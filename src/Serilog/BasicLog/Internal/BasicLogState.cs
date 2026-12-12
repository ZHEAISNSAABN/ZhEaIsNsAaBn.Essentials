#region Usings
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SerilogConfiguration = global::Serilog.Configuration;
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
using SerilogFormattingCompact = global::Serilog.Formatting.Compact;
using SerilogRoot = global::Serilog;
using global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Shared registration state behind the builder: one options instance, the pieces and enrichers
/// selected, the sink selections, and the single host-integration hook. Applying the selections to
/// a <see cref="SerilogRoot.LoggerConfiguration"/> always runs in canonical order (levels and
/// sinks, enrichment, destructuring, escape hatch) regardless of verb order, so building twice -
/// or building a second builder over the same services - never double-registers the console sink,
/// an enricher, or the destructuring policy.
/// </summary>
internal sealed class BasicLogState
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif


    /// <summary>The shared options every verb configures.</summary>
    public BasicLogOptions Options { get; } = new();

    /// <summary>Pieces selected so far.</summary>
    public BasicLogPieces Pieces { get; private set; } = BasicLogPieces.None;

    /// <summary>Enrichers selected so far.</summary>
    public BasicLogEnrichments Enrichment { get; private set; } = BasicLogEnrichments.None;

    /// <summary>Constant properties from <c>WithProperty</c> verbs.</summary>
    public List<CustomPropertySettings> CustomProperties { get; } = [];

    /// <summary>Enricher instances from <c>WithEnricher</c> verbs.</summary>
    public List<SerilogCore.ILogEventEnricher> CustomEnrichers { get; } = [];

    /// <summary>Enricher types from <c>WithEnricher&lt;TEnricher&gt;</c> verbs, resolved from DI.</summary>
    public List<Type> CustomEnricherTypes { get; } = [];

    /// <summary>Rolling file sinks from <c>WithFileSink</c> verbs.</summary>
    public List<FileSinkSettings> FileSinks { get; } = [];

    /// <summary>Async-wrapped sinks from <c>WithAsyncSink</c> verbs.</summary>
    public List<AsyncSinkSettings> AsyncSinks { get; } = [];

    /// <summary>Sink instances from <c>WithSink</c> verbs - any sink the application brings.</summary>
    public List<SerilogCore.ILogEventSink> CustomSinks { get; } = [];

    /// <summary>Sink configurations from <c>WithSink</c> verbs.</summary>
    public List<Action<SerilogConfiguration.LoggerSinkConfiguration>> CustomSinkConfigurations { get; } = [];

    /// <summary>Configuration captured for binding and for the <c>Serilog</c> section, when known.</summary>
    public IConfiguration? Configuration { get; set; }

    /// <summary>Section bound into <see cref="Options"/>. Default: <c>BasicLog</c>.</summary>
    public string ConfigurationSection { get; set; } = "BasicLog";

    /// <summary>Whether the configuration section has been bound (once, before verb overrides).</summary>
    public bool ConfigurationBound { get; set; }

    /// <summary>Whether the host-integration hook has been installed.</summary>
    public bool HostIntegrationInstalled { get; set; }

    /// <summary>Whether the bootstrap logger has been installed.</summary>
    public bool BootstrapInstalled { get; set; }

    /// <summary>Whether any sink was selected; levels and the <c>Serilog</c> section apply only then.</summary>
    public bool HasSinkSelection =>
        Pieces.HasFlag( BasicLogPieces.Console )
        || FileSinks.Count > 0
        || AsyncSinks.Count > 0
        || CustomSinks.Count > 0
        || CustomSinkConfigurations.Count > 0;


    /// <summary>Marks a piece selected; returns <see langword="false"/> when it already was.</summary>
    public bool TryApplyPiece( BasicLogPieces piece )
    {
        lock ( _gate )
        {
            if ( Pieces.HasFlag( piece ) )
            {
                return false;
            }

            Pieces |= piece;

            return true;
        }
    }


    /// <summary>Unions enrichment selections; each enricher still applies at most once.</summary>
    public void AddEnrichment( BasicLogEnrichments enrichment )
    {
        lock ( _gate )
        {
            Enrichment |= enrichment;
        }
    }


    /// <summary>
    /// Binds the configuration section into <see cref="Options"/> once. Manual binding of the known
    /// keys: predictable for enums, dictionaries, and lists, and it never touches the delegate
    /// options. Builder verbs run after this and win.
    /// </summary>
    public void BindConfiguration()
    {
        if ( ConfigurationBound || Configuration is null )
        {
            return;
        }

        ConfigurationBound = true;

        var section = Configuration.GetSection( ConfigurationSection );

        if ( !section.Exists() )
        {
            return;
        }

        BindScalars( section );
        BindCollections( section );
    }


    private void BindScalars( IConfigurationSection section )
    {
        if ( Enum.TryParse<SerilogEvents.LogEventLevel>( section[ "MinimumLevel" ], ignoreCase: true, out var minimumLevel ) )
        {
            Options.MinimumLevel = minimumLevel;
        }

        if ( Enum.TryParse<BasicLogConsoleFormat>( section[ "ConsoleFormat" ], ignoreCase: true, out var consoleFormat ) )
        {
            Options.ConsoleFormat = consoleFormat;
        }

        Options.ServiceName    = section[ "ServiceName" ] ?? Options.ServiceName;
        Options.ServiceVersion = section[ "ServiceVersion" ] ?? Options.ServiceVersion;
        Options.OutputTemplate = section[ "OutputTemplate" ] ?? Options.OutputTemplate;

        if ( bool.TryParse( section[ "UseDefaultSensitiveNames" ], out var useDefaults ) )
        {
            Options.UseDefaultSensitiveNames = useDefaults;
        }

        if ( int.TryParse( section[ "DestructuringMaxDepth" ], NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxDepth ) )
        {
            Options.DestructuringMaxDepth = maxDepth;
        }

        if ( int.TryParse( section[ "DestructuringMaxCollectionItems" ], NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxItems ) )
        {
            Options.DestructuringMaxCollectionItems = maxItems;
        }

    }


    private void BindCollections( IConfigurationSection section )
    {
        foreach ( var child in section.GetSection( "LevelOverrides" ).GetChildren() )
        {
            if ( Enum.TryParse<SerilogEvents.LogEventLevel>( child.Value, ignoreCase: true, out var level ) )
            {
                Options.LevelOverrides[ child.Key ] = level;
            }
        }

        AddConfiguredNames( section.GetSection( "SensitiveNames" ), Options.SensitiveNames );
        AddConfiguredNames( section.GetSection( "HealthCheckPaths" ), Options.HealthCheckPaths );
    }


    private static void AddConfiguredNames( IConfigurationSection section, IList<string> target )
    {
        foreach ( var child in section.GetChildren().Where( child => !string.IsNullOrWhiteSpace( child.Value ) ) )
        {
            target.Add( child.Value! );
        }
    }


    /// <summary>
    /// Applies the selections to a logger configuration in canonical order. Used by the host hook
    /// and by <c>ApplyBasicLogPieces</c> for applications configuring Serilog themselves.
    /// </summary>
    public void Apply( SerilogRoot.LoggerConfiguration configuration, IConfiguration? appConfiguration,
                       IHostEnvironment? environment, IServiceProvider? provider )
    {
        if ( HasSinkSelection )
        {
            ApplyLevelsAndSinks( configuration, appConfiguration, environment );
        }

        if ( Pieces.HasFlag( BasicLogPieces.Enrichment ) )
        {
            ApplyEnrichment( configuration, environment, provider );
        }

        if ( Pieces.HasFlag( BasicLogPieces.Destructuring ) )
        {
            configuration.Destructure.With( new LogIgnoreDestructuringPolicy( () => Options.EffectiveSensitiveNames() ) );
            configuration.Destructure.ToMaximumDepth( Options.DestructuringMaxDepth );
            configuration.Destructure.ToMaximumCollectionCount( Options.DestructuringMaxCollectionItems );
        }

        Options.ConfigureSerilog?.Invoke( configuration );
    }


    private void ApplyLevelsAndSinks( SerilogRoot.LoggerConfiguration configuration, IConfiguration? appConfiguration,
                                      IHostEnvironment? environment )
    {
        configuration.MinimumLevel.Is( Options.MinimumLevel );

        foreach ( var levelOverride in Options.LevelOverrides )
        {
            configuration.MinimumLevel.Override( levelOverride.Key, levelOverride.Value );
        }

        if ( appConfiguration is not null )
        {
            // The Serilog section overrides the defaults above (levels, extra sinks the app declares).
            configuration.ReadFrom.Configuration( appConfiguration );
        }

        // Console sink only when selected, and only when the Serilog section does not declare its
        // own sinks - otherwise the app would get every event twice. Explicit sink verbs always
        // apply: they are the application's stated intent.
        if ( Pieces.HasFlag( BasicLogPieces.Console )
             && appConfiguration?.GetSection( "Serilog:WriteTo" ).Exists() != true )
        {
            if ( UseCompactJson( environment ) )
            {
                configuration.WriteTo.Console( new SerilogFormattingCompact.CompactJsonFormatter() );
            }
            else
            {
                configuration.WriteTo.Console( outputTemplate: Options.OutputTemplate, formatProvider: CultureInfo.InvariantCulture );
            }
        }

        foreach ( var fileSink in FileSinks )
        {
            ApplyFileSink( configuration, fileSink, environment );
        }

        foreach ( var asyncSink in AsyncSinks )
        {
            configuration.WriteTo.Async( asyncSink.Configure, asyncSink.BufferSize, asyncSink.BlockWhenFull );
        }

        foreach ( var sink in CustomSinks )
        {
            configuration.WriteTo.Sink( sink );
        }

        foreach ( var configureSink in CustomSinkConfigurations )
        {
            configureSink( configuration.WriteTo );
        }
    }


    private void ApplyFileSink( SerilogRoot.LoggerConfiguration configuration, FileSinkSettings fileSink,
                                IHostEnvironment? environment )
    {
        // Our own sink verb is opinionated: file writes run behind the async queue by default
        // (opt out with async: false), and the parent directory is created so "logs/app.log"
        // works on a fresh deployment. Consumer sinks are never wrapped - see WithSink.
        var directory = Path.GetDirectoryName( Path.GetFullPath( fileSink.Path ) );

        if ( !string.IsNullOrEmpty( directory ) )
        {
            Directory.CreateDirectory( directory );
        }
        if ( fileSink.Async )
        {
            configuration.WriteTo.Async( sink => WriteFileSink( sink, fileSink, environment ) );

            return;
        }

        WriteFileSink( configuration.WriteTo, fileSink, environment );
    }


    private void WriteFileSink( SerilogConfiguration.LoggerSinkConfiguration writeTo, FileSinkSettings fileSink,
                                IHostEnvironment? environment )
    {
        if ( UseCompactJson( environment ) )
        {
            writeTo.File( new SerilogFormattingCompact.CompactJsonFormatter(),
                                        fileSink.Path,
                                        fileSizeLimitBytes: fileSink.FileSizeLimitBytes,
                                        shared: fileSink.Shared,
                                        rollingInterval: fileSink.RollingInterval,
                                        rollOnFileSizeLimit: fileSink.FileSizeLimitBytes.HasValue,
                                        retainedFileCountLimit: fileSink.RetainedFileCountLimit );
        }
        else
        {
            writeTo.File( fileSink.Path,
                                        outputTemplate: Options.OutputTemplate,
                                        formatProvider: CultureInfo.InvariantCulture,
                                        fileSizeLimitBytes: fileSink.FileSizeLimitBytes,
                                        shared: fileSink.Shared,
                                        rollingInterval: fileSink.RollingInterval,
                                        rollOnFileSizeLimit: fileSink.FileSizeLimitBytes.HasValue,
                                        retainedFileCountLimit: fileSink.RetainedFileCountLimit );
        }
    }


    private bool UseCompactJson( IHostEnvironment? environment ) => Options.ConsoleFormat switch
    {
        BasicLogConsoleFormat.CompactJson => true,
        BasicLogConsoleFormat.Text        => false,
        _                                 => environment?.IsDevelopment() != true,
    };


    private void ApplyEnrichment( SerilogRoot.LoggerConfiguration configuration, IHostEnvironment? environment,
                                  IServiceProvider? provider )
    {
        ApplyBuiltinEnrichment( configuration, environment );
        ApplyCustomEnrichment( configuration, provider );
    }


    private void ApplyBuiltinEnrichment( SerilogRoot.LoggerConfiguration configuration, IHostEnvironment? environment )
    {
        if ( Enrichment.HasFlag( BasicLogEnrichments.LogContext ) )
        {
            configuration.Enrich.FromLogContext();
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.MachineName ) )
        {
            configuration.Enrich.WithMachineName();
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.ThreadId ) )
        {
            configuration.Enrich.WithThreadId();
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.ProcessId ) )
        {
            configuration.Enrich.With( new ProcessIdEnricher() );
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.Trace ) )
        {
            configuration.Enrich.With( new ActivityEnricher() );
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.ServiceName ) )
        {
            EnrichWithProperty( configuration, "ServiceName", Options.ServiceName ?? environment?.ApplicationName );
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.ServiceVersion ) )
        {
            EnrichWithProperty( configuration, "ServiceVersion", Options.ServiceVersion ?? EntryAssemblyVersion() );
        }

        if ( Enrichment.HasFlag( BasicLogEnrichments.EnvironmentName ) )
        {
            EnrichWithProperty( configuration, "Environment",
                                environment?.EnvironmentName
                                ?? Environment.GetEnvironmentVariable( "ASPNETCORE_ENVIRONMENT" )
                                ?? Environment.GetEnvironmentVariable( "DOTNET_ENVIRONMENT" ) );
        }
    }


    private void ApplyCustomEnrichment( SerilogRoot.LoggerConfiguration configuration, IServiceProvider? provider )
    {
        foreach ( var property in CustomProperties )
        {
            configuration.Enrich.WithProperty( property.Name, property.Value, property.DestructureObjects );
        }

        foreach ( var enricher in CustomEnrichers )
        {
            configuration.Enrich.With( enricher );
        }

        foreach ( var enricherType in CustomEnricherTypes )
        {
            var enricher = provider?.GetService( enricherType ) as SerilogCore.ILogEventEnricher
                           ?? throw new InvalidOperationException(
                                  $"Enricher {enricherType.FullName} could not be resolved from the service provider. "
                                  + "Register it in DI, or use the WithEnricher(instance) verb." );

            configuration.Enrich.With( enricher );
        }
    }


    private static void EnrichWithProperty( SerilogRoot.LoggerConfiguration configuration, string name, string? value )
    {
        if ( !string.IsNullOrWhiteSpace( value ) )
        {
            configuration.Enrich.WithProperty( name, value );
        }
    }


    private static string? EntryAssemblyVersion() =>
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
}
