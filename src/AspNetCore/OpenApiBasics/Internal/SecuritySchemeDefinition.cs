namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>One declared security scheme (explicit verb or derived from authentication).</summary>
internal sealed record SecuritySchemeDefinition( string Name, SecuritySchemeKind Kind, string? HeaderName );
