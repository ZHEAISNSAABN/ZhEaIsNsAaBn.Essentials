using System.Net;
using System.Text.Json;
using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Tests;

/// <summary>Document shape: info, per-version documents, security, envelope, UI exposure.</summary>
[ TestFixture ]
public sealed class DocumentTests
{
    private static async Task<JsonDocument> GetDocumentAsync( TestApp app, string name = "v1" )
    {
        var response = await app.Client.GetAsync( new Uri( "/openapi/" + name + ".json", UriKind.Relative ) );
        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        return JsonDocument.Parse( await response.Content.ReadAsStringAsync() );
    }


    [ Test ]
    public async Task Document_HasInfo_SecurityFromAuthentication_AndEnvelopeSchemas()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             root     = document.RootElement;

        Assert.That( root.GetProperty( "openapi" ).GetString(), Does.StartWith( "3.1" ) );
        Assert.That( root.GetProperty( "info" ).GetProperty( "title" ).GetString(), Is.EqualTo( "Claims API" ) );
        Assert.That( root.GetProperty( "info" ).GetProperty( "version" ).GetString(), Is.EqualTo( "1.0" ) );

        var schemes = root.GetProperty( "components" ).GetProperty( "securitySchemes" );
        Assert.That( schemes.TryGetProperty( "Bearer", out var bearer ), Is.True );
        Assert.That( bearer.GetProperty( "scheme" ).GetString(), Is.EqualTo( "bearer" ) );

