using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.Tests;

/// Every handler picks its HTTP status through APIResponsesSettings: the same code gives the same status as a returned Error.
[ TestFixture ]
public class StatusMappingTests
{
    private static IEnumerable<TestCaseData> Defaults()
    {
        yield return Case( "Unauthorized", new UnauthorizedAccessException(), HttpStatusCode.Unauthorized, "Unauthorized" );
        yield return Case( "Json", new JsonException( "bad body" ), HttpStatusCode.BadRequest, "InvalidJson" );
        yield return Case( "HttpRequest", new HttpRequestException( "down" ), HttpStatusCode.BadGateway, "BadGateway" );
        yield return Case( "Timeout", new TaskCanceledException( "slow" ), HttpStatusCode.GatewayTimeout, "GatewayTimeout" );
        yield return Case( "Anything", new InvalidOperationException( "boom" ), HttpStatusCode.InternalServerError, "Unknown" );


        static TestCaseData Case( string name, Exception exception, HttpStatusCode status, string code ) => new TestCaseData( exception, status, code ).SetName( $"Default_{name}" );
    }

    [ TestCaseSource( nameof( Defaults ) ) ]
    public async Task Defaults_StatusAndCodeMatchTheReturnedErrorMapping( Exception exception, HttpStatusCode expected, string code )
    {
        await using var app = await TestApp.StartAsync( exception );

        var (status, body) = await app.GetAsync();
        var json           = TestApp.Json( body );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( (int) expected ), "HTTP status" );
            Assert.That( json.GetProperty( "status" ).GetInt32(), Is.EqualTo( (int) expected ), "body status" );
            Assert.That( json.GetProperty( "errors" )[ 0 ].GetProperty( "code" ).GetString(), Is.EqualTo( code ).IgnoreCase );
        } );
    }


    private static IEnumerable<TestCaseData> AppMappings()
    {
        yield return Case( "CodeUnauthorized", new UnauthorizedAccessException(), s => s.MapCode( "Unauthorized", HttpStatusCode.Forbidden ), HttpStatusCode.Forbidden );
        yield return Case( "CategoryValidationJson", new JsonException( "bad body" ), s => s.MapCategory( "Validation", HttpStatusCode.UnprocessableEntity ),
                           HttpStatusCode.UnprocessableEntity );
        yield return Case( "CodeBadGateway", new HttpRequestException( "down" ), s => s.MapCode( "BadGateway", HttpStatusCode.ServiceUnavailable ), HttpStatusCode.ServiceUnavailable );
        yield return Case( "CodeUnknown", new InvalidOperationException( "boom" ), s => s.MapCode( "Unknown", HttpStatusCode.ServiceUnavailable ), HttpStatusCode.ServiceUnavailable );


        static TestCaseData Case( string name, Exception exception, Action<APIResponses.APIResponsesSettings> configure, HttpStatusCode status )
            => new TestCaseData( exception, configure, status ).SetName( $"App_{name}" );
    }

    [ TestCaseSource( nameof( AppMappings ) ) ]
    public async Task AppMapping_FromAddAPIResponses_Wins( Exception exception, Action<APIResponses.APIResponsesSettings> configure, HttpStatusCode expected )
    {
        await using var app = await TestApp.StartAsync( exception, services => services.AddAPIResponses( configure ) );

        var (status, _) = await app.GetAsync();

        Assert.That( status, Is.EqualTo( (int) expected ) );
    }

    [ Test ]
    public async Task Body_CarriesTraceAndTransIds_LikeEveryHandler()
    {
        await using var app = await TestApp.StartAsync( new JsonException( "bad body" ) );

        var json = TestApp.Json( ( await app.GetAsync( transId: "T-42" ) ).Body );

        Assert.Multiple( () =>
        {
            Assert.That( json.GetProperty( "transId" ).GetString(), Is.EqualTo( "T-42" ) );
            Assert.That( json.GetProperty( "traceId" ).GetString(), Is.Not.Empty );
        } );
    }

    [ Test ]
    public async Task Localized_WhenErrorLocalizationIsRegistered()
    {
        await using var app = await TestApp.StartAsync( new JsonException( "bad body" ),
                                                       services => services.AddErrorLocalization( s => s.Cultures( "ar", "en" ) ),
                                                       useErrorLocalization: true );

        var (status, body) = await app.GetAsync();
        var json           = TestApp.Json( body );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 400 ) );
            Assert.That( json.GetProperty( "errors" )[ 0 ].GetProperty( "localizedMessage" ).GetProperty( "message" ).GetString(),
                         Is.EqualTo( "صيغة JSON غير صالحة أو نوع بيانات غير مطابق في جسم الطلب." ) );
        } );
    }
}
