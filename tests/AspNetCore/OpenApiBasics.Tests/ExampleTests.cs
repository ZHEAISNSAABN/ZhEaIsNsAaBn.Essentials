using System.Net;
using System.Text.Json;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Tests;

/// <summary>The three example layers plus DTO-level fill-in.</summary>
[ TestFixture ]
public sealed class ExampleTests
{
    private static async Task<JsonDocument> GetDocumentAsync( TestApp app )
    {
        var response = await app.Client.GetAsync( new Uri( "/openapi/v1.json", UriKind.Relative ) );
        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        return JsonDocument.Parse( await response.Content.ReadAsStringAsync() );
    }


    private static JsonElement Operation( JsonDocument document, string path, string method ) =>
        document.RootElement.GetProperty( "paths" ).GetProperty( path ).GetProperty( method );


    private static JsonElement RequestExamples( JsonElement operation ) =>
        operation.GetProperty( "requestBody" ).GetProperty( "content" )
                 .EnumerateObject().First().Value.GetProperty( "examples" );


    [ Test ]
    public async Task EndpointLocalExamples_RenderNamedDropdownMap()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             examples = RequestExamples( Operation( document, "/api/v1/claims", "post" ) );

        var valid = examples.GetProperty( "Valid claim" ).GetProperty( "value" );
        Assert.That( valid.GetProperty( "policyNumber" ).GetString(), Is.EqualTo( "POL-1001" ) );
        Assert.That( valid.GetProperty( "amount" ).GetInt32(), Is.EqualTo( 1500 ) );
        Assert.That( examples.TryGetProperty( "Travel claim", out _ ), Is.True );

        var created = Operation( document, "/api/v1/claims", "post" )
                      .GetProperty( "responses" ).GetProperty( "201" )
                      .GetProperty( "content" ).EnumerateObject().First().Value
                      .GetProperty( "examples" ).GetProperty( "Created" ).GetProperty( "value" );
        Assert.That( created.GetProperty( "data" ).GetProperty( "policyNumber" ).GetString(), Is.EqualTo( "POL-1001" ) );
    }


    [ Test ]
    public async Task ControllerAttributes_RenderSameExamplesMap()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             operation = Operation( document, "/api/v1/controller-claims", "post" );

        var example = RequestExamples( operation ).GetProperty( "Controller claim" ).GetProperty( "value" );
        Assert.That( example.GetProperty( "policyNumber" ).GetString(), Is.EqualTo( "POL-CTRL" ) );

        var created = operation.GetProperty( "responses" ).GetProperty( "201" )
                               .GetProperty( "content" ).EnumerateObject().First().Value
                               .GetProperty( "examples" ).GetProperty( "Controller created" ).GetProperty( "value" );
        Assert.That( created.GetProperty( "data" ).GetProperty( "id" ).GetInt32(), Is.EqualTo( 7 ) );
    }


    [ Test ]
    public async Task PropertyExamples_SerializeWithCorrectJsonTypes()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             schemas  = document.RootElement.GetProperty( "components" ).GetProperty( "schemas" );

        var request = schemas.EnumerateObject()
                             .First( s => s.Name.Contains( "CreateClaimRequest", StringComparison.Ordinal ) ).Value;
        var properties = request.GetProperty( "properties" );

        var amount = properties.GetProperty( "amount" ).GetProperty( "examples" )[ 0 ];
        Assert.That( amount.ValueKind, Is.EqualTo( JsonValueKind.Number ) );
        Assert.That( amount.GetInt32(), Is.EqualTo( 1500 ) );

        var urgent = properties.GetProperty( "urgent" ).GetProperty( "examples" )[ 0 ];
        Assert.That( urgent.ValueKind, Is.EqualTo( JsonValueKind.True ) );

        var policy = properties.GetProperty( "policyNumber" ).GetProperty( "examples" )[ 0 ];
        Assert.That( policy.GetString(), Is.EqualTo( "POL-1001" ) );
    }


    [ Test ]
    public async Task DtoLevelExamples_FillInBehindEndpointLocal()
    {
        await using var app = await TestApp.StartAsync( b => b
            .WithExample( "Dto claim", new CreateClaimRequest { PolicyNumber = "POL-DTO", Amount = 10 } )
            .WithExample( "Valid claim", new CreateClaimRequest { PolicyNumber = "POL-SHADOWED", Amount = 1 } ) );
        using var document = await GetDocumentAsync( app );
        var       examples = RequestExamples( Operation( document, "/api/v1/claims", "post" ) );

        Assert.That( examples.GetProperty( "Dto claim" ).GetProperty( "value" )
                             .GetProperty( "policyNumber" ).GetString(), Is.EqualTo( "POL-DTO" ) );
        // Endpoint-local wins the name clash.
        Assert.That( examples.GetProperty( "Valid claim" ).GetProperty( "value" )
                             .GetProperty( "policyNumber" ).GetString(), Is.EqualTo( "POL-1001" ) );
    }
}
