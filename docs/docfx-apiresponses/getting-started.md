# Getting started

## Convert a result and return it

Services return `LayerResponse`; endpoints convert and return:

```csharp
[HttpGet("{id}")]
public IActionResult Get(int id) => ((BaseResponse<Order>)_orders.Get(id)).ToAPI(HttpContext);
```

`ToAPI` wraps the response in an `ObjectResult` whose status code is the response `Status`, and fills `TraceId` (current `Activity`, else `HttpContext.TraceIdentifier`) and `TransId` (`HttpContext.Items["transId"]`).

- Success → 200 with `data` — also when the data is `0`, `false`, `null` or an empty list.
- Failure → the status mapped from the first error, with `errors` and the result as `data` when there is one.

An `Error` converts directly, and so does a payload:

```csharp
BaseResponse missing = CommonErrors.NotFound;        // 404
BaseResponse<Order> ok = order;                       // 200 with data
```

Named alternates exist for every conversion (`FromLayerResponse`, `FromError`, `FromValue`, `ToLayerResponse`) for code that prefers explicit calls.

## Validation errors

Validation failures are ordinary errors: code = the field name (or `ValidationFailed`), category `Validation`.

```csharp
var errors = new List<Error>
{
    new("Name", "Validation", "Name is required.", Severity.Medium),
    new("Email", "Validation", "Email is not valid.", Severity.Medium)
};

return BaseResponse.FromValidation(errors).ToAPI(HttpContext);   // 400 with both errors
```

`FromValidation` answers 200 when the list is null, empty, or holds only `Error.None`. `BaseResponse<T>.FromValidation` does the same with a payload slot.

## Explicit statuses

`BaseResponse.Ok()` and `BaseResponse.BadRequest(errors)` set the status explicitly; an explicit status is never remapped by `APIResponsesSettings`. Use them when the endpoint itself decides the status, and the conversions when the error should decide.

## Back to a layer result

A `BaseResponse` converts back: 2xx is success; anything else is a failure with its errors, or one `HttpStatusError` (with the status in its `Status` argument) when it carries none:

```csharp
LayerResponse layer = (LayerResponse)response;
```
