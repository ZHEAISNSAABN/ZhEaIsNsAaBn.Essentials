#region Usings
using Microsoft.AspNetCore.Builder;
using ZhEaIsNsAaBn.OpenAPI.Basics;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// OpenApiBasics registration entry points. Both return the fluent
/// <see cref="OpenApiBasicsBuilder"/>: chain verbs, then
/// <see cref="OpenApiBasicsBuilder.Build"/>. Pair with <c>app.MapOpenApiBasics()</c>.
/// </summary>
public static class OpenApiBasicsRegistration
{
    /// <summary>Starts OpenApiBasics registration on the service collection.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The fluent builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// builder.Services.AddOpenApiBasics()
    ///        .WithApiName( "General Claims Online Services API" )
    ///        .WithBearerAuth()
    ///        .WithDefaultApiVersion( new ApiVersion( 1, 0 ) )
    ///        .Build();
    /// </code>
    /// </example>
    public static OpenApiBasicsBuilder AddOpenApiBasics( this IServiceCollection services )
    {
        ArgumentNullException.ThrowIfNull( services );
        return new OpenApiBasicsBuilder( services, webBuilder: null );
    }

    /// <summary>
    /// Starts OpenApiBasics registration on the web application builder; configuration is
    /// captured automatically (the <c>OpenApiBasics</c> section binds at
    /// <see cref="OpenApiBasicsBuilder.Build"/> time, verbs override it).
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The fluent builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static OpenApiBasicsBuilder AddOpenApiBasics( this WebApplicationBuilder builder )
    {
        ArgumentNullException.ThrowIfNull( builder );
        return new OpenApiBasicsBuilder( builder.Services, builder );
    }
}
