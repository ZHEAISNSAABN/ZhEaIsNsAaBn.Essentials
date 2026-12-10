#region Usings
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses;

/// <summary>Fills the user-facing messages of a <see cref="BaseResponse"/> just before it is written.</summary>
public static class BaseResponseLocalizationExtensions
{
    /// <summary>
    /// Sets <see cref="Error.LocalizedMessage"/> on every error (except <see cref="Error.None"/>) in the request's UI culture
    /// (<see cref="IRequestCultureFeature"/>, else <see cref="CultureInfo.CurrentUICulture"/>) and writes the locales actually used to the
    /// <c>Content-Language</c> header. Does nothing when <c>AddErrorLocalization()</c> wasn't called or there are no errors. Called by <c>ToAPI</c> results and the exception handlers; call it yourself only when you write a
    /// <see cref="BaseResponse"/> by hand.
    /// </summary>
    /// <param name="response">The response about to be written.</param>
    /// <param name="httpContext">The request; its services provide the <see cref="IErrorLocalizer"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="response"/> or <paramref name="httpContext"/> is <see langword="null"/>.</exception>
    public static void LocalizeErrors( this BaseResponse response, HttpContext httpContext )
    {
        ArgumentNullException.ThrowIfNull( response );
        ArgumentNullException.ThrowIfNull( httpContext );

        var localizer = httpContext.RequestServices?.GetService<IErrorLocalizer>();

        if ( localizer is null || response.Errors is not { Count: > 0 } errors ) { return; }


        var culture   = httpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture ?? CultureInfo.CurrentUICulture;
        var localized = new List<Error>( errors );   // a copy: the list may still belong to the LayerResponse

        for ( var i = 0; i < localized.Count; i++ )
        {
            if ( localized[ i ] is { } error && error != Error.None ) { localized[ i ] = error with { LocalizedMessage = localizer.Localize( error, culture ) }; }
        }


        response.Errors = localized;


        string[] locales = [ ..localized.Select( e => e?.LocalizedMessage?.Locale ).OfType<string>().Distinct( StringComparer.OrdinalIgnoreCase ) ];

        if ( locales.Length > 0 && !httpContext.Response.HasStarted ) { httpContext.Response.Headers.ContentLanguage = string.Join( ", ", locales ); }
    }
}
