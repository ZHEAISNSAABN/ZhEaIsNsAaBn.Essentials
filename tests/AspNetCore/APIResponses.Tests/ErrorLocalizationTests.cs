using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// AddErrorLocalization: ToAPI results fill Error.LocalizedMessage in CurrentUICulture and set Content-Language to the locales used.
[ TestFixture ]
public class ErrorLocalizationTests
{
    private static readonly Error _notFound = CommonErrors.NotFound;
    private static readonly Error _invalid  = new( "Invalid", "Validation", "Invalid", Severity.Medium );


    [ Test ]
    public async Task ToAPI_Arabic_FillsLocalizedMessageAndContentLanguage()
    {
        var response = (BaseResponse) LayerResponse.Failure( _notFound );


        var httpContext = await ExecuteAsync( response, "ar", services => services.AddErrorLocalization() );


        Assert.Multiple( () =>
        {
            Assert.That( response.Errors![ 0 ].LocalizedMessage, Is.EqualTo( new LocalizedMessage( "ar", "العنصر المطلوب غير موجود." ) ) );
            Assert.That( httpContext.Response.Headers.ContentLanguage.ToString(), Is.EqualTo( "ar" ) );
        } );
    }

    [ Test ]
    public async Task ToAPI_WithoutAddErrorLocalization_LeavesErrorsAndHeaderAlone()
    {
        var response = (BaseResponse) LayerResponse.Failure( _notFound );


        var httpContext = await ExecuteAsync( response, "ar", _ => { } );


        Assert.Multiple( () =>
        {
            Assert.That( response.Errors![ 0 ].LocalizedMessage, Is.Null );
            Assert.That( httpContext.Response.Headers.ContentLanguage.Count, Is.Zero );
        } );
    }

