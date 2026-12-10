using NUnit.Framework;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.Tests;

/// Status-code pages (no exception) go through problem details: the body must be one BaseResponse with the real status.
[ TestFixture ]
public class ProblemDetailsTests
{
    [ Test ]
    public async Task StatusCodePage_404_IsOneBaseResponseWithTheRealStatus()
    {
        await using var app = await TestApp.StartAsync( new InvalidOperationException( "unused" ) );

        var (status, body) = await app.GetAsync( "/missing", transId: "T-7" );

        Assert.That( status, Is.EqualTo( 404 ) );

        var json = TestApp.Json( body ); // throws when two JSON documents were written

        Assert.Multiple( () =>
        {
            Assert.That( json.GetProperty( "status" ).GetInt32(), Is.EqualTo( 404 ) );
            Assert.That( json.GetProperty( "errors" )[ 0 ].GetProperty( "code" ).GetString(), Is.EqualTo( "NotFound" ) );
            Assert.That( json.GetProperty( "transId" ).GetString(), Is.EqualTo( "T-7" ) );
        } );
    }
}
