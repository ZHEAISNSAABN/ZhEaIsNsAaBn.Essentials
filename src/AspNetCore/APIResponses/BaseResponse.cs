namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>
/// The JSON envelope every API endpoint returns: HTTP <see cref="Status"/>, <see cref="Errors"/>, a <see cref="Message"/>, and the
/// <see cref="TraceId"/> / <see cref="TransId"/> that tie the response to the logs.
/// </summary>
/// <remarks>
/// Build one from a <see cref="LayerResponse"/> (explicit conversion), from an <see cref="Error"/> or a list of errors (implicit),
/// or with the <see cref="Ok()"/> / <see cref="BadRequest(IReadOnlyList{Error})"/> / <see cref="FromValidation"/> factories, then return
/// <c>response.ToAPI( HttpContext )</c> from the endpoint. A status mapped from errors is resolved again with the app's
/// <see cref="APIResponsesSettings"/> when the result executes.
/// </remarks>
/// <example>
/// <code>
/// [ HttpGet( "{id}" ) ]
/// public IActionResult Get( int id ) =&gt; ( (BaseResponse&lt;Order&gt;) _orders.Get( id ) ).ToAPI( HttpContext );
/// </code>
/// </example>
public class BaseResponse
{
    /// <summary>The HTTP status code, also used as the response status by <see cref="ToAPI"/>.</summary>
    public int Status { get; set; }

    /// <summary>The errors; <see langword="null"/> on success.</summary>
    [ SuppressMessage( "Design", "MA0016:Prefer using collection abstraction instead of implementation",
                       Justification = "BaseResponse is the JSON wire envelope: Errors stays a concrete List<Error> with a setter for serialization, the same recorded decision behind the CA1002/CA2227 NoWarn in this project's csproj." ) ]
    public List<Error>? Errors { get; set; }

    /// <summary>An optional message for the caller.</summary>
    public string? Message { get; set; }

    /// <summary>The transaction id from <c>HttpContext.Items["transId"]</c>, set by <see cref="ToAPI"/>.</summary>
    public string? TransId { get; set; }

    /// <summary>The trace id of the current <see cref="Activity"/>, else the request's <see cref="HttpContext.TraceIdentifier"/>.</summary>
    public string? TraceId { get; set; } = Activity.Current?.TraceId.ToString();


    /// <summary>A 400 response with <paramref name="errors"/>.</summary>
    /// <param name="errors">The errors.</param>
    /// <returns>The response.</returns>
    public static BaseResponse BadRequest( IReadOnlyList<Error> errors ) => new() { Status = (int) HttpStatusCode.BadRequest, Errors = [ ..errors ] };

    /// <summary>
    /// A 400 response carrying the validation <paramref name="errors"/>, or 200 when there are none. Validation failures are
    /// ordinary errors: code = the field name (or <c>ValidationFailed</c>), category <c>Validation</c>.
    /// </summary>
    /// <param name="errors">The validation errors; <see cref="Error.None"/> entries are ignored.</param>
    /// <returns>The response.</returns>
    public static BaseResponse FromValidation( IEnumerable<Error>? errors )
    {
        var real = errors?.Where( e => e is not null && e != Error.None ).ToList() ?? [];

        return real.Count > 0
                   ? new BaseResponse { Status = (int) HttpStatusCode.BadRequest, Errors = real }
                   : new BaseResponse { Status = (int) HttpStatusCode.OK };
    }

    /// <summary>A 200 response.</summary>
    /// <returns>The response.</returns>
    public static BaseResponse Ok() => new() { Status = (int) HttpStatusCode.OK };

    /// <summary>
    /// 200 on success; otherwise the errors with the status mapped from the first error (see <see cref="APIResponsesSettings"/>;
    /// defaults here, the app's settings when <see cref="ToAPI"/> executes).
    /// </summary>
    /// <param name="response">The layer result.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static explicit operator BaseResponse( LayerResponse response ) => FromLayerResponse( response );

    /// <summary>Named alternate for the explicit conversion from <see cref="LayerResponse"/> (CA2225).</summary>
    /// <param name="response">The layer result.</param>
    /// <returns>The response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static BaseResponse FromLayerResponse( LayerResponse response )
    {
        ArgumentNullException.ThrowIfNull( response );

        return response.IsSuccess ? new BaseResponse { Status = (int) HttpStatusCode.OK } : FromErrors<BaseResponse>( response.Errors );
    }

