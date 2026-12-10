// ReSharper disable once CheckNamespace
namespace Microsoft.AspNetCore.Builder;

/// <summary>Adds the request-localization middleware configured by <c>AddErrorLocalization()</c>.</summary>
public static class ErrorLocalizationApplicationBuilderExtensions
{
    /// <summary>
    /// Sets <c>CultureInfo.CurrentUICulture</c> per request from the cultures given to <c>AddErrorLocalization()</c>. Call it
    /// <b>first</b> - before <c>UseExceptionHandler</c> and anything that writes errors: the culture flows only to middleware that runs
    /// after it.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    public static IApplicationBuilder UseErrorLocalization( this IApplicationBuilder app )
    {
        ArgumentNullException.ThrowIfNull( app );

        return app.UseRequestLocalization();
    }
}
