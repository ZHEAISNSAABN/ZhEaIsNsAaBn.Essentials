using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>
/// The <see cref="ObjectResult"/> returned by <see cref="BaseResponse.ToAPI"/>. When it executes, a status that came from errors is
/// resolved again with the app's <see cref="APIResponsesSettings"/> from the request services (defaults when none are registered), and
/// the errors get their <see cref="Error.LocalizedMessage"/> when <c>AddErrorLocalization()</c> was called.
/// </summary>
public sealed class BaseResponseResult : ObjectResult
{
    private readonly BaseResponse _response;


    /// <summary>Creates the result.</summary>
    /// <param name="response">The response body.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> is <see langword="null"/>.</exception>
    public BaseResponseResult( BaseResponse response ) : base( response )
    {
        ArgumentNullException.ThrowIfNull( response );

        _response  = response;
        StatusCode = response.Status;
    }


    /// <summary>Resolves the status (see <see cref="APIResponsesSettings"/>), localizes the errors, then writes the response.</summary>
    /// <param name="context">The action context.</param>
    /// <returns>A task that completes when the response is written.</returns>
    public override Task ExecuteResultAsync( ActionContext context )
    {
        ArgumentNullException.ThrowIfNull( context );

        if ( _response.StatusFromErrors )
        {
            var settings = context.HttpContext.RequestServices?.GetService<IOptions<APIResponsesSettings>>()?.Value;

            if ( settings is not null )
            {
                _response.Status = (int) settings.StatusFor( _response.Errors );
                StatusCode       = _response.Status;
            }
        }


        _response.LocalizeErrors( context.HttpContext );


        return base.ExecuteResultAsync( context );
    }
}
