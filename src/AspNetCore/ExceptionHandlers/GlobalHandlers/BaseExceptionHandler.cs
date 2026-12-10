using Microsoft.Extensions.Options;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// Shared logging and JSON writing for the exception handlers. The HTTP status comes from the app's <see cref="APIResponsesSettings"/>
/// (registered with <c>AddAPIResponses</c>; defaults otherwise), so an exception answers with the same status as the same
/// <see cref="Error"/> returned from an endpoint.
/// </summary>
/// <typeparam name="T">The handler type (its logger category).</typeparam>
public abstract class BaseExceptionHandler< T >
    where T : BaseExceptionHandler<T>
{


    /// <summary>Stores the shared services.</summary>
    /// <param name="logger">The handler's logger.</param>
    /// <param name="environment">The host environment; JSON is indented in Development.</param>
    /// <param name="settings">The status mapping; defaults when <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> or <paramref name="environment"/> is <see langword="null"/>.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Usage", "S6672:Generic logger injection should match enclosing type", Justification = "T is the concrete derived handler, so its log category is the handler that ran." ) ]
    protected BaseExceptionHandler( ILogger<T> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings>? settings )
    {
        ArgumentNullException.ThrowIfNull( logger );
        ArgumentNullException.ThrowIfNull( environment );

        Logger      = logger;
        Environment = environment;
        Settings    = settings?.Value ?? new APIResponsesSettings();
    }


    /// <summary>The handler's logger.</summary>
    protected ILogger<T> Logger { get; }

    /// <summary>The host environment.</summary>
    protected IWebHostEnvironment Environment { get; }

    /// <summary>The status mapping (codes, categories, fallback).</summary>
    protected APIResponsesSettings Settings { get; }


    /// <summary>Answers with <paramref name="error"/>; see <see cref="GenerateErrors"/>.</summary>
    /// <param name="httpContext">The request.</param>
    /// <param name="error">The error.</param>
    /// <param name="cancellationToken">Token to cancel the write.</param>
    /// <returns>A task that completes when the body is written.</returns>
    protected ValueTask GenerateError( HttpContext httpContext, Error error, CancellationToken cancellationToken ) => GenerateErrors( httpContext, [ error ], cancellationToken );

    /// <summary>
    /// Sets the HTTP status from the first error (<see cref="APIResponsesSettings.StatusFor"/>) and writes the errors as a
    /// <see cref="BaseResponse"/> with the same <c>status</c>, the trace id and the transaction id.
    /// </summary>
    /// <param name="httpContext">The request.</param>
    /// <param name="errors">The errors.</param>
    /// <param name="cancellationToken">Token to cancel the write.</param>
    /// <returns>A task that completes when the body is written.</returns>
    protected async ValueTask GenerateErrors( HttpContext httpContext, IReadOnlyList<Error> errors, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );
        ArgumentNullException.ThrowIfNull( errors );

        var status = (int) Settings.StatusFor( errors );

        var response = new BaseResponse { Errors = [ ..errors ] };
        response.Status = status;
        response.TraceId = GetTraceId( httpContext );
        response.TransId = GetTransId( httpContext );


        httpContext.Response.StatusCode  = status;
        httpContext.Response.ContentType = "application/json";
        response.LocalizeErrors( httpContext );


        var json = JsonSerializer.Serialize( response, Environment.IsDevelopment() ? ExceptionHandlerJson.Indented : ExceptionHandlerJson.Compact );
        await httpContext.Response.WriteAsync( json, cancellationToken ).ConfigureAwait( false );
    }

    /// <summary>The trace id of the current activity, else the request's <see cref="HttpContext.TraceIdentifier"/>.</summary>
    /// <param name="httpContext">The request.</param>
    /// <returns>The trace id.</returns>
    protected static string GetTraceId( HttpContext httpContext )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        return System.Diagnostics.Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
    }

    /// <summary>The transaction id: <c>HttpContext.Items["transId"]</c> (as <c>ToAPI</c> uses), else the <c>TransId</c> request header, else empty.</summary>
    /// <param name="httpContext">The request.</param>
    /// <returns>The transaction id.</returns>
    protected static string GetTransId( HttpContext httpContext )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        return httpContext.Items[ "transId" ]?.ToString() ?? httpContext.Request.Headers[ "TransId" ].FirstOrDefault() ?? string.Empty;
    }
}
