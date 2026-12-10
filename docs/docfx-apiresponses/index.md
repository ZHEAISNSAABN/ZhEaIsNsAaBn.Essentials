# ZhEaIsNsAaBn.AspNetCore.APIResponses

`LayerResponse` results as HTTP responses for ASP.NET Core: one `BaseResponse` envelope with the HTTP status, coded errors, trace and transaction ids; error-code and category to status mapping; and per-request error localization. Built-in texts in English, Arabic, German, Spanish, French and Portuguese.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.AspNetCore.APIResponses
```

Targets `net8.0` and `net10.0`. Depends on `ZhEaIsNsAaBn.LayerResponse` and the ASP.NET Core shared framework.

## Quick start

```csharp
builder.Services.AddAPIResponses();        // optional: status overrides
builder.Services.AddErrorLocalization();   // optional: localized error texts (en, ar by default)

var app = builder.Build();
app.UseErrorLocalization();
```

```csharp
[HttpGet("{id}")]
public IActionResult Get(int id) => ((BaseResponse<Order>)_orders.Get(id)).ToAPI(HttpContext);
```

A failure answers with the status mapped from its first error; a success answers 200 with `data`.

## What to read next

- [Getting started](getting-started.md) - convert results, return the envelope, validation errors
- [Status mapping](status-mapping.md) - codes, categories, fallback, and your overrides
- [Localization](localization.md) - request cultures, your texts, Content-Language
- [FAQ](faq.md) - common questions
- [API Reference](api/ZhEaIsNsAaBn.AspNetCore.APIResponses/toc.yml)

Companions: [LayerResponse](https://hassanragai.dev/Documentations/Essentials/LayerResponse/) (the result type) and [ExceptionHandlers](https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/) (exceptions in the same envelope).
