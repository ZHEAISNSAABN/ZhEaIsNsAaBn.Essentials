using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using SerilogEvents = global::Serilog.Events;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// Capture and configuration edge cases: non-JSON and array bodies, class-level marks, collection
/// DTOs, buffered-writer overflow and failure, stream write paths, config-section binding, and
/// traceparent correlation.
/// </summary>
[ TestFixture ]
public class CaptureEdgeCaseTests
{
    [ LogIgnore ]
    private sealed class VaultOmit
    {
        public string Combination { get; set; } = "";
    }

    [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
    private sealed class VaultMask
    {
        public string Combination { get; set; } = "";
    }

    private sealed class Nested
    {
        [ LogIgnore ]
        public string SecretAnswer { get; set; } = "";

        public string Visible { get; set; } = "";
    }

    private sealed class Collections
    {
        public Nested[]       Items  { get; set; } = [];
        public List<Nested>   Listed { get; set; } = [];
        public string         Name   { get; set; } = "";
        public int[]          Numbers { get; set; } = [];
    }

    [ Test ]
    public void LogIgnoreAttribute_DefaultModeIsOmit_AndMaskIsSelectable() =>
        Assert.Multiple( () =>
        {
            Assert.That( new LogIgnoreAttribute().Mode, Is.EqualTo( LogIgnoreMode.Omit ) );
            Assert.That( new LogIgnoreAttribute { Mode = LogIgnoreMode.Mask }.Mode,
                         Is.EqualTo( LogIgnoreMode.Mask ) );
            Assert.That( new VaultOmit().Combination, Is.Empty );
            Assert.That( new VaultMask().Combination, Is.Empty );
            Assert.That( new Collections { Items = [ new Nested() ], Listed = [ new Nested() ] }.Items,
                         Has.Length.EqualTo( 1 ) );
        } );

    [ Test ]
    public async Task NonJsonAndArrayBodies_AreCapturedSafely()
    {
        await using var app = await StartDirectCaptureAsync();

        using var textContent  = new StringContent( "plain text, not json", Encoding.UTF8, "text/plain" );
        using var textResponse = await app.PostAsync( "/echo", textContent );
        using var arrayContent = Json( """[null,{"password":"x","name":"n"}]""" );
        using var arrayResponse = await app.PostAsync( "/echo", arrayContent );


        Assert.That( textResponse.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( arrayResponse.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( app.Store.Inserts[ 0 ].Entry.RequestBody, Is.EqualTo( "plain text, not json" ),
                     "non-JSON passes through unchanged" );

        var array = JsonDocument.Parse( app.Store.Inserts[ 1 ].Entry.RequestBody! ).RootElement;

        Assert.Multiple( () =>
        {
            Assert.That( array[ 0 ].ValueKind, Is.EqualTo( JsonValueKind.Null ), "null element preserved" );
            Assert.That( array[ 1 ].GetProperty( "password" ).GetString(), Is.EqualTo( "***" ) );
            Assert.That( array[ 1 ].GetProperty( "name" ).GetString(), Is.EqualTo( "n" ) );
        } );
    }

    [ Test ]
    public async Task ClassLevelLogIgnore_OmitAndMask_InCapture()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered                = false;
                options.RequestBodyTypeResolver = context =>
                    context.Request.Query.ContainsKey( "mask" ) ? typeof( VaultMask ) : typeof( VaultOmit );
            } ).Build();
        } );

        using var omitContent  = Json( """{"combination":"1234"}""" );
        using var omitResponse = await app.PostAsync( "/echo", omitContent );
        using var maskContent  = Json( """{"combination":"1234"}""" );
        using var maskResponse = await app.PostAsync( "/echo?mask=1", maskContent );


        Assert.That( omitResponse.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( maskResponse.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );

        var omitted = JsonDocument.Parse( app.Store.Inserts[ 0 ].Entry.RequestBody! ).RootElement;
        var masked  = JsonDocument.Parse( app.Store.Inserts[ 1 ].Entry.RequestBody! ).RootElement;

        Assert.Multiple( () =>
        {
            Assert.That( omitted.TryGetProperty( "combination", out _ ), Is.False, "class-level omit drops values" );
            Assert.That( masked.GetProperty( "combination" ).GetString(), Is.EqualTo( "***" ),
                         "class-level mask keeps the shape" );
        } );
    }

    [ Test ]
    public async Task CollectionDtoProperties_AreSanitizedRecursively()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered                = false;
                options.RequestBodyTypeResolver = _ => typeof( Collections );
            } ).Build();
        } );

        using var content  = Json( """{"items":[{"secretAnswer":"a","visible":"1"}],"listed":[{"secretAnswer":"b","visible":"2"}],"name":"hassan","numbers":[1,2]}""" );
        using var response = await app.PostAsync( "/echo", content );


        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );

        var body = JsonDocument.Parse( app.Store.Inserts.Single().Entry.RequestBody! ).RootElement;

        Assert.Multiple( () =>
        {
            Assert.That( body.GetProperty( "items" )[ 0 ].TryGetProperty( "secretAnswer", out _ ), Is.False,
                         "array element omit" );
            Assert.That( body.GetProperty( "listed" )[ 0 ].TryGetProperty( "secretAnswer", out _ ), Is.False,
                         "list element omit" );
            Assert.That( body.GetProperty( "listed" )[ 0 ].GetProperty( "visible" ).GetString(), Is.EqualTo( "2" ) );
            Assert.That( body.GetProperty( "name" ).GetString(), Is.EqualTo( "hassan" ) );
            Assert.That( body.GetProperty( "numbers" )[ 1 ].GetInt32(), Is.EqualTo( 2 ) );
        } );
    }

    [ Test ]
    public async Task BufferedStoreThrowing_DoesNotBreakRequest_AndLogsError()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            store.ThrowOnWrite = true;
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>().Build();
        } );

        using var response = await app.GetAsync( "/ok" );

        await TestApp.WaitForAsync(
            () => app.Sink.Events.Any( logEvent => logEvent.Level == SerilogEvents.LogEventLevel.Error ),
            "buffered store failure is logged" );


        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( app.Sink.Events.Any( logEvent =>
                         logEvent.MessageTemplate.Text.Contains( "store write failed", StringComparison.Ordinal ) ),
                     Is.True );
    }

    [ Test ]
    public async Task BufferedQueueFull_DropsOldest_AndWarns()
    {
        var gate = new TaskCompletionSource( TaskCreationOptions.RunContinuationsAsynchronously );

        var app = await StartGatedCaptureAsync( gate );

        try
        {
            using var first = await app.GetAsync( "/ok" );

            Assert.That( first.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );

            await TestApp.WaitForAsync( () => app.Store.InsertAttempts >= 1,
                                        "writer picked up the first insert and is held at the gate" );

            await FireOkRequestsAsync( app, 7 );
        }
        finally
        {
            gate.TrySetResult();
        }

        await app.DisposeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( app.Store.Inserts.Count + app.Store.Completions.Count, Is.LessThan( 16 ),
                         "oldest writes were dropped instead of growing the queue" );
            Assert.That( app.Sink.Events.Any( logEvent =>
                             logEvent.Level == SerilogEvents.LogEventLevel.Warning
                             && logEvent.MessageTemplate.Text.Contains( "queue full", StringComparison.Ordinal ) ),
                         Is.True, "the drop is counted in a warning" );
        } );
    }

    [ Test ]
    public async Task CompletionStoreThrowing_DoesNotBreakRequest()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            store.ThrowOnComplete = true;
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
        } );

        using var response = await app.GetAsync( "/ok" );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( app.Store.Inserts, Has.Count.EqualTo( 1 ), "insert landed; only completion failed" );
            Assert.That( app.Sink.Events.Any( logEvent =>
                             logEvent.MessageTemplate.Text.Contains( "completion failed", StringComparison.Ordinal ) ),
                         Is.True );
        } );
    }

    [ Test ]
    public async Task StreamResponse_AllWritePaths_CapturedWithCap()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered     = false;
                options.MaxBodyBytes = 16;
            } ).Build();
        } );

        using var response = await app.GetAsync( "/stream" );
        var       payload  = await response.Content.ReadAsStringAsync( CancellationToken.None );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( payload, Does.Contain( "sync-array;sync-span;async-array;async-memory;" ),
                         "every write path reaches the client unchanged" );
            Assert.That( payload, Does.Contain( "not-readable,not-seekable,writable" ) );
            Assert.That( payload, Does.Contain( "no-length,no-position,no-seek-set,no-read,no-seek,no-set-length" ) );

            var captured = app.Store.Completions.Single().Done.ResponseBody;

            Assert.That( captured, Does.EndWith( "...[truncated]" ) );
            Assert.That( captured!.Length, Is.LessThan( 40 ), "capture stays bounded by the cap" );
        } );
    }

    [ Test ]
    public async Task RequestLogContext_ExposesLogIdAndTransId_DirectMode()
    {
        await using var app = await StartDirectCaptureAsync();

        using var request = new HttpRequestMessage( HttpMethod.Get, new Uri( "/context", UriKind.Relative ) );
        request.Headers.Add( "X-Request-Id", "ctx-1" );

        using var response = await app.Client.SendAsync( request, CancellationToken.None );
        var       payload  = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync( CancellationToken.None ) ).RootElement;


        Assert.Multiple( () =>
        {
            Assert.That( payload.GetProperty( "transId" ).GetString(), Is.EqualTo( "ctx-1" ) );
            Assert.That( payload.GetProperty( "logId" ).GetGuid(), Is.EqualTo( app.Store.Inserts.Single().Id ),
                         "direct mode: the id is known inside the request" );
        } );
    }

    [ Test ]
    public async Task TraceparentHeader_ProvidesTraceId()
    {
        await using var app = await StartDirectCaptureAsync();

        using var request = new HttpRequestMessage( HttpMethod.Get, new Uri( "/ok", UriKind.Relative ) );
        request.Headers.Add( "traceparent", "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01" );

        using var response = await app.Client.SendAsync( request, CancellationToken.None );


        Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( app.Store.Inserts.Single().Entry.TraceId,
                     Is.EqualTo( "4bf92f3577b34da6a3ce929d0e0e4736" ) );
    }

    [ Test ]
    public async Task CaptureToggles_DisableRequestAndResponseBodies()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options =>
            {
                options.Buffered            = false;
                options.CaptureRequestBody  = false;
                options.CaptureResponseBody = false;
            } ).Build();
        } );

        using var content  = Json( """{"name":"hassan"}""" );
        using var response = await app.PostAsync( "/echo", content );
        var       payload  = await response.Content.ReadAsStringAsync( CancellationToken.None );


        Assert.Multiple( () =>
        {
            Assert.That( payload, Does.Contain( "hassan" ), "the endpoint still reads its body" );
            Assert.That( app.Store.Inserts.Single().Entry.RequestBody, Is.Null );
            Assert.That( app.Store.Completions.Single().Done.ResponseBody, Is.Null );
        } );
    }

    private static Task<TestApp> StartGatedCaptureAsync( TaskCompletionSource gate ) =>
        TestApp.StartAsync( ( builder, sink, store ) =>
        {
            store.InsertGate = gate;
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.ChannelCapacity = 2 ).Build();
        } );

    private static async Task FireOkRequestsAsync( TestApp app, int count )
    {
        for ( var i = 0; i < count; i++ )
        {
            using var response = await app.GetAsync( "/ok" );

            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ),
                         "a full audit queue never blocks requests" );
        }
    }

    private static Task<TestApp> StartDirectCaptureAsync() =>
        TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
        } );

    private static StringContent Json( string body ) => new( body, Encoding.UTF8, "application/json" );
}
