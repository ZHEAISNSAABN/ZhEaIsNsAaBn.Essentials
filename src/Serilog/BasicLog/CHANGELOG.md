# Changelog

## 0.9.0

First release.

- Fluent builder registration: `AddBasicLog()` returns a builder - no verbs registers every default (console sink with bootstrap logger, Compact JSON outside Development and readable template in Development, level overrides, `ReadFrom.Configuration`, enrichment, destructuring, request-logging services); naming a piece verb (`WithConsoleSink`, `WithFileSink`, `WithEnrichment`, `WithDestructuring`, `WithRequestLogging`, `WithRequestStore<TStore>`) switches to explicit selection, and `WithDefaults()` composes the default set with extras. `Build()` is idempotent. `ReadFromConfiguration` binds the `BasicLog` section and verbs override configuration; `ConfigureSerilog` is the escape hatch applied last.
- Sink verbs: console (format or output template), rolling file (daily, size cap, retained count; async queue by default with `async: false` opt-out), async wrapper, and `WithSink` for any sink the application brings. Consumer sinks are taken as-is and never force-wrapped - async is explicit opt-in (`async: true`) because durability semantics belong to the sink owner; the console sink stays direct as the bootstrap/fallback path. No vendor sinks are bundled.
- Enrichment verbs: log context, machine name, thread id, process id, environment name, Activity trace/span, service name/version, custom properties, and custom enrichers (instance or DI-resolved type).
- `[LogIgnore]` attribute (omit or mask) honoured by the destructuring policy recursively through nested objects and collections; class-level marks destructure as the type name. Sensitive-name masking (password, token, Authorization, ...) as the safety net at any depth.
- `UseBasicRequestLogging`: correlation id (`X-Request-Id` honoured or generated, `HttpContext.Items["transId"]`, response header, log-context properties) and one request-completion log with level by outcome; health-check paths skipped.
- Request-audit store abstraction: `IRequestLogStore` (insert at request start, complete at request end), flat `RequestLogEntry`/`RequestLogCompletion` records, body capture with `[LogIgnore]` stripping and sensitive-name redaction, buffered background writer by default. Storage is entirely the application's implementation, and capture activates only when a store is registered.
