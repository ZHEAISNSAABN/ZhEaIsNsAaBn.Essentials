using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// Status for a failed response: first error's code (app, then default) -> its category = Error.Type (app, then default) -> Fallback.
[ TestFixture ]
public class StatusMappingTests
{
    private static IEnumerable<TestCaseData> Defaults()
    {
        yield return Case( "ValidationFailed", "Validation", HttpStatusCode.BadRequest );
        yield return Case( "Invalid", "Validation", HttpStatusCode.BadRequest );
        yield return Case( "InvalidJson", "Validation", HttpStatusCode.BadRequest );
        yield return Case( "RuleBroken", "Business", HttpStatusCode.BadRequest );
        yield return Case( "Unauthorized", "Security", HttpStatusCode.Unauthorized );
        yield return Case( "UnAuthorized", "General", HttpStatusCode.Unauthorized );
        yield return Case( "Forbidden", "Security", HttpStatusCode.Forbidden );
        yield return Case( "PolicyDenied", "Security", HttpStatusCode.Forbidden );
        yield return Case( "NotFound", "General", HttpStatusCode.NotFound );
        yield return Case( "Conflict", "Conflict", HttpStatusCode.Conflict );
        yield return Case( "UniqueConstraintViolation", "DatabaseError", HttpStatusCode.Conflict );
        yield return Case( "UniqueConstraint", "DatabaseError", HttpStatusCode.Conflict );
        yield return Case( "ConcurrencyException", "DatabaseError", HttpStatusCode.Conflict );
        yield return Case( "ForeignKey", "DatabaseError", HttpStatusCode.InternalServerError );
        yield return Case( "OperationHasBeenCanceled", "General", (HttpStatusCode) 499 );
        yield return Case( "Unknown", "General", HttpStatusCode.InternalServerError );
        yield return Case( "Undocumented", "General", HttpStatusCode.InternalServerError );
        yield return Case( "UnknownError", "Unknown", HttpStatusCode.InternalServerError );
        yield return Case( "Crashed", "Exception", HttpStatusCode.InternalServerError );
        yield return Case( "BadGateway", "ExternalService", HttpStatusCode.BadGateway );
        yield return Case( "Unavailable", "Availability", HttpStatusCode.ServiceUnavailable );
        yield return Case( "GatewayTimeout", "ExternalService", HttpStatusCode.GatewayTimeout );
        yield return Case( "Anything", "General", HttpStatusCode.BadRequest );


        static TestCaseData Case( string code, string type, HttpStatusCode status ) => new TestCaseData( code, type, status ).SetName( string.Create( CultureInfo.InvariantCulture, $"Default_{code}_{type}_{(int) status}" ) );
    }


    [ TestCaseSource( nameof( Defaults ) ) ]
    public async Task Defaults_FromConversionAndAtExecution( string code, string type, HttpStatusCode expected )
    {
        var error = new Error( code, type, "Error", Severity.Medium );


        var fromLayer   = (BaseResponse) LayerResponse.Failure( error );
        var fromLayerOf = (BaseResponse<int>) LayerResponse<int>.Failure( error );
        BaseResponse fromError = error;
        var executed = await ExecuteAsync( (BaseResponse) LayerResponse.Failure( error ), services => services.AddAPIResponses() );


        Assert.Multiple( () =>
        {
            Assert.That( fromLayer.Status, Is.EqualTo( (int) expected ) );
            Assert.That( fromLayerOf.Status, Is.EqualTo( (int) expected ) );
            Assert.That( fromError.Status, Is.EqualTo( (int) expected ) );
            Assert.That( executed, Is.EqualTo( (int) expected ) );
        } );
    }

    [ Test ]
    public void Defaults_UseTheFirstRealError()
    {
        // LayerResponse.Failure rejects Error.None entries, so the skip is exercised on StatusFor directly.
        var status = new APIResponsesSettings().StatusFor( [ Error.None, new Error( "NotFound", "General", "x", Severity.Medium ), new Error( "Invalid", "Validation", "x", Severity.Medium ) ] );


        Assert.That( status, Is.EqualTo( HttpStatusCode.NotFound ) );
    }

