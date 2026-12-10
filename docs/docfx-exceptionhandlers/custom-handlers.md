# Custom handlers

Derive from `BaseExceptionHandler<T>` — it writes the envelope, maps the status through `APIResponsesSettings`, localizes, and gives you `Logger`, `Environment` and `Settings`:

```csharp
public sealed class PolicyExpiredHandler : BaseExceptionHandler<PolicyExpiredHandler>, IExceptionHandler
{
    public PolicyExpiredHandler(ILogger<PolicyExpiredHandler> logger, IWebHostEnvironment environment,
                                IOptions<APIResponsesSettings> settings)
        : base(logger, environment, settings) { }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not PolicyExpiredException) { return false; }

        await GenerateError(httpContext,
            new Error("PolicyExpired", "Business", "The policy has expired.", Severity.Medium),
            cancellationToken);
        return true;
    }
}
```

Record it before `Build()`:

```csharp
builder.Services.AddCustomExceptionHandlers()
                .WithHandler<PolicyExpiredHandler>()
                .Build();
```

Extras run after the built-in JSON, business and external-service handlers, in call order, and always before the fallback. Return `false` for exceptions that are not yours; the next handler (or the fallback) takes them.

`GenerateErrors(httpContext, errors, cancellationToken)` answers with several errors at once — the status comes from the first one. The response is written indented in Development and compact elsewhere, `application/json`, with `Content-Language` set when localization is registered.

A handler that should answer a different shape can implement `IExceptionHandler` directly and write the response itself; the builder treats it the same way.
