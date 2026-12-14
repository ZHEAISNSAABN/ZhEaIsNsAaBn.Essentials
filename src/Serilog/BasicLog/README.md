# ZhEaIsNsAaBn.Serilog.BasicLog

Serilog defaults for ASP.NET Core without the fat: a bootstrap logger, one console sink (Compact JSON in production, readable text in Development), correlation and enrichment wired correctly, `[LogIgnore]` destructuring with sensitive-name redaction, one request-completion log - and an opt-in request-audit store abstraction whose storage you implement against your own database. No vendor sinks are bundled; plug in any sink you bring through the `WithSink` verb.

## Key features

- **Fluent builder** - `AddBasicLog()` returns a builder; no verbs means every default, naming a piece verb (`WithConsoleSink`, `WithEnrichment`, ...) switches to explicit selection, and `WithDefaults()` composes the default set with your extras. `Build()` is idempotent - defaults plus extras never double-register.
- **`[LogIgnore]`** - mark a property (omit, or mask as `"***"`) or a whole type; destructuring and audit capture honour it recursively, through nested objects and collections. Sensitive names (`password`, `token`, `Authorization`, ...) are masked at any depth as the safety net.
- **Correlation done once** - inbound `X-Request-Id` honoured or generated, set on `HttpContext.Items["transId"]` (the APIResponses envelope reads it), the response header, and every log event of the request, alongside Activity `TraceId`/`SpanId`.
- **One completion log** - method, route template (not raw path), status, elapsed; Information for 2xx/3xx, Warning for 4xx, Error for 5xx/exceptions. Health-check paths are skipped.
- **Request audit, your storage** - implement `IRequestLogStore` (insert at request start, complete at request end; an entry with no completion means the process died mid-request). Bodies are captured stripped and redacted, writes are buffered off the request path by default, and store failures never break a request. No store registered = no body buffering at all.
- **Sink durability contract** - a sink you bring through `WithSink(...)` is taken as-is, never wrapped: durability semantics belong to the sink's owner, and an async queue can drop under load, so it is never imposed. Async is explicit opt-in (`WithSink(sink, async: true)` or `WithAsyncSink(...)`). BasicLog's own verbs may be opinionated: `WithFileSink(...)` writes behind the async queue by default (`async: false` opts out), and the console sink stays direct because it is the bootstrap/fallback path.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.Serilog.BasicLog
```

Targets .NET 8 and .NET 10. Depends on the Serilog family (console, file and async sinks, Compact JSON formatter, machine/thread enrichers) and the ASP.NET Core shared framework.

## How to use

The one-line path - every default:

```csharp
var builder = WebApplication.CreateBuilder( args );

builder.AddBasicLog().Build();

var app = builder.Build();

app.UseRouting();
app.UseBasicRequestLogging();
```

Or say exactly what you want. Naming any piece verb switches to explicit selection - only the named pieces register:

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
```

Defaults plus extras compose through `WithDefaults()`:

```csharp
builder.Services.AddBasicLog()
       .WithDefaults()
       .WithFileSink( "logs/app.log" )          // daily rolling, async by default
       .WithSink( mySink )                       // your sink, taken as-is
       .Build();
```

| Verb | What it registers |
|---|---|
| *(no verbs)* / `WithDefaults()` | Console sink + bootstrap logger, default enrichment, destructuring, request-logging services |
| `WithConsoleSink()` / `(format)` / `(outputTemplate)` | Bootstrap logger, console sink (format by environment), level defaults + framework overrides, `ReadFrom.Configuration` |
| `WithFileSink(path, ...)` | Rolling file sink (daily, 100 MB, 31 files by default; async queue unless `async: false`) |
| `WithAsyncSink(configure, ...)` | Your sink configuration behind the async queue (explicit opt-in) |
| `WithSink(sink)` / `WithSink(configure)` | Any sink you bring, taken as-is; `async: true` opts into the queue |
| `WithEnrichment()` / `WithEnrichment(e => ...)` | Log context, machine name, thread id, process id, Activity trace/span, service/environment properties, custom properties and enrichers |
| `WithDestructuring()` | `[LogIgnore]` destructuring policy + sensitive-name masking, depth/collection caps |
| `WithRequestLogging()` | Shared options + scoped `IRequestLogContext` (middleware: `UseBasicRequestLogging()`) |
| `WithRequestStore<TStore>(...)` | Request-audit capture against your `IRequestLogStore` implementation |
| `ReadFromConfiguration(configuration)` | Binds the `BasicLog` section (verbs override configuration) |
| `WithMinimumLevel(...)` / `WithLevelOverride(...)` / `WithSensitiveNames(...)` | Level and redaction tuning |
| `ConfigureSerilog(...)` / `ConfigureOptions(...)` | Escape hatches, applied last / over the shared options |

Already configure Serilog yourself? Take only the pieces you want and apply them to your own configuration:

```csharp
builder.Services.AddBasicLog().WithDestructuring().WithoutHostIntegration().Build();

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

Omit (the default) removes the property entirely. On a class, the value destructures as the type name only. Properties named like secrets (`password`, `token`, `apiKey`, `otp`, ...) are masked even without the attribute; add your own names with `WithSensitiveNames(...)` or configuration.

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

builder.Services.AddBasicLog()
       .WithDefaults()
       .WithRequestStore<SqlRequestLogStore>()
       .Build();
```

Capture notes:

- Bodies are stripped (`[LogIgnore]`, when the DTO type is known through `RequestLogOptions.RequestBodyTypeResolver` / `ResponseBodyTypeResolver`) and redacted (sensitive names) before they reach your store; headers likewise. Bodies are capped (64 KB default) with a truncation marker.
- Writes are buffered through a bounded channel by default - insert and completion stay in order, store latency stays off the request path, and a full queue drops the oldest write (counted in a warning) instead of growing memory. `o.Buffered = false` awaits the store inline.
- `IRequestLogContext` (scoped) exposes the correlation id and, once the insert is confirmed, the audit entry id. In buffered mode the id may still be `null` while the request runs.
- Store exceptions are caught and logged; auditing never breaks a request.

## Configuration

`ReadFromConfiguration(builder.Configuration)` binds the `BasicLog` section (the `WebApplicationBuilder` entry point captures configuration automatically); verbs override configuration regardless of call order. The standard `Serilog` section is also read (`ReadFrom.Configuration`) and overrides the defaults - when it declares its own `WriteTo` sinks, no console sink is added on top.

```json
{
  "BasicLog": {
    "MinimumLevel": "Information",
    "LevelOverrides": { "Microsoft.EntityFrameworkCore": "Warning" },
    "SensitiveNames": [ "nationalId" ]
  }
}
```

The escape hatch runs last, for anything the verbs do not cover:

```csharp
builder.Services.AddBasicLog()
       .WithDefaults()
       .ConfigureSerilog( configuration => configuration.WriteTo.Sink( mySink ) )
       .Build();
```

## Companions

[LayerResponse](https://hassanragai.dev/Documentations/Essentials/LayerResponse/) (the result type), [APIResponses](https://hassanragai.dev/Documentations/Essentials/APIResponses/) (the HTTP envelope; its `TransId` is the correlation id this package sets), and [ExceptionHandlers](https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/) (exceptions in the same envelope).
