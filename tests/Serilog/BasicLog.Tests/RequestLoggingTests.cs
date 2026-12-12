using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Text;
using System.Text.Json;
using NUnit.Framework;
using SerilogEvents = global::Serilog.Events;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>Correlation, completion-log levels, health-check skip, and piece composition.</summary>
[ TestFixture ]
public class RequestLoggingTests
{
    [ Test ]
    public async Task Correlation_InboundRequestId_IsHonouredEverywhere()
    {
        await using var app = await TestApp.StartAsync( TestApp.Defaults() );

        using var request = new HttpRequestMessage( HttpMethod.Get, "/ok" );
        request.Headers.Add( "X-Request-Id", "corr-123" );

        using var response = await app.Client.SendAsync( request );


        Assert.Multiple( () =>
        {
            Assert.That( response.Headers.GetValues( "X-Request-Id" ).Single(), Is.EqualTo( "corr-123" ) );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "TransId" ), Is.EqualTo( "corr-123" ) );
        } );
    }

    [ Test ]
    public async Task Correlation_WithoutInboundId_GeneratesOne()
    {
        await using var app = await TestApp.StartAsync( TestApp.Defaults() );

        using var response = await app.GetAsync( "/ok" );


        var generated = response.Headers.GetValues( "X-Request-Id" ).Single();

        Assert.Multiple( () =>
        {
            Assert.That( generated, Is.Not.Empty );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "TransId" ), Is.EqualTo( generated ) );
        } );
    }

    [ Test ]
    public async Task CompletionLog_LevelByOutcome_AndRouteTemplate()
    {
        await using var app = await TestApp.StartAsync( TestApp.Defaults() );

        using var ok      = await app.GetAsync( "/items/42" );
        using var missing = await app.GetAsync( "/missing" );


        var events = app.Sink.CompletionEvents;

        Assert.Multiple( () =>
        {
            Assert.That( events, Has.Count.EqualTo( 2 ) );
            Assert.That( events[ 0 ].Level, Is.EqualTo( SerilogEvents.LogEventLevel.Information ) );
            Assert.That( Scalar( events[ 0 ], "RouteTemplate" ), Is.EqualTo( "/items/{id}" ) );
            Assert.That( Scalar( events[ 0 ], "StatusCode" ), Is.EqualTo( 200 ) );
            Assert.That( events[ 1 ].Level, Is.EqualTo( SerilogEvents.LogEventLevel.Warning ) );
            Assert.That( Scalar( events[ 1 ], "StatusCode" ), Is.EqualTo( 404 ) );
        } );
    }

    [ Test ]
    public async Task CompletionLog_Exception_IsErrorLevel()
    {
        await using var app = await TestApp.StartAsync(
            TestApp.Defaults(),
            webApp => webApp.UseExceptionHandler( handler => handler.Run( context =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;

                return Task.CompletedTask;
            } ) ) );

        using var response = await app.GetAsync( "/boom" );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.InternalServerError ) );
            Assert.That( app.Sink.CompletionEvents.Single().Level, Is.EqualTo( SerilogEvents.LogEventLevel.Error ) );
        } );
    }

    [ Test ]
    public async Task HealthCheckPath_IsNeitherLoggedNorCaptured()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );
            builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
        } );

        using var response = await app.GetAsync( "/health" );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( app.Sink.CompletionEvents, Is.Empty );
            Assert.That( app.Store.Inserts, Is.Empty );
        } );
    }

    [ Test ]
    public async Task DefaultsPlusExplicitVerbs_DoNotDoubleRegister()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, store ) =>
        {
            TestApp.Defaults()( builder, sink, store );

            var extra = builder.Services.AddBasicLog()
                               .WithConsoleSink()
                               .WithEnrichment()
                               .WithDestructuring();

            extra.Build();
            extra.Build();   // second Build is a no-op
            builder.Services.AddBasicLog().Build();
        } );

        using var response = await app.GetAsync( "/ok" );


        Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ), "one completion log, not one per registration" );
    }

    [ Test ]
    public async Task WithoutStore_RequestBodyIsNotBuffered()
    {
        await using var app = await TestApp.StartAsync( TestApp.Defaults() );

        using var content  = new StringContent( """{"name":"hassan"}""", Encoding.UTF8, "application/json" );
        using var response = await app.PostAsync( "/echo", content );
        var       payload  = JsonDocument.Parse( await response.Content.ReadAsStringAsync() ).RootElement;


        Assert.Multiple( () =>
        {
            Assert.That( payload.GetProperty( "seekable" ).GetBoolean(), Is.False, "no store = no EnableBuffering" );
            Assert.That( payload.GetProperty( "body" ).GetString(), Is.EqualTo( """{"name":"hassan"}""" ) );
            Assert.That( app.Store.Inserts, Is.Empty );
        } );
    }

    [ Test ]
    public async Task ConfigurationSection_MinimumLevel_FiltersCompletionLog()
    {
        await using var app = await TestApp.StartAsync(
            TestApp.Defaults(),
            configuration: new Dictionary<string, string?>( StringComparer.Ordinal ) { [ "BasicLog:MinimumLevel" ] = "Warning" } );

        using var ok      = await app.GetAsync( "/ok" );
        using var missing = await app.GetAsync( "/missing" );


        Assert.Multiple( () =>
        {
            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ), "Information completion filtered, Warning kept" );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "StatusCode" ), Is.EqualTo( 404 ) );
        } );
    }


    private static object? Scalar( SerilogEvents.LogEvent logEvent, string name ) =>
        ( (SerilogEvents.ScalarValue) logEvent.Properties[ name ] ).Value;
}
