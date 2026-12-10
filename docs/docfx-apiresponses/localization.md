# Localization

`AddErrorLocalization()` registers request localization plus an `IErrorLocalizer`; `app.UseErrorLocalization()` (call it first, before `UseExceptionHandler`) sets the request culture from the query string, cookie, or `Accept-Language`. When a `ToAPI` result executes — and in the exception handlers — each error's `LocalizedMessage` is filled in that culture, and `Content-Language` lists the locales actually used.

```csharp
builder.Services.AddErrorLocalization(s => s
    .Cultures("en", "ar", "fr")                      // default: en, ar; first = default culture
    .AddResources(AppErrors.ResourceManager));      // your texts, keyed by Error.Code
```

## How a text is chosen

For each error, the localizer walks the culture's parents (`ar-EG` → `ar`) through, in order:

1. Your sources (`AddSource`, `AddResources`) — these win.
2. Every registered `IErrorMessageSource` (packages register theirs; `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` registers its handler texts this way).
3. This package's built-in texts (`HttpStatusError`) and LayerResponse's built-in `CommonErrors` texts.
4. The neutral (English) text, then `Error.Message`.

Placeholders in a text (`{Status}`, `{Name}`) are filled from `Error.Arguments`. `LocalizedMessage.Locale` is the language really used after fallback, which is what `Content-Language` reports.

## Your own texts

Keep one `.resx` per language, named by your resource base name, with one entry per error code:

```text
AppErrors.resx        OrderNotFound -> "Order {Id} was not found."
AppErrors.ar.resx     OrderNotFound -> "الطلب {Id} غير موجود."
```

Register the neutral file's `ResourceManager` with `AddResources`. Texts for codes you don't translate fall back per the chain above; `Error.Message` stays the developer text and last fallback — never put secrets or internal detail in it.

## Without localization

Skip `AddErrorLocalization` and errors serialize with `message` only, no `localizedMessage`, no `Content-Language` — the envelope is otherwise identical.
