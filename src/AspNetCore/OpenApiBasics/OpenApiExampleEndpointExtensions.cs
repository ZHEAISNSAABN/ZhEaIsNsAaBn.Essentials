#region Usings
using ZhEaIsNsAaBn.OpenAPI.Basics.Internal;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Endpoint-local named examples for Minimal APIs. Each call adds one named entry to the
/// operation's <c>examples</c> map - the Examples dropdown in Scalar and Swagger UI.
/// The instance is a real typed object, serialized with the application's JSON options,
/// so examples cannot drift from the DTO. Controllers use
/// <see cref="ZhEaIsNsAaBn.OpenAPI.Basics.OpenApiExampleAttribute"/> instead.
/// </summary>
/// <example>
/// <code>
/// app.MapPost( "/claims", CreateClaim )
///    .WithExample( "Valid claim", new CreateClaimRequest { PolicyNumber = "POL-1001", Amount = 1500 } )
///    .WithExample( "Travel claim", new CreateClaimRequest { PolicyNumber = "POL-2002", Amount = 300 } )
///    .WithResponseExample( 201, "Created", BaseResponse&lt;ClaimDto&gt;.Ok( sample ) );
/// </code>
/// </example>
public static class OpenApiExampleEndpointExtensions
{
    /// <summary>Adds a named request example to the endpoint.</summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="builder">The endpoint builder.</param>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="instance">The example instance.</param>
    /// <returns>The endpoint builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    public static IEndpointConventionBuilder WithExample<TRequest>( this IEndpointConventionBuilder builder, string name, TRequest instance )
    {
        ArgumentNullException.ThrowIfNull( builder );
        ArgumentException.ThrowIfNullOrWhiteSpace( name );
        builder.Add( endpoint => endpoint.Metadata.Add( new ExampleMetadata( name, typeof( TRequest ), instance, IsResponse: false, StatusCode: 0 ) ) );
        return builder;
    }

    /// <summary>Adds a named response example to the endpoint at one status code.</summary>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="builder">The endpoint builder.</param>
    /// <param name="statusCode">The HTTP status code the example belongs to.</param>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="instance">The example instance.</param>
    /// <returns>The endpoint builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    public static IEndpointConventionBuilder WithResponseExample<TResponse>( this IEndpointConventionBuilder builder,
                                                                             int statusCode,
                                                                             string name,
                                                                             TResponse instance )
    {
        ArgumentNullException.ThrowIfNull( builder );
        ArgumentException.ThrowIfNullOrWhiteSpace( name );
        builder.Add( endpoint => endpoint.Metadata.Add( new ExampleMetadata( name, typeof( TResponse ), instance, IsResponse: true, statusCode ) ) );
        return builder;
    }
}
