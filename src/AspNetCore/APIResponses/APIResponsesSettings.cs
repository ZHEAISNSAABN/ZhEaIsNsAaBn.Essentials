#region Usings
using System.Collections.Frozen;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>
/// How a failed response's HTTP status is chosen from its first error: the error <see cref="Error.Code"/> (app mapping, then
/// the defaults), then its category, <see cref="Error.Type"/> (app mapping, then the defaults), then <see cref="Fallback"/>.
/// Register with <c>services.AddAPIResponses( s =&gt; ... )</c>; without it the defaults apply.
/// </summary>
/// <remarks>
/// Defaults - codes: <c>ValidationFailed</c> 400, <c>Unauthorized</c> / <c>UnAuthorized</c> 401, <c>Forbidden</c> 403,
/// <c>NotFound</c> 404, <c>Conflict</c> / <c>UniqueConstraintViolation</c> / <c>UniqueConstraint</c> / <c>ConcurrencyException</c> 409,
/// <c>OperationHasBeenCanceled</c> 499, <c>Unknown</c> / <c>Undocumented</c> 500, <c>BadGateway</c> 502, <c>Unavailable</c> 503,
/// <c>GatewayTimeout</c> 504. An <c>HttpStatusError</c> error answers with the status in its <c>Status</c> argument.
/// Categories: <c>Validation</c> / <c>Business</c> 400, <c>Security</c> 403, <c>Conflict</c> 409, <c>ExternalService</c> 502,
/// <c>Availability</c> 503, <c>DatabaseError</c> / <c>Unknown</c> / <c>Exception</c> 500. Fallback 400. Codes and categories ignore case.
/// </remarks>
/// <example>
/// <code>
/// builder.Services.AddAPIResponses( s =&gt; s.MapCode( "PolicyExpired", HttpStatusCode.Gone )
///                                          .MapCategory( "Billing", HttpStatusCode.PaymentRequired ) );
/// </code>
/// </example>
public sealed class APIResponsesSettings
{
    private static readonly FrozenDictionary<string, HttpStatusCode> _defaultCodes = new Dictionary<string, HttpStatusCode>( StringComparer.OrdinalIgnoreCase )
                                                                                         {
                                                                                             [ "ValidationFailed" ]          = HttpStatusCode.BadRequest,
                                                                                             [ "Unauthorized" ]              = HttpStatusCode.Unauthorized,
                                                                                             [ "UnAuthorized" ]              = HttpStatusCode.Unauthorized,
                                                                                             [ "Forbidden" ]                 = HttpStatusCode.Forbidden,
                                                                                             [ "NotFound" ]                  = HttpStatusCode.NotFound,
                                                                                             [ "Conflict" ]                  = HttpStatusCode.Conflict,
                                                                                             [ "UniqueConstraintViolation" ] = HttpStatusCode.Conflict,
                                                                                             [ "UniqueConstraint" ]          = HttpStatusCode.Conflict,
                                                                                             [ "ConcurrencyException" ]      = HttpStatusCode.Conflict,
                                                                                             [ "OperationHasBeenCanceled" ]  = (HttpStatusCode) 499,
                                                                                             [ "Unknown" ]                   = HttpStatusCode.InternalServerError,
                                                                                             [ "Undocumented" ]              = HttpStatusCode.InternalServerError,
                                                                                             [ "BadGateway" ]                = HttpStatusCode.BadGateway,
                                                                                             [ "Unavailable" ]               = HttpStatusCode.ServiceUnavailable,
                                                                                             [ "GatewayTimeout" ]            = HttpStatusCode.GatewayTimeout,
                                                                                         }.ToFrozenDictionary( StringComparer.OrdinalIgnoreCase );

