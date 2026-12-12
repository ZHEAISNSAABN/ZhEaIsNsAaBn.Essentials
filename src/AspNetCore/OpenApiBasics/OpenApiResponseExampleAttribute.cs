namespace ZhEaIsNsAaBn.OpenAPI.Basics;

/// <summary>
/// A named response example for a controller action at one status code, produced by a
/// parameterless static factory method. Minimal APIs use the endpoint-local
/// <c>WithResponseExample(statusCode, name, instance)</c> verb instead.
/// </summary>
/// <example>
/// <code>
/// [ HttpPost ]
/// [ OpenApiResponseExample( 201, "Created", typeof( BaseResponse&lt;ClaimDto&gt; ), nameof( CreatedClaim ) ) ]
/// public IActionResult Create( CreateClaimRequest request ) =&gt; Ok();
/// </code>
/// </example>
[ AttributeUsage( AttributeTargets.Method, AllowMultiple = true ) ]
public sealed class OpenApiResponseExampleAttribute : Attribute
{
    /// <summary>Creates a named response example declaration.</summary>
    /// <param name="statusCode">The HTTP status code the example belongs to.</param>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="exampleType">The response type the example is an instance of.</param>
    /// <param name="factoryMethodName">The static factory method that creates the example instance.</param>
    public OpenApiResponseExampleAttribute( int statusCode, string name, Type exampleType, string factoryMethodName )
    {
        StatusCode        = statusCode;
        Name              = name;
        ExampleType       = exampleType;
        FactoryMethodName = factoryMethodName;
    }


    /// <summary>The HTTP status code the example belongs to.</summary>
    public int StatusCode { get; }

    /// <summary>The example name shown in the Examples dropdown.</summary>
    public string Name { get; }

    /// <summary>The example instance type.</summary>
    public Type ExampleType { get; }

    /// <summary>The factory method name that creates the example instance.</summary>
    public string FactoryMethodName { get; }
}
