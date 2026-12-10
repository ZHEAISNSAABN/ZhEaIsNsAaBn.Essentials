# ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers

An exception escapes your endpoint and ASP.NET Core answers with an HTML error page or a bare 500 — a different shape from every other response your API sends. This package makes exceptions answer like everything else: the `BaseResponse` envelope from `ZhEaIsNsAaBn.AspNetCore.APIResponses`, with a coded error, the mapped HTTP status, and trace and transaction ids.

## Key features

- **Four built-in handlers** — bad JSON (`InvalidJson`, 400), `UnauthorizedAccessException` (`Unauthorized`, 401), failed calls to other services (`BadGateway` 502, `GatewayTimeout` 504), and a fallback that answers `Unknown` (500) for everything else.
- **One fluent builder** — `AddCustomExceptionHandlers().WithHandler<MyHandler>().Build()`: your handlers run after the built-ins and always before the fallback; duplicates register once; recording after `Build()` throws instead of silently never running.
- **Same status mapping as returned errors** — statuses come from `APIResponsesSettings`, so an exception and a returned `Error` with the same code give the same status. Configure once with `AddAPIResponses(s => ...)`.
- **Problem details in the same envelope** — status-code pages (a bare 404, `Results.Problem`, …) are written as a `BaseResponse` with the real status, not a second JSON shape.
- **Localized** — with `AddErrorLocalization()` from APIResponses, handler errors carry `LocalizedMessage` in the request culture. Built-in texts ship in English, Arabic, German, Spanish, French and Portuguese.
- **Logged** — every handled exception is logged with its request path, method and trace id (compiled `LoggerMessage` delegates).

## Install

```bash
dotnet add package ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers
```

Targets .NET 8 and .NET 10. Depends on `ZhEaIsNsAaBn.AspNetCore.APIResponses` (and through it `ZhEaIsNsAaBn.LayerResponse`) and the ASP.NET Core shared framework.

## How to use

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCustomExceptionHandlers()
                .WithHandler<MyHandler>()   // optional extras, in call order
                .Build();                   // nothing is registered before Build()

// Optional: statuses and localization, shared with returned errors.
builder.Services.AddAPIResponses(s => s.MapCode("PolicyExpired", HttpStatusCode.Gone));
builder.Services.AddErrorLocalization(s => s.Cultures("en", "ar"));

var app = builder.Build();
app.UseErrorLocalization();   // first, when localization is registered
app.UseExceptionHandler();
app.UseStatusCodePages();     // optional: bare statuses answer in the envelope too
```

A failed request body then answers:

```json
{
  "status": 400,
  "errors": [
    {
      "code": "InvalidJson",
      "type": "Validation",
      "message": "Invalid JSON format or data type mismatch in request body.",
      "severity": "Medium"
    }
  ],
  "transId": "T-42",
  "traceId": "0HNQMGL7N94SV"
}
```

## The handlers

| Handler | Catches | Error code | Default status |
|---|---|---|---|
| `JsonExceptionHandler` | `JsonException` | `InvalidJson` | 400 |
| `BusinessExceptionHandler` | `UnauthorizedAccessException` | `Unauthorized` | 401 |
| `ExternalServiceExceptionHandler` | `HttpRequestException` | `BadGateway` | 502 |
| `ExternalServiceExceptionHandler` | `TaskCanceledException` (timeout) | `GatewayTimeout` | 504 |
| `FallbackExceptionHandler` | everything else | `Unknown` | 500 |

In Development the `BadGateway` message includes the HTTP error text; in Production it never leaks internals. A request the client aborted never reaches these handlers — ASP.NET Core's exception middleware answers 499 itself.

## Your own handlers

Derive from `BaseExceptionHandler<T>` to reuse the envelope writing, status mapping and localization:

```csharp
public sealed class PolicyExpiredHandler : BaseExceptionHandler<PolicyExpiredHandler>, IExceptionHandler
{
    public PolicyExpiredHandler(ILogger<PolicyExpiredHandler> logger, IWebHostEnvironment environment,
                                IOptions<APIResponsesSettings> settings)
        : base(logger, environment, settings) { }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not PolicyExpiredException) { return false; }

        await GenerateError(httpContext, new Error("PolicyExpired", "Business", "The policy has expired.", Severity.Medium), cancellationToken);
        return true;
    }
}
```

Then record it: `.WithHandler<PolicyExpiredHandler>()`.

## Main types

| Type | Role |
|---|---|
| `AddCustomExceptionHandlers` | Starts the fluent registration |
| `IExceptionHandlersBuilder` | `WithHandler<T>()` records extras; `Build()` registers everything in order |
| `BaseExceptionHandler<T>` | Base for custom handlers: `GenerateError(s)`, `Settings`, `Logger`, `Environment` |
| `JsonExceptionHandler`, `BusinessExceptionHandler`, `ExternalServiceExceptionHandler`, `FallbackExceptionHandler` | The built-ins |

## When to use / when not

Use it when your API answers the `BaseResponse` envelope and exceptions should too. Expected failures belong in `LayerResponse` results, not exceptions — this package is the safety net for the rest. If your API speaks RFC 9457 problem details natively with no envelope, you don't need it.

## Additional documentation

- Guide and API reference: <https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/>
- APIResponses (the envelope and status mapping): <https://hassanragai.dev/Documentations/Essentials/APIResponses/>
- LayerResponse (the result type): <https://hassanragai.dev/Documentations/Essentials/LayerResponse/>

## Feedback

Issues and ideas: <https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/issues>. Translation corrections are welcome — the German, Spanish, French and Portuguese texts are drafts awaiting native review; Arabic is approved by the author.

## License

MIT. Dependencies: `ZhEaIsNsAaBn.AspNetCore.APIResponses` and the ASP.NET Core shared framework.
