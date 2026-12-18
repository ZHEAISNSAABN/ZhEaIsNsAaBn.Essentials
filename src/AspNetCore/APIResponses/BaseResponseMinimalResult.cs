using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>
/// The minimal-API <see cref="IResult"/> returned by <see cref="BaseResponse.ToMinimalAPI"/>: writes the same envelope as
/// <see cref="BaseResponseResult"/> - status resolved with the app's <see cref="APIResponsesSettings"/> when it came from
/// errors, errors localized when <c>AddErrorLocalization()</c> was called, <see cref="Error.Details"/> inside each error entry.
/// </summary>
public sealed class BaseResponseMinimalResult : IResult
{
    private readonly BaseResponse _response;


    /// <summary>Creates the result.</summary>
    /// <param name="response">The response body.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public BaseResponseMinimalResult( BaseResponse response )
    {
        ArgumentNullException.ThrowIfNull( response );

        _response = response;
    }


    /// <summary>Resolves the status, localizes the errors, then writes the envelope as JSON with that status.</summary>
    /// <param name="httpContext">The request.</param>
    /// <returns>A task that completes when the response is written.</returns>
    public Task ExecuteAsync( HttpContext httpContext )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        if ( _response.StatusFromErrors )
        {
            var settings = httpContext.RequestServices?.GetService<IOptions<APIResponsesSettings>>()?.Value;

            if ( settings is not null ) { _response.Status = (int) settings.StatusFor( _response.Errors ); }
        }


        _response.LocalizeErrors( httpContext );


        return Results.Json( _response, statusCode: _response.Status ).ExecuteAsync( httpContext );
    }
}
