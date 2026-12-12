# ZhEaIsNsAaBn.Serilog.BasicLog

Serilog defaults for ASP.NET Core without the fat: a bootstrap logger, one console sink (Compact JSON in production, readable text in Development), correlation and enrichment wired correctly, `[LogIgnore]` destructuring with sensitive-name redaction, one request-completion log - and an opt-in request-audit store abstraction whose storage you implement against your own database. No vendor sinks are bundled; add Seq, SQL, or anything else yourself through the escape hatch.

## Key features

- **One call or pick your pieces** - `AddBasicLog()` composes every default; each piece (`AddBasicLogConsole`, `AddBasicLogEnrichment`, `AddBasicLogDestructuring`, `AddBasicLogRequestLogging`) registers independently and idempotently, so umbrella-plus-piece never double-registers.
- **`[LogIgnore]`** - mark a property (omit, or mask as `"***"`) or a whole type; destructuring and audit capture honour it recursively, through nested objects and collections. Sensitive names (`password`, `token`, `Authorization`, ...) are masked at any depth as the safety net.
- **Correlation done once** - inbound `X-Request-Id` honoured or generated, set on `HttpContext.Items["transId"]` (the APIResponses envelope reads it), the response header, and every log event of the request, alongside Activity `TraceId`/`SpanId`.
- **One completion log** - method, route template (not raw path), status, elapsed; Information for 2xx/3xx, Warning for 4xx, Error for 5xx/exceptions. Health-check paths are skipped.
- **Request audit, your storage** - implement `IRequestLogStore` (insert at request start, complete at request end; an entry with no completion means the process died mid-request). Bodies are captured stripped and redacted, writes are buffered off the request path by default, and store failures never break a request. No store registered = no body buffering at all.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.Serilog.BasicLog
```

Targets .NET 8 and .NET 10. Depends on Serilog (console sink, Compact JSON formatter, machine/thread enrichers) and the ASP.NET Core shared framework.

## How to use

The one-line path:

```csharp
var builder = WebApplication.CreateBuilder( args );

builder.AddBasicLog();

var app = builder.Build();

app.UseRouting();
app.UseBasicRequestLogging();
```

Or pick only what you need:

| Piece | What it registers |
|---|---|
| `AddBasicLogConsole()` | Bootstrap logger, console sink (format by environment), level defaults + framework overrides, `ReadFrom.Configuration` |
| `AddBasicLogEnrichment()` | Log context, machine name, thread id, Activity trace/span, service/environment properties |
| `AddBasicLogDestructuring()` | `[LogIgnore]` destructuring policy + sensitive-name masking, depth/collection caps |
| `AddBasicLogRequestLogging()` | Shared options + scoped `IRequestLogContext` (middleware: `UseBasicRequestLogging()`) |
| `AddRequestLogStore<TStore>()` | Request-audit capture against your `IRequestLogStore` implementation |

Already configure Serilog yourself? Take only the destructuring piece and apply it to your own configuration:

```csharp
builder.AddBasicLogDestructuring( o => o.InstallHostIntegration = false );
builder.Host.UseSerilog( ( context, services, configuration ) =>
    configuration.ApplyBasicLogPieces( services )
                 .WriteTo.Console() );
```

## [LogIgnore]

```csharp
public sealed class LoginRequest
{
    public string UserName { get; set; } = "";

    [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
    public string Password { get; set; } = "";
}

Log.Information( "Login {@Request}", request );   // Password renders as "***"
```

Omit (the default) removes the property entirely. On a class, the value destructures as the type name only. Properties named like secrets (`password`, `token`, `apiKey`, `otp`, ...) are masked even without the attribute; add your own names through `BasicLogOptions.SensitiveNames`.

## Request audit store

```csharp
public sealed class SqlRequestLogStore( AppDbContext db ) : IRequestLogStore
{
    public async Task<Guid> InsertAsync( RequestLogEntry entry, CancellationToken cancellationToken )
    {
        var row = new RequestLogRow { /* map entry fields, Status = "Pending" */ };
        db.RequestLogs.Add( row );
        await db.SaveChangesAsync( cancellationToken );
        return row.Id;
    }

    public async Task CompleteAsync( Guid id, RequestLogCompletion completion, CancellationToken cancellationToken )
    {
        var row = await db.RequestLogs.FindAsync( [ id ], cancellationToken );
        if ( row is null ) { return; }
        /* map completion fields, set final status */
        await db.SaveChangesAsync( cancellationToken );
    }
}

builder.Services.AddRequestLogStore<SqlRequestLogStore>();
```

Capture notes:

- Bodies are stripped (`[LogIgnore]`, when the DTO type is known through `RequestLogOptions.RequestBodyTypeResolver` / `ResponseBodyTypeResolver`) and redacted (sensitive names) before they reach your store; headers likewise. Bodies are capped (64 KB default) with a truncation marker.
- Writes are buffered through a bounded channel by default - insert and completion stay in order, store latency stays off the request path, and a full queue drops the oldest write (counted in a warning) instead of growing memory. `RequestLogOptions.Buffered = false` awaits the store inline.
- `IRequestLogContext` (scoped) exposes the correlation id and, once the insert is confirmed, the audit entry id. In buffered mode the id may still be `null` while the request runs.
- Store exceptions are caught and logged; auditing never breaks a request.

## Configuration

Options bind from the `BasicLog` configuration section; fluent configure actions run after binding and win. The standard `Serilog` section is also read (`ReadFrom.Configuration`) and overrides the defaults - when it declares its own `WriteTo` sinks, no console sink is added on top.

```json
{
  "BasicLog": {
    "MinimumLevel": "Information",
    "LevelOverrides": { "Microsoft.EntityFrameworkCore": "Warning" },
    "SensitiveNames": [ "nationalId" ]
  }
}
```

The escape hatch runs last, for sinks BasicLog does not bundle:

```csharp
builder.AddBasicLog( o => o.ConfigureSerilog = configuration =>
    configuration.WriteTo.Seq( "http://localhost:5341" ) );   // your package, your choice
```

## Companions

[LayerResponse](https://hassanragai.dev/Documentations/Essentials/LayerResponse/) (the result type), [APIResponses](https://hassanragai.dev/Documentations/Essentials/APIResponses/) (the HTTP envelope; its `TransId` is the correlation id this package sets), and [ExceptionHandlers](https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/) (exceptions in the same envelope).
