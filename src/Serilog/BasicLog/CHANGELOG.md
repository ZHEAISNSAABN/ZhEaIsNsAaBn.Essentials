# Changelog

## 0.9.0

First release.

- Granular registration pieces with an `AddBasicLog` umbrella: console defaults (bootstrap logger, console sink only - Compact JSON outside Development, readable template in Development - level overrides, `ReadFrom.Configuration`), enrichment (log context, machine name, thread id, Activity trace/span, service/environment properties), destructuring/redaction, and request-logging services. Pieces compose and are idempotent; shared `BasicLogOptions`, `BasicLog` configuration section, `ConfigureSerilog` escape hatch.
- `[LogIgnore]` attribute (omit or mask) honoured by the destructuring policy recursively through nested objects and collections; class-level marks destructure as the type name. Sensitive-name masking (password, token, Authorization, ...) as the safety net at any depth.
- `UseBasicRequestLogging`: correlation id (`X-Request-Id` honoured or generated, `HttpContext.Items["transId"]`, response header, log-context properties) and one request-completion log with level by outcome; health-check paths skipped.
- Request-audit store abstraction: `IRequestLogStore` (insert at request start, complete at request end), flat `RequestLogEntry`/`RequestLogCompletion` records, body capture with `[LogIgnore]` stripping and sensitive-name redaction, buffered background writer by default. Storage is entirely the application's implementation - no vendor sinks are bundled, and capture activates only when a store is registered.
