using Microsoft.Extensions.Options;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// Handles every exception the other handlers didn't, with <see cref="Error.Unknown"/> (default 500). <c>Build()</c> always registers it last.
/// </summary>
public sealed class FallbackExceptionHandler : BaseExceptionHandler<FallbackExceptionHandler>, IExceptionHandler
{
    /// <summary>Creates the handler.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="environment">The host environment.</param>
    /// <param name="settings">The status mapping.</param>
    public FallbackExceptionHandler( ILogger<FallbackExceptionHandler> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings> settings )
        : base( logger, environment, settings ) { }


    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );
        ArgumentNullException.ThrowIfNull( exception );

        Log.Unhandled( Logger, exception, httpContext.Request.Path, httpContext.Request.Method, httpContext.TraceIdentifier );


        await GenerateError( httpContext, Error.Unknown( exception ), cancellationToken ).ConfigureAwait( false );

        return true;
    }
}
