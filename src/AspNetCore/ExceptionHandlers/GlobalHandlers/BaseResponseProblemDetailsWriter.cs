namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// Writes problem-details responses (status-code pages, <c>Results.Problem</c>, ...) as the <see cref="BaseResponse"/> envelope: the
/// response's own status, one error whose code is the status name (e.g. <c>NotFound</c>), and the trace and transaction ids.
/// Registered ahead of the default writer by <c>AddCustomExceptionHandlers().Build()</c>.
/// </summary>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection (TryAddEnumerable in ExceptionHandlersBuilder.Build)." ) ]
internal sealed class BaseResponseProblemDetailsWriter : IProblemDetailsWriter
{
    private static readonly JsonSerializerOptions Compact  = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static readonly JsonSerializerOptions Indented = new( Compact ) { WriteIndented = true };

    private readonly IWebHostEnvironment _environment;


    public BaseResponseProblemDetailsWriter( IWebHostEnvironment environment ) => _environment = environment;


    public bool CanWrite( ProblemDetailsContext context ) => true;

    public async ValueTask WriteAsync( ProblemDetailsContext context )
    {
        ArgumentNullException.ThrowIfNull( context );

        var httpContext = context.HttpContext;
        var status      = context.ProblemDetails.Status ?? httpContext.Response.StatusCode;
        var code        = Enum.IsDefined( typeof( HttpStatusCode ), status ) ? ( (HttpStatusCode) status ).ToString() : APIResponsesSettings.HttpStatusErrorCode;
        var message     = context.ProblemDetails.Title ?? context.ProblemDetails.Detail ?? StatusMessage( status );

        var error = new Error( code, "Http", message, Severity.Medium )
                        {
                            Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Status" ] = status },
                        };

        var response = new BaseResponse
                           {
                               Status  = status,
                               Errors  = [ error ],
                               TraceId = System.Diagnostics.Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier,
                               TransId = httpContext.Items[ "transId" ]?.ToString() ?? httpContext.Request.Headers[ "TransId" ].FirstOrDefault() ?? string.Empty,
                           };


        httpContext.Response.StatusCode  = status;
        httpContext.Response.ContentType = "application/json";
        response.LocalizeErrors( httpContext );


        await httpContext.Response.WriteAsync( JsonSerializer.Serialize( response, _environment.IsDevelopment() ? Indented : Compact ), httpContext.RequestAborted ).ConfigureAwait( false );
    }


    private static string StatusMessage( int status ) => string.Create( CultureInfo.InvariantCulture, $"The request failed with HTTP status {status}." );
}
