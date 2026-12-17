# Changelog

## 0.9.3

`Error.Details`: machine-readable, caller-safe details (e.g. `rule`) serialized inside the error entry as `details`. `AdditionalData` stays logs-only and never serialized; `Details` is the explicit wire-contract counterpart. Not part of equality.

## 0.9.2
Analyzer cleanup from the SlopThreshold 2.3.0 adoption (named arguments, invariant-culture formatting, documentation fixes). No API or behavior changes.

## 0.9.1
Documentation-only patch: the package README now points at the published `ZhEaIsNsAaBn.AspNetCore.APIResponses` companion (it previously described the companion as planned). No code or API changes.

## 0.9.0
First release. Targets `net8.0` and `net10.0`.

### Added
- **Error localization (any language):** `Error.Arguments` (named placeholders), `Error.LocalizedMessage` / `LocalizedMessage( Locale, Message )`, `IErrorLocalizer` + `ErrorLocalizer` (culture chain, app sources first, built-in CommonErrors resources, neutral English, then `Message`), `IErrorMessageSource` + `ResourceErrorMessageSource` (`.resx`, resource name = error code). `Error.Message` is the English developer text. Built-in CommonErrors and `Unknown` texts ship in English, Arabic, German, Spanish, French and Portuguese.
- **Lean CommonErrors catalog:** eight predefined errors - `NotFound`, `OperationHasBeenCanceled`, `Undocumented`, `ValidationFailed`, `Unauthorized`, `Forbidden`, `Conflict`, `Unavailable`. New codes use category `Type` values (`Validation`, `Security`, `Conflict`, `Availability`); the original three keep `General`.
- **`TryGetResult` and deconstruction** on `LayerResponse<T>`: `response.TryGetResult( out var value )` and `var ( ok, value, errors ) = response;` read the value without ever silently turning a failure into `default`.
- **Cancellation never converts:** the implicit conversion from `Exception` rethrows `OperationCanceledException` (including `TaskCanceledException`) instead of wrapping it, so `return ex;` in a catch block cannot stop cancellation from propagating. `LayerResponse` (non-generic) gains the same exception conversion `LayerResponse<T>` already had.
- **Trim/AOT compatible:** the package declares `IsTrimmable` and `IsAotCompatible`; the trim/AOT analyzers guard every build.
- **JSON round-trip for responses:** `LayerResponse` / `LayerResponse<T>` deserialize through a `[JsonConstructor]` that re-checks the invariants, so invalid wire data (success with errors, a failure with none) is rejected on read. The computed `IsFailure` / `IsFailureOrEmpty` are not serialized, so writing a response never runs the empty check (which can enumerate the result).

### Migrating from the earlier private package
- **Breaking:** `Errors` is never `null` and is **empty on success** (it used to hold `Error.None`, or be `null` for some pauses). The implicit conversion to `Error` still returns `Error.None` on success.
- **Breaking:** `Errors` is now `IReadOnlyList<Error>` and the response owns its copy - mutating the list a failure was built from no longer changes the response, and a success cannot be given an error. `Failure` accepts any `IReadOnlyList<Error>`. The implicit conversions to and from `List<Error>` are removed; propagate a failure with `Failure(response)` or `Failure(errors)`.
- **Breaking:** the implicit conversion from `LayerResponse<T>` to `T` is removed - it silently turned a failed response into `default`. Use `TryGetResult`, deconstruction, or `.Result`.
- **Breaking:** `IsFailureOrEmpty` now means failure or **no value** (`null`, `""`, an empty collection/sequence - empty `HashSet`s and LINQ iterators included). `0` and `false` are real answers and no longer count as empty. An `IQueryable` result is never executed from the property and counts as not empty.
- **Breaking:** `Error` equality is by `Code` + `Type` + `Arguments` only - a localized or JSON-round-tripped copy now equals the original, and identical errors dedup in a `HashSet`. Argument values compare by their invariant text form, so `10`, `10L` and `"10"` are the same argument.
- **Breaking:** the predefined error catalog is now `CommonErrors`. `CommonErrors.UNDOCUMENTED` is renamed `Undocumented`, `CommonErrors.UnknownError` is removed (use `Error.Unknown( exception )`), and every predefined error has real localized text (`NotFound` previously carried the text `"NotFound"` in both languages). `Error.MessageAR` is removed before this first release: Arabic now comes from resources through `ErrorLocalizer`, like every other language.
- Namespace is `ZhEaIsNsAaBn.Utilities`.
- `Error.Unknown` accepts `null` additional data; nullable annotations throughout; XML docs on every public member.
- Fixed in this release:
  - A failed response must carry at least one real error; the old check could never fire.
  - `Severity` serializes as a plain JSON string (`"Severity":"High"`), not an object (`{"Value":"High"}`).
    `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`; names read back case-insensitively (`"high"` -> `High`).
  - Null arguments fail loudly with `ArgumentNullException` / `ArgumentException` instead of being stored or surfacing as `NullReferenceException`; every factory and operator documents its exceptions.
  - `Error.Unknown` has `Type` `General` (was `""`). `Severity.Value` is get-only.
  - An `Error` owns its `Arguments` and `AdditionalData` copies: mutating the caller's dictionary after construction (or after a `with`) no longer changes the error or its hash, so `HashSet<Error>` dedup stays sound.
  - Empty or whitespace error codes are rejected with `ArgumentException` (construction and `with`); only `Error.None` has no code, and its JSON shape still round-trips.
  - `Severity` reads JSON `null` as `Unknown`, as documented (the converter now handles null instead of falling back to the constructor default).
  - A numeric argument read back from JSON formats with the wanted culture again (`1,5` in de-DE, not `1.5`).

### Removed
- `LayerResponseAsync` / `LayerResponseAsync<T>` (paused state) - deferred, not in 0.9.0. The paused `Pause()` factories go with them.
- The `new`-hidden generic `ToLayerResponse<TResult2>` duplicate on `LayerResponse<T>` - the base `LayerResponse.ToLayerResponse<TResult>` serves the same calls, including through the derived type name.
