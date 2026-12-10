#region Usings
using Microsoft.Extensions.Options;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>Handles <see cref="JsonException"/> (bad request body) with an <c>InvalidJson</c> error, category <c>Validation</c> (default 400).</summary>
public sealed class JsonExceptionHandler : BaseExceptionHandler<JsonExceptionHandler>, IExceptionHandler
{
    /// <summary>Creates the handler.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="environment">The host environment.</param>
    /// <param name="settings">The status mapping.</param>
    public JsonExceptionHandler( ILogger<JsonExceptionHandler> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings> settings )
        : base( logger, environment, settings ) { }


    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        if ( exception is not JsonException jsonException ) { return false; }


        Log.JsonError( Logger, jsonException, httpContext.Request.Path, httpContext.Request.Method, httpContext.TraceIdentifier );


        var error = new Error( "InvalidJson", "Validation", "Invalid JSON format or data type mismatch in request body.", Severity.Medium );


        await GenerateError( httpContext, error, cancellationToken ).ConfigureAwait( false );

        return true;
    }
}
