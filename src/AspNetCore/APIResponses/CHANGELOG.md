# Changelog

## 0.9.1
Analyzer cleanup from the SlopThreshold 2.3.0 adoption (named arguments, documentation fixes). No API or behavior changes. LayerResponse dependency moves to 0.9.2.

## 0.9.0

First public release, ported from `ZhEaIsNsAaBn.Libraries.V1` and adapted to Essentials `Error` / `CommonErrors`.

- `BaseResponse` / `BaseResponse<T>` envelope: `Status`, `Errors`, `Message`, `TransId`, `TraceId`, `Data`.
- Conversions: explicit from/to `LayerResponse` / `LayerResponse<T>` (named alternates `FromLayerResponse`, `ToLayerResponse`, `FromError`, `FromValue`), implicit from `Error` and from the payload.
- `APIResponsesSettings`: error code (app, then defaults) → category (`Error.Type`) → `Fallback`; `CommonErrors` codes and categories mapped by default; `HttpStatusError` answers with its `Status` argument. A status mapped from errors re-resolves with the registered settings when the result executes.
- `FromValidation(IEnumerable<Error>)` replaces the V1 `ValidationResponses` types: validation failures are ordinary errors (400 with errors, 200 without).
- `AddErrorLocalization` / `UseErrorLocalization`: request-culture localization fills `Error.LocalizedMessage` and `Content-Language`; built-in `HttpStatusError` texts in English, Arabic, German, Spanish, French and Portuguese, overridable by app sources.
