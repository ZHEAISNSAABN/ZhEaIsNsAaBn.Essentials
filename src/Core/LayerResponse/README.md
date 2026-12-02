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
if ( !response.TryGetResult( out var found ) ) { Log( response.Errors[ 0 ].Message ); }
```

## Configuration
None. Types live in the `ZhEaIsNsAaBn.Utilities` namespace. For user-facing text in other languages, see `AddErrorLocalization()` in ZhEaIsNsAaBn.AspNetCore.APIResponses, or:
```csharp
var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( AppErrors.ResourceManager ) ] );
var text      = localizer.Localize( error ).Message;   // CultureInfo.CurrentUICulture
```

**Transitional:** `MessageAR` still serves as the `ar` text when no source has one. It is removed once every error catalog ships `.resx` files.

## Features
- **`LayerResponse`, `LayerResponse<T>`** - success or failure with a read-only `Errors` list (empty on success, copied on construction); implicit conversions from value, `Error`, and `Exception`. Read the value with `TryGetResult( out var value )` or `var ( ok, value, errors ) = response;` - there is no implicit conversion to the value, so a failure can never silently read as `default`. `IsFailureOrEmpty` covers failure and "no value" (`null`, `""`, empty collections); `0` and `false` are real answers. Both response types round-trip through JSON, with the invariants re-checked on read.
- **`Error`** - sealed record: `Code`, `Type`, `Message` (English, for developers), `Severity`, `Arguments` (named placeholder values, e.g. `{Field}`), `LocalizedMessage` (set at the API edge); `Exception` and `AdditionalData` are never serialized. Two errors are equal when `Code`, `Type` and `Arguments` match, so localized and round-tripped copies still compare equal. `MessageAR` is transitional (see below).
- **Error localization** - `IErrorLocalizer` / `ErrorLocalizer`: message in any language from `IErrorMessageSource`s (`.resx` via `ResourceErrorMessageSource`, resource name = error code), culture chain `ar-EG` -> `ar` -> English; returns `LocalizedMessage( Locale, Message )` with the locale actually used. ASP.NET Core apps wire it with `AddErrorLocalization()` (ZhEaIsNsAaBn.AspNetCore.APIResponses); other apps create `new ErrorLocalizer( sources )`.
- **`Severity`** - `High`, `Medium`, `Low`, `Unknown`. In JSON it is a plain string (`"Severity":"High"`), not an object; names read back case-insensitively.
- **`CommonErrors`** - `NotFound`, `OperationHasBeenCanceled`, `Undocumented`, each with real Arabic and English text. For a caught exception, `Error.Unknown( exception )` is the one "unknown" error.
- **`NotifyMode`, `NotifyPriority`** - how and how urgently an error should be reported.

## Dependencies
- None.
