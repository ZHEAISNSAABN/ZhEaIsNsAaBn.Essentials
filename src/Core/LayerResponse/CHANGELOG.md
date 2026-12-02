# Changelog

## 0.9.0 (unreleased)
First release. Targets `net8.0` and `net10.0`.

### Added
- **Error localization (any language):** `Error.Arguments` (named placeholders), `Error.LocalizedMessage` / `LocalizedMessage( Locale, Message )`, `IErrorLocalizer` + `ErrorLocalizer` (culture chain, app sources first, neutral English, then `Message`), `IErrorMessageSource` + `ResourceErrorMessageSource` (`.resx`, resource name = error code). `Error.Message` is the English developer text.
- **Transitional:** `MessageAR` is used as the `ar` text when no source has one; it is removed once every catalog ships `.resx` files.
- **`TryGetResult` and deconstruction** on `LayerResponse<T>`: `response.TryGetResult( out var value )` and `var ( ok, value, errors ) = response;` read the value without ever silently turning a failure into `default`.
- **JSON round-trip for responses:** `LayerResponse` / `LayerResponse<T>` deserialize through a `[JsonConstructor]` that re-checks the invariants, so invalid wire data (success with errors, a failure with none) is rejected on read.

### Hardened before the first publish (pre-publish review, 2026-12-01)
- **Breaking:** `Errors` is now `IReadOnlyList<Error>` and the response owns its copy - mutating the list a failure was built from no longer changes the response, and a success cannot be given an error. `Failure` accepts any `IReadOnlyList<Error>`. The implicit conversions to and from `List<Error>` are removed; propagate a failure with `Failure(response)` or `Failure(errors)`.
- **Breaking:** the implicit conversion from `LayerResponse<T>` to `T` is removed - it silently turned a failed response into `default`. Use `TryGetResult`, deconstruction, or `.Result`.
- **Breaking:** `IsFailureOrEmpty` now means failure or **no value** (`null`, `""`, an empty collection/sequence - empty `HashSet`s and LINQ iterators included). `0` and `false` are real answers and no longer count as empty.
- **Breaking:** `Error` equality is by `Code` + `Type` + `Arguments` only - a localized or JSON-round-tripped copy now equals the original, and identical errors dedup in a `HashSet`.
- **Breaking:** `CommonErrors.UNDOCUMENTED` is renamed `Undocumented`, `CommonErrors.UnknownError` is removed (use `Error.Unknown( exception )`), and every predefined error has `Type` `General` and real Arabic + English text (`NotFound` previously carried the text `"NotFound"` in both languages).
- Null arguments fail loudly with `ArgumentNullException` / `ArgumentException` instead of being stored or surfacing as `NullReferenceException`; every factory and operator documents its exceptions.
- `Error.Unknown` has `Type` `General` (was `""`). `Severity.Value` is get-only, and severity JSON names read back case-insensitively (`"high"` -> `High`).

### Migrating from the earlier private package
- **Breaking:** `Errors` is never `null` and is **empty on success** (it used to hold `Error.None`, or be `null` for some pauses). The implicit conversion to `Error` still returns `Error.None` on success.
- **Breaking:** the predefined error catalog is now `CommonErrors`.
- Namespace is `ZhEaIsNsAaBn.Utilities`.
- `Error.Unknown` accepts `null` additional data; nullable annotations throughout; XML docs on every public member.
- Fixed in this release:
  - A failed response must carry at least one real error; the old check could never fire.
  - `Severity` serializes as a plain JSON string (`"Severity":"High"`), not an object (`{"Value":"High"}`).
    `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`.

### Removed
- `LayerResponseAsync` / `LayerResponseAsync<T>` (paused state) - deferred, not in 0.9.0. The paused `Pause()` factories go with them.