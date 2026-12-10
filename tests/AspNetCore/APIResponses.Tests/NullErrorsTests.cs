using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// A non-2xx response without errors still converts to a failure (with an error), never throws.
[ TestFixture ]
public class NullErrorsTests
{
    [ TestCase( 400 ) ]
    [ TestCase( 404 ) ]
    [ TestCase( 500 ) ]
    public void ToLayerResponse_FailureStatusWithoutErrors_IsFailureWithAnError( int status )
    {
        var response = new BaseResponse { Status = status, Errors = null };


        var layer = (LayerResponse) response;


        Assert.Multiple( () =>
        {
            Assert.That( layer.IsFailure, Is.True );
            Assert.That( layer.Errors, Is.Not.Empty );
            Assert.That( layer.Errors.Single().Code, Is.EqualTo( APIResponsesSettings.HttpStatusErrorCode ) );
            Assert.That( layer.Errors.Single().Arguments![ "Status" ], Is.EqualTo( status ) );
        } );
    }
}
