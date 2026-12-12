#region Usings
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Asp.Versioning;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>Group-name formatting, example serialization and factory invocation.</summary>
internal static class OpenApiBasicsHelpers
{
    private static readonly JsonSerializerOptions WebJsonOptions = new( JsonSerializerDefaults.Web );

    /// <summary>
    /// Formats an Asp.Versioning group name. Supports the common format strings:
    /// quoted literals plus <c>V</c> (major), <c>VV</c> (major.minor), <c>VVV</c>
    /// (major[.minor][.status]) and <c>VVVV</c> (major.minor[.status]).
    /// </summary>
    public static string FormatGroupName( string format, ApiVersion version )
    {
        var builder = new StringBuilder();
        var i       = 0;
        while ( i < format.Length )
        {
            var c = format[ i ];
            if ( c == '\'' )
            {
                var end = format.IndexOf( '\'', i + 1 );
                if ( end < 0 )
                {
                    builder.Append( format.AsSpan( i + 1 ) );
                    break;
                }

                builder.Append( format.AsSpan( i + 1, end - i - 1 ) );
                i = end + 1;
            }
            else if ( c == 'V' )
            {
                var count = 0;
                while ( i < format.Length && format[ i ] == 'V' )
                {
                    count++;
                    i++;
                }

                builder.Append( FormatVersion( version, count ) );
            }
            else
            {
                builder.Append( c );
                i++;
            }
        }

        return builder.ToString();
    }


    private static string FormatVersion( ApiVersion version, int count )
    {
        var major = version.MajorVersion?.ToString( CultureInfo.InvariantCulture ) ?? "0";
        var minor = version.MinorVersion?.ToString( CultureInfo.InvariantCulture );
        var text  = count switch
        {
            1 => major,
            2 => minor is null ? major : major + "." + minor,
            3 => minor is null or "0" ? major : major + "." + minor,
            _ => major + "." + ( minor ?? "0" ),
        };
        return string.IsNullOrEmpty( version.Status ) ? text : text + "-" + version.Status;
    }


    /// <summary>Serializes an example instance with the application's JSON options.</summary>
    public static JsonNode? SerializeExample( IServiceProvider services, Type exampleType, object? instance )
    {
        if ( instance is null )
        {
            return null;
        }

        var jsonOptions = ( services.GetService( typeof( IOptions<JsonOptions> ) ) as IOptions<JsonOptions> )?.Value.SerializerOptions
                          ?? WebJsonOptions;
        return JsonSerializer.SerializeToNode( instance, exampleType, jsonOptions );
    }


    /// <summary>
    /// Invokes a parameterless public static factory method by name on the example type,
    /// falling back to the declaring (controller) type.
    /// </summary>
    public static object? InvokeFactory( Type exampleType, Type? declaringType, string factoryMethodName )
    {
        var method = FindFactory( exampleType, factoryMethodName ) ?? ( declaringType is null ? null : FindFactory( declaringType, factoryMethodName ) );
        return method?.Invoke( obj: null, parameters: null );
    }


    private static MethodInfo? FindFactory( Type type, string name ) =>
        type.GetMethods( BindingFlags.Public | BindingFlags.Static )
            .FirstOrDefault( m => string.Equals( m.Name, name, StringComparison.Ordinal ) && m.GetParameters().Length == 0 );
}
