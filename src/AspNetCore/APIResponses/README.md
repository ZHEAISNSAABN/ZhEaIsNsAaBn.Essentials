# ZhEaIsNsAaBn.AspNetCore.APIResponses

Your services return `LayerResponse` results; your API still needs HTTP status codes, a stable JSON shape, and error texts in the caller's language. This package is that edge: it turns a `LayerResponse` into one `BaseResponse` envelope — HTTP status, coded errors, trace and transaction ids — maps error codes and categories to statuses, and localizes the errors per request.

## Key features

- **One envelope** — `BaseResponse` / `BaseResponse<T>`: `status`, `errors`, `message`, `transId`, `traceId`, plus `data` on the generic.
- **Status from the error** — the first error's `Code` (your mapping, then defaults), then its category (`Error.Type`), then a fallback. `CommonErrors` codes map out of the box: `ValidationFailed` 400, `Unauthorized` 401, `Forbidden` 403, `NotFound` 404, `Conflict` 409, `Unavailable` 503, `Unknown`/`Undocumented` 500.
- **Per-request localization** — `AddErrorLocalization()` + `UseErrorLocalization()` fill each error's `LocalizedMessage` in the request culture and set `Content-Language` to the locales actually used. Built-in texts for `CommonErrors` and `HttpStatusError` ship in English, Arabic, German, Spanish, French and Portuguese; your own resource files override them.
- **Validation as errors** — `FromValidation(errors)` answers 400 with the errors, 200 when there are none. No separate validation-response types.
- **Round trip** — a `BaseResponse` converts back to a `LayerResponse` (2xx = success), so clients and layers speak the same language.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.AspNetCore.APIResponses
```

Targets .NET 8 and .NET 10. Depends on `ZhEaIsNsAaBn.LayerResponse` and the ASP.NET Core shared framework only.

## How to use

```csharp
var builder = WebApplication.CreateBuilder(args);

// Optional: override statuses. Without this call the defaults apply.
builder.Services.AddAPIResponses(s => s.MapCode("PolicyExpired", HttpStatusCode.Gone));

// Optional: localize error texts per request (default cultures: en, ar).
builder.Services.AddErrorLocalization(s => s.Cultures("en", "ar", "fr")
                                            .AddResources(AppErrors.ResourceManager));

var app = builder.Build();
app.UseErrorLocalization();   // first, before UseExceptionHandler
```

In an endpoint, convert the layer result and return it:

```csharp
[HttpGet("{id}")]
public IActionResult Get(int id) => ((BaseResponse<Order>)_orders.Get(id)).ToAPI(HttpContext);
```

A failure answers with the mapped status and the errors; a success answers 200 with `data` — including when the data is `0`, `false` or an empty list. An error converts directly too:

```csharp
BaseResponse response = CommonErrors.NotFound;   // 404
```

Validation failures are ordinary errors — code = the field name (or `ValidationFailed`), category `Validation`:

```csharp
var errors = new List<Error> { new("Name", "Validation", "Name is required.", Severity.Medium) };
return BaseResponse.FromValidation(errors).ToAPI(HttpContext);   // 400; 200 when the list is empty
```

## Status mapping

`APIResponsesSettings.StatusFor` picks the status from the first real error:

1. Your `MapCode` mapping for `Error.Code`.
2. An `HttpStatusError` error answers with the status in its `Status` argument.
3. Default codes: `ValidationFailed`/`InvalidJson` 400, `Unauthorized`/`UnAuthorized` 401, `Forbidden` 403, `NotFound` 404, `Conflict`/`UniqueConstraintViolation`/`UniqueConstraint`/`ConcurrencyException` 409, `OperationHasBeenCanceled` 499, `Unknown`/`Undocumented` 500, `BadGateway` 502, `Unavailable` 503, `GatewayTimeout` 504.
4. Your `MapCategory` mapping for `Error.Type`, then default categories: `Validation`/`Business` 400, `Security` 403, `Conflict` 409, `ExternalService` 502, `Availability` 503, `DatabaseError`/`Unknown`/`Exception` 500.
5. `Fallback` (default 400).

Codes and categories ignore case. A status mapped from errors is resolved again with your registered settings when the result executes, so the HTTP status and the body's `status` always agree. An explicitly set status (`BaseResponse.BadRequest(...)`, `Ok()`) is never remapped.

## The JSON envelope

```json
{
  "status": 404,
  "errors": [
    {
      "code": "NotFound",
      "type": "General",
      "message": "The requested item was not found.",
      "localizedMessage": { "locale": "ar", "message": "العنصر المطلوب غير موجود." },
      "severity": "Medium"
    }
  ],
  "transId": "T-42",
  "traceId": "0HNQMGL7N94SV"
}
```

Clients branch on `code`, never on `message`. `message` is developer text (it may hold `{Placeholder}` arguments); `localizedMessage` is the text to show the user. `transId` comes from `HttpContext.Items["transId"]`; `traceId` from the current `Activity` or the request's `TraceIdentifier`.

## Main types

| Type | Role |
|---|---|
| `BaseResponse`, `BaseResponse<T>` | The envelope; factories `Ok`, `BadRequest`, `FromValidation`; conversions from/to `LayerResponse` |
| `APIResponsesSettings` | Code/category → status mapping (`MapCode`, `MapCategory`, `Fallback`, `StatusFor`) |
| `ErrorLocalizationSettings` | Supported cultures and your error-text sources (`Cultures`, `AddSource`, `AddResources`) |
| `AddAPIResponses`, `AddErrorLocalization`, `UseErrorLocalization` | Registration and middleware |

## When to use / when not

Use it when your layers return `LayerResponse` and your API should answer one consistent envelope with localized, coded errors. Skip it when your API speaks RFC 9457 problem details natively and needs no envelope — though the companion `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` writes problem-details responses (status-code pages, `Results.Problem`) as this same envelope, so the two combine well.

Pair it with `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` so exceptions that escape your endpoints answer in the same shape.

## Additional documentation

- Guide and API reference: <https://hassanragai.dev/Documentations/Essentials/APIResponses/>
- LayerResponse (the result type): <https://hassanragai.dev/Documentations/Essentials/LayerResponse/>
- ExceptionHandlers (the companion): <https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/>

## Feedback

Issues and ideas: <https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/issues>. Translation corrections are welcome — the German, Spanish, French and Portuguese texts are drafts awaiting native review; Arabic is approved by the author.

## License

MIT. Dependencies: `ZhEaIsNsAaBn.LayerResponse` and the ASP.NET Core shared framework.
