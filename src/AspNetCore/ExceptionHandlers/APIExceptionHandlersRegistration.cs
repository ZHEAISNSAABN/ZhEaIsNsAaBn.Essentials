#region Usings
using ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the API exception handlers.</summary>
public static class APIExceptionHandlersRegistration
{
    /// <summary>
    /// Starts a fluent registration of the exception handlers; <b>call <see cref="IExceptionHandlersBuilder.Build"/> at the end</b> -
    /// nothing is registered before it. <c>Build()</c> adds, in order, the JSON, business and external-service handlers, the
    /// handlers recorded with <c>With*</c>, and the fallback last, plus problem details written as the <see cref="BaseResponse"/> envelope
    /// (status-code pages included). Call <c>app.UseExceptionHandler()</c> in the pipeline. Statuses come from
    /// <see cref="APIResponsesSettings"/>: configure them once with <c>services.AddAPIResponses( s =&gt; ... )</c> (before or after) and
    /// returned errors and exceptions map the same way.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// services.AddCustomExceptionHandlers().WithHandler&lt;MyHandler&gt;().Build();
    /// </code>
    /// </example>
    public static IExceptionHandlersBuilder AddCustomExceptionHandlers( this IServiceCollection services ) => new ExceptionHandlersBuilder( services );
}
