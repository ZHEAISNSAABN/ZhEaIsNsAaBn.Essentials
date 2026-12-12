namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>A named example instance, endpoint-local or DTO-level.</summary>
internal sealed record ExampleDefinition( string Name, Type ExampleType, object? Instance, bool IsResponse, int StatusCode );
