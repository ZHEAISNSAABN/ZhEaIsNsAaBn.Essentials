# Getting started

## Register

```csharp
builder.Services.AddCustomExceptionHandlers()
                .WithHandler<MyHandler>()   // optional extras, in call order
                .Build();                   // nothing is registered before Build()
```

`WithHandler<T>()` only records. `Build()` registers, in order: the JSON, business and external-service handlers, your recorded extras, and `FallbackExceptionHandler` last — plus `AddAPIResponses()` defaults, this package's error texts, and problem details written as the `BaseResponse` envelope. A handler type recorded twice (or a built-in type) registers once. Recording after `Build()` throws `InvalidOperationException`, because the fallback is already registered and a late handler would never run. Calling `Build()` again adds nothing.

## Pipeline

```csharp
var app = builder.Build();
app.UseErrorLocalization();   // first, when AddErrorLocalization is registered
app.UseExceptionHandler();
app.UseStatusCodePages();     // optional
```

`UseExceptionHandler()` is ASP.NET Core's own middleware; it walks the registered `IExceptionHandler`s in order. `UseStatusCodePages()` routes bare statuses (a 404 with no exception) through problem details, which this package writes as the envelope.

## Statuses and localization

Handlers pick their status through `APIResponsesSettings` — the same mapping returned errors use. Configure it once, before or after the builder:

```csharp
builder.Services.AddAPIResponses(s => s.MapCode("PolicyExpired", HttpStatusCode.Gone));
builder.Services.AddErrorLocalization(s => s.Cultures("en", "ar"));
```

With localization registered, handler errors carry `localizedMessage` in the request culture; this package's texts (`InvalidJson`, `BadGateway`, `GatewayTimeout`) ship in English, Arabic, German, Spanish, French and Portuguese.

## The envelope

Every answer is a `BaseResponse`: `status`, `errors` (code, type, message, severity, localized message when registered), `transId` (from `HttpContext.Items["transId"]`, else the `TransId` header) and `traceId`. Clients branch on the error `code`, never on `message`.
