using System.Net;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

[ TestFixture ]
public class BaseResponseTests
{
    private static readonly Error _invalid      = new( "Invalid", "Validation", "Invalid", Severity.Medium );
    private static readonly Error _unauthorized = CommonErrors.Unauthorized;


    [ Test ]
    public void LayerResponse_Success_Is200()
        => Assert.That( ( (BaseResponse) LayerResponse.Success() ).Status, Is.EqualTo( (int) HttpStatusCode.OK ) );

    [ Test ]
    public void LayerResponse_Failure_Is400WithErrors()
    {
        var response = (BaseResponse) LayerResponse.Failure( _invalid );


        Assert.Multiple( () =>
        {
            Assert.That( response.Status, Is.EqualTo( (int) HttpStatusCode.BadRequest ) );
            Assert.That( response.Errors, Is.EqualTo( new List<Error> { _invalid } ) );
        } );
    }

    [ Test ]
    public void LayerResponse_UnauthorizedError_Is401()
        => Assert.Multiple( () =>
        {
            Assert.That( ( (BaseResponse) LayerResponse.Failure( _unauthorized ) ).Status, Is.EqualTo( (int) HttpStatusCode.Unauthorized ) );
            Assert.That( ( (BaseResponse<int>) LayerResponse<int>.Failure( _unauthorized ) ).Status, Is.EqualTo( (int) HttpStatusCode.Unauthorized ) );
        } );

    [ Test ]
    public void LayerResponseOfT_SuccessWithValue_Is200WithData()
    {
        var response = (BaseResponse<string>) LayerResponse<string>.Success( "done" );


        Assert.Multiple( () =>
        {
            Assert.That( response.Status, Is.EqualTo( (int) HttpStatusCode.OK ) );
            Assert.That( response.Data, Is.EqualTo( "done" ) );
            Assert.That( response.Errors, Is.Null );
        } );
    }

    [ Test ]
    public void ImplicitConversions_ErrorAndPayload()
    {
        BaseResponse         fromError   = _invalid;
        BaseResponse<string> fromPayload = "x";


        Assert.Multiple( () =>
        {
            Assert.That( fromError.Status, Is.EqualTo( 400 ) );
            Assert.That( fromError.Errors, Has.Count.EqualTo( 1 ) );
            Assert.That( fromPayload.Status, Is.EqualTo( 200 ) );
            Assert.That( (string?) fromPayload, Is.EqualTo( "x" ) );
        } );
    }

    [ Test ]
    public void FromValidation_ErrorsAre400_NoneIs200()
    {
        var errors = new List<Error> { new( "Name", "Validation", "Name is required.", Severity.Medium ) };


        Assert.Multiple( () =>
        {
            Assert.That( BaseResponse.FromValidation( errors ).Status, Is.EqualTo( 400 ) );
            Assert.That( BaseResponse.FromValidation( errors ).Errors, Has.Count.EqualTo( 1 ) );
            Assert.That( BaseResponse.FromValidation( [] ).Status, Is.EqualTo( 200 ) );
            Assert.That( BaseResponse.FromValidation( errors: null ).Status, Is.EqualTo( 200 ) );
            Assert.That( BaseResponse<string>.FromValidation( errors ).Status, Is.EqualTo( 400 ) );
            Assert.That( BaseResponse<string>.FromValidation( [ Error.None ] ).Status, Is.EqualTo( 200 ) );
        } );
    }

    [ Test ]
    public void ToAPI_UsesStatusAndFillsTraceAndTransIds()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "trace-1" };
        context.Items[ "transId" ] = "trans-7";

        var response = BaseResponse.BadRequest( [ _invalid ] );
        response.TraceId = null;


        var result = response.ToAPI( context );


        Assert.Multiple( () =>
        {
            Assert.That( result.StatusCode, Is.EqualTo( 400 ) );
            Assert.That( result.Value, Is.SameAs( response ) );
            Assert.That( response.TraceId, Is.EqualTo( "trace-1" ) );
            Assert.That( response.TransId, Is.EqualTo( "trans-7" ) );
        } );
    }

    [ Test ]
    public void ToLayerResponse_2xxIsSuccess_OtherIsFailureWithErrors()
    {
        var ok     = (LayerResponse) BaseResponse.Ok();
        var failed = (LayerResponse) BaseResponse.BadRequest( [ _invalid ] );


        Assert.Multiple( () =>
        {
            Assert.That( ok.IsSuccess );
            Assert.That( failed.IsFailure );
            Assert.That( failed.Errors, Is.EqualTo( new List<Error> { _invalid } ) );
        } );
    }

    [ Test ]
    public void NamedAlternates_MatchTheOperators()
    {
        var failed = LayerResponse.Failure( _invalid );


        Assert.Multiple( () =>
        {
            Assert.That( BaseResponse.FromLayerResponse( failed ).Status, Is.EqualTo( ( (BaseResponse) failed ).Status ) );
            Assert.That( BaseResponse.FromError( _invalid ).Status, Is.EqualTo( 400 ) );
            Assert.That( BaseResponse.Ok().ToLayerResponse().IsSuccess );
            Assert.That( BaseResponse<string>.FromValue( "x" ).Data, Is.EqualTo( "x" ) );
            Assert.That( BaseResponse<string>.FromLayerResponse( LayerResponse<string>.Success( "x" ) ).Data, Is.EqualTo( "x" ) );
        } );
    }
}
