# JSON and cancellation

## JSON contract

Responses round-trip through `System.Text.Json`, and the invariants are re-checked on read: success with errors, or failure with no real error, is rejected.

- `Severity` is a plain string (`"Severity":"High"`); names read back case-insensitively, `null` and `""` read as `Unknown`.
- `Error.Message` is serialized as developer text and last fallback. Never put secrets or internal detail in it.
- `LocalizedMessage` is written only when the edge set it.
- `Exception` and `AdditionalData` are never serialized; they are logs only.
- `IsFailure` / `IsFailureOrEmpty` are not serialized, so writing a response never runs the empty check.

## Cancellation

Expected failures are errors; cancellation stays an exception. The implicit conversion from `Exception` rethrows `OperationCanceledException` (including `TaskCanceledException`) instead of wrapping it, so `return ex;` in a catch block cannot swallow cancellation. Use `CommonErrors.OperationHasBeenCanceled` only when your own code decides to report cancellation as a result.
