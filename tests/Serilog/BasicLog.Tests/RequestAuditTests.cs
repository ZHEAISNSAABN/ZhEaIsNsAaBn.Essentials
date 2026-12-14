using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// Request-audit capture: lifecycle, body stripping/redaction, failure isolation, buffered writer,
/// and capture with the store verb only.
/// </summary>
[ TestFixture ]
public class RequestAuditTests
{
    private static readonly string[] InsertComplete = [ "insert", "complete" ];

    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes",
                                                       Justification = "DTO shape only: the resolver hands its type to the sanitizer; nothing constructs it." ) ]
    private sealed class LoginRequest
    {
        [ JsonPropertyName( "user_name" ) ]
        public string UserName { get; set; } = "";

        [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
        [ JsonPropertyName( "pwd_hash" ) ]
        public string PasswordHash { get; set; } = "";

        [ LogIgnore ]
        public string InternalNote { get; set; } = "";

        public Nested Nested { get; set; } = new();
    }

    private sealed class Nested
    {
        [ LogIgnore ]
        public string SecretAnswer { get; set; } = "";

        public string Visible { get; set; } = "";
    }


    [ Test ]
    public async Task DirectMode_InsertThenComplete_WithCorrelationAndRedactedHeaders()
    {
        await using var app = await StartCaptureAppAsync();

        using var response = await SendLoginAsync( app );


        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( app.Store.Calls, Is.EqualTo( InsertComplete ) );

        var entry      = app.Store.Inserts.Single().Entry;
        var completion = app.Store.Completions.Single().Done;

        Assert.Multiple( () =>
        {
            Assert.That( entry.Method, Is.EqualTo( "POST" ) );
            Assert.That( entry.Path, Is.EqualTo( "/echo" ) );
            Assert.That( entry.TransId, Is.EqualTo( "audit-1" ) );
            Assert.That( entry.RequestHeaders[ "Authorization" ], Is.EqualTo( "***" ) );
            Assert.That( completion.StatusCode, Is.EqualTo( 200 ) );
            Assert.That( completion.ResponseBody, Does.Contain( "seekable" ) );
            Assert.That( completion.ExceptionType, Is.Null );
        } );
    }

    [ Test ]
    public async Task DirectMode_BodyIsStrippedAndRedacted()
    {
        await using var app = await StartCaptureAppAsync();

        using var response = await SendLoginAsync( app );


        var body = JsonDocument.Parse( app.Store.Inserts.Single().Entry.RequestBody! ).RootElement;

        Assert.Multiple( () =>
        {
            Assert.That( body.GetProperty( "user_name" ).GetString(), Is.EqualTo( "hassan" ) );
            Assert.That( body.GetProperty( "pwd_hash" ).GetString(), Is.EqualTo( "***" ), "JsonPropertyName-renamed mask" );
            Assert.That( body.TryGetProperty( "internalNote", out _ ), Is.False, "case-insensitive omit" );
            Assert.That( body.GetProperty( "token" ).GetString(), Is.EqualTo( "***" ), "sensitive-name redaction" );
            Assert.That( body.GetProperty( "nested" ).TryGetProperty( "secretAnswer", out _ ), Is.False, "nested omit" );
            Assert.That( body.GetProperty( "nested" ).GetProperty( "visible" ).GetString(), Is.EqualTo( "z" ) );
        } );
    }


    private static Task<TestApp> StartCaptureAppAsync() =>
        TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered                = false;
                options.RequestBodyTypeResolver = _ => typeof( LoginRequest );
            } ).Build();
        } );

    private static async Task<HttpResponseMessage> SendLoginAsync( TestApp app )
    {
        using var request = new HttpRequestMessage( HttpMethod.Post, new Uri( "/echo", UriKind.Relative ) )
        {
            Content = Json( """{"user_name":"hassan","pwd_hash":"abc","internalNote":"x","nested":{"secretAnswer":"y","visible":"z"},"token":"t1"}""" ),
        };
        request.Headers.Add( "X-Request-Id", "audit-1" );
        request.Headers.Add( "Authorization", "Bearer secret-token" );

        return await app.Client.SendAsync( request );
    }


    [ Test ]
    public async Task StoreThrowing_DoesNotBreakTheRequest()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            store.ThrowOnWrite = true;
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
        } );

        using var response = await app.GetAsync( "/ok" );


        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
    }

    [ Test ]
    public async Task Capture_WithStoreVerbOnly_Works()
    {
        await using var app = await TestApp.StartAsync( ( builder, _, _ ) =>
            builder.Services.AddBasicLog()
                   .WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false )
                   .Build() );

        using var response = await app.GetAsync( "/ok" );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( response.Headers.Contains( "X-Request-Id" ), Is.True );
            Assert.That( app.Store.Calls, Is.EqualTo( InsertComplete ) );
        } );
    }

    [ Test ]
    public async Task BufferedMode_PreservesOrder_AndFlushesOnShutdown()
    {
        var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>().Build();   // buffered by default
        } );

        for ( var i = 0; i < 5; i++ )
        {
            using var response = await app.GetAsync( "/ok" );
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        }

        await app.DisposeAsync();   // shutdown drains the queue


        Assert.Multiple( () =>
        {
            Assert.That( app.Store.Inserts, Has.Count.EqualTo( 5 ) );
            Assert.That( app.Store.Completions, Has.Count.EqualTo( 5 ) );
            Assert.That( app.Store.Calls,
                         Is.EqualTo( Enumerable.Range( 0, 5 ).SelectMany( _ => InsertComplete ) ) );
            Assert.That( app.Store.Completions.Select( completion => completion.Id ),
                         Is.EqualTo( app.Store.Inserts.Select( insert => insert.Id ) ) );
        } );
    }

    [ Test ]
    public async Task BodyOverCap_IsTruncatedWithMarker()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered     = false;
                options.MaxBodyBytes = 32;
            } ).Build();
        } );

        using var content  = Json( $$"""{"data":"{{new string( 'x', 200 )}}"}""" );
        using var response = await app.PostAsync( "/echo", content );


        var body = app.Store.Inserts.Single().Entry.RequestBody;

        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( body, Does.EndWith( "...[truncated]" ) );
            Assert.That( body!.Length, Is.LessThan( 80 ) );
        } );
    }

    [ Test ]
    public async Task Exception_IsCapturedInCompletion_AndRethrown()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
        } );

        await Assert.ThrowsAsync<InvalidOperationException>( async () => await app.GetAsync( "/boom" ) );


        var completion = app.Store.Completions.Single().Done;

        Assert.Multiple( () =>
        {
            Assert.That( completion.ExceptionType, Is.EqualTo( typeof( InvalidOperationException ).FullName ) );
            Assert.That( completion.ExceptionMessage, Is.EqualTo( "boom" ) );
        } );
    }


    private static StringContent Json( string body ) => new( body, Encoding.UTF8, "application/json" );
}
