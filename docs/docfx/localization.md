# Localization

`Error.Message` is English developer text. Users read `LocalizedMessage`, produced by `ErrorLocalizer` for the request culture.

## Built-in languages

`CommonErrors` and `Error.Unknown` ship with texts in English, Arabic, German, Spanish, French and Portuguese. No wiring is needed:

```csharp
var localizer = new ErrorLocalizer( [] );
var text = localizer.Localize( CommonErrors.NotFound, CultureInfo.GetCultureInfo( "pt-BR" ) );
// text.Locale is "pt" - the locale actually used after fallback.
```

Fallback walks parents (`ar-EG` -> `ar`, `pt-BR` -> `pt`, `fr-CA` -> `fr`), then neutral English, then `Error.Message`. English text is never labelled with the requested locale.

## Your own texts

Add `.resx` files with resource name = error code, then pass a `ResourceErrorMessageSource`. App sources win over built-in texts, so you can reword a CommonError or add codes and languages:

```csharp
var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( AppErrors.ResourceManager ) ] );
var localized = error with { LocalizedMessage = localizer.Localize( error ) };
```

Named placeholders (`{Field}`, `{Max}`) fill from `Error.Arguments`, formatted for the requested culture. Unknown placeholders stay as written.