    [ Test ]
    public void HttpStatusError_AnswersWithItsStatusArgument()
    {
        var error = new Error( APIResponsesSettings.HttpStatusErrorCode, "Http", "The request failed with HTTP status {Status}.", Severity.Medium )
                        {
                            Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Status" ] = 418 },
                        };


        Assert.That( new APIResponsesSettings().StatusFor( [ error ] ), Is.EqualTo( (HttpStatusCode) 418 ) );
    }

    [ Test ]
    public async Task CodeOverride_WinsOverDefaults()
    {
        var response = (BaseResponse) LayerResponse.Failure( new Error( "NotFound", "General", "x", Severity.Medium ) );


        var status = await ExecuteAsync( response, services => services.AddAPIResponses( s => s.MapCode( "NotFound", HttpStatusCode.Gone ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 410 ) );
            Assert.That( response.Status, Is.EqualTo( 410 ), "the body's status matches the HTTP status" );
        } );
    }

    [ Test ]
    public async Task CategoryOverride_AppliesWhenNoCodeMatches()
    {
        var foreignKey = (BaseResponse) LayerResponse.Failure( new Error( "ForeignKey", "DatabaseError", "x", Severity.Medium ) );
        var unique     = (BaseResponse) LayerResponse.Failure( new Error( "UniqueConstraintViolation", "DatabaseError", "x", Severity.Medium ) );


        static void Register( IServiceCollection services ) => services.AddAPIResponses( s => s.MapCategory( "DatabaseError", HttpStatusCode.ServiceUnavailable ) );


        await Assert.MultipleAsync( async () =>
        {
            Assert.That( await ExecuteAsync( foreignKey, Register ), Is.EqualTo( 503 ) );
            Assert.That( await ExecuteAsync( unique, Register ), Is.EqualTo( 409 ), "a default code mapping comes before any category" );
        } );
    }

    [ Test ]
    public async Task FallbackOverride_AppliesWhenNothingMatches()
    {
        var response = (BaseResponse) LayerResponse.Failure( new Error( "Anything", "General", "x", Severity.Medium ) );


        var status = await ExecuteAsync( response, services => services.AddAPIResponses( s => s.Fallback = HttpStatusCode.UnprocessableEntity ) );


        Assert.That( status, Is.EqualTo( 422 ) );
    }

    [ Test ]
    public async Task WithoutAddAPIResponses_DefaultsApply()
    {
        var response = (BaseResponse) LayerResponse.Failure( new Error( "ForeignKey", "DatabaseError", "x", Severity.Medium ) );


        var status = await ExecuteAsync( response, _ => { } );


        Assert.That( status, Is.EqualTo( 500 ) );
    }

    [ Test ]
    public async Task ExplicitStatus_IsNotRemapped()
    {
        var response = BaseResponse.BadRequest( [ new Error( "ForeignKey", "DatabaseError", "x", Severity.Medium ) ] );


        var status = await ExecuteAsync( response, services => services.AddAPIResponses( s => s.MapCategory( "DatabaseError", HttpStatusCode.ServiceUnavailable ) ) );


        Assert.That( status, Is.EqualTo( 400 ) );
    }

    [ Test ]
    public async Task Success_StaysOk()
    {
        var status = await ExecuteAsync( (BaseResponse) LayerResponse.Success(), services => services.AddAPIResponses( s => s.Fallback = HttpStatusCode.Conflict ) );


        Assert.That( status, Is.EqualTo( 200 ) );
    }


    /// Runs <c>ToAPI</c>'s result through MVC's executor and returns the HTTP status written.
    private static async Task<int> ExecuteAsync( BaseResponse response, Action<IServiceCollection> register )
    {
        var services = new ServiceCollection().AddLogging();
        services.AddMvcCore();
        register( services );

        await using var provider = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = provider, Response = { Body = new MemoryStream() } };
        var result      = response.ToAPI( httpContext );


        await result.ExecuteResultAsync( new ActionContext( httpContext, new RouteData(), new ActionDescriptor() ) );


        return httpContext.Response.StatusCode;
    }
}
