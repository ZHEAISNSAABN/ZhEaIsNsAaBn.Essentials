using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>
/// Fluent builder registration: defaults with no verbs, explicit selection, defaults plus extras,
/// configuration precedence, enrichment/sink verbs, the sink durability contract (consumer sinks
/// as-is, async only by opt-in; file sink async by default with opt-out), and idempotent Build.
/// </summary>
[ TestFixture ]
public class BuilderTests
{
    private sealed class LoginRequest
    {
        public string UserName { get; set; } = "hassan";

        [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
        public string Password { get; set; } = "s3cret";
    }

    private sealed class MarkerEnricher : SerilogCore.ILogEventEnricher
    {
        public void Enrich( SerilogEvents.LogEvent logEvent, SerilogCore.ILogEventPropertyFactory propertyFactory ) =>
            logEvent.AddPropertyIfAbsent( propertyFactory.CreateProperty( "Marker", "instance" ) );
    }

    private sealed record MarkerDependency( string Value );

    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes",
        Justification = "Instantiated by dependency injection through WithEnricher<DiMarkerEnricher>()." ) ]
    private sealed class DiMarkerEnricher( MarkerDependency dependency ) : SerilogCore.ILogEventEnricher
    {
        public void Enrich( SerilogEvents.LogEvent logEvent, SerilogCore.ILogEventPropertyFactory propertyFactory ) =>
            logEvent.AddPropertyIfAbsent( propertyFactory.CreateProperty( "DiMarker", dependency.Value ) );
    }


    [ Test ]
    public async Task DefaultsOnly_NoPieceVerbs_RegistersDefaults()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .ConfigureSerilog( configuration => configuration.WriteTo.Sink( sink ) )
                   .Build() );

        using var response = await app.GetAsync( "/ok" );

        var completion = app.Sink.CompletionEvents.Single();

        Assert.Multiple( () =>
        {
            Assert.That( completion.Properties.ContainsKey( "MachineName" ), Is.True );
            Assert.That( completion.Properties.ContainsKey( "ThreadId" ), Is.True );
            Assert.That( completion.Properties.ContainsKey( "ServiceName" ), Is.True );
            Assert.That( Scalar( completion, "Environment" ), Is.EqualTo( "Production" ) );
            Assert.That( completion.Properties.ContainsKey( "ProcessId" ), Is.False,
                         "process id is opt-in, not part of the default set" );
        } );
    }

    [ Test ]
    public void ExplicitDestructuringOnly_NoEnrichmentNoSinks()
    {
        var sink    = new MemorySink();
        var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder();

        builder.Services.AddBasicLog().WithDestructuring().WithoutHostIntegration().Build();

        using var provider = builder.Services.BuildServiceProvider();
        using var logger   = new global::Serilog.LoggerConfiguration()
                                 .ApplyBasicLogPieces( provider )
                                 .WriteTo.Sink( sink )
                                 .CreateLogger();

        logger.Information( "Login {@Request}", new LoginRequest() );

        var logEvent  = sink.Events.Single();
        var structure = (SerilogEvents.StructureValue) logEvent.Properties[ "Request" ];

        Assert.Multiple( () =>
        {
            Assert.That( Scalar( structure, "Password" ), Is.EqualTo( "***" ) );
            Assert.That( logEvent.Properties.ContainsKey( "MachineName" ), Is.False,
                         "explicit selection: enrichment was not named, so it does not register" );
            Assert.That( logEvent.Properties.ContainsKey( "ServiceName" ), Is.False );
        } );
    }

    [ Test ]
    public async Task WithDefaults_PlusFileSink_WritesFile()
    {
        var directory = NewTempDirectory();
        var path      = Path.Combine( directory, "app.log" );

        try
        {
            var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
                builder.Services.AddBasicLog()
                       .WithDefaults()
                       .WithSink( sink )
                       .WithFileSink( path )
                       .Build() );

            using var response = await app.GetAsync( "/ok" );

            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ), "defaults still apply" );

            await app.DisposeAsync();   // shutdown flushes the async file queue

            var content = await ReadLogFilesAsync( directory );

            Assert.That( content, Does.Contain( "TransId" ), "completion log reached the file sink" );
        }
        finally
        {
            DeleteDirectory( directory );
        }
    }

    [ Test ]
    public async Task FileSinkOnly_ExplicitSelection_NoEnrichment_AsyncOptOut()
    {
        var directory = NewTempDirectory();
        var path      = Path.Combine( directory, "app.log" );

        try
        {
            var app = await TestApp.StartAsync(
                ( builder, sink, _ ) =>
                    builder.Services.AddBasicLog()
                           .WithFileSink( path, async: false )
                           .WithSink( sink )
                           .WithRequestLogging()
                           .Build(),
                environment: "Development" );

            using var response = await app.GetAsync( "/ok" );

            var completion = app.Sink.CompletionEvents.Single();

            Assert.That( completion.Properties.ContainsKey( "MachineName" ), Is.False,
                         "explicit selection: enrichment was not named" );

            await app.DisposeAsync();

            var content = await ReadLogFilesAsync( directory );

            Assert.That( content, Does.Contain( "HTTP" ), "text-template file sink wrote the completion log" );
        }
        finally
        {
            DeleteDirectory( directory );
        }
    }

    [ Test ]
    public async Task ReadFromConfiguration_VerbsOverrideConfig()
    {
        var configuration = new Dictionary<string, string?>( StringComparer.Ordinal )
        {
            [ "BasicLog:MinimumLevel" ]   = "Warning",
            [ "BasicLog:ServiceName" ]    = "config-name",
            [ "BasicLog:ServiceVersion" ] = "1.2.3",
        };

        await using var app = await TestApp.StartAsync(
            ( builder, sink, _ ) =>
                builder.Services.AddBasicLog()
                       .ReadFromConfiguration( builder.Configuration )
                       .WithDefaults()
                       .WithSink( sink )
                       .WithMinimumLevel( SerilogEvents.LogEventLevel.Information )
                       .WithEnrichment( enrichment => enrichment.WithServiceName( "verb-name" )
                                                               .WithServiceVersion() )
                       .Build(),
            configuration: configuration );

        using var response = await app.GetAsync( "/ok" );

        var completion = app.Sink.CompletionEvents.Single();

        Assert.Multiple( () =>
        {
            Assert.That( completion.Level, Is.EqualTo( SerilogEvents.LogEventLevel.Information ),
                         "verb minimum level wins over configuration" );
            Assert.That( Scalar( completion, "ServiceName" ), Is.EqualTo( "verb-name" ) );
            Assert.That( Scalar( completion, "ServiceVersion" ), Is.EqualTo( "1.2.3" ),
                         "parameterless verb resolves from configuration" );
        } );
    }

    [ Test ]
    public async Task ReadFromConfiguration_CustomSection_Binds()
    {
        var configuration = new Dictionary<string, string?>( StringComparer.Ordinal )
        {
            [ "Logging:ServiceName" ] = "section-name",
        };

        await using var app = await TestApp.StartAsync(
            ( builder, sink, _ ) =>
                builder.Services.AddBasicLog()
                       .ReadFromConfiguration( builder.Configuration, "Logging" )
                       .WithDefaults()
                       .WithSink( sink )
                       .Build(),
            configuration: configuration );

        using var response = await app.GetAsync( "/ok" );

        Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "ServiceName" ), Is.EqualTo( "section-name" ) );
    }

    [ Test ]
    public async Task EnrichmentVerbs_ProcessIdPropertyAndCustomEnrichers()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
        {
            builder.Services.AddSingleton( new MarkerDependency( "di-marker" ) );
            builder.Services.AddBasicLog()
                   .WithSink( sink )
                   .WithRequestLogging()
                   .WithEnrichment( enrichment => enrichment.WithLogContext()
                                                           .WithMachineName()
                                                           .WithThreadId()
                                                           .WithProcessId()
                                                           .WithEnvironmentName()
                                                           .WithServiceName()
                                                           .WithServiceVersion( "9.9.9" )
                                                           .WithTrace()
                                                           .WithProperty( "Tenant", "acig" )
                                                           .WithProperty( "Region", new { Name = "eu" }, destructureObjects: true )
                                                           .WithEnricher( new MarkerEnricher() )
                                                           .WithEnricher<DiMarkerEnricher>() )
                   .Build();
        } );

        using var response = await app.GetAsync( "/ok" );

        var completion = app.Sink.CompletionEvents.Single();
        var region     = (SerilogEvents.StructureValue) completion.Properties[ "Region" ];

        Assert.Multiple( () =>
        {
            Assert.That( Scalar( completion, "ProcessId" ), Is.EqualTo( Environment.ProcessId ) );
            Assert.That( Scalar( completion, "Tenant" ), Is.EqualTo( "acig" ) );
            Assert.That( Scalar( region, "Name" ), Is.EqualTo( "eu" ) );
            Assert.That( Scalar( completion, "Marker" ), Is.EqualTo( "instance" ) );
            Assert.That( Scalar( completion, "DiMarker" ), Is.EqualTo( "di-marker" ),
                         "enricher type resolved from DI with its dependency" );
            Assert.That( Scalar( completion, "ServiceVersion" ), Is.EqualTo( "9.9.9" ) );
            Assert.That( Scalar( completion, "Environment" ), Is.EqualTo( "Production" ) );
            Assert.That( completion.Properties.ContainsKey( "MachineName" ), Is.True );
            Assert.That( completion.Properties.ContainsKey( "ThreadId" ), Is.True );
            Assert.That( completion.Properties.ContainsKey( "ServiceName" ), Is.True );
            Assert.That( completion.Properties.ContainsKey( "TransId" ), Is.True,
                         "log context carries the correlation id" );
        } );
    }

    [ Test ]
    public async Task ConsumerSink_AsIs_ReceivesEventsSynchronously()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithSink( sink )
                   .WithRequestLogging()
                   .Build() );

        using var response = await app.GetAsync( "/ok" );

        // No waiting: a consumer sink is never queue-wrapped, so the completion event is already
        // here when the response returns. Durability semantics belong to the sink owner.
        Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
        Assert.That( app.Sink.CompletionEvents.Single().Properties.ContainsKey( "ServiceName" ), Is.False,
                     "explicit selection: only the named pieces register" );
    }

    [ Test ]
    public async Task AsyncOptIn_DeliversThroughWrapper()
    {
        var asyncSink = new MemorySink();

        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithAsyncSink( configuration => configuration.Sink( sink ), bufferSize: 100, blockWhenFull: true )
                   .WithSink( asyncSink, async: true )
                   .WithRequestLogging()
                   .Build() );

        using var response = await app.GetAsync( "/ok" );

        await TestApp.WaitForAsync( () => app.Sink.CompletionEvents.Count == 1, "async verb delivers" );
        await TestApp.WaitForAsync( () => asyncSink.CompletionEvents.Count == 1, "async opt-in delivers" );
    }

    [ Test ]
    public async Task WithSink_ConfigurationVerb_ReceivesEvents()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithSink( configuration => configuration.Sink( sink ) )
                   .WithRequestLogging()
                   .Build() );

        using var response = await app.GetAsync( "/ok" );

        Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
    }

    [ Test ]
    public async Task ConsoleSinkVerbs_FormatAndTemplate()
    {
        await using ( var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
                          builder.Services.AddBasicLog()
                                 .WithConsoleSink( BasicLogConsoleFormat.Text )
                                 .WithSink( sink )
                                 .WithRequestLogging()
                                 .Build() ) )
        {
            using var response = await app.GetAsync( "/ok" );

            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
        }

        await using var templateApp = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithConsoleSink( "[{Level:u3}] {Message:lj}{NewLine}" )
                   .WithSink( sink )
                   .WithRequestLogging()
                   .Build() );

        using var templateResponse = await templateApp.GetAsync( "/ok" );

        Assert.That( templateApp.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
    }

    [ Test ]
    public async Task LevelOverrideVerb_FiltersInformationCompletions()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithDefaults()
                   .WithSink( sink )
                   .WithLevelOverride( "ZhEaIsNsAaBn", SerilogEvents.LogEventLevel.Warning )
                   .Build() );

        using var ok      = await app.GetAsync( "/ok" );
        using var missing = await app.GetAsync( "/missing" );

        Assert.Multiple( () =>
        {
            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ),
                         "Information completion filtered by the override, Warning kept" );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "StatusCode" ), Is.EqualTo( 404 ) );
        } );
    }

    [ Test ]
    public async Task SensitiveNamesVerb_MasksInStoredBody()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .WithDefaults()
                   .WithSink( sink )
                   .WithSensitiveNames( "customSecret" )
                   .WithRequestStore<FakeRequestLogStore>( options => options.Buffered = false )
                   .Build() );

        using var content = new StringContent( """{"customSecret":"x"}""", Encoding.UTF8, "application/json" );
        using var echo    = await app.PostAsync( "/echo", content );

        var body = JsonDocument.Parse( app.Store.Inserts[ ^1 ].Entry.RequestBody! ).RootElement;

        Assert.That( body.GetProperty( "customSecret" ).GetString(), Is.EqualTo( "***" ) );
    }

    [ Test ]
    public async Task ConfigureSerilogVerb_Composes()
    {
        var secondSink = new MemorySink();

        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
            builder.Services.AddBasicLog()
                   .ConfigureSerilog( configuration => configuration.WriteTo.Sink( sink ) )
                   .ConfigureSerilog( configuration => configuration.WriteTo.Sink( secondSink ) )
                   .ConfigureOptions( options => options.DestructuringMaxDepth = 5 )
                   .Build() );

        using var response = await app.GetAsync( "/ok" );

        Assert.Multiple( () =>
        {
            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
            Assert.That( secondSink.CompletionEvents, Has.Count.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task DoubleBuild_AndSecondBuilder_OneCompletion()
    {
        await using var app = await TestApp.StartAsync( ( builder, sink, _ ) =>
        {
            var basicLog = builder.Services.AddBasicLog().WithDefaults().WithSink( sink );

            basicLog.Build();
            basicLog.Build();
            builder.Services.AddBasicLog().Build();
        } );

        using var response = await app.GetAsync( "/ok" );

        Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ) );
    }

    [ Test ]
    public async Task WebApplicationBuilderEntry_AutoBindsConfiguration()
    {
        var configuration = new Dictionary<string, string?>( StringComparer.Ordinal )
        {
            [ "BasicLog:MinimumLevel" ] = "Warning",
        };

        await using var app = await TestApp.StartAsync(
            ( builder, sink, _ ) =>
                builder.AddBasicLog()
                       .WithDefaults()
                       .WithSink( sink )
                       .Build(),
            environment: "Development",
            configuration: configuration );

        using var ok      = await app.GetAsync( "/ok" );
        using var missing = await app.GetAsync( "/missing" );

        Assert.Multiple( () =>
        {
            Assert.That( app.Sink.CompletionEvents, Has.Count.EqualTo( 1 ),
                         "configuration captured from the web builder without an explicit verb" );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "StatusCode" ), Is.EqualTo( 404 ) );
            Assert.That( Scalar( app.Sink.CompletionEvents.Single(), "Environment" ), Is.EqualTo( "Development" ) );
        } );
    }


    private static string NewTempDirectory()
    {
        var directory = Path.Combine( Path.GetTempPath(), "basiclog-tests-" + Guid.NewGuid().ToString( "N" ) );

        Directory.CreateDirectory( directory );

        return directory;
    }

    private static async Task<string> ReadLogFilesAsync( string directory )
    {
        // The async file queue drains on shutdown; poll briefly instead of racing the drain.
        for ( var attempt = 0; attempt < 100; attempt++ )
        {
            var files = Directory.GetFiles( directory, "*.log" );

            if ( files.Length > 0 )
            {
                var contents = new List<string>();

                foreach ( var file in files )
                {
                    contents.Add( await File.ReadAllTextAsync( file, CancellationToken.None ) );
                }

                var joined = string.Join( '\n', contents );

                if ( joined.Length > 0 )
                {
                    return joined;
                }
            }

            await Task.Delay( 50, CancellationToken.None );
        }

        Assert.Fail( "the file sink created no log file with content" );

        return string.Empty;
    }

    private static void DeleteDirectory( string directory )
    {
        if ( Directory.Exists( directory ) )
        {
            Directory.Delete( directory, recursive: true );
        }
    }

    private static object? Scalar( SerilogEvents.LogEvent logEvent, string name ) =>
        ( (SerilogEvents.ScalarValue) logEvent.Properties[ name ] ).Value;

    private static object? Scalar( SerilogEvents.StructureValue structure, string name ) =>
        ( (SerilogEvents.ScalarValue) structure.Properties
                                              .Single( property => string.Equals( property.Name, name,
                                                                                  StringComparison.Ordinal ) )
                                              .Value ).Value;
}