    /// <summary>
    /// Success for a 2xx <see cref="Status"/>; otherwise a failure with the <see cref="Errors"/>, or, when there are none, one
    /// <c>HttpStatusError</c> error whose <c>Status</c> argument holds the status.
    /// </summary>
    /// <param name="response">The API response.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public static explicit operator LayerResponse( BaseResponse response )
    {
        ArgumentNullException.ThrowIfNull( response );

        return response.ToLayerResponse();
    }

    /// <summary>Named alternate for the explicit conversion to <see cref="LayerResponse"/> (CA2225): success for a 2xx <see cref="Status"/>, else the failure.</summary>
    /// <returns>The layer result.</returns>
    public LayerResponse ToLayerResponse()
    {
        if ( Status is >= 200 and < 300 ) { return LayerResponse.Success(); }


        var errors = Errors?.Where( e => e != Error.None ).ToList() ?? [];


        return LayerResponse.Failure( errors.Count > 0 ? errors : [ HttpStatusError( Status ) ] );
    }

    /// <summary>A failed response with one error; status mapped from it (see <see cref="APIResponsesSettings"/>).</summary>
    /// <param name="error">The error.</param>
    public static implicit operator BaseResponse( Error error ) => FromError( error );

    /// <summary>Named alternate for the implicit conversion from <see cref="Error"/> (CA2225).</summary>
    /// <param name="error">The error.</param>
    /// <returns>The response.</returns>
    public static BaseResponse FromError( Error error ) => FromErrors<BaseResponse>( [ error ] );

    /// <summary>
    /// Wraps the response in a <see cref="BaseResponseResult"/> with <see cref="Status"/> as the HTTP status code. A status that came
    /// from errors is mapped again with the app's <see cref="APIResponsesSettings"/> when the result executes.
    /// </summary>
    /// <param name="httpContext">The request; when given, fills <see cref="TraceId"/> (if empty) and <see cref="TransId"/>.</param>
    /// <returns>The action result.</returns>
    public ObjectResult ToAPI( HttpContext? httpContext )
    {
        if ( httpContext is not null )
        {
            TraceId ??= httpContext.TraceIdentifier;
            TransId =   httpContext.Items[ "transId" ]?.ToString() ?? string.Empty;
        }


        return new BaseResponseResult( this );
    }

    /// <summary>
    /// The minimal-API form of <see cref="ToAPI"/>: an <see cref="IResult"/> writing the same envelope (status resolved
    /// with the app's <see cref="APIResponsesSettings"/>, errors localized when <c>AddErrorLocalization()</c> was called,
    /// <see cref="Error.Details"/> serialized inside each error entry).
    /// </summary>
    /// <param name="httpContext">The request; when given, fills <see cref="TraceId"/> (if empty) and <see cref="TransId"/>.</param>
    /// <returns>The result to return from a minimal-API endpoint.</returns>
    public IResult ToMinimalAPI( HttpContext? httpContext )
    {
        if ( httpContext is not null )
        {
            TraceId ??= httpContext.TraceIdentifier;
            TransId =   httpContext.Items[ "transId" ]?.ToString() ?? string.Empty;
        }


        return new BaseResponseMinimalResult( this );
    }


    /// <summary><see langword="true"/> when <see cref="Status"/> was mapped from <see cref="Errors"/> (not set explicitly).</summary>
    internal bool StatusFromErrors { get; private protected set; }


    /// <summary>A failed response whose status comes from the default mapping of <paramref name="errors"/>.</summary>
    private protected static TResponse FromErrors< TResponse >( IReadOnlyList<Error> errors )
        where TResponse : BaseResponse, new()
        => new() { Status = (int) new APIResponsesSettings().StatusFor( errors ), Errors = [ ..errors ], StatusFromErrors = true };


    private static Error HttpStatusError( int status )
        => new( APIResponsesSettings.HttpStatusErrorCode, "Http", "The request failed with HTTP status {Status}.", Severity.Medium )
               {
                   Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Status" ] = status },
               };
}
