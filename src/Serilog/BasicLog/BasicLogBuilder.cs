#region Usings
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ZhEaIsNsAaBn.Serilog.BasicLog.Internal;
using SerilogConfiguration = global::Serilog.Configuration;
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
using SerilogRoot = global::Serilog;
using global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Fluent registration for BasicLog. With no piece verbs, <see cref="Build"/> registers the
/// defaults (console sink, default enrichment, destructuring/redaction, request-logging services).
/// Calling any piece verb (<see cref="WithConsoleSink()"/>, <see cref="WithFileSink"/>,
/// <see cref="WithEnrichment()"/>, <see cref="WithDestructuring"/>, <see cref="WithRequestLogging"/>,
/// <see cref="WithRequestStore{TStore}"/>, sink verbs) switches to explicit selection: only the
/// pieces named register. <see cref="WithDefaults"/> adds the default set explicitly, so defaults
/// and extras compose. Configuration binds first; verbs override it. The builder is not
/// thread-safe; <see cref="Build"/> is idempotent, and building a second builder over the same
/// services unions the selections without double-registering.
/// </summary>
/// <example>
/// <code>
/// builder.Services.AddBasicLog()
///        .ReadFromConfiguration( builder.Configuration )
///        .WithConsoleSink()
///        .WithEnrichment( enrichment =&gt; enrichment.WithMachineName()
///                                                   .WithThreadId()
///                                                   .WithTrace()
///                                                   .WithServiceName( "GeneralClaims" ) )
///        .WithDestructuring()
///        .WithRequestLogging()
///        .WithRequestStore&lt;MyDbRequestLogStore&gt;( options =&gt; options.Buffered = true )
///        .Build();
///
/// app.UseBasicRequestLogging();
/// </code>
/// </example>
public sealed class BasicLogBuilder
{
    private readonly IServiceCollection       _services;
    private readonly WebApplicationBuilder?   _webBuilder;
    private readonly List<Action<BasicLogOptions>>   _optionActions        = [];
    private readonly List<Action<RequestLogOptions>> _requestOptionActions = [];
    private readonly List<CustomPropertySettings>    _customProperties     = [];
    private readonly List<SerilogCore.ILogEventEnricher> _customEnrichers  = [];
    private readonly List<Type>                      _customEnricherTypes  = [];
    private readonly List<FileSinkSettings>          _fileSinks            = [];
    private readonly List<AsyncSinkSettings>         _asyncSinks           = [];
    private readonly List<SerilogCore.ILogEventSink> _customSinks          = [];
    private readonly List<Action<SerilogConfiguration.LoggerSinkConfiguration>> _customSinkConfigurations = [];

    private BasicLogPieces     _pieces;
    private BasicLogEnrichments _enrichment;
    private Type?              _storeType;
    private IConfiguration?    _configuration;
    private string             _configurationSection = "BasicLog";
    private bool               _configurationExplicit;
    private bool               _explicit;
    private bool               _defaults;
    private bool               _built;


    internal BasicLogBuilder( IServiceCollection services, WebApplicationBuilder? webBuilder )
    {
        _services   = services;
        _webBuilder = webBuilder;

        // The WebApplicationBuilder convenience entry captures configuration automatically;
        // ReadFromConfiguration replaces it explicitly.
        _configuration = webBuilder?.Configuration;
    }


    /// <summary>
    /// Binds the <c>BasicLog</c> section of <paramref name="configuration"/> into the options at
    /// <see cref="Build"/> time, before verb overrides apply, and reads the standard
    /// <c>Serilog</c> section for levels and sinks the application declares.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder ReadFromConfiguration( IConfiguration configuration ) =>
        ReadFromConfiguration( configuration, "BasicLog" );

    /// <summary>Binds a named section of <paramref name="configuration"/>; see the parameterless-section overload.</summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="sectionName">Section bound into the options.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="sectionName"/> is null, empty, or whitespace.</exception>
    public BasicLogBuilder ReadFromConfiguration( IConfiguration configuration, string sectionName )
    {
        ArgumentNullException.ThrowIfNull( configuration );
        ArgumentException.ThrowIfNullOrWhiteSpace( sectionName );

        _configuration         = configuration;
        _configurationSection  = sectionName;
        _configurationExplicit = true;

        return this;
    }

