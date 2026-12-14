#region Usings
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Reflection plan for one type: class-level mode plus every readable property with its
/// <see cref="LogIgnoreAttribute"/> mode. Cached per type; shared by the destructuring policy
/// and the JSON body sanitizer so both honour the attribute the same way.
/// </summary>
internal sealed class LogIgnorePlan
{
    private static readonly ConcurrentDictionary<Type, LogIgnorePlan> _cache = new();


    private LogIgnorePlan( LogIgnoreMode? classMode, IReadOnlyList<LogIgnoreProperty> properties )
    {
        ClassMode  = classMode;
        Properties = properties;
    }


    /// <summary>Class-level mode, or <see langword="null"/> when the type itself is not marked.</summary>
    public LogIgnoreMode? ClassMode { get; }

    /// <summary>Every public readable instance property, in metadata order.</summary>
    public IReadOnlyList<LogIgnoreProperty> Properties { get; }

    /// <summary>Whether any property carries <see cref="LogIgnoreAttribute"/>.</summary>
    public bool HasIgnoredProperties => Properties.Any( property => property.Mode is not null );


    /// <summary>The cached plan for <paramref name="type"/>.</summary>
    public static LogIgnorePlan For( Type type ) => _cache.GetOrAdd( type, Build );


    private static LogIgnorePlan Build( Type type )
    {
        var classMode = type.GetCustomAttribute<LogIgnoreAttribute>( inherit: true )?.Mode;

        var properties = type.GetProperties( BindingFlags.Public | BindingFlags.Instance )
                             .Where( property => property.CanRead && property.GetIndexParameters().Length == 0 )
                             .Select( property => new LogIgnoreProperty(
                                          property,
                                          property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name,
                                          property.GetCustomAttribute<LogIgnoreAttribute>( inherit: true )?.Mode ) )
                             .ToList();

        return new LogIgnorePlan( classMode, properties );
    }


    /// <summary>
    /// The property whose serialized name matches <paramref name="jsonName"/> case-insensitively,
    /// or <see langword="null"/> when the JSON field has no CLR property (extra fields stay, subject
    /// only to sensitive-name redaction).
    /// </summary>
    public LogIgnoreProperty? Match( string jsonName ) =>
        Properties.FirstOrDefault( property => string.Equals( property.SerializedName, jsonName, StringComparison.OrdinalIgnoreCase ) );
}
