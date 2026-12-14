# Getting started

## The builder: defaults, explicit pieces, or both

`AddBasicLog()` returns a fluent builder. Call no verbs and `Build()` registers every default. Name a piece verb and registration switches to explicit selection - only the named pieces register. `WithDefaults()` adds the default set explicitly, so defaults and extras compose. `Build()` is idempotent: calling it twice, or building a second builder over the same services, never double-registers a sink, enricher or policy.

```csharp
builder.Services.AddBasicLog()
       .ReadFromConfiguration( builder.Configuration )
       .WithConsoleSink()
       .WithEnrichment( e => e.WithMachineName()
                              .WithThreadId()
                              .WithProcessId()
                              .WithTrace()
                              .WithServiceName( "GeneralClaims" ) )
       .WithDestructuring()
       .WithRequestLogging()
       .WithRequestStore<MyDbRequestLogStore>( o => o.Buffered = true )
       .Build();

app.UseBasicRequestLogging();
```

| Verb | What it registers |
| --- | --- |
| *(no verbs)* / `WithDefaults()` | Console sink + bootstrap logger, default enrichment, destructuring, request-logging services |
| `WithConsoleSink()` / `(format)` / `(outputTemplate)` | Bootstrap logger, console sink (Compact JSON outside Development, readable template in Development), level defaults and overrides, `Serilog` configuration section |
| `WithFileSink(path, ...)` | Rolling file sink: daily rolling, 100 MB per file, 31 files kept by default |
| `WithAsyncSink(configure, ...)` | Your sink configuration behind the async queue |
| `WithSink(sink)` / `WithSink(configure)` | Any sink you bring, taken as-is |
| `WithEnrichment()` / `WithEnrichment(e => ...)` | `FromLogContext`, machine name, thread id, process id, environment name, Activity `TraceId`/`SpanId`, `ServiceName`/`ServiceVersion`, custom properties and enrichers |
| `WithDestructuring()` | `[LogIgnore]` destructuring policy + sensitive-name redaction defaults |
| `WithRequestLogging()` | Options + correlation services for `UseBasicRequestLogging()` |
| `WithRequestStore<TStore>(...)` | Opt-in capture into your own store |
| `ReadFromConfiguration(configuration)` | Binds the `BasicLog` section; verbs override configuration |
| `WithMinimumLevel(...)` / `WithLevelOverride(...)` / `WithSensitiveNames(...)` | Level and redaction tuning |
| `ConfigureSerilog(...)` / `ConfigureOptions(...)` | Escape hatches |

The `WebApplicationBuilder` entry point (`builder.AddBasicLog()`) captures `builder.Configuration` automatically; the `IServiceCollection` entry point binds configuration only through the `ReadFromConfiguration` verb.

### The sink durability contract

A sink you bring through `WithSink(...)` is taken as-is - BasicLog never wraps a consumer sink, because durability semantics belong to the sink's owner and an async queue can drop under load, so it is never imposed. Async is explicit opt-in: `WithSink(sink, async: true)` or the `WithAsyncSink(...)` verb. BasicLog's own verbs may be opinionated: `WithFileSink(...)` writes behind the async queue by default (file latency stays off the request path; `async: false` opts out when every event must reach the file before the call returns), and the console sink stays direct because it is the bootstrap/fallback path.

If you configure Serilog yourself, register only the pieces you want and apply them to your own `LoggerConfiguration`:

```csharp
builder.Services.AddBasicLog().WithDestructuring().WithoutHostIntegration().Build();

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

On a class, `[LogIgnore]` destructures as the type name only. Independently of attributes, a default sensitive-name list (`Authorization`, `Cookie`, `password`, `token`, `apiKey`, and friends, case-insensitive) is masked in destructured objects, captured bodies and captured headers. Add your own names with `WithSensitiveNames(...)` or configuration.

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

builder.Services.AddBasicLog()
       .WithDefaults()
       .WithRequestStore<SqlRequestLogStore>()
       .Build();
```

Bodies are size-capped (64 KB by default, truncated with a marker), `[LogIgnore]`-stripped and name-redacted before they reach your store. JSON body stripping is serialized-name aware (`JsonPropertyName` renames and casing differences are honoured); because the middleware sees raw JSON, tell it the DTO type when you want attribute stripping:

```csharp
builder.Services.AddBasicLog()
       .WithDefaults()
       .WithRequestStore<SqlRequestLogStore>( options =>
       {
           options.RequestBodyTypeResolver = context => typeof( LoginRequest );
       } )
       .Build();
```

Without a resolver, sensitive-name redaction still applies. By default writes go through a bounded background queue (single reader, order preserved, flushed on shutdown) so store latency stays off the request path; set `o.Buffered = false` for direct writes. Store failures are caught and logged, never breaking the request. The scoped `IRequestLogContext` exposes the audit row id and the transaction id; in buffered mode the id may still be null while the request runs.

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

The `BasicLog` section binds the options; the standard `Serilog` section is read as usual and wins for sinks and levels it defines. Verbs win over both, and `ConfigureSerilog(...)` is the escape hatch applied after every default.
