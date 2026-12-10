# FAQ

## How do I handle exceptions globally in ASP.NET Core and return JSON?

Register `AddCustomExceptionHandlers().Build()` and call `app.UseExceptionHandler()`. Every escaped exception answers with the `BaseResponse` envelope (status, coded errors, trace/transaction ids) instead of an HTML error page.

## How do I return the same error shape for exceptions and validation errors?

Use this package with `ZhEaIsNsAaBn.AspNetCore.APIResponses`: returned errors convert through `ToAPI`, exceptions through these handlers, and both pick their status from `APIResponsesSettings` — the same code gives the same status and shape either way.

## Why does my handler never run?

Two usual causes: `Build()` was not called (nothing registers before it), or the handler was recorded after `Build()` — that throws, because the fallback is already registered. Record every handler first, then `Build()` once.

## How do I change the status a handler answers?

Map the error code: `builder.Services.AddAPIResponses(s => s.MapCode("BadGateway", HttpStatusCode.ServiceUnavailable))`. Handlers and returned errors share the mapping.

## What answers a bare 404 (no exception)?

With `app.UseStatusCodePages()`, the problem-details writer registered by `Build()` answers a `BaseResponse` with status 404 and a `NotFound` error — the same envelope as everything else.

## Are handler messages localized?

Yes, when `AddErrorLocalization()` is registered and `UseErrorLocalization()` runs first. The built-in texts ship in English, Arabic, German, Spanish, French and Portuguese; your own sources override them.

## Where are the FluentValidation and database handlers?

Parked. Validation failures are ordinary errors in this bundle (`BaseResponse.FromValidation`), and the EFCore database handler returns when the infrastructure packages join Essentials. Log EventIds 2 and 3 stay reserved for them.

## What happens when the client disconnects mid-request?

Nothing here: a client-aborted request never reaches these handlers — the exception middleware answers 499 itself. The `GatewayTimeout` handler is for the other direction: your code waiting on an external service that timed out.
