namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>
/// The JSON options every <see cref="BaseExceptionHandler{T}"/> writes with. Non-generic, so all handler types share two instances
/// (and their metadata caches) instead of building their own.
/// </summary>
internal static class ExceptionHandlerJson
{
    /// <summary>Camel case, nulls omitted, one line.</summary>
    internal static readonly JsonSerializerOptions Compact = Options( indented: false );

    /// <summary>Same, indented (Development).</summary>
    internal static readonly JsonSerializerOptions Indented = Options( indented: true );


    private static JsonSerializerOptions Options( bool indented )
        => new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, WriteIndented = indented };
}
