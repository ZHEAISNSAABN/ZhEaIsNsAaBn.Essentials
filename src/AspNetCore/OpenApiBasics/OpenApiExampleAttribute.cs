namespace ZhEaIsNsAaBn.OpenAPI.Basics;

/// <summary>
/// Declares an example. Two shapes share this attribute:
/// on a <b>property</b>, a typed schema example written into the property's schema with the
/// correct JSON type (<c>42</c> stays a number, never <c>"42"</c>);
/// on a <b>controller action</b>, a named request example produced by a static factory method,
/// rendered in the UI's Examples dropdown next to the other named examples.
/// Minimal APIs use the endpoint-local <c>WithExample(name, instance)</c> verb instead.
/// </summary>
/// <example>
/// <code>
/// public sealed class CreateClaimRequest
/// {
///     [ OpenApiExample( "POL-1001" ) ]
///     public string PolicyNumber { get; set; } = "";
///
///     [ OpenApiExample( 1500 ) ]
///     public int Amount { get; set; }
/// }
///
/// [ HttpPost ]
/// [ OpenApiExample( "Valid claim", typeof( CreateClaimRequest ), nameof( ValidClaim ) ) ]
/// public IActionResult Create( CreateClaimRequest request ) =&gt; Ok();
/// </code>
/// </example>
[ AttributeUsage( AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true ) ]
public sealed class OpenApiExampleAttribute : Attribute
{
    /// <summary>A string schema example for a property.</summary>
    /// <param name="example">The example value.</param>
    public OpenApiExampleAttribute( string example ) => Example = example;

    /// <summary>An integer schema example for a property; serialized as a JSON number.</summary>
    /// <param name="example">The example value.</param>
    public OpenApiExampleAttribute( int example ) => Example = example;

    /// <summary>A long schema example for a property; serialized as a JSON number.</summary>
    /// <param name="example">The example value.</param>
    public OpenApiExampleAttribute( long example ) => Example = example;

    /// <summary>A double schema example for a property; serialized as a JSON number.</summary>
    /// <param name="example">The example value.</param>
    public OpenApiExampleAttribute( double example ) => Example = example;

    /// <summary>A boolean schema example for a property; serialized as a JSON boolean.</summary>
    /// <param name="example">The example value.</param>
    public OpenApiExampleAttribute( bool example ) => Example = example;

    /// <summary>
    /// A named request example for a controller action, produced by a parameterless static
    /// factory method on <paramref name="exampleType"/> (or on the controller when the factory
    /// is not found there). The instance is serialized with the application's JSON options.
    /// </summary>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="exampleType">The request type the example is an instance of.</param>
    /// <param name="factoryMethodName">The static factory method that creates the example instance.</param>
    public OpenApiExampleAttribute( string name, Type exampleType, string factoryMethodName )
    {
        Name              = name;
        ExampleType       = exampleType;
        FactoryMethodName = factoryMethodName;
    }


    /// <summary>The property schema example value, for the property shape; otherwise <see langword="null"/>.</summary>
    public object? Example { get; }

    /// <summary>The example name, for the controller-action shape; otherwise <see langword="null"/>.</summary>
    public string? Name { get; }

    /// <summary>The example instance type, for the controller-action shape; otherwise <see langword="null"/>.</summary>
    public Type? ExampleType { get; }

    /// <summary>The factory method name, for the controller-action shape; otherwise <see langword="null"/>.</summary>
    public string? FactoryMethodName { get; }
}
