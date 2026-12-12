namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>A constant property selected through the <c>WithProperty</c> enrichment verb.</summary>
/// <param name="Name">Property name.</param>
/// <param name="Value">Property value.</param>
/// <param name="DestructureObjects">Whether the value is destructured instead of stored as a scalar.</param>
internal sealed record CustomPropertySettings( string Name, object? Value, bool DestructureObjects );