    /// <summary>
    /// Adds the default set explicitly (console sink, default enrichment, destructuring/redaction,
    /// request-logging services), so defaults compose with extra verbs:
    /// <c>AddBasicLog().WithDefaults().WithFileSink("logs/app.log").Build()</c>.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithDefaults()
    {
        _defaults = true;

        return this;
    }

    /// <summary>
    /// Console sink with a bootstrap logger (host-startup failures are captured): Compact JSON
    /// outside Development, readable template in Development. Always direct, never async-wrapped:
    /// it is the bootstrap/fallback path. When the <c>Serilog</c> section declares its own
    /// <c>WriteTo</c> sinks, no console sink is added on top.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithConsoleSink() => SelectPiece( BasicLogPieces.Console );

    /// <summary>Console sink with an explicit format; wins over configuration.</summary>
    /// <param name="format">Console rendering.</param>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithConsoleSink( BasicLogConsoleFormat format )
    {
        RecordOptionAction( options => options.ConsoleFormat = format );

        return SelectPiece( BasicLogPieces.Console );
    }

    /// <summary>Console sink with a readable output template; wins over configuration.</summary>
    /// <param name="outputTemplate">Serilog output template for the text format.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="outputTemplate"/> is null, empty, or whitespace.</exception>
    public BasicLogBuilder WithConsoleSink( string outputTemplate )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( outputTemplate );

        RecordOptionAction( options =>
        {
            options.OutputTemplate = outputTemplate;
            options.ConsoleFormat  = BasicLogConsoleFormat.Text;
        } );

