#region Usings
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ZhEaIsNsAaBn.Serilog.BasicLog.Internal;
using SerilogRoot = global::Serilog;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog;

/// <summary>
/// Applies the registered BasicLog selections to an application's own logger configuration, for
/// applications that configure Serilog themselves and take only pieces (for example destructuring).
/// Build with <see cref="BasicLogBuilder.WithoutHostIntegration"/> so BasicLog does not also
/// install the host hook.
/// </summary>
public static class BasicLogLoggerConfigurationExtensions
{
    /// <summary>
    /// Applies the selections built on <paramref name="services"/> (sinks, enrichment,
    /// destructuring - whichever verbs were called) to <paramref name="configuration"/>, in
    /// canonical order, with the <see cref="BasicLogOptions.ConfigureSerilog"/> escape hatch last.
    /// </summary>
    /// <param name="configuration">The application's logger configuration.</param>
    /// <param name="services">The service provider the pieces were registered on.</param>
    /// <returns>The logger configuration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> or <paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddBasicLog().WithDestructuring().WithoutHostIntegration().Build();
    /// builder.Host.UseSerilog( ( context, services, configuration ) =&gt;
    ///     configuration.ApplyBasicLogPieces( services )
    ///                  .WriteTo.Console() );
    /// </code>
    /// </example>
    public static SerilogRoot.LoggerConfiguration ApplyBasicLogPieces( this SerilogRoot.LoggerConfiguration configuration,
                                                                       IServiceProvider services )
    {
        ArgumentNullException.ThrowIfNull( configuration );
        ArgumentNullException.ThrowIfNull( services );

        var state = services.GetService<BasicLogState>()
                    ?? throw new InvalidOperationException(
                           "No BasicLog selections are registered. Call AddBasicLog()...Build() before ApplyBasicLogPieces." );

        state.Apply( configuration,
                     state.Configuration ?? services.GetService<IConfiguration>(),
                     services.GetService<IHostEnvironment>(),
                     services );

        return configuration;
    }
}
