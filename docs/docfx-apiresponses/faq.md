# FAQ

## How do I map a LayerResponse to an HTTP status code in ASP.NET Core?

Convert it: `((BaseResponse<Order>)result).ToAPI(HttpContext)`. The status comes from the first error's code (your `MapCode` overrides, then defaults like `NotFound` 404), then its category, then the fallback. See [Status mapping](status-mapping.md).

## How do I return validation errors from an ASP.NET Core API?

Build one `Error` per field (code = field name, category `Validation`) and return `BaseResponse.FromValidation(errors).ToAPI(HttpContext)` — 400 with the errors, 200 when the list is empty.

## How do I localize API error messages per request?

Register `AddErrorLocalization()` and call `app.UseErrorLocalization()` first in the pipeline. Errors gain `localizedMessage` in the request culture and the response sets `Content-Language`. Your `.resx` texts (keyed by error code) override the built-ins. See [Localization](localization.md).

## Why does my success response have status 200 when the data is 0 or false?

Because `0` and `false` are real answers, not missing ones. A successful `LayerResponse<T>` always converts to 200 with its data, including `0`, `false`, `null` and empty lists.

## How do I change the status for one error code?

`builder.Services.AddAPIResponses(s => s.MapCode("PolicyExpired", HttpStatusCode.Gone))`. Code mappings beat defaults and categories; `MapCategory` covers a whole `Error.Type`.

## What is HttpStatusError?

The error built when a non-2xx `BaseResponse` without errors converts back to a `LayerResponse`. Its `Status` argument holds the HTTP status, and `StatusFor` answers with that status, so the round trip keeps it.

## Does this package handle exceptions?

No — that is `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers`, which answers escaped exceptions and problem-details responses in this same envelope. The two packages share `APIResponsesSettings`, so returned errors and exceptions map to the same statuses.
