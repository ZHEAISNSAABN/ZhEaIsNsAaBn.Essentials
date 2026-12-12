#region Usings
using ZhEaIsNsAaBn.Serilog.BasicLog.Internal;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.AspNetCore.Builder;

/// <summary>Pipeline registration for BasicLog request logging.</summary>
public static class BasicLogApplicationBuilderExtensions
{
    /// <summary>
    /// Adds correlation and request logging: honours an inbound <c>X-Request-Id</c> (else generates
    /// one), sets <c>HttpContext.Items["transId"]</c> and the response <c>X-Request-Id</c> header,
    /// pushes <c>TransId</c>/<c>TraceId</c> into the Serilog log context, and writes one
    /// request-completion log (method, route template, status, elapsed; Information for 2xx/3xx,
    /// Warning for 4xx, Error for 5xx/exceptions). Health-check paths are skipped. Body capture
    /// for the request-audit store activates only when the <c>WithRequestStore</c> verb was built;
    /// without a store no body is ever buffered. Place after <c>UseRouting</c> so the route
    /// template is known, and early enough to wrap the endpoints being audited.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    public static IApplicationBuilder UseBasicRequestLogging( this IApplicationBuilder app )
    {
        ArgumentNullException.ThrowIfNull( app );

        return app.UseMiddleware<RequestLoggingMiddleware>();
    }
}