        var schemas = root.GetProperty( "components" ).GetProperty( "schemas" );
        Assert.That( schemas.TryGetProperty( "BaseResponse", out var envelope ), Is.True );
        Assert.That( envelope.GetProperty( "properties" ).TryGetProperty( "traceId", out _ ), Is.True );
        Assert.That( schemas.TryGetProperty( "Error", out _ ), Is.True );
    }


    [ Test ]
    public async Task PerVersionDocuments_ExistForV1AndV2()
    {
        await using var app = await TestApp.StartAsync();
        using var       v1  = await GetDocumentAsync( app, "v1" );
        using var       v2  = await GetDocumentAsync( app, "v2" );

        Assert.That( v2.RootElement.GetProperty( "info" ).GetProperty( "version" ).GetString(), Is.EqualTo( "2.0" ) );
        Assert.That( v1.RootElement.GetProperty( "paths" ).TryGetProperty( "/api/v1/claims", out _ ), Is.True );
        Assert.That( v2.RootElement.GetProperty( "paths" ).TryGetProperty( "/api/v2/claims", out _ ), Is.True );
    }


    [ Test ]
    public async Task Operation_RequiresSecurity_UnlessAnonymous()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             paths    = document.RootElement.GetProperty( "paths" );

        var secured = paths.GetProperty( "/api/v1/claims" ).GetProperty( "post" );
        Assert.That( secured.TryGetProperty( "security", out var security ), Is.True );
        Assert.That( security[ 0 ].TryGetProperty( "Bearer", out _ ), Is.True );

        var anonymous = paths.GetProperty( "/api/v1/public" ).GetProperty( "get" );
        Assert.That( anonymous.TryGetProperty( "security", out _ ), Is.False );
    }


    [ Test ]
    public async Task ErrorResponses_AreFilledWithEnvelopeProblemJson()
    {
        await using var app      = await TestApp.StartAsync();
        using var       document = await GetDocumentAsync( app );
        var             responses = document.RootElement.GetProperty( "paths" )
                                            .GetProperty( "/api/v1/claims" ).GetProperty( "post" )
                                            .GetProperty( "responses" );

        foreach ( var status in new[] { "400", "401", "403", "404", "409", "500" } )
        {
            Assert.That( responses.TryGetProperty( status, out var response ), Is.True, status );
            var content = response.GetProperty( "content" );
            Assert.That( content.TryGetProperty( "application/problem+json", out var media ), Is.True, status );
            var example = media.GetProperty( "examples" ).EnumerateObject().First().Value.GetProperty( "value" );
            Assert.That( example.GetProperty( "status" ).GetInt32(), Is.EqualTo( int.Parse( status, System.Globalization.CultureInfo.InvariantCulture ) ) );
            Assert.That( example.TryGetProperty( "traceId", out _ ), Is.True, status );
        }
    }


    [ Test ]
    public async Task ExplicitSecurityVerbs_DeclareSchemes_WithoutAuthentication()
    {
        await using var app = await TestApp.StartAsync(
            b => b.WithBasicAuth().WithApiKeyAuth( "X-Key" ).WithoutSecurityFromAuthentication(),
            withAuthentication: false );
        using var document = await GetDocumentAsync( app );
        var       schemes  = document.RootElement.GetProperty( "components" ).GetProperty( "securitySchemes" );

        Assert.That( schemes.GetProperty( "Basic" ).GetProperty( "scheme" ).GetString(), Is.EqualTo( "basic" ) );
        Assert.That( schemes.GetProperty( "ApiKey" ).GetProperty( "name" ).GetString(), Is.EqualTo( "X-Key" ) );
        Assert.That( schemes.TryGetProperty( "Bearer", out _ ), Is.False );
    }


    [ Test ]
    public async Task Production_DoesNotMapDocumentsOrUi_ByDefault()
    {
        await using var app = await TestApp.StartAsync( environment: "Production" );

        var document = await app.Client.GetAsync( new Uri( "/openapi/v1.json", UriKind.Relative ) );
        var ui       = await app.Client.GetAsync( new Uri( "/scalar/", UriKind.Relative ) );
        Assert.That( document.StatusCode, Is.EqualTo( HttpStatusCode.NotFound ) );
        Assert.That( ui.StatusCode, Is.EqualTo( HttpStatusCode.NotFound ) );
    }


    [ Test ]
    public async Task UiOutsideDevelopment_MapsDocumentsAndScalar()
    {
        await using var app = await TestApp.StartAsync( b => b.WithUiOutsideDevelopment(), environment: "Production" );

        var document = await app.Client.GetAsync( new Uri( "/openapi/v1.json", UriKind.Relative ) );
        var ui       = await app.Client.GetAsync( new Uri( "/scalar/", UriKind.Relative ) );
        Assert.That( document.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( ui.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
    }


    [ Test ]
    public async Task Yaml_ServesYamlDocument()
    {
        await using var app      = await TestApp.StartAsync( b => b.WithYaml() );
        var             response = await app.Client.GetAsync( new Uri( "/openapi/v1.yaml", UriKind.Relative ) );

        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        var text = await response.Content.ReadAsStringAsync();
        Assert.That( text, Does.Contain( "openapi:" ) );
        Assert.That( text, Does.Contain( "Claims API" ) );
    }


    [ Test ]
    public async Task OpenApi30_Emits30Document()
    {
        await using var app      = await TestApp.StartAsync( b => b.WithOpenApi30() );
        using var       document = await GetDocumentAsync( app );

        Assert.That( document.RootElement.GetProperty( "openapi" ).GetString(), Does.StartWith( "3.0" ) );
    }


    [ Test ]
    public async Task Configuration_BindsFirst_VerbsOverride()
    {
        var configuration = new Dictionary<string, string?>( StringComparer.Ordinal )
        {
            [ "OpenApiBasics:ApiName" ] = "Configured API",
            [ "OpenApiBasics:UiPath" ]  = "/docs",
        };
        await using var app      = await TestApp.StartAsync( configuration: configuration );
        using var       document = await GetDocumentAsync( app );

        // The TestApp verb WithApiName("Claims API") overrides the configured name.
        Assert.That( document.RootElement.GetProperty( "info" ).GetProperty( "title" ).GetString(), Is.EqualTo( "Claims API" ) );
        var options = app.Services.GetRequiredService<OpenApiBasicsOptions>();
        Assert.That( options.UiPath, Is.EqualTo( "/docs" ) );
    }


    [ Test ]
    public void Build_Twice_IsIdempotent()
    {
        var services = new ServiceCollection();
        services.AddOpenApiBasics().WithBearerAuth().Build();
        var count = services.Count;
        services.AddOpenApiBasics().WithBasicAuth().Build();

        Assert.That( services.Count, Is.EqualTo( count ) );
    }


    [ Test ]
    public async Task DefaultVersionAndReaderVerbs_AreAccepted()
    {
        await using var app = await TestApp.StartAsync( b => b.WithDefaultApiVersion( new ApiVersion( 1, 0 ) )
                                                              .WithGroupNameFormat( "'v'VVV" )
                                                              .WithSubstituteApiVersionInUrl()
                                                              .WithReportApiVersions()
                                                              .WithAssumeDefaultVersionWhenUnspecified()
                                                              .WithApiVersionReader( new UrlSegmentApiVersionReader() ) );
        using var document = await GetDocumentAsync( app );
        Assert.That( document.RootElement.GetProperty( "info" ).GetProperty( "title" ).GetString(), Is.EqualTo( "Claims API" ) );
    }
}
