using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// AddAPIResponses: automatic [ApiController] validation answers with the envelope, ValidationFailed first, field errors preserved.
[ TestFixture ]
public class ValidationEnvelopeTests
{
    private static readonly string[] _codes = [ "ValidationFailed", "Email", "Age" ];

    [ Test ]
    public async Task InvalidModelState_Default_EnvelopeWithFieldErrors()
    {
        var (result, _) = await InvokeAsync( services => services.AddAPIResponses() );


        Assert.Multiple( () =>
        {
            Assert.That( result.StatusCode, Is.EqualTo( 400 ) );

            var body = (BaseResponse) result.Value!;
            Assert.That( body.Status, Is.EqualTo( 400 ) );
            Assert.That( body.Errors![ 0 ].Code, Is.EqualTo( "ValidationFailed" ) );
            Assert.That( body.Errors.Select( e => e.Code ), Is.EquivalentTo( _codes ) );

            var email = body.Errors.Single( e => string.Equals( e.Code, "Email", StringComparison.Ordinal ) );
            Assert.That( email.Message, Is.EqualTo( "The Email field is required." ) );
            Assert.That( email.Arguments![ "Field" ], Is.EqualTo( "Email" ) );
        } );
    }

    [ Test ]
    public async Task InvalidModelState_Arabic_ValidationFailedLocalized()
    {
        var (result, httpContext) = await InvokeAsync( services =>
        {
            services.AddAPIResponses();
            services.AddErrorLocalization();
        }, "ar" );


        var body = (BaseResponse) result.Value!;
        Assert.Multiple( () =>
        {
            Assert.That( body.Errors![ 0 ].LocalizedMessage!.Locale, Is.EqualTo( "ar" ) );
            Assert.That( httpContext.Response.Headers.ContentLanguage.ToString(), Does.Contain( "ar" ) );
        } );
    }

    [ Test ]
    public void InvalidModelState_OptedOut_FactoryUntouched()
    {
        var services = new ServiceCollection();
        services.AddAPIResponses( s => s.ValidationEnvelope = false );


        using var provider = services.BuildServiceProvider();
        var behavior = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;


        Assert.That( behavior.InvalidModelStateResponseFactory, Is.Null );
    }


    private static async Task<(ObjectResult Result, HttpContext HttpContext)> InvokeAsync( Action<IServiceCollection> register, string culture = "en" )
    {
        var services = new ServiceCollection().AddLogging();
        services.AddMvcCore();
        register( services );

        await using var provider = services.BuildServiceProvider();
        var behavior = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;

        var httpContext = new DefaultHttpContext { RequestServices = provider };
        httpContext.Features.Set<IRequestCultureFeature>( new RequestCultureFeature( new RequestCulture( CultureInfo.GetCultureInfo( culture ) ), provider: null ) );
        httpContext.Response.Body = new MemoryStream();

        var modelState = new ModelStateDictionary();
        modelState.AddModelError( "Email", "The Email field is required." );
        modelState.AddModelError( "Age", "The field Age must be between 18 and 99." );

        var context = new ActionContext( httpContext, new RouteData(), new ActionDescriptor(), modelState );
        var result  = (ObjectResult) behavior.InvalidModelStateResponseFactory( context );
        await result.ExecuteResultAsync( context );


        return ( result, httpContext );
    }
}
