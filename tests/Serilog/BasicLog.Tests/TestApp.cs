using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text;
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

        // The fake is pre-registered so the WithRequestStore verb keeps this instance (TryAdd)
        // and assertions see the same store the capture wrote to. Without the verb there is no
        // capture marker, so capture stays off.
        builder.Services.AddSingleton( store );
        builder.Services.AddScoped<IRequestLogStore>( _ => store );
        builder.Services.AddRouting();

        configureBuilder?.Invoke( builder, sink, store );

        var app = builder.Build();

        configureApp?.Invoke( app );

        app.UseRouting();
        app.UseBasicRequestLogging();
        MapEndpoints( app );

        await app.StartAsync( CancellationToken.None );

        return new TestApp( app, sink, store );
    }


    private static void MapEndpoints( WebApplication app )
    {
        app.MapGet( "/ok", () => Results.Ok( new { ok = true } ) );
        app.MapGet( "/items/{id}", ( int id ) => Results.Ok( new { id } ) );
        app.MapGet( "/missing", () => Results.NotFound() );
        app.MapGet( "/health", () => Results.Ok( new { healthy = true } ) );
        app.MapGet( "/boom", (RequestDelegate) ( _ => throw new InvalidOperationException( "boom" ) ) );
        app.MapGet( "/context", ( IRequestLogContext logContext ) =>
            Results.Ok( new { logId = logContext.LogId, transId = logContext.TransId } ) );
        app.MapGet( "/stream", WriteStreamAsync );
        app.MapPost( "/echo", async ( HttpContext context ) =>
        {
            using var reader = new StreamReader( context.Request.Body );
            var       body   = await reader.ReadToEndAsync( context.RequestAborted );

            return Results.Ok( new { seekable = context.Request.Body.CanSeek, body } );
        } );
    }


    // Synchronous writes and the byte[] WriteAsync overload are deliberate: the capture stream
    // must handle every Stream write path an endpoint can take, sync ones included.
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1849:Call async methods when in an async method",
                                                       Justification = "Sync stream paths are the behaviour under test (capture stream coverage)." ) ]
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "S6966:Await WriteAsync instead",
                                                       Justification = "Sync stream paths are the behaviour under test (capture stream coverage)." ) ]
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1835:Prefer the Memory-based overloads",
                                                       Justification = "The byte[] WriteAsync overload is the behaviour under test (capture stream coverage)." ) ]
    private static async Task WriteStreamAsync( HttpContext context )
    {
        // Sync writes are the behaviour under test; TestServer disallows them by default.
        context.Features.Get<IHttpBodyControlFeature>()!.AllowSynchronousIO = true;

        var body = context.Response.Body;

        WriteSyncPaths( body );
        await body.WriteAsync( Encoding.UTF8.GetBytes( "async-array;" ), 0, 12, context.RequestAborted );
        await body.WriteAsync( Encoding.UTF8.GetBytes( "async-memory;" ).AsMemory(), context.RequestAborted );
        await body.FlushAsync( context.RequestAborted );

        await body.WriteAsync( Encoding.UTF8.GetBytes( string.Join( ',', StreamMarkers( body ) ) ).AsMemory(),
                               context.RequestAborted );
    }

    private static void WriteSyncPaths( Stream body )
    {
        body.Write( Encoding.UTF8.GetBytes( "sync-array;" ), 0, 11 );
        body.Write( Encoding.UTF8.GetBytes( "sync-span;" ).AsSpan() );
        body.Flush();
    }

    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1849:Call async methods when in an async method",
                                                       Justification = "Sync Read is the behaviour under test (capture stream coverage)." ) ]
    private static List<string> StreamMarkers( Stream body )
    {
        var markers = new List<string>
        {
            body.CanRead ? "readable" : "not-readable",
            body.CanSeek ? "seekable" : "not-seekable",
            body.CanWrite ? "writable" : "not-writable",
        };

        try { _ = body.Length; } catch ( NotSupportedException ) { markers.Add( "no-length" ); }
        try { _ = body.Position; } catch ( NotSupportedException ) { markers.Add( "no-position" ); }
        try { body.Position = 0; } catch ( NotSupportedException ) { markers.Add( "no-seek-set" ); }
        try { _ = body.Read( new byte[ 1 ], 0, 1 ); } catch ( NotSupportedException ) { markers.Add( "no-read" ); }
        try { _ = body.Seek( 0, SeekOrigin.Begin ); } catch ( NotSupportedException ) { markers.Add( "no-seek" ); }
        try { body.SetLength( 0 ); } catch ( NotSupportedException ) { markers.Add( "no-set-length" ); }

        return markers;
    }


    /// <summary>GET <paramref name="path"/> through the test client.</summary>
    public async Task<HttpResponseMessage> GetAsync( string path )
    {
        using var request = new HttpRequestMessage( HttpMethod.Get, new Uri( path, UriKind.Relative ) );

        return await Client.SendAsync( request, CancellationToken.None );
    }

    /// <summary>POST <paramref name="content"/> to <paramref name="path"/> through the test client.</summary>
    public async Task<HttpResponseMessage> PostAsync( string path, HttpContent content )
    {
        using var request = new HttpRequestMessage( HttpMethod.Post, new Uri( path, UriKind.Relative ) ) { Content = content };

        return await Client.SendAsync( request, CancellationToken.None );
    }


    /// <summary>Default registration with the memory sink attached through the sink verb.</summary>
    public static Action<WebApplicationBuilder, MemorySink, FakeRequestLogStore> Defaults() =>
        ( builder, sink, _ ) => builder.Services.AddBasicLog()
                                       .ReadFromConfiguration( builder.Configuration )
                                       .WithDefaults()
                                       .WithSink( sink )
                                       .Build();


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
        await _app.StopAsync( CancellationToken.None );
        await _app.DisposeAsync();
    }
}
