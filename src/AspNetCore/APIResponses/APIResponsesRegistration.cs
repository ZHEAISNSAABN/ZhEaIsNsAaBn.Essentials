#region Usings
using System.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ZhEaIsNsAaBn.AspNetCore.APIResponses;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the API response settings and error localization.</summary>
public static class APIResponsesRegistration
{
    // This package's own texts (HttpStatusError), asked after the app's sources so an app can override them.
    private static readonly ResourceErrorMessageSource _builtInTexts =
        new( new ResourceManager( "ZhEaIsNsAaBn.AspNetCore.APIResponses.APIResponses", typeof( APIResponsesRegistration ).Assembly ) );


    /// <summary>
    /// Registers <see cref="APIResponsesSettings"/> (as <c>IOptions</c>) so <c>ToAPI</c> results map error codes and categories to
    /// HTTP statuses with the app's overrides, and answers automatic <c>[ApiController]</c> model-validation failures with the
    /// <see cref="BaseResponse"/> envelope (<c>ValidationFailed</c> first, localized when <c>AddErrorLocalization()</c> is registered,
    /// then one error per field message) instead of the default ProblemDetails; opt out with
    /// <see cref="APIResponsesSettings.ValidationEnvelope"/> = <see langword="false"/>. Without this call the built-in defaults apply.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Overrides, e.g. <c>s =&gt; s.MapCode( "PolicyExpired", HttpStatusCode.Gone )</c>.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddAPIResponses( this IServiceCollection services, Action<APIResponsesSettings>? configure = null )
    {
        ArgumentNullException.ThrowIfNull( services );

        var options = services.AddOptions<APIResponsesSettings>();

        if ( configure is not null ) { options.Configure( configure ); }


        var settings = new APIResponsesSettings();
        configure?.Invoke( settings );

        if ( settings.ValidationEnvelope )
        {
            services.Configure<ApiBehaviorOptions>( behavior => behavior.InvalidModelStateResponseFactory = ValidationEnvelope );
        }


        return services;
    }

    // Automatic [ApiController] validation: same envelope as every other failure, field messages preserved.
    private static ObjectResult ValidationEnvelope( ActionContext context )
    {
        var errors = new List<Error> { CommonErrors.ValidationFailed };

        foreach ( var (field, state) in context.ModelState )
        {
            errors.AddRange( state.Errors.Select( error => new Error(
                                                              string.IsNullOrWhiteSpace( field ) ? nameof( CommonErrors.ValidationFailed ) : field,
                                                              "Validation",
                                                              string.IsNullOrWhiteSpace( error.ErrorMessage ) ? "The value is invalid." : error.ErrorMessage )
                                                          {
                                                              Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Field" ] = field },
                                                          } ) );
        }


        return BaseResponse.BadRequest( errors ).ToAPI( context.HttpContext );
    }

    /// <summary>
    /// Registers error localization: request localization (culture from query string, cookie, <c>Accept-Language</c>) limited to
    /// <see cref="ErrorLocalizationSettings.SupportedCultures"/>, and an <see cref="IErrorLocalizer"/> over the app's sources, then every
    /// registered <see cref="IErrorMessageSource"/>, then this package's built-in texts. <c>ToAPI</c> results and the exception handlers
    /// then fill <see cref="Error.LocalizedMessage"/> and the <c>Content-Language</c> header. Pair with <c>app.UseErrorLocalization()</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Cultures and the app's texts, e.g. <c>s =&gt; s.Cultures( "en", "ar", "fr" )</c>. Default: <c>en</c>, <c>ar</c>.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="configure"/> sets an empty culture list or name.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddErrorLocalization( s =&gt; s.Cultures( "en", "ar" ) );
    /// ...
    /// app.UseErrorLocalization();   // first: before UseExceptionHandler
    /// </code>
    /// </example>
    public static IServiceCollection AddErrorLocalization( this IServiceCollection services, Action<ErrorLocalizationSettings>? configure = null )
    {
        ArgumentNullException.ThrowIfNull( services );

        var settings = new ErrorLocalizationSettings();
        configure?.Invoke( settings );


        services.AddSingleton( settings );
        services.Configure<RequestLocalizationOptions>( options =>
        {
            string[] cultures = [ ..settings.SupportedCultures ];

            options.SetDefaultCulture( settings.DefaultCulture )
                   .AddSupportedCultures( cultures )
                   .AddSupportedUICultures( cultures );

            options.ApplyCurrentCultureToResponseHeaders = false;   // Content-Language is the locale actually used, set per response
        } );


        services.TryAddSingleton<IErrorLocalizer>( provider => new ErrorLocalizer( [ ..settings.Sources, ..provider.GetServices<IErrorMessageSource>(), _builtInTexts ] ) );


        return services;
    }
}
