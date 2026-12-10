namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// The JSON options every <see cref="BaseExceptionHandler{T}"/> writes with. Non-generic, so all handler types share two instances
/// (and their metadata caches) instead of building their own.
internal static class ExceptionHandlerJson
{
    /// Camel case, nulls omitted, one line.
    internal static readonly JsonSerializerOptions Compact = Options( false );

    /// Same, indented (Development).
    internal static readonly JsonSerializerOptions Indented = Options( true );


    private static JsonSerializerOptions Options( bool indented )
        => new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, WriteIndented = indented };
}
