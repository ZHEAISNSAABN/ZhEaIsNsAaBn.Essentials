#region Usings
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SerilogEvents = global::Serilog.Events;
using SerilogFormattingCompact = global::Serilog.Formatting.Compact;
using SerilogRoot = global::Serilog;
using global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Shared registration state behind the pieces and the umbrella: one options instance, the set of
/// pieces applied, and the single host-integration hook. Applying the pieces to a
/// <see cref="SerilogRoot.LoggerConfiguration"/> always runs in canonical order (console,
/// enrichment, destructuring, escape hatch) regardless of registration order, so calling the
/// umbrella and then a piece - or a piece twice - never double-registers a sink, enricher, or policy.
/// </summary>
internal sealed class BasicLogState
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif


    /// <summary>The shared options every piece configures.</summary>
    public BasicLogOptions Options { get; } = new();

    /// <summary>Pieces applied so far.</summary>
    public BasicLogPieces Pieces { get; private set; } = BasicLogPieces.None;

    /// <summary>Whether the configuration section has been bound (once, before fluent configure actions).</summary>
    public bool ConfigurationBound { get; set; }

    /// <summary>Whether the <c>UseSerilog</c> host hook has been installed.</summary>
    public bool HostIntegrationInstalled { get; set; }

    /// <summary>Whether the bootstrap logger has been installed.</summary>
    public bool BootstrapInstalled { get; set; }


    /// <summary>Marks a piece applied; returns <see langword="false"/> when it already was.</summary>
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


    /// <summary>
    /// Binds the <c>BasicLog</c> configuration section into <see cref="Options"/> once. Manual
    /// binding of the known keys: predictable for enums, dictionaries, and lists, and it never
    /// touches the delegate options. Fluent configure actions run after this and win.
    /// </summary>
    public void BindConfiguration( IConfiguration configuration )
    {
        if ( ConfigurationBound )
        {
            return;
        }

        ConfigurationBound = true;

        var section = configuration.GetSection( "BasicLog" );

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
        foreach ( var child in section.GetChildren() )
        {
            if ( !string.IsNullOrWhiteSpace( child.Value ) )
            {
                target.Add( child.Value );
            }
        }
    }


    /// <summary>
    /// Applies the registered pieces to a logger configuration in canonical order. Used by the host
    /// hook and by <c>ApplyBasicLogPieces</c> for applications configuring Serilog themselves.
    /// </summary>
    public void Apply( SerilogRoot.LoggerConfiguration configuration, IConfiguration? appConfiguration, IHostEnvironment? environment )
    {
        if ( Pieces.HasFlag( BasicLogPieces.Console ) )
        {
            ApplyConsole( configuration, appConfiguration, environment );
        }

        if ( Pieces.HasFlag( BasicLogPieces.Enrichment ) )
        {
            ApplyEnrichment( configuration, environment );
        }

        if ( Pieces.HasFlag( BasicLogPieces.Destructuring ) )
        {
            configuration.Destructure.With( new LogIgnoreDestructuringPolicy( () => Options.EffectiveSensitiveNames() ) );
            configuration.Destructure.ToMaximumDepth( Options.DestructuringMaxDepth );
            configuration.Destructure.ToMaximumCollectionCount( Options.DestructuringMaxCollectionItems );
        }

        Options.ConfigureSerilog?.Invoke( configuration );
    }


    private void ApplyConsole( SerilogRoot.LoggerConfiguration configuration, IConfiguration? appConfiguration, IHostEnvironment? environment )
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

        // Console sink only, and only when the Serilog section does not declare its own sinks -
        // otherwise the app would get every event twice.
        if ( appConfiguration?.GetSection( "Serilog:WriteTo" ).Exists() != true )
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
    }


    private bool UseCompactJson( IHostEnvironment? environment ) => Options.ConsoleFormat switch
    {
        BasicLogConsoleFormat.CompactJson => true,
        BasicLogConsoleFormat.Text        => false,
        _                                 => environment?.IsDevelopment() != true,
    };


    private void ApplyEnrichment( SerilogRoot.LoggerConfiguration configuration, IHostEnvironment? environment )
    {
        configuration.Enrich.FromLogContext();
        configuration.Enrich.WithMachineName();
        configuration.Enrich.WithThreadId();
        configuration.Enrich.With( new ActivityEnricher() );

        var serviceName = Options.ServiceName ?? environment?.ApplicationName;

        if ( !string.IsNullOrWhiteSpace( serviceName ) )
        {
            configuration.Enrich.WithProperty( "ServiceName", serviceName );
        }

        var serviceVersion = Options.ServiceVersion ?? EntryAssemblyVersion();

        if ( !string.IsNullOrWhiteSpace( serviceVersion ) )
        {
            configuration.Enrich.WithProperty( "ServiceVersion", serviceVersion );
        }

        if ( environment is not null )
        {
            configuration.Enrich.WithProperty( "Environment", environment.EnvironmentName );
        }
    }


    private static string? EntryAssemblyVersion() =>
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
}
