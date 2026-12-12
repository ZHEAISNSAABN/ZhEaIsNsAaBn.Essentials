# Getting started

## One call, or pick the pieces

`AddBasicLog()` composes every default piece. Each piece is also independently registrable, and pieces are idempotent: calling the umbrella and then a piece (or a piece twice) never double-registers a sink, enricher or policy. All pieces share one `BasicLogOptions` and accept the same optional configure action.

| Piece | Registration | What it does |
| --- | --- | --- |
| Umbrella | `builder.AddBasicLog()` | All pieces below with the defaults |
| Console | `builder.AddBasicLogConsole()` | Bootstrap logger, console sink (Compact JSON outside Development, readable template in Development), level defaults and overrides, `Serilog` configuration section |
| Enrichment | `builder.AddBasicLogEnrichment()` | `FromLogContext`, machine name, thread id, Activity `TraceId`/`SpanId`, `ServiceName`/`ServiceVersion`/`Environment` |
| Destructuring | `builder.AddBasicLogDestructuring()` | `[LogIgnore]` destructuring policy + sensitive-name redaction defaults |
| Request logging | `builder.AddBasicLogRequestLogging()` | Options + correlation services for `UseBasicRequestLogging()` |
| Request audit | `services.AddRequestLogStore<TStore>()` | Opt-in capture into your own store |

If you configure Serilog yourself, register only the pieces you want and apply them to your own `LoggerConfiguration`:

```csharp
builder.AddBasicLogDestructuring();   // just [LogIgnore] + redaction

// inside your own Serilog setup:
configuration.ApplyBasicLogPieces( serviceProvider );
```

## Keep secrets out of logs with [LogIgnore]

```csharp
public sealed class LoginRequest
{
    public string UserName { get; set; } = "";

    [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
    public string Password { get; set; } = "";

    [ LogIgnore ]
    public string InternalNote { get; set; } = "";
}

logger.Information( "Login {@Request}", request );
// Password renders as "***", InternalNote is omitted - recursively, also in collections.
```

On a class, `[LogIgnore]` destructures as the type name only. Independently of attributes, a default sensitive-name list (`Authorization`, `Cookie`, `password`, `token`, `apiKey`, and friends, case-insensitive) is masked in destructured objects, captured bodies and captured headers. Add your own names through `BasicLogOptions.SensitiveNames` or configuration.

## Request logging and correlation

```csharp
var app = builder.Build();
app.UseBasicRequestLogging();
```

The middleware honours an inbound `X-Request-Id` (or generates one), pushes `TransId`/`TraceId` into the Serilog log context, sets the response `X-Request-Id` header, and stores the id in `HttpContext.Items["transId"]` - the same slot the APIResponses `BaseResponse` envelope reads, so logs and API answers share one transaction id. Each request ends with one completion log (method, route template, status code, elapsed milliseconds) at Information for 2xx/3xx, Warning for 4xx, Error for 5xx and exceptions. Health-check paths (`/health`, `/healthz`, `/ready`, `/live` by default) are neither logged nor captured.

## Request-audit capture (you own the storage)

Capture activates only when a store is registered; without one there is zero body buffering. Essentials ships no storage - implement `IRequestLogStore` against your own database:

```csharp
public sealed class SqlRequestLogStore : IRequestLogStore
{
    public async Task<Guid> InsertAsync( RequestLogEntry entry, CancellationToken cancellationToken )
    {
        // INSERT the pending row (started-at, method, path, trans id, redacted headers/body);
        // return its id. A row with no completion means the process died mid-request.
    }

    public async Task CompleteAsync( Guid id, RequestLogCompletion completion, CancellationToken cancellationToken )
    {
        // UPDATE the row with status code, elapsed time, response body, exception fields.
    }
}

builder.Services.AddRequestLogStore<SqlRequestLogStore>();
```

Bodies are size-capped (64 KB by default, truncated with a marker), `[LogIgnore]`-stripped and name-redacted before they reach your store. JSON body stripping is serialized-name aware (`JsonPropertyName` renames and casing differences are honoured); because the middleware sees raw JSON, tell it the DTO type when you want attribute stripping:

```csharp
builder.Services.AddRequestLogStore<SqlRequestLogStore>( options =>
{
    options.RequestBodyTypeResolver = context => typeof( LoginRequest );
} );
```

Without a resolver, sensitive-name redaction still applies. By default writes go through a bounded background queue (single reader, order preserved, flushed on shutdown) so store latency stays off the request path; set `RequestLogOptions.Buffered = false` for direct writes. Store failures are caught and logged, never breaking the request. The scoped `IRequestLogContext` exposes the audit row id and the transaction id; in buffered mode the id may still be null while the request runs.

## Configuration

```json
{
  "BasicLog": {
    "MinimumLevel": "Information",
    "LevelOverrides": { "Microsoft": "Warning" },
    "ConsoleFormat": "Auto",
    "ServiceName": "orders-api",
    "SensitiveNames": [ "iban" ]
  },
  "Serilog": {
    "MinimumLevel": { "Default": "Debug" }
  }
}
```

The `BasicLog` section binds the options; the standard `Serilog` section is read as usual and wins for sinks and levels it defines. Fluent configuration wins over both, and `BasicLogOptions.ConfigureSerilog` is the escape hatch applied after every default.
