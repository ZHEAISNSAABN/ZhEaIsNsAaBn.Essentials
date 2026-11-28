# Changelog

## 0.9.0 (unreleased)
First release. Targets `net8.0` and `net10.0`.

### Added
- **Error localization (any language):** `Error.Arguments` (named placeholders), `Error.LocalizedMessage` / `LocalizedMessage( Locale, Message )`, `IErrorLocalizer` + `ErrorLocalizer` (culture chain, app sources first, neutral English, then `Message`), `IErrorMessageSource` + `ResourceErrorMessageSource` (`.resx`, resource name = error code). `Error.Message` is the English developer text.
- **Transitional:** `MessageAR` is used as the `ar` text when no source has one; it is removed once every catalog ships `.resx` files.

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
- `LayerResponseAsync` / `LayerResponseAsync<T>` (paused state) — deferred, not in 0.9.0. The paused `Pause()` factories go with them.