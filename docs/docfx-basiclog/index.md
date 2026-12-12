# ZhEaIsNsAaBn.Serilog.BasicLog

Lean Serilog defaults for ASP.NET Core, plus an opt-in request-audit capture: bootstrap logger, console sink (Compact JSON outside Development, readable template in Development), correlation and enrichment on every event, `[LogIgnore]` destructuring and body stripping, sensitive-name redaction, one request-completion log per request, and a store abstraction where you own the storage. No vendor sinks are bundled.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.Serilog.BasicLog
```

Targets `net8.0` and `net10.0`. Depends on the Serilog family and the ASP.NET Core shared framework.

## Quick start

```csharp
builder.AddBasicLog().Build();    // every default: console, enrichment, destructuring, request logging

var app = builder.Build();
app.UseBasicRequestLogging();     // correlation + one completion log per request
```

Every log event then carries `TransId`, `TraceId`, `MachineName`, `ThreadId`, `ServiceName`, `ServiceVersion` and `Environment`, and each request ends with one completion log at a level chosen by outcome. The transaction id aligns with the APIResponses `BaseResponse` envelope.

Want only some pieces, or defaults plus extras? The builder says it in verbs:

```csharp
builder.Services.AddBasicLog()
       .WithDefaults()
       .WithFileSink( "logs/app.log" )
       .WithRequestStore<MyDbRequestLogStore>()
       .Build();
```

## What to read next

- [Getting started](getting-started.md): the builder verbs, `[LogIgnore]`, request-audit capture, configuration.
- API Reference: generated from the XML documentation.
