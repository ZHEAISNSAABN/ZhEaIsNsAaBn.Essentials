# FAQ

## How do I return errors without throwing exceptions in .NET?

Return `LayerResponse<T>` from the method: `return value;` for success, `return CommonErrors.NotFound;` or `return new Error(code, message);` for expected failures. Read the result with `TryGetResult`.

## How do I localize error messages in Arabic or other languages?

Use `ErrorLocalizer`. CommonErrors already ship in English, Arabic, German, Spanish, French and Portuguese; add `.resx` sources for your own codes. The localizer returns `LocalizedMessage(Locale, Message)` with the locale actually used.

## What is the difference between Message and LocalizedMessage?

`Message` is English developer text, serialized as the last fallback, and must never carry secrets. `LocalizedMessage` is the user text in the request language, set at the API edge.

## Which error should I return for validation, duplicates or downtime?

`ValidationFailed` for invalid input, `Conflict` for duplicates and state/concurrency conflicts, `Unavailable` for transient dependency failures where a retry may succeed, `Unauthorized` when authentication is required, `Forbidden` when the caller may not perform the action.

## Does LayerResponse work with trimming and Native AOT?

Yes. The package declares `IsTrimmable` and `IsAotCompatible`, has zero dependencies, and targets `net8.0` and `net10.0`.
