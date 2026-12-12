#region Usings
using Microsoft.AspNetCore.Builder;
using ZhEaIsNsAaBn.Serilog.BasicLog;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// BasicLog registration entry points. Both return the fluent
/// <see cref="BasicLogBuilder"/>: chain verbs for the pieces needed, then
/// <see cref="BasicLogBuilder.Build"/>. No piece verbs means the defaults.
/// </summary>
public static class BasicLogRegistration
{
    /// <summary>
    /// Starts BasicLog registration on the service collection. Pair
    /// <see cref="BasicLogBuilder.ReadFromConfiguration(Microsoft.Extensions.Configuration.IConfiguration)"/>
    /// for the <c>BasicLog</c> configuration section, and <c>app.UseBasicRequestLogging()</c> for
    /// correlation and the request-completion log.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The fluent builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddBasicLog()
    ///        .ReadFromConfiguration( builder.Configuration )
    ///        .WithConsoleSink()
    ///        .WithEnrichment()
    ///        .WithDestructuring()
    ///        .WithRequestLogging()
    ///        .Build();
    /// </code>
    /// </example>
    public static BasicLogBuilder AddBasicLog( this IServiceCollection services )
    {
        ArgumentNullException.ThrowIfNull( services );

        return new BasicLogBuilder( services, webBuilder: null );
    }

    /// <summary>
    /// Starts BasicLog registration on the web application builder; configuration is captured
    /// automatically (the <c>BasicLog</c> section binds at
    /// <see cref="BasicLogBuilder.Build"/> time, verbs override it).
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The fluent builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.AddBasicLog()
    ///        .WithDefaults()
    ///        .WithFileSink( "logs/app.log" )
    ///        .Build();
    /// </code>
    /// </example>
    public static BasicLogBuilder AddBasicLog( this WebApplicationBuilder builder )
    {
        ArgumentNullException.ThrowIfNull( builder );

        return new BasicLogBuilder( builder.Services, builder );
    }
}
