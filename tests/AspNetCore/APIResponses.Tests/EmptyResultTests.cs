using System.Net;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// A successful LayerResponse is 200 even when its result is 0, false or an empty list.
[ TestFixture ]
public class EmptyResultTests
{
    [ Test ]
    public void SuccessWithZero_Is200()
    {
        var response = (BaseResponse<int>) LayerResponse<int>.Success( 0 );


        Assert.Multiple( () =>
        {
            Assert.That( response.Status, Is.EqualTo( (int) HttpStatusCode.OK ) );
            Assert.That( response.Data, Is.Zero );
            Assert.That( response.Errors, Is.Null );
        } );
    }

    [ Test ]
    public void SuccessWithFalse_Is200() => Assert.That( ( (BaseResponse<bool>) LayerResponse<bool>.Success( result: false ) ).Status, Is.EqualTo( 200 ) );

    [ Test ]
    public void SuccessWithEmptyList_Is200()
    {
        var response = (BaseResponse<List<string>>) LayerResponse<List<string>>.Success( [] );


        Assert.Multiple( () =>
        {
            Assert.That( response.Status, Is.EqualTo( 200 ) );
            Assert.That( response.Data, Is.Empty );
        } );
    }

    [ Test ]
    public void SuccessWithNull_Is200() => Assert.That( ( (BaseResponse<string>) LayerResponse<string>.Success( result: null ) ).Status, Is.EqualTo( 200 ) );
}
