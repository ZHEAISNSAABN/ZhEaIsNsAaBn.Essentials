#region Usings
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// Fluent registration for the exception handlers (STYLE_GUIDE S3, B1). <c>With*</c> methods only record; nothing is added to the
/// service collection until <see cref="Build"/>.
/// </summary>
public interface IExceptionHandlersBuilder
{
    /// <summary>
    /// Records an extra handler. In <see cref="Build"/> the extras run after the built-in JSON, business and external-service
    /// handlers, in call order, and always before the fallback. A type recorded twice (or a built-in type) is registered once.
    /// </summary>
    /// <typeparam name="THandler">The handler type.</typeparam>
    /// <returns>This builder.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Build"/> was already called (the fallback is registered, so the handler would never run).</exception>
    IExceptionHandlersBuilder WithHandler< THandler >()
        where THandler : class, IExceptionHandler;

    /// <summary>
    /// Registers <see cref="APIResponsesSettings"/> (<c>AddAPIResponses</c>), then the handlers in order - JSON, business, external
    /// service, the recorded extras, and <see cref="FallbackExceptionHandler"/> last - this package's error texts, and problem
    /// details written as the <see cref="BaseResponse"/> envelope. Calling it again adds nothing new.
    /// </summary>
    /// <returns>The service collection.</returns>
    IServiceCollection Build();
}
