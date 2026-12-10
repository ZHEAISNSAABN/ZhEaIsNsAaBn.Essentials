# ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers

ASP.NET Core exception handlers that answer with the `BaseResponse` envelope: JSON, unauthorized, external-service and fallback handlers behind one fluent builder, plus problem-details responses written in the same shape. Statuses come from the same `APIResponsesSettings` mapping returned errors use.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers
```

Targets `net8.0` and `net10.0`. Depends on `ZhEaIsNsAaBn.AspNetCore.APIResponses` and the ASP.NET Core shared framework.

## Quick start

```csharp
builder.Services.AddCustomExceptionHandlers()
                .WithHandler<MyHandler>()   // optional extras
                .Build();                   // nothing is registered before Build()

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();   // optional: bare statuses answer in the envelope too
```

An escaped `JsonException` now answers 400 with an `InvalidJson` error in the envelope; anything unhandled answers 500 `Unknown`.

## What to read next

- [Getting started](getting-started.md) - registration, pipeline order, the envelope
- [The handlers](handlers.md) - what each built-in catches and answers
- [Custom handlers](custom-handlers.md) - derive from `BaseExceptionHandler<T>`
- [FAQ](faq.md) - common questions
- [API Reference](api/ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers/toc.yml)

Companions: [APIResponses](https://hassanragai.dev/Documentations/Essentials/APIResponses/) (the envelope and status mapping) and [LayerResponse](https://hassanragai.dev/Documentations/Essentials/LayerResponse/) (the result type).