    [ Test ]
    public async Task ToAPI_AppSource_OverridesAndMixedLocalesAreListed()
    {
        var response = (BaseResponse) LayerResponse.Failure( [ _notFound, _invalid ] );
        var app      = new DictionarySource( ( "NotFound", "fr", "Élément introuvable" ) );


        var httpContext = await ExecuteAsync( response, "fr", services => services.AddErrorLocalization( s => s.Cultures( "en", "fr" ).AddSource( app ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( response.Errors![ 0 ].LocalizedMessage, Is.EqualTo( new LocalizedMessage( "fr", "Élément introuvable" ) ) );
            Assert.That( response.Errors[ 1 ].LocalizedMessage, Is.EqualTo( new LocalizedMessage( "en", "Invalid" ) ) );
            Assert.That( httpContext.Response.Headers.ContentLanguage.ToString(), Is.EqualTo( "fr, en" ) );
        } );
    }

    [ Test ]
    public async Task ToAPI_AppSourceBeforeRegisteredPackageSource()
    {
        var response = (BaseResponse) LayerResponse.Failure( _notFound );
        var app      = new DictionarySource( ( "NotFound", "fr", "App" ) );
        var package  = new DictionarySource( ( "NotFound", "fr", "Package" ), ( "NotFound", "de", "Paket" ) );


        await ExecuteAsync( response, "fr", services => services.AddSingleton<IErrorMessageSource>( package ).AddErrorLocalization( s => s.AddSource( app ) ) );
        var german = (BaseResponse) LayerResponse.Failure( _notFound );
        await ExecuteAsync( german, "de", services => services.AddSingleton<IErrorMessageSource>( package ).AddErrorLocalization( s => s.AddSource( app ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( response.Errors![ 0 ].LocalizedMessage!.Message, Is.EqualTo( "App" ) );
            Assert.That( german.Errors![ 0 ].LocalizedMessage!.Message, Is.EqualTo( "Paket" ) );
        } );
    }

    [ Test ]
    public async Task ToAPI_HttpStatusError_LocalizesFromTheBuiltInTexts()
    {
        var response = (BaseResponse) LayerResponse.Failure( new Error( APIResponsesSettings.HttpStatusErrorCode, "Http", "The request failed with HTTP status {Status}.", Severity.Medium )
                                                                 {
                                                                     Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Status" ] = 503 },
                                                                 } );


        await ExecuteAsync( response, "ar", services => services.AddErrorLocalization() );


        Assert.That( response.Errors![ 0 ].LocalizedMessage, Is.EqualTo( new LocalizedMessage( "ar", "فشل الطلب (رمز الحالة 503)." ) ) );
    }

    [ Test ]
    public async Task ToAPI_RequestCultureFeature_WinsOverCurrentUICulture()
    {
        var response = (BaseResponse) LayerResponse.Failure( _notFound );


        var httpContext = await ExecuteAsync( response, "ar", services => services.AddErrorLocalization(), new RequestCulture( "en" ) );


        Assert.Multiple( () =>
        {
            Assert.That( response.Errors![ 0 ].LocalizedMessage, Is.EqualTo( new LocalizedMessage( "en", "The requested item was not found." ) ) );
            Assert.That( httpContext.Response.Headers.ContentLanguage.ToString(), Is.EqualTo( "en" ) );
        } );
    }

    [ Test ]
    public async Task ToAPI_DoesNotChangeTheLayerResponseErrors()
    {
        var layer    = LayerResponse.Failure( _notFound );
        var response = (BaseResponse) layer;


        await ExecuteAsync( response, "ar", services => services.AddErrorLocalization() );


        Assert.That( layer.Errors[ 0 ].LocalizedMessage, Is.Null );
    }

    [ Test ]
    public void AddErrorLocalization_ConfiguresRequestLocalization()
    {
        var services = new ServiceCollection().AddErrorLocalization( s => s.Cultures( "ar", "en", "fr" ) );

        using var provider = services.BuildServiceProvider();


        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;


        Assert.Multiple( () =>
        {
            Assert.That( options.DefaultRequestCulture.UICulture.Name, Is.EqualTo( "ar" ) );
            Assert.That( options.SupportedUICultures!.Select( c => c.Name ), Is.EqualTo( new List<string> { "ar", "en", "fr" } ) );
            Assert.That( options.ApplyCurrentCultureToResponseHeaders, Is.False );
        } );
    }

    [ Test ]
    public void Cultures_Empty_Throws()
    {
        var settings = new ErrorLocalizationSettings();


        Assert.Multiple( () =>
        {
            Assert.That( () => settings.Cultures(), Throws.ArgumentException );
            Assert.That( () => settings.Cultures( "en", " " ), Throws.ArgumentException );
        } );
    }


    /// Runs ToAPI's result through MVC's executor with CurrentUICulture = culture (as UseErrorLocalization would set it) and, when given,
    /// an IRequestCultureFeature holding requestCulture.
    private static async Task<HttpContext> ExecuteAsync( BaseResponse response, string culture, Action<IServiceCollection> register, RequestCulture? requestCulture = null )
    {
        var services = new ServiceCollection().AddLogging();
        services.AddMvcCore();
        register( services );

        await using var provider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = provider, Response = { Body = new MemoryStream() } };
        var previous    = CultureInfo.CurrentUICulture;

        if ( requestCulture is not null ) { httpContext.Features.Set<IRequestCultureFeature>( new RequestCultureFeature( requestCulture, provider: null ) ); }

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo( culture );


            await response.ToAPI( httpContext ).ExecuteResultAsync( new ActionContext( httpContext, new RouteData(), new ActionDescriptor() ) );
        }
        finally { CultureInfo.CurrentUICulture = previous; }


        return httpContext;
    }


    /// Messages keyed by (code, exact culture name); "" = neutral.
    private sealed class DictionarySource : IErrorMessageSource
    {
        private readonly Dictionary<(string Code, string Culture), string> _messages;


        public DictionarySource( params (string Code, string Culture, string Message)[] messages )
            => _messages = messages.ToDictionary( m => ( m.Code, m.Culture ), m => m.Message );


        public string? Find( string code, CultureInfo culture ) => _messages.GetValueOrDefault( ( code, culture.Name ) );
    }
}
