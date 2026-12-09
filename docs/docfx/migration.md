# Migration

## From exceptions

Replace `throw` for expected failures (not found, validation, conflict, authorization outcomes, transient unavailability) with `return CommonErrors...` or an app `Error`. Keep `throw` for bugs and invariant violations. Caught exceptions convert to `Error.Unknown` with the exception kept for logs; cancellation still propagates.

## From ErrorOr

`Error.Validation`, `Error.Unauthorized`, `Error.Forbidden`, `Error.NotFound` and `Error.Conflict` map to the same-named CommonErrors, or to app errors carrying those `Type` values (`Validation`, `Security`, `Conflict`). `Error.Unexpected` maps to `Error.Unknown(exception)`. ErrorOr's HTTP mapping moves to your edge (see the ASP.NET Core guide).

## From FluentResults

`Result.Fail(new Error("..."))` maps to `LayerResponse.Failure(new Error(code, message))`. FluentResults reasons become separate app errors, `Arguments` for placeholder values, or `AdditionalData` for log-only detail.

## From OneOf

Replace union cases with `TryGetResult` plus branching on `Errors[0].Code`, or deconstruct: `var (ok, value, errors) = response;` handles all three together.
