#region Usings
using System.Collections;
using System.Text.Json;
using System.Text.Json.Nodes;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Sanitizes a captured body before it reaches the audit store: sensitive-named JSON fields are
/// masked at any depth, and when the DTO type is known, <see cref="LogIgnoreAttribute"/> properties
/// are omitted or masked by their serialized names (<c>JsonPropertyName</c> honoured,
/// case-insensitive), recursing into nested DTOs and collections. Non-JSON bodies pass through
/// unchanged (headers are still redacted separately).
/// </summary>
internal static class JsonBodySanitizer
{
    private const string Mask = "***";


    /// <summary>The sanitized body, or <see langword="null"/> when there is no body.</summary>
    public static string? Sanitize( string? body, Type? dtoType, HashSet<string> sensitiveNames )
    {
        if ( string.IsNullOrWhiteSpace( body ) )
        {
            return null;
        }

        var trimmed = body.TrimStart();

        if ( trimmed.Length == 0 || ( trimmed[ 0 ] != '{' && trimmed[ 0 ] != '[' ) )
        {
            return body;
        }

        try
        {
            var node = JsonNode.Parse( body );

            if ( node is null )
            {
                return body;
            }

            SanitizeNode( node, dtoType, sensitiveNames );

            return node.ToJsonString();
        }
        catch ( JsonException )
        {
            return body;
        }
    }


    /// <summary>Headers with sensitive values masked; names keep their original casing.</summary>
    public static IReadOnlyDictionary<string, string> SanitizeHeaders( IHeaderDictionary headers, HashSet<string> sensitiveNames )
    {
        var result = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

        foreach ( var header in headers )
        {
            result[ header.Key ] = sensitiveNames.Contains( header.Key ) ? Mask : header.Value.ToString();
        }

        return result;
    }


    private static void SanitizeNode( JsonNode node, Type? type, HashSet<string> sensitiveNames )
    {
        switch ( node )
        {
            case JsonObject obj:
                SanitizeObject( obj, type, sensitiveNames );
                break;

            case JsonArray array:
                foreach ( var item in array )
                {
                    if ( item is not null )
                    {
                        SanitizeNode( item, ElementType( type ), sensitiveNames );
                    }
                }

                break;
        }
    }


    private static void SanitizeObject( JsonObject obj, Type? type, HashSet<string> sensitiveNames )
    {
        var plan = type is null ? null : LogIgnorePlan.For( type );

        if ( plan?.ClassMode is { } classMode )
        {
            SanitizeMarkedObject( obj, classMode );

            return;
        }

        foreach ( var field in obj.ToList() )
        {
            var property = plan?.Match( field.Key );

            if ( property?.Mode == LogIgnoreMode.Omit )
            {
                obj.Remove( field.Key );

                continue;
            }

            if ( property?.Mode == LogIgnoreMode.Mask || sensitiveNames.Contains( field.Key ) )
            {
                obj[ field.Key ] = Mask;

                continue;
            }

            if ( field.Value is not null )
            {
                SanitizeNode( field.Value, property?.Property.PropertyType, sensitiveNames );
            }
        }
    }


    /// <summary>The whole DTO is marked: keep the shape, drop or mask every value.</summary>
    private static void SanitizeMarkedObject( JsonObject obj, LogIgnoreMode classMode )
    {
        foreach ( var name in obj.Select( field => field.Key ).ToList() )
        {
            if ( classMode == LogIgnoreMode.Omit )
            {
                obj.Remove( name );
            }
            else
            {
                obj[ name ] = Mask;
            }
        }
    }


    private static Type? ElementType( Type? type )
    {
        if ( type is null )
        {
            return null;
        }

        var unwrapped = Nullable.GetUnderlyingType( type ) ?? type;

        if ( unwrapped.IsArray )
        {
            return unwrapped.GetElementType();
        }

        if ( unwrapped == typeof( string ) || !typeof( IEnumerable ).IsAssignableFrom( unwrapped ) )
        {
            return null;
        }

        return unwrapped.GetInterfaces()
                        .Concat( [ unwrapped ] )
                        .FirstOrDefault( candidate => candidate.IsGenericType
                                                      && candidate.GetGenericTypeDefinition() == typeof( IEnumerable<> ) )
                        ?.GetGenericArguments()[ 0 ];
    }
}
