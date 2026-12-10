# Status mapping

`APIResponsesSettings.StatusFor` chooses the HTTP status from the first real error (entries equal to `Error.None` are skipped), in this order:

1. Your `MapCode` mapping for `Error.Code`.
2. An `HttpStatusError` error answers with the status in its `Status` argument (100–599).
3. Default codes (below).
4. Your `MapCategory` mapping for `Error.Type`, then default categories.
5. `Fallback` — 400 unless you change it.

Codes and categories ignore case.

## Default codes

| Code | Status |
|---|---|
| `ValidationFailed`, `InvalidJson` | 400 |
| `Unauthorized`, `UnAuthorized` | 401 |
| `Forbidden` | 403 |
| `NotFound` | 404 |
| `Conflict`, `UniqueConstraintViolation`, `UniqueConstraint`, `ConcurrencyException` | 409 |
| `OperationHasBeenCanceled` | 499 |
| `Unknown`, `Undocumented` | 500 |
| `BadGateway` | 502 |
| `Unavailable` | 503 |
| `GatewayTimeout` | 504 |

## Default categories

| Category (`Error.Type`) | Status |
|---|---|
| `Validation`, `Business` | 400 |
| `Security` | 403 |
| `Conflict` | 409 |
| `ExternalService` | 502 |
| `Availability` | 503 |
| `DatabaseError`, `Unknown`, `Exception` | 500 |

## Your overrides

```csharp
builder.Services.AddAPIResponses(s => s
    .MapCode("PolicyExpired", HttpStatusCode.Gone)
    .MapCategory("Billing", HttpStatusCode.PaymentRequired));
```

A code mapping beats every default and every category; a category mapping applies only when no code mapping (yours or default) matches. Without `AddAPIResponses`, the defaults apply.

## When the mapping runs

A conversion maps with the defaults immediately. When the result executes, a status that came from errors is mapped again with your registered settings — so the HTTP status and the body's `status` always agree, and registering `AddAPIResponses` after the conversion still counts. An explicitly set status (`Ok()`, `BadRequest(...)`) is never remapped.
