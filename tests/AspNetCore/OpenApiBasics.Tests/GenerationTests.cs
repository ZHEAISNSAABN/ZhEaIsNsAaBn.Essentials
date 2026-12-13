using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Tests;

/// <summary>Build-time spec and .http generation.</summary>
[ TestFixture ]
public sealed class GenerationTests
{
    [ Test ]
    public async Task HttpFile_HasOperationsExampleVariantsAndVariables()
    {
        await using var app      = await TestApp.StartAsync();
        var             provider = app.Services.GetKeyedService<IOpenApiDocumentProvider>( "v1" );
        Assert.That( provider, Is.Not.Null );
        var document = await provider!.GetOpenApiDocumentAsync();
        var http     = OpenApiHttpFileGenerator.Generate( document );

        Assert.That( http, Does.Contain( "@host = https://localhost:5001" ) );
        Assert.That( http, Does.Contain( "@token = {{token}}" ) );
        Assert.That( http, Does.Contain( "POST {{host}}/api/v1/claims" ) );
        Assert.That( http, Does.Contain( "Valid claim" ) );
        Assert.That( http, Does.Contain( "Travel claim" ) );
        Assert.That( http, Does.Contain( "\"policyNumber\": \"POL-1001\"" ) );
        Assert.That( http, Does.Contain( "Authorization: Bearer {{token}}" ) );
        Assert.That( http, Does.Not.Contain( "Bearer ey" ) );
    }


    [ Test ]
    public async Task GenerateDocuments_WritesSpecAndHttpPerVersion()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine( Path.GetTempPath(), "openapibasics-" + Guid.NewGuid().ToString( "N" ) ) );
        try
        {
            var specPath = Path.Combine( directory.FullName, "openapi.json" );
            var httpPath = Path.Combine( directory.FullName, "api.http" );
            await using var app = await TestApp.StartAsync( b => b.WithDocumentGeneration( specPath, httpPath ) );

            await app.App.GenerateOpenApiBasicsDocumentsAsync();

            var specV1 = Path.Combine( directory.FullName, "openapi.v1.json" );
            var httpV2 = Path.Combine( directory.FullName, "api.v2.http" );
            Assert.That( File.Exists( specV1 ), Is.True );
            Assert.That( File.Exists( httpV2 ), Is.True );
            Assert.That( await File.ReadAllTextAsync( specV1 ), Does.Contain( "Claims API" ) );
            Assert.That( await File.ReadAllTextAsync( httpV2 ), Does.Contain( "/api/v2/claims" ) );
        }
        finally
        {
            directory.Delete( recursive: true );
        }
    }


    [ Test ]
    public async Task GenerateDocuments_WithoutPaths_Throws()
    {
        await using var app = await TestApp.StartAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await app.App.GenerateOpenApiBasicsDocumentsAsync() );
    }
}
