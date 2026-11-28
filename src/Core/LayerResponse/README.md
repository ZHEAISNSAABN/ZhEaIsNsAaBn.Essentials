# ZhEaIsNsAaBn.LayerResponse
The result type every ZhEaIsNsAaBn package returns: `LayerResponse` / `LayerResponse<T>` with coded `Error` records, localized at the edge in any language.

## Install
dotnet add package ZhEaIsNsAaBn.LayerResponse

## Quick start
```csharp
using ZhEaIsNsAaBn.Utilities;

public LayerResponse<Customer> Find( int id )
{
    var customer = _customers.Find( id );
    if ( customer is null ) { return CommonErrors.NotFound; }   // implicit failure


    return customer;                                           // implicit success
}

var response = Find( 7 );
if ( response.IsFailure ) { Log( response.Errors[ 0 ].Message ); }
```

## Configuration
None. Types live in the `ZhEaIsNsAaBn.Utilities` namespace. For user-facing text in other languages, see `AddErrorLocalization()` in ZhEaIsNsAaBn.AspNetCore.APIResponses, or:
```csharp
var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( AppErrors.ResourceManager ) ] );
var text      = localizer.Localize( error ).Message;   // CultureInfo.CurrentUICulture
```

**Transitional:** `MessageAR` still serves as the `ar` text when no source has one. It is removed once every error catalog ships `.resx` files (before the first release).

## Features
- **`LayerResponse`, `LayerResponse<T>`** — success or failure with `Errors`; implicit conversions from value, `Error`, `List<Error>`, `Exception`.
- **`LayerResponseAsync`, `LayerResponseAsync<T>`** — adds a paused state for long-running work.
- **`Error`** — sealed record: `Code`, `Type`, `Message` (English, for developers), `Severity`, `Arguments` (named placeholder values, e.g. `{Field}`), `LocalizedMessage` (set at the API edge); `Exception` and `AdditionalData` are never serialized. `MessageAR` is transitional (see below).
- **Error localization** — `IErrorLocalizer` / `ErrorLocalizer`: message in any language from `IErrorMessageSource`s (`.resx` via `ResourceErrorMessageSource`, resource name = error code), culture chain `ar-EG` → `ar` → English; returns `LocalizedMessage( Locale, Message )` with the locale actually used. ASP.NET Core apps wire it with `AddErrorLocalization()` (ZhEaIsNsAaBn.AspNetCore.APIResponses); other apps create `new ErrorLocalizer( sources )`.
- **`Severity`** — `High`, `Medium`, `Low`, `Unknown`.
- **`CommonErrors`** — `NotFound`, `OperationHasBeenCanceled`, `UNDOCUMENTED`, `UnknownError`.
- **`NotifyMode`, `NotifyPriority`** — how and how urgently an error should be reported.

## Dependencies
- None.
