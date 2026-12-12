namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>Endpoint metadata written by the WithExample verbs.</summary>
internal sealed record ExampleMetadata( string Name, Type ExampleType, object? Instance, bool IsResponse, int StatusCode );
