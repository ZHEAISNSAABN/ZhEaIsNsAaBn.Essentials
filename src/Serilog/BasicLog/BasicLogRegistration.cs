#region Usings
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ZhEaIsNsAaBn.Serilog.BasicLog;
using ZhEaIsNsAaBn.Serilog.BasicLog.Internal;
using SerilogRoot = global::Serilog;
using global::Serilog;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// BasicLog registration: one umbrella call for the defaults, or granular pieces for only what the
/// application needs. Pieces compose and are idempotent - calling the umbrella and then a piece, or
/// a piece twice, never double-registers a sink, enricher, or policy. Every piece accepts the same
/// optional <see cref="BasicLogOptions"/> configure action; options are shared across pieces.
/// </summary>
public static class BasicLogRegistration
{
    /// <summary>
    /// The umbrella: console defaults, enrichment, destructuring/redaction, and request-logging
    /// services in one call. Pair with <c>app.UseBasicRequestLogging()</c>. The request-audit store
    /// stays separate (<see cref="AddRequestLogStore{TStore}"/>) because capture is opt-in.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <param name="configure">Shared options overrides; fluent values win over the <c>BasicLog</c> configuration section.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// var builder = WebApplication.CreateBuilder( args );
    /// builder.AddBasicLog();
    /// var app = builder.Build();
    /// app.UseBasicRequestLogging();
    /// </code>
    /// </example>
    public static WebApplicationBuilder AddBasicLog( this WebApplicationBuilder builder, Action<BasicLogOptions>? configure = null )
    {
        ArgumentNullException.ThrowIfNull( builder );

        builder.AddBasicLogConsole( configure );
        builder.AddBasicLogEnrichment();
        builder.AddBasicLogDestructuring();
        builder.AddBasicLogRequestLogging();

        return builder;
    }

    /// <summary>
    /// Console/defaults piece: bootstrap logger (host-startup failures are captured), console sink
    /// only (Compact JSON outside Development, readable template in Development), minimum level with
    /// framework overrides, and <c>ReadFrom.Configuration</c> so the <c>Serilog</c> section can
    /// override. When the <c>Serilog</c> section declares its own <c>WriteTo</c> sinks, no console
    /// sink is added on top.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <param name="configure">Shared options overrides.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static WebApplicationBuilder AddBasicLogConsole( this WebApplicationBuilder builder, Action<BasicLogOptions>? configure = null ) =>
        AddPiece( builder, BasicLogPieces.Console, configure, bootstrap: true );

    /// <summary>
    /// Enrichment piece: <c>FromLogContext</c> (correlation properties pushed by the middleware),
    /// machine name, thread id, Activity <c>TraceId</c>/<c>SpanId</c>, and
    /// <c>ServiceName</c>/<c>ServiceVersion</c>/<c>Environment</c> properties.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <param name="configure">Shared options overrides.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static WebApplicationBuilder AddBasicLogEnrichment( this WebApplicationBuilder builder, Action<BasicLogOptions>? configure = null ) =>
        AddPiece( builder, BasicLogPieces.Enrichment, configure );

    /// <summary>
    /// Destructuring/redaction piece: the <see cref="LogIgnoreAttribute"/> destructuring policy
    /// (omit/mask, recursive through nested objects and collections, class-level marks destructure
    /// as the type name) plus sensitive-name masking, with depth/collection caps from options.
    /// Take only this piece when the application configures Serilog itself - set
    /// <see cref="BasicLogOptions.InstallHostIntegration"/> to <see langword="false"/> and call
    /// <c>ApplyBasicLogPieces</c> on the application's logger configuration.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <param name="configure">Shared options overrides.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static WebApplicationBuilder AddBasicLogDestructuring( this WebApplicationBuilder builder, Action<BasicLogOptions>? configure = null ) =>
        AddPiece( builder, BasicLogPieces.Destructuring, configure );

    /// <summary>
    /// Request-logging services piece: shared options and the scoped
    /// <see cref="IRequestLogContext"/>. The middleware itself is <c>app.UseBasicRequestLogging()</c>;
    /// body capture additionally needs <see cref="AddRequestLogStore{TStore}"/>.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <param name="configure">Shared options overrides.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static WebApplicationBuilder AddBasicLogRequestLogging( this WebApplicationBuilder builder, Action<BasicLogOptions>? configure = null )
    {
        ArgumentNullException.ThrowIfNull( builder );

        var state = State( builder, configure );

        state.TryApplyPiece( BasicLogPieces.RequestLogging );
        builder.Services.TryAddScoped<RequestLogContext>();
        builder.Services.TryAddScoped<IRequestLogContext>( provider => provider.GetRequiredService<RequestLogContext>() );

        return builder;
    }

