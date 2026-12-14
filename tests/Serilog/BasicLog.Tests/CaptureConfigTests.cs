using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using SerilogEvents = global::Serilog.Events;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// Configuration-section binding and enrichment/destructuring edges: every scalar and collection
/// key, console-format selection, the Serilog WriteTo escape, scalar fall-through, throwing
/// getters, and logging outside a request.
/// </summary>
[ TestFixture ]
public partial class CaptureConfigTests
{
    private sealed class ThrowingGetter
    {
        private string Boom { get; } = "getter boom";

        [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "S1144:Remove the unused private property",
                                                           Justification = "Read by the destructuring policy through reflection; that is the behaviour under test." ) ]
        public string Explosive => throw new InvalidOperationException( Boom );

        [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
        public string Password { get; set; } = "s3cret";
    }


    [ Test ]
    public async Task ConfigurationSection_AllScalarsAndCollections_Bind()
    {
        var configuration = FullConfiguration();

        await using var app = await TestApp.StartAsync(
            ( builder, sink, store ) =>
            {
                TestApp.Defaults()( builder, sink, store );
                builder.Services.AddBasicLog().WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false ).Build();
            },
            configuration: configuration );

        using var health  = await app.GetAsync( "/custom-health" );
        using var content = Json( """{"customSecret":"x","password":"y"}""" );
        using var echo    = await app.PostAsync( "/echo", content );


        Assert.That( echo.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
        Assert.That( app.Store.Inserts, Has.Count.EqualTo( 1 ), "configured health path is not captured" );

        var body       = JsonDocument.Parse( app.Store.Inserts.Single().Entry.RequestBody! ).RootElement;
        var completion = app.Sink.CompletionEvents.Single();

        Assert.Multiple( () =>
        {
            Assert.That( body.GetProperty( "customSecret" ).GetString(), Is.EqualTo( "***" ),
                         "configured sensitive name is masked" );
            Assert.That( body.GetProperty( "password" ).GetString(), Is.EqualTo( "y" ),
                         "defaults disabled by configuration: password is not masked" );
            Assert.That( Scalar( completion, "ServiceName" ), Is.EqualTo( "claims-api" ) );
            Assert.That( Scalar( completion, "ServiceVersion" ), Is.EqualTo( "1.2.3" ) );
            Assert.That( Scalar( completion, "Environment" ), Is.EqualTo( "Production" ) );
        } );
    }

    [ Test ]
    public async Task ConfigurationSection_CompactJsonFormat_AndSerilogWriteTo_SkipConsoleDefault()
    {
        var configuration = new Dictionary<string, string?>( StringComparer.Ordinal )
        {
            [ "BasicLog:ConsoleFormat" ] = "CompactJson",
            [ "Serilog:WriteTo:0:Name" ] = "Console",
        };

        await using var app = await TestApp.StartAsync( TestApp.Defaults(), configuration: configuration );

        using var response = await app.GetAsync( "/ok" );


        Assert.Multiple( () =>
        {
            Assert.That( response.StatusCode, Is.EqualTo( HttpStatusCode.OK ) );
            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ),
                         "the app-declared Serilog sink replaces the console default; events still flow" );
        } );
    }

    [ Test ]
    public void Destructure_ScalarValue_FallsThroughToDefault()
    {
        var sink   = new MemorySink();
        var logger = Logger( sink );

        logger.Information( "Count {@Count} Name {@Name}", 42, "hassan" );


        var logEvent = sink.Events.Single();

        Assert.Multiple( () =>
        {
            Assert.That( Scalar( logEvent, "Count" ), Is.EqualTo( 42 ) );
            Assert.That( Scalar( logEvent, "Name" ), Is.EqualTo( "hassan" ) );
        } );
    }

    [ Test ]
    public async Task LogOutsideRequest_HasNoTraceProperties()
    {
        await using var app = await TestApp.StartAsync( TestApp.Defaults() );

        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger( "OutsideRequest" );

        LogBackgroundWork( logger );


        var logEvent = app.Sink.Events.Single( candidate =>
            candidate.MessageTemplate.Text.Contains( "background work", StringComparison.Ordinal ) );

        Assert.Multiple( () =>
        {
            Assert.That( logEvent.Properties.ContainsKey( "SpanId" ), Is.False,
                         "no active trace outside a request" );
            Assert.That( logEvent.Properties.ContainsKey( "ServiceName" ), Is.True,
                         "enrichment still applies" );
        } );
    }


    [ Test ]
    public void Destructure_ThrowingGetter_RendersMarker()
    {
        var sink   = new MemorySink();
        var logger = Logger( sink );

        logger.Information( "Value {@Value}", new ThrowingGetter() );


        var structure = (SerilogEvents.StructureValue) sink.Events.Single().Properties[ "Value" ];

        Assert.Multiple( () =>
        {
            Assert.That( Scalar( structure, "Explosive" ), Is.EqualTo( "(getter threw InvalidOperationException)" ) );
            Assert.That( Scalar( structure, "Password" ), Is.EqualTo( "***" ) );
        } );
    }



    private static Dictionary<string, string?> FullConfiguration() =>
        new( StringComparer.Ordinal )
        {
            [ "BasicLog:ConsoleFormat" ]                   = "Text",
            [ "BasicLog:ServiceName" ]                     = "claims-api",
            [ "BasicLog:ServiceVersion" ]                  = "1.2.3",
            [ "BasicLog:OutputTemplate" ]                  = "{Message:lj}{NewLine}",
            [ "BasicLog:UseDefaultSensitiveNames" ]        = "false",
            [ "BasicLog:DestructuringMaxDepth" ]           = "3",
            [ "BasicLog:DestructuringMaxCollectionItems" ] = "5",
            [ "BasicLog:LevelOverrides:Microsoft" ]        = "Error",
            [ "BasicLog:SensitiveNames:0" ]                = "customSecret",
            [ "BasicLog:HealthCheckPaths:0" ]              = "/custom-health",
        };


    private static StringContent Json( string body ) => new( body, Encoding.UTF8, "application/json" );

    private static object? Scalar( SerilogEvents.LogEvent logEvent, string name ) =>
        ( (SerilogEvents.ScalarValue) logEvent.Properties[ name ] ).Value;

    private static object? Scalar( SerilogEvents.StructureValue structure, string name ) =>
        ( (SerilogEvents.ScalarValue) structure.Properties
                                              .Single( property => string.Equals( property.Name, name,
                                                                                  StringComparison.Ordinal ) )
                                              .Value ).Value;

    private static global::Serilog.Core.Logger Logger( MemorySink sink )
    {
        var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder();

        builder.Services.AddBasicLog().WithDestructuring().WithoutHostIntegration().Build();

        using var provider = builder.Services.BuildServiceProvider();

        return new global::Serilog.LoggerConfiguration()
               .ApplyBasicLogPieces( provider )
               .WriteTo.Sink( sink )
               .CreateLogger();
    }


    [ LoggerMessage( EventId = 1, Level = LogLevel.Information, Message = "background work" ) ]
    private static partial void LogBackgroundWork( ILogger logger );
}
