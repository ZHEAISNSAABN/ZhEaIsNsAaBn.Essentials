using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// An in-memory API over TestServer. Endpoints: <c>GET /ok</c>, <c>GET /items/{id}</c>,
/// <c>GET /missing</c> (404), <c>GET /boom</c> (throws), <c>GET /health</c>,
/// <c>POST /echo</c> (reads the body, answers whether it was seekable, echoes it back).
/// Registration and pipeline are the test's choice, so pieces can be exercised alone.
/// </summary>
internal sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplication _app;


    private TestApp( WebApplication app, MemorySink sink, FakeRequestLogStore store )
    {
        _app   = app;
        Sink   = sink;
        Store  = store;
        Client = app.GetTestClient();
    }


    public MemorySink          Sink   { get; }
    public FakeRequestLogStore Store  { get; }
    public HttpClient          Client { get; }
    public IServiceProvider    Services => _app.Services;


    public static async Task<TestApp> StartAsync( Action<WebApplicationBuilder, MemorySink, FakeRequestLogStore>? configureBuilder = null,
                                                  Action<WebApplication>? configureApp = null,
                                                  string environment = "Production",
                                                  IDictionary<string, string?>? configuration = null )
    {
        var sink  = new MemorySink();
        var store = new FakeRequestLogStore();

        var builder = WebApplication.CreateBuilder( new WebApplicationOptions { EnvironmentName = environment } );

        builder.WebHost.UseTestServer();

        if ( configuration is not null )
        {
            builder.Configuration.AddInMemoryCollection( configuration );
        }

        // The fake is pre-registered so AddRequestLogStore<FakeRequestLogStore> keeps this
        // instance (TryAdd) and assertions see the same store the capture wrote to. Without
        // AddRequestLogStore there is no capture marker, so capture stays off.
        builder.Services.AddSingleton( store );
        builder.Services.AddScoped<IRequestLogStore>( _ => store );
        builder.Services.AddRouting();

        configureBuilder?.Invoke( builder, sink, store );

        var app = builder.Build();

        configureApp?.Invoke( app );

        app.UseRouting();
        app.UseBasicRequestLogging();
        MapEndpoints( app );

        await app.StartAsync();

        return new TestApp( app, sink, store );
    }


    private static void MapEndpoints( WebApplication app )
    {
        app.MapGet( "/ok", () => Results.Ok( new { ok = true } ) );
        app.MapGet( "/items/{id}", ( int id ) => Results.Ok( new { id } ) );
        app.MapGet( "/missing", () => Results.NotFound() );
        app.MapGet( "/health", () => Results.Ok( new { healthy = true } ) );
        app.MapGet( "/boom", (RequestDelegate) ( _ => throw new InvalidOperationException( "boom" ) ) );
        app.MapPost( "/echo", async ( HttpContext context ) =>
        {
            using var reader = new StreamReader( context.Request.Body );
            var       body   = await reader.ReadToEndAsync();

            return Results.Ok( new { seekable = context.Request.Body.CanSeek, body } );
        } );
    }


    /// <summary>GET <paramref name="path"/> through the test client.</summary>
    public async Task<HttpResponseMessage> GetAsync( string path )
    {
        using var request = new HttpRequestMessage( HttpMethod.Get, new Uri( path, UriKind.Relative ) );

        return await Client.SendAsync( request );
    }

    /// <summary>POST <paramref name="content"/> to <paramref name="path"/> through the test client.</summary>
    public async Task<HttpResponseMessage> PostAsync( string path, HttpContent content )
    {
        using var request = new HttpRequestMessage( HttpMethod.Post, new Uri( path, UriKind.Relative ) ) { Content = content };

        return await Client.SendAsync( request );
    }


    /// <summary>Umbrella registration with the memory sink attached through the escape hatch.</summary>
    public static Action<WebApplicationBuilder, MemorySink, FakeRequestLogStore> Umbrella(
        Action<BasicLogOptions>? configure = null ) =>
        ( builder, sink, _ ) => builder.AddBasicLog( options =>
        {
            options.ConfigureSerilog = configuration => configuration.WriteTo.Sink( sink );
            configure?.Invoke( options );
        } );


    /// <summary>Waits until <paramref name="condition"/> holds or the timeout expires.</summary>
    public static async Task WaitForAsync( Func<bool> condition, string because )
    {
        var deadline = DateTime.UtcNow.AddSeconds( 10 );

        while ( !condition() && DateTime.UtcNow < deadline )
        {
            await Task.Delay( 25 );
        }

        Assert.That( condition(), Is.True, because );
    }


    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
