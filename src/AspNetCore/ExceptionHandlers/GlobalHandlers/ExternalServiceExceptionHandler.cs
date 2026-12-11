#region Usings
using Microsoft.Extensions.Options;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// Handles failed calls to other services: <see cref="HttpRequestException"/> -> <c>BadGateway</c> (default 502),
/// <see cref="TaskCanceledException"/> (a timeout) -> <c>GatewayTimeout</c> (default 504). Category: <c>ExternalService</c>.
/// A request the client aborted never gets here: ASP.NET Core's exception middleware answers 499 itself.
/// </summary>
public sealed class ExternalServiceExceptionHandler : BaseExceptionHandler<ExternalServiceExceptionHandler>, IExceptionHandler
{
    private const string Category = "ExternalService";


    /// <summary>Creates the handler.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="environment">The host environment; Development adds the HTTP error text.</param>
    /// <param name="settings">The status mapping.</param>
    public ExternalServiceExceptionHandler( ILogger<ExternalServiceExceptionHandler> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings> settings )
        : base( logger, environment, settings ) { }


    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        var error = exception switch
                        {
                            HttpRequestException http => new Error( "BadGateway", Category,
                                                                    "An external service is currently unavailable. Please try again later."
                                                                    + ( Environment.IsDevelopment() ? $" HTTP Error: {http.Message}" : string.Empty ), Severity.High ),
                            TaskCanceledException => new Error( "GatewayTimeout", Category,
                                                                "The request timed out while waiting for an external service.", Severity.Medium ),
                            _ => null,
                        };

        if ( error is null ) { return false; }


        Log.ExternalServiceError( Logger, exception, httpContext.Request.Path, httpContext.Request.Method, httpContext.TraceIdentifier );


        await GenerateError( httpContext, error, cancellationToken ).ConfigureAwait( false );

        return true;
    }
}
