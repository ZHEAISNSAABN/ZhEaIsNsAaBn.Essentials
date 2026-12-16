using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.AspNetCore.APIResponses.Tests;

/// ToMinimalAPI: same envelope from minimal APIs; Error.Details serialized inside the error entry, AdditionalData never.
[ TestFixture ]
public class MinimalApiEnvelopeTests
{
    [ Test ]
    public async Task ToMinimalAPI_DetailsInsideErrorEntry_AdditionalDataAbsent()
    {
        var error = new Error( "DestinationRejected", "Validation", "The destination is not allowed." )
                    {
                        Details        = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "rule" ] = "destination_allowlist" },
                        AdditionalData = new Dictionary<string, object>( StringComparer.Ordinal ) { [ "internal" ] = "secret" },
                    };
        var response = BaseResponse.BadRequest( [ error ] );


        var services = new ServiceCollection().AddLogging();
        await using var provider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        httpContext.Response.Body = new MemoryStream();

        await response.ToMinimalAPI( httpContext ).ExecuteAsync( httpContext );


        httpContext.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync( httpContext.Response.Body, cancellationToken: TestContext.CurrentContext.CancellationToken );
        var entry = document.RootElement.GetProperty( "errors" )[ 0 ];

        Assert.Multiple( () =>
        {
            Assert.That( httpContext.Response.StatusCode, Is.EqualTo( 400 ) );
            Assert.That( entry.GetProperty( "details" ).GetProperty( "rule" ).GetString(), Is.EqualTo( "destination_allowlist" ) );
            Assert.That( entry.TryGetProperty( "additionalData", out _ ), Is.False );
            Assert.That( document.RootElement.GetRawText(), Does.Not.Contain( "secret" ) );
        } );
    }
}
