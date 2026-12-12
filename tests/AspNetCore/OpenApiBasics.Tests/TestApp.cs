using System.Security.Claims;
using System.Text.Encodings.Web;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using ZhEaIsNsAaBn.AspNetCore.APIResponses;

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Tests;

/// <summary>An in-memory API over TestServer: Minimal API + controller, versions 1 and 2.</summary>
internal sealed class TestApp : IAsyncDisposable
{
    private TestApp( WebApplication app )
    {
        App    = app;
        Client = app.GetTestClient();
    }


    public HttpClient Client { get; }

    public IServiceProvider Services => App.Services;

    public WebApplication App { get; }


    public static async Task<TestApp> StartAsync( Action<OpenApiBasicsBuilder>? configure = null,
                                                  string environment = "Development",
                                                  IDictionary<string, string?>? configuration = null,
                                                  bool withAuthentication = true )
    {
        var builder = WebApplication.CreateBuilder( new WebApplicationOptions { EnvironmentName = environment } );
        builder.WebHost.UseTestServer();
        if ( configuration is not null )
        {
            builder.Configuration.AddInMemoryCollection( configuration );
        }

        // Explicit application part: under the NUnit test host the entry assembly is
        // testhost, whose dependency context does not include this test assembly, so
        // default controller discovery finds nothing.
        builder.Services.AddControllers()
               .AddApplicationPart( typeof( ClaimsController ).Assembly );
        if ( withAuthentication )
        {
            builder.Services.AddAuthentication( "Bearer" )
                   .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>( "Bearer", configureOptions: null );
            builder.Services.AddAuthorization();
        }

        var openApi = builder.AddOpenApiBasics()
                             .WithApiName( "Claims API" )
                             .WithApiDescription( "Claims for tests" )
                             .WithApiVersions( new ApiVersion( 1, 0 ), new ApiVersion( 2, 0 ) );
        configure?.Invoke( openApi );
        openApi.Build();

        var app = builder.Build();
        app.MapOpenApiBasics();
        app.MapControllers();
        MapEndpoints( app );

        await app.StartAsync( CancellationToken.None );
        return new TestApp( app );
    }


    private static void MapEndpoints( WebApplication app )
    {
        var versions = app.NewApiVersionSet()
                          .HasApiVersion( new ApiVersion( 1, 0 ) )
                          .HasApiVersion( new ApiVersion( 2, 0 ) )
                          .Build();

        app.MapPost( "/api/v{version:apiVersion}/claims", ( CreateClaimRequest request ) =>
                         Results.Created( "/claims/1", BaseResponse<ClaimDto>.Ok( new ClaimDto { Id = 1, PolicyNumber = request.PolicyNumber } ) ) )
           .WithApiVersionSet( versions )
           .MapToApiVersion( new ApiVersion( 1, 0 ) )
           .MapToApiVersion( new ApiVersion( 2, 0 ) )
           .WithExample( "Valid claim", new CreateClaimRequest { PolicyNumber = "POL-1001", Amount = 1500, Urgent = true } )
           .WithExample( "Travel claim", new CreateClaimRequest { PolicyNumber = "POL-2002", Amount = 300, Urgent = false } )
           .WithResponseExample( 201, "Created", BaseResponse<ClaimDto>.Ok( new ClaimDto { Id = 1, PolicyNumber = "POL-1001" } ) );

        app.MapGet( "/api/v{version:apiVersion}/public", () => Results.Ok( new { ok = true } ) )
           .WithApiVersionSet( versions )
           .MapToApiVersion( new ApiVersion( 1, 0 ) )
           .AllowAnonymous();
    }


    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await App.DisposeAsync();
    }
}
