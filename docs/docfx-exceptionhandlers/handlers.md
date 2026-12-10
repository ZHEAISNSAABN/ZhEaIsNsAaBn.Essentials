# The handlers

| Handler | Catches | Error code | Category | Default status |
|---|---|---|---|---|
| `JsonExceptionHandler` | `JsonException` | `InvalidJson` | `Validation` | 400 |
| `BusinessExceptionHandler` | `UnauthorizedAccessException` | `Unauthorized` | `Security` | 401 |
| `ExternalServiceExceptionHandler` | `HttpRequestException` | `BadGateway` | `ExternalService` | 502 |
| `ExternalServiceExceptionHandler` | `TaskCanceledException` | `GatewayTimeout` | `ExternalService` | 504 |
| `FallbackExceptionHandler` | everything else | `Unknown` | `General` | 500 |

Default statuses come from `APIResponsesSettings`; your `MapCode` / `MapCategory` overrides apply to handlers exactly as they do to returned errors.

## Notes per handler

- **JSON** — a malformed request body or a type mismatch during deserialization. The client fixes the body; the status is 400, not 500.
- **Business** — `UnauthorizedAccessException` answers `CommonErrors.Unauthorized`, so its localized texts come from LayerResponse's built-in resources.
- **External service** — a failed call to another service is a gateway problem (502), a timeout is 504. In Development the `BadGateway` message includes the HTTP error text; in Production it never leaks internals. A request the client aborted never reaches this handler: ASP.NET Core's exception middleware answers 499 itself.
- **Fallback** — answers `Error.Unknown(exception)`: code `Unknown`, status 500, the exception attached for logging. It always returns handled, so nothing escapes as an HTML error page.

## Logging

Every handled exception is logged at Error level with the request path, method and trace id, under the handler's own category (compiled `LoggerMessage` delegates, EventIds 1, 4, 5, 6). EventIds 2 and 3 stay reserved for the parked validation and database handlers, so log queries keep their meaning when those packages arrive.

## Problem details

Status-code pages and `Results.Problem` go through `IProblemDetailsWriter`. `Build()` registers a writer ahead of the default that answers with the envelope: the response's own status, one error whose code is the status name (`NotFound`, `Unauthorized`, …; `HttpStatusError` for unnamed statuses), the problem title or detail as the message, and the trace/transaction ids. One JSON shape for the whole API.