    private static readonly FrozenDictionary<string, HttpStatusCode> _defaultCategories = new Dictionary<string, HttpStatusCode>( StringComparer.OrdinalIgnoreCase )
                                                                                              {
                                                                                                  [ "Validation" ]      = HttpStatusCode.BadRequest,
                                                                                                  [ "Business" ]        = HttpStatusCode.BadRequest,
                                                                                                  [ "Security" ]        = HttpStatusCode.Forbidden,
                                                                                                  [ "Conflict" ]        = HttpStatusCode.Conflict,
                                                                                                  [ "ExternalService" ] = HttpStatusCode.BadGateway,
                                                                                                  [ "Availability" ]    = HttpStatusCode.ServiceUnavailable,
                                                                                                  [ "DatabaseError" ]   = HttpStatusCode.InternalServerError,
                                                                                                  [ "Unknown" ]         = HttpStatusCode.InternalServerError,
                                                                                                  [ "Exception" ]       = HttpStatusCode.InternalServerError,
                                                                                              }.ToFrozenDictionary( StringComparer.OrdinalIgnoreCase );

    private readonly Dictionary<string, HttpStatusCode> _categories = new( StringComparer.OrdinalIgnoreCase );
    private readonly Dictionary<string, HttpStatusCode> _codes      = new( StringComparer.OrdinalIgnoreCase );


    /// <summary>
    /// Answer automatic <c>[ApiController]</c> model-validation failures with the <see cref="BaseResponse"/> envelope
    /// (<c>ValidationFailed</c> first, then one error per field message) instead of the default ProblemDetails.
    /// Default: <see langword="true"/>; set <see langword="false"/> to keep the framework response.
    /// </summary>
    public bool ValidationEnvelope { get; set; } = true;

    /// <summary>The status when neither the code nor the category is mapped. Default: 400.</summary>
    public HttpStatusCode Fallback { get; set; } = HttpStatusCode.BadRequest;


    /// <summary>Maps an error code to a status; it wins over every default and every category.</summary>
    /// <param name="code">The <see cref="Error.Code"/>, e.g. <c>NotFound</c>.</param>
    /// <param name="status">The HTTP status.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty.</exception>
    public APIResponsesSettings MapCode( string code, HttpStatusCode status )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( code );

        _codes[ code ] = status;

        return this;
    }

    /// <summary>Maps an error category (<see cref="Error.Type"/>) to a status; used when no code mapping (app or default) matches.</summary>
    /// <param name="category">The <see cref="Error.Type"/>, e.g. <c>DatabaseError</c>.</param>
    /// <param name="status">The HTTP status.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="ArgumentException"><paramref name="category"/> is empty.</exception>
    public APIResponsesSettings MapCategory( string category, HttpStatusCode status )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( category );

        _categories[ category ] = status;

        return this;
    }

    /// <summary>The status for a failed response with <paramref name="errors"/>, from the first real error.</summary>
    /// <param name="errors">The errors; <see cref="Error.None"/> entries are skipped.</param>
    /// <returns>The status; <see cref="Fallback"/> when there is no real error.</returns>
    public HttpStatusCode StatusFor( IEnumerable<Error>? errors )
    {
        var error = errors?.FirstOrDefault( e => e is not null && e != Error.None );

        if ( error is null ) { return Fallback; }


        if ( _codes.TryGetValue( error.Code, out var mapped ) ) { return mapped; }


        // An HttpStatusError carries its status as an argument: the status it was built from wins over the defaults.
        if ( string.Equals( error.Code, HttpStatusErrorCode, StringComparison.OrdinalIgnoreCase )
             && error.Arguments is not null
             && error.Arguments.TryGetValue( "Status", out var status )
             && status is int statusCode and >= 100 and <= 599 )
        {
            return (HttpStatusCode) statusCode;
        }


        if ( _defaultCodes.TryGetValue( error.Code, out var byCode ) ) { return byCode; }


        return Find( _categories, _defaultCategories, error.Type ) ?? Fallback;
    }


    /// <summary>The code of the error <see cref="BaseResponse"/> builds for a bare HTTP status; its <c>Status</c> argument holds the status.</summary>
    public const string HttpStatusErrorCode = "HttpStatusError";


    private static HttpStatusCode? Find( Dictionary<string, HttpStatusCode> app, FrozenDictionary<string, HttpStatusCode> defaults, string? key )
    {
        if ( string.IsNullOrEmpty( key ) ) { return null; }


        if ( app.TryGetValue( key, out var mapped ) ) { return mapped; }


        return defaults.TryGetValue( key, out var fallback ) ? fallback : null;
    }
}