        return SelectPiece( BasicLogPieces.Console );
    }

    /// <summary>
    /// Rolling file sink. Renders Compact JSON outside Development and the readable template in
    /// Development, like the console sink. Defaults: daily rolling, 100 MB per file, 31 files kept.
    /// The parent directory is created when missing, so <c>"logs/app.log"</c> works as-is.
    /// This is BasicLog's own sink verb, so it is opinionated: writes run behind the async queue
    /// by default, keeping file latency off the request path. The queue is bounded and can drop
    /// under sustained load; pass <paramref name="async"/> as <see langword="false"/> when every
    /// event must reach the file before the call returns.
    /// </summary>
    /// <param name="path">Log file path; the rolling period is inserted into the file name.</param>
    /// <param name="rollingInterval">How often a new file starts. Default: daily.</param>
    /// <param name="fileSizeLimitBytes">Size cap per file (rolls on size too), or <see langword="null"/> for no cap.</param>
    /// <param name="retainedFileCountLimit">Files kept, or <see langword="null"/> to keep all.</param>
    /// <param name="shared">Whether several processes may write the same file.</param>
    /// <param name="async">Whether writes run behind the async queue. Default: <see langword="true"/>.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty, or whitespace.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Naming", "S2306:Async keyword should not be used as an identifier",
        Justification = "Deliberate API: consumers opt in with the named argument async: true (Hassan, 2026-12-12); review 2027-06-01." ) ]
    public BasicLogBuilder WithFileSink( string path,
                                         SerilogRoot.RollingInterval rollingInterval = SerilogRoot.RollingInterval.Day,
                                         long? fileSizeLimitBytes = 100 * 1024 * 1024,
                                         int? retainedFileCountLimit = 31,
                                         bool shared = false,
                                         bool async = true )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( path );

        _explicit = true;
        _fileSinks.Add( new FileSinkSettings( path, rollingInterval, fileSizeLimitBytes, retainedFileCountLimit, shared, async ) );

        return this;
    }

    /// <summary>
    /// Async-wrapped sink(s): writes run on a background thread behind a bounded queue, so a slow
    /// sink stays off the request path. Configure the wrapped sink inside
    /// <paramref name="configure"/> (for example <c>sink =&gt; sink.File("logs/app.log")</c>).
    /// </summary>
    /// <param name="configure">Configures the wrapped sink(s).</param>
    /// <param name="bufferSize">Bounded queue capacity. Default: 10000.</param>
    /// <param name="blockWhenFull">Whether a full queue blocks the caller instead of dropping.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder WithAsyncSink( Action<SerilogConfiguration.LoggerSinkConfiguration> configure,
                                          int bufferSize = 10000,
                                          bool blockWhenFull = false )
    {
        ArgumentNullException.ThrowIfNull( configure );

        _explicit = true;
        _asyncSinks.Add( new AsyncSinkSettings( configure, bufferSize, blockWhenFull ) );

        return this;
    }

    /// <summary>
    /// Adds a sink instance the application brings - any sink, your package, your choice. The sink
    /// is taken as-is: BasicLog never wraps a consumer sink, because durability semantics belong
    /// to the sink's owner and an async queue can drop under load. Pass
    /// <paramref name="async"/> as <see langword="true"/> to opt into the async queue explicitly.
    /// </summary>
    /// <param name="sink">The sink.</param>
    /// <param name="async">Whether to wrap the sink in the async queue. Default: <see langword="false"/> (as-is).</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Naming", "S2306:Async keyword should not be used as an identifier",
        Justification = "Deliberate API: consumers opt in with the named argument async: true (Hassan, 2026-12-12); review 2027-06-01." ) ]
    public BasicLogBuilder WithSink( SerilogCore.ILogEventSink sink, bool async = false )
    {
        ArgumentNullException.ThrowIfNull( sink );

        _explicit = true;

        if ( async )
        {
            _asyncSinks.Add( new AsyncSinkSettings( configuration => configuration.Sink( sink ),
                                                    BufferSize: 10000, BlockWhenFull: false ) );
        }
        else
        {
            _customSinks.Add( sink );
        }

        return this;
    }

    /// <summary>
    /// Configures sink(s) the application brings, through Serilog's own sink configuration. Taken
    /// as-is, never wrapped, unless <paramref name="async"/> opts into the async queue.
    /// </summary>
    /// <param name="configure">Configures the sink(s), for example <c>sink =&gt; sink.Console()</c>.</param>
    /// <param name="async">Whether to wrap the configured sink(s) in the async queue. Default: <see langword="false"/> (as-is).</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Naming", "S2306:Async keyword should not be used as an identifier",
        Justification = "Deliberate API: consumers opt in with the named argument async: true (Hassan, 2026-12-12); review 2027-06-01." ) ]
    public BasicLogBuilder WithSink( Action<SerilogConfiguration.LoggerSinkConfiguration> configure, bool async = false )
    {
        ArgumentNullException.ThrowIfNull( configure );

        _explicit = true;

        if ( async )
        {
            _asyncSinks.Add( new AsyncSinkSettings( configure, BufferSize: 10000, BlockWhenFull: false ) );
        }
        else
        {
            _customSinkConfigurations.Add( configure );
        }

        return this;
    }

    /// <summary>
    /// Default enrichment set: log context, machine name, thread id, Activity
    /// <c>TraceId</c>/<c>SpanId</c>, and <c>ServiceName</c>/<c>ServiceVersion</c>/<c>Environment</c>
    /// properties.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithEnrichment()
    {
        _enrichment |= BasicLogEnrichments.Default;

        return SelectPiece( BasicLogPieces.Enrichment );
    }

    /// <summary>Explicit enrichment selection through the enrichment verbs.</summary>
    /// <param name="configure">Selects the enrichers every event carries.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder WithEnrichment( Action<BasicLogEnrichmentBuilder> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        SelectPiece( BasicLogPieces.Enrichment );
        configure( new BasicLogEnrichmentBuilder( this ) );

        return this;
    }

    /// <summary>
    /// <see cref="LogIgnoreAttribute"/> destructuring policy (omit/mask, recursive through nested
    /// objects and collections, class-level marks destructure as the type name) plus
    /// sensitive-name masking, with depth/collection caps from options.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithDestructuring() => SelectPiece( BasicLogPieces.Destructuring );

    /// <summary>
    /// Request-logging services: shared options and the scoped <see cref="IRequestLogContext"/>.
    /// The middleware itself is <c>app.UseBasicRequestLogging()</c>; body capture additionally
    /// needs <see cref="WithRequestStore{TStore}"/>.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithRequestLogging() => SelectPiece( BasicLogPieces.RequestLogging );

    /// <summary>
    /// Registers the request-audit store (scoped) and turns body capture on in
    /// <c>UseBasicRequestLogging</c>. Storage is entirely the application's implementation of
    /// <see cref="IRequestLogStore"/>; BasicLog ships none. Registering twice keeps the first store.
    /// </summary>
    /// <typeparam name="TStore">The application's store implementation.</typeparam>
    /// <param name="configure">Capture options (buffered writer, body cap, resolvers).</param>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithRequestStore<TStore>( Action<RequestLogOptions>? configure = null )
        where TStore : class, IRequestLogStore
    {
        _explicit  = true;
        _storeType = typeof( TStore );

        if ( configure is not null )
        {
            _requestOptionActions.Add( configure );
        }

        return this;
    }

    /// <summary>Sets the minimum level; wins over configuration.</summary>
    /// <param name="level">Minimum level for the application.</param>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithMinimumLevel( SerilogEvents.LogEventLevel level )
    {
        RecordOptionAction( options => options.MinimumLevel = level );

        return this;
    }

    /// <summary>Adds or replaces a per-namespace level override; wins over configuration.</summary>
    /// <param name="source">Source-context prefix, for example <c>Microsoft.EntityFrameworkCore</c>.</param>
    /// <param name="level">Minimum level for that source.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="source"/> is null, empty, or whitespace.</exception>
    public BasicLogBuilder WithLevelOverride( string source, SerilogEvents.LogEventLevel level )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( source );

        RecordOptionAction( options => options.LevelOverrides[ source ] = level );

        return this;
    }

    /// <summary>
    /// Adds sensitive property names masked at any depth (case-insensitive), on top of
    /// <see cref="BasicLogOptions.DefaultSensitiveNames"/> and any configured names.
    /// </summary>
    /// <param name="names">Property names to mask.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="names"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder WithSensitiveNames( params string[] names )
    {
        ArgumentNullException.ThrowIfNull( names );

        RecordOptionAction( options =>
        {
            foreach ( var name in names )
            {
                options.SensitiveNames.Add( name );
            }
        } );

        return this;
    }

    /// <summary>
    /// Escape hatch applied after every BasicLog default, for sinks and enrichers BasicLog does
    /// not bundle. Composes when called more than once; runs last, so it can also override what
    /// the verbs set.
    /// </summary>
    /// <param name="configure">Configures the logger after the defaults.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder ConfigureSerilog( Action<SerilogRoot.LoggerConfiguration> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        RecordOptionAction( options =>
        {
            var previous = options.ConfigureSerilog;

            options.ConfigureSerilog = configuration =>
            {
                previous?.Invoke( configuration );
                configure( configuration );
            };
        } );

        return this;
    }

    /// <summary>
    /// Direct options access for settings without a dedicated verb (destructuring caps, health-check
    /// paths, sensitive-name defaults). Runs after configuration binding, in call order.
    /// </summary>
    /// <param name="configure">Configures the shared options.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public BasicLogBuilder ConfigureOptions( Action<BasicLogOptions> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        RecordOptionAction( configure );

        return this;
    }

    /// <summary>
    /// Does not install the Serilog host integration: the application configures Serilog itself and
    /// applies the selections through <c>ApplyBasicLogPieces</c> on its own logger configuration.
    /// </summary>
    /// <returns>The builder.</returns>
    public BasicLogBuilder WithoutHostIntegration()
    {
        RecordOptionAction( options => options.InstallHostIntegration = false );

        return this;
    }

    /// <summary>
    /// Registers the selections: configuration binds first, verb overrides apply, pieces union into
    /// the shared state, and the host integration installs once. Idempotent - a second call is a
    /// no-op.
    /// </summary>
    /// <returns>The service collection, for chaining further registrations.</returns>
    public IServiceCollection Build()
    {
        if ( _built )
        {
            return _services;
        }

        _built = true;

        var state = State();

        if ( _configuration is not null && ( _configurationExplicit || state.Configuration is null ) )
        {
            state.Configuration        = _configuration;
            state.ConfigurationSection = _configurationSection;
        }

        state.BindConfiguration();

        foreach ( var action in _optionActions )
        {
            action( state.Options );
        }

        CommitSelections( state );
        RegisterServices( state );
        InstallBootstrapLogger( state );
        InstallHostIntegration( state );

        return _services;
    }


    internal void RecordOptionAction( Action<BasicLogOptions> action ) => _optionActions.Add( action );

    internal void SelectEnrichment( BasicLogEnrichments enrichment ) => _enrichment |= enrichment;

    internal void AddCustomProperty( CustomPropertySettings property ) => _customProperties.Add( property );

    internal void AddCustomEnricher( SerilogCore.ILogEventEnricher enricher ) => _customEnrichers.Add( enricher );

    internal void AddCustomEnricherType( Type enricherType ) => _customEnricherTypes.Add( enricherType );


    private BasicLogBuilder SelectPiece( BasicLogPieces piece )
    {
        _explicit = true;
        _pieces  |= piece;

        return this;
    }


    private void CommitSelections( BasicLogState state )
    {
        var pieces     = _pieces;
        var enrichment = _enrichment;

        if ( !_explicit || _defaults )
        {
            pieces     |= BasicLogPieces.Console | BasicLogPieces.Enrichment
                          | BasicLogPieces.Destructuring | BasicLogPieces.RequestLogging;
            enrichment |= BasicLogEnrichments.Default;
        }

        foreach ( var piece in Enum.GetValues<BasicLogPieces>() )
        {
            if ( piece != BasicLogPieces.None && pieces.HasFlag( piece ) )
            {
                state.TryApplyPiece( piece );
            }
        }

        state.AddEnrichment( enrichment );
        state.CustomProperties.AddRange( _customProperties );
        state.CustomEnrichers.AddRange( _customEnrichers );
        state.CustomEnricherTypes.AddRange( _customEnricherTypes );
        state.FileSinks.AddRange( _fileSinks );
        state.AsyncSinks.AddRange( _asyncSinks );
        state.CustomSinks.AddRange( _customSinks );
        state.CustomSinkConfigurations.AddRange( _customSinkConfigurations );
    }


    private void RegisterServices( BasicLogState state )
    {
        if ( state.Pieces.HasFlag( BasicLogPieces.RequestLogging ) || _storeType is not null )
        {
            _services.TryAddScoped<RequestLogContext>();
            _services.TryAddScoped<IRequestLogContext>( provider => provider.GetRequiredService<RequestLogContext>() );
        }

        foreach ( var enricherType in _customEnricherTypes )
        {
            _services.TryAddSingleton( enricherType );
        }

        if ( _storeType is null )
        {
            return;
        }

        var options = RequestOptions();

        foreach ( var action in _requestOptionActions )
        {
            action( options );
        }

        _services.TryAddScoped( typeof( IRequestLogStore ), _storeType );
        _services.TryAddSingleton<RequestLogCaptureMarker>();

        if ( options.Buffered )
        {
            _services.TryAddEnumerable( ServiceDescriptor.Singleton<IHostedService, BufferedRequestLogWriter>() );
            _services.TryAddSingleton( provider => provider.GetServices<IHostedService>()
                                                           .OfType<BufferedRequestLogWriter>()
                                                           .First() );
        }
    }


    private static void InstallBootstrapLogger( BasicLogState state )
    {
        if ( state.BootstrapInstalled || !state.Pieces.HasFlag( BasicLogPieces.Console ) )
        {
            return;
        }

        state.BootstrapInstalled = true;
        SerilogRoot.Log.Logger   = new SerilogRoot.LoggerConfiguration()
                                       .WriteTo.Console( outputTemplate: state.Options.OutputTemplate,
                                                         formatProvider: CultureInfo.InvariantCulture )
                                       .CreateBootstrapLogger();
    }


    private void InstallHostIntegration( BasicLogState state )
    {
        if ( state.HostIntegrationInstalled || !state.Options.InstallHostIntegration )
        {
            return;
        }

        state.HostIntegrationInstalled = true;

        if ( _webBuilder is not null )
        {
            _webBuilder.Host.UseSerilog( ( context, provider, configuration ) =>
                                             state.Apply( configuration,
                                                          state.Configuration ?? context.Configuration,
                                                          context.HostingEnvironment,
                                                          provider ) );
        }
        else
        {
            _services.AddSerilog( ( provider, configuration ) =>
                                      state.Apply( configuration,
                                                   state.Configuration ?? provider.GetService<IConfiguration>(),
                                                   provider.GetService<IHostEnvironment>(),
                                                   provider ) );
        }
    }


    /// <summary>The shared state for these services, created on first build.</summary>
    private BasicLogState State()
    {
        if ( _services.FirstOrDefault( descriptor => descriptor.ServiceType == typeof( BasicLogState ) )
                      ?.ImplementationInstance is not BasicLogState state )
        {
            state = new BasicLogState();
            _services.AddSingleton( state );
            _services.AddSingleton( state.Options );
        }

        return state;
    }


    private RequestLogOptions RequestOptions()
    {
        if ( _services.FirstOrDefault( descriptor => descriptor.ServiceType == typeof( RequestLogOptions ) )
                      ?.ImplementationInstance is not RequestLogOptions options )
        {
            options = new RequestLogOptions();
            _services.AddSingleton( options );
        }

        return options;
    }
}