    /// <summary>
    /// Registers the request-audit store (scoped) and turns body capture on in
    /// <c>UseBasicRequestLogging</c>. Storage is entirely the application's implementation of
    /// <see cref="IRequestLogStore"/>; BasicLog ships none. Works with or without the umbrella.
    /// Registering twice keeps the first store.
    /// </summary>
    /// <typeparam name="TStore">The application's store implementation.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Capture options (buffered writer, body cap, resolvers).</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddRequestLogStore&lt;SqlRequestLogStore&gt;();
    /// </code>
    /// </example>
    public static IServiceCollection AddRequestLogStore<TStore>( this IServiceCollection services,
                                                                 Action<RequestLogOptions>? configure = null )
        where TStore : class, IRequestLogStore
    {
        ArgumentNullException.ThrowIfNull( services );

        var options = RequestOptions( services );

        configure?.Invoke( options );

        services.TryAddScoped<IRequestLogStore, TStore>();
        services.TryAddSingleton<RequestLogCaptureMarker>();
        services.TryAddScoped<RequestLogContext>();
        services.TryAddScoped<IRequestLogContext>( provider => provider.GetRequiredService<RequestLogContext>() );

        if ( options.Buffered )
        {
            services.TryAddEnumerable( ServiceDescriptor.Singleton<IHostedService, BufferedRequestLogWriter>() );
            services.TryAddSingleton( provider => (BufferedRequestLogWriter) provider.GetServices<IHostedService>()
                                                                                       .OfType<BufferedRequestLogWriter>()
                                                                                       .First() );
        }

        return services;
    }


    private static WebApplicationBuilder AddPiece( WebApplicationBuilder builder, BasicLogPieces piece,
                                                   Action<BasicLogOptions>? configure, bool bootstrap = false )
    {
        ArgumentNullException.ThrowIfNull( builder );

        var state = State( builder, configure );

        state.TryApplyPiece( piece );

        if ( bootstrap && !state.BootstrapInstalled )
        {
            state.BootstrapInstalled = true;
            SerilogRoot.Log.Logger   = new SerilogRoot.LoggerConfiguration()
                                           .WriteTo.Console( outputTemplate: state.Options.OutputTemplate, formatProvider: CultureInfo.InvariantCulture )
                                           .CreateBootstrapLogger();
        }

        EnsureHostIntegration( builder, state );

        return builder;
    }


    private static void EnsureHostIntegration( WebApplicationBuilder builder, BasicLogState state )
    {
        if ( state.HostIntegrationInstalled || !state.Options.InstallHostIntegration )
        {
            return;
        }

        state.HostIntegrationInstalled = true;

        builder.Host.UseSerilog( ( context, _, configuration ) =>
                                     state.Apply( configuration, context.Configuration, context.HostingEnvironment ) );
    }


    /// <summary>
    /// The shared state for this builder, created on first piece registration: configuration section
    /// bound first, then the piece's configure action, so fluent overrides win.
    /// </summary>
    private static BasicLogState State( WebApplicationBuilder builder, Action<BasicLogOptions>? configure )
    {
        if ( builder.Services.FirstOrDefault( descriptor => descriptor.ServiceType == typeof( BasicLogState ) )
                             ?.ImplementationInstance is not BasicLogState state )
        {
            state = new BasicLogState();
            builder.Services.AddSingleton( state );
            builder.Services.AddSingleton( state.Options );
        }

        state.BindConfiguration( builder.Configuration );
        configure?.Invoke( state.Options );

        return state;
    }


    private static RequestLogOptions RequestOptions( IServiceCollection services )
    {
        if ( services.FirstOrDefault( descriptor => descriptor.ServiceType == typeof( RequestLogOptions ) )
                     ?.ImplementationInstance is not RequestLogOptions options )
        {
            options = new RequestLogOptions();
            services.AddSingleton( options );
        }

        return options;
    }
}
