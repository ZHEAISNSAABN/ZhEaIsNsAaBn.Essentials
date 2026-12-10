# ZhEaIsNsAaBn.LayerResponse

Result pattern for .NET: return success or coded, localizable errors for expected failures instead of throwing exceptions.

`LayerResponse` / `LayerResponse<T>` carry either a value or a read-only list of `Error` records. Clients branch on the stable `Error.Code`; users read `LocalizedMessage` in their language; developers read the English `Error.Message` in logs. Built-in `CommonErrors` texts ship in English, Arabic, German, Spanish, French and Portuguese, and your app resources can override or extend them. Zero dependencies, trim/AOT-friendly.

## Key features

- Success or failure with `Errors` empty on success and copied on construction; a failure can never silently read as `default`.
- Implicit conversions from value, `Error`, and `Exception`; cancellation is never wrapped (`OperationCanceledException` propagates).
- Coded `Error` records with `Type`, `Severity`, named `Arguments`, and equality by code + type + arguments.
- Localization at the edge: culture chain (`ar-EG` -> `ar` -> English), app `.resx` sources first, built-in CommonErrors resources next.
- JSON round-tripping with invariants re-checked on read; `Severity` is a plain string; exceptions and log data never serialize.
- Lean predefined catalog: `NotFound`, `OperationHasBeenCanceled`, `Undocumented`, `ValidationFailed`, `Unauthorized`, `Forbidden`, `Conflict`, `Unavailable`.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.LayerResponse
```

Targets `net8.0` and `net10.0`. Types live in the `ZhEaIsNsAaBn.Utilities` namespace.

## How to use

### Return results from a service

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

### Map at the ASP.NET Core edge

```csharp
app.MapGet( "/customers/{id:int}", ( int id, CustomerService service ) =>
{
    var response = service.Find( id );
    if ( response.TryGetResult( out var customer ) ) { return Results.Ok( customer ); }


    var error = response.Errors[ 0 ];
    var status = error.Code switch
    {
        "ValidationFailed" => StatusCodes.Status400BadRequest,
        "Unauthorized"     => StatusCodes.Status401Unauthorized,
        "Forbidden"        => StatusCodes.Status403Forbidden,
        "NotFound"         => StatusCodes.Status404NotFound,
        "Conflict"         => StatusCodes.Status409Conflict,
        "Unavailable"      => StatusCodes.Status503ServiceUnavailable,
        _                  => StatusCodes.Status500InternalServerError
    };
    return Results.Problem( title: error.Code, statusCode: status );
} );
```

`ZhEaIsNsAaBn.AspNetCore.APIResponses` wires this mapping and `AddErrorLocalization()` for you (see its docs: <https://hassanragai.dev/Documentations/Essentials/APIResponses/>); the core package stays framework-free.

### Localize errors

Built-in CommonErrors texts work with no wiring:

```csharp
var localizer = new ErrorLocalizer( [] );
var text = localizer.Localize( CommonErrors.NotFound, CultureInfo.GetCultureInfo( "ar" ) );
// text.Locale is "ar"; text.Message is the Arabic built-in text.
```

Add your own codes or reword built-ins with `.resx` resources (resource name = error code). App sources win:

```csharp
var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( AppErrors.ResourceManager ) ] );
var localized = error with { LocalizedMessage = localizer.Localize( error ) };
```

Placeholders in messages (`{Field}`, `{Max}`) fill from `Error.Arguments`, formatted for the requested culture.

### JSON

Responses round-trip through `System.Text.Json`. `Severity` writes as a plain string (`"Severity":"High"`). `Error.Message` is serialized as developer text and last fallback, so it must never carry secrets or internal detail; `LocalizedMessage` is written only when the edge set it. `Exception` and `AdditionalData` are never serialized.

## Main types

- `LayerResponse` - result with no value: `Success()`, `Failure(error)`, `Failure(errors)`, `IsSuccess`, `Errors`.
- `LayerResponse<T>` - result with a value: `Success(value)`, `TryGetResult(out value)`, deconstruction, `IsFailureOrEmpty`.
- `Error` - sealed record: `Code`, `Type`, `Message`, `Severity`, `Arguments`, `LocalizedMessage`.
- `CommonErrors` - the eight predefined errors above, plus `Error.Unknown(exception)` for caught exceptions.
- `IErrorLocalizer` / `ErrorLocalizer`, `IErrorMessageSource` / `ResourceErrorMessageSource`, `LocalizedMessage(Locale, Message)`.
- `Severity` (`High`, `Medium`, `Low`, `Unknown`), `NotifyMode`, `NotifyPriority`.

## When to use it / when not

Use it for expected failures callers must handle: not found, validation, conflicts, authorization outcomes, transient unavailability. Keep exceptions for bugs and truly exceptional faults; the exception conversion exists for catch-block ergonomics and becomes `Error.Unknown`, never a domain error. If your code has no branching on failures and no user-facing error text, a plain return value or a nullable may be simpler.

## Coming from exceptions, ErrorOr, FluentResults or OneOf

- Exceptions: replace `throw` for expected failures with `return CommonErrors...` or an app `Error`; keep `throw` for invariant violations. Cancellation still propagates as an exception.
- ErrorOr: `Error.Validation/Unauthorized/Forbidden/NotFound/Conflict` map to the same-named CommonErrors or app errors with those `Type` values; `Error.Unexpected` maps to `Error.Unknown(exception)`.
- FluentResults: `Result.Fail(new Error(...))` maps to `LayerResponse.Failure(new Error(code, message))`; reasons become `Arguments`/`AdditionalData` or separate app errors.
- OneOf: replace union cases with `TryGetResult` + `Errors` branching on `Code`; deconstruction gives `(ok, value, errors)` in one step.

## Additional documentation

- [Documentation and guides](https://hassanragai.dev/Documentations/Essentials/LayerResponse/)
- [API reference](https://hassanragai.dev/Documentations/Essentials/LayerResponse/api/ZhEaIsNsAaBn.LayerResponse/)
- [NuGet package](https://www.nuget.org/packages/ZhEaIsNsAaBn.LayerResponse)
- [Changelog](https://hassanragai.dev/Documentations/Essentials/LayerResponse/) - release notes ship with each version on NuGet.

## Feedback

Issues and translation corrections are welcome through the documentation site and the package repository. Built-in translations cover the eight CommonErrors codes plus `Unknown`; native-speaker corrections are especially welcome.

## License

MIT. Dependencies: none.
