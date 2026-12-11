# Changelog

## 0.9.1
Analyzer cleanup from the SlopThreshold 2.3.0 adoption (named arguments, trailing commas, documentation fixes). No API or behavior changes.

## 0.9.0

First public release, ported from `ZhEaIsNsAaBn.Libraries.V1` and adapted to Essentials `Error` / `CommonErrors`.

- Fluent registration: `AddCustomExceptionHandlers().WithHandler<T>().Build()` — built-ins first (JSON, business, external service), extras in call order, `FallbackExceptionHandler` last; duplicates register once; recording after `Build()` throws.
- Handlers answer with the `BaseResponse` envelope and pick their status through `APIResponsesSettings`, the same mapping returned errors use.
- `BusinessExceptionHandler` answers `CommonErrors.Unauthorized` (401); `JsonExceptionHandler` answers `InvalidJson` (400); `ExternalServiceExceptionHandler` answers `BadGateway` (502) / `GatewayTimeout` (504); the fallback answers `Error.Unknown` (500).
- Problem-details responses (status-code pages, `Results.Problem`) are written as the same envelope with the real status.
- Built-in error texts (`InvalidJson`, `BadGateway`, `GatewayTimeout`) in English, Arabic, German, Spanish, French and Portuguese, registered for `AddErrorLocalization`.
- Not in this release: the V1 FluentValidation handler and the EFCore database handler — parked until their packages join Essentials. Log EventIds 2 and 3 stay reserved for them.
