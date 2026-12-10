#region Usings
using Microsoft.Extensions.Options;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>Handles <see cref="UnauthorizedAccessException"/> with <see cref="CommonErrors.Unauthorized"/> (default 401).</summary>
public sealed class BusinessExceptionHandler : BaseExceptionHandler<BusinessExceptionHandler>, IExceptionHandler
{
    /// <summary>Creates the handler.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="environment">The host environment.</param>
    /// <param name="settings">The status mapping.</param>
    public BusinessExceptionHandler( ILogger<BusinessExceptionHandler> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings> settings )
        : base( logger, environment, settings ) { }


    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        if ( exception is not UnauthorizedAccessException ) { return false; }


        Log.BusinessError( Logger, exception, httpContext.Request.Path, httpContext.Request.Method, httpContext.TraceIdentifier );


        await GenerateError( httpContext, CommonErrors.Unauthorized, cancellationToken ).ConfigureAwait( false );

        return true;
    }
}
