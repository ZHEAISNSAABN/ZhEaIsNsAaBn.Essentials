#region Usings
using System.Reflection;
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>
/// Serilog destructuring policy honouring <see cref="LogIgnoreAttribute"/> and the sensitive-name
/// list. It only claims types that need handling (class-level attribute, an attributed property, or
/// a sensitive-named property); every other type falls through to Serilog's default destructuring,
/// and nested values recurse through the property-value factory, so attributed DTOs inside
/// collections and dictionaries are handled at any depth. Depth and collection caps are Serilog's
/// own (<c>Destructure.ToMaximumDepth</c> / <c>ToMaximumCollectionCount</c>), wired from options.
/// </summary>
internal sealed class LogIgnoreDestructuringPolicy : SerilogCore.IDestructuringPolicy
{
    private readonly Func<HashSet<string>> _sensitiveNames;


    public LogIgnoreDestructuringPolicy( Func<HashSet<string>> sensitiveNames ) => _sensitiveNames = sensitiveNames;


    public bool TryDestructure( object value, SerilogCore.ILogEventPropertyValueFactory propertyValueFactory,
                                [ NotNullWhen( true ) ] out SerilogEvents.LogEventPropertyValue? result )
    {
        result = null;

        var type = value.GetType();

        if ( IsScalar( type ) )
        {
            return false;
        }

        var plan           = LogIgnorePlan.For( type );
        var sensitiveNames = _sensitiveNames();

        if ( plan.ClassMode is not null )
        {
            result = new SerilogEvents.ScalarValue( type.Name );

            return true;
        }

        if ( !plan.HasIgnoredProperties && !plan.Properties.Any( property => sensitiveNames.Contains( property.Property.Name ) ) )
        {
            return false;
        }

        result = Destructure( value, type, plan, sensitiveNames, propertyValueFactory );

        return true;
    }


    private static SerilogEvents.StructureValue Destructure( object value, Type type, LogIgnorePlan plan,
                                                             HashSet<string> sensitiveNames,
                                                             SerilogCore.ILogEventPropertyValueFactory propertyValueFactory )
    {
        var properties = new List<SerilogEvents.LogEventProperty>();

        foreach ( var property in plan.Properties )
        {
            if ( property.Mode == LogIgnoreMode.Omit )
            {
                continue;
            }

            if ( property.Mode == LogIgnoreMode.Mask || sensitiveNames.Contains( property.Property.Name ) )
            {
                properties.Add( new SerilogEvents.LogEventProperty( property.Property.Name, new SerilogEvents.ScalarValue( "***" ) ) );

                continue;
            }

            properties.Add( new SerilogEvents.LogEventProperty(
                                property.Property.Name,
                                propertyValueFactory.CreatePropertyValue( ReadValue( property, value ), destructureObjects: true ) ) );
        }

        return new SerilogEvents.StructureValue( properties, type.Name );
    }


    [ SuppressMessage( "Design", "CA1031:Do not catch general exception types",
                       Justification = "A throwing getter must not break logging; the property renders as a marker, like Serilog's default destructuring." ) ]
    private static object? ReadValue( LogIgnoreProperty property, object value )
    {
        try
        {
            return property.Property.GetValue( value );
        }
        catch ( Exception exception )
        {
            // Reflection wraps the getter's own exception; name the real one.
            while ( exception is TargetInvocationException { InnerException: { } inner } )
            {
                exception = inner;
            }

            return $"(getter threw {exception.GetType().Name})";
        }
    }


    private static bool IsScalar( Type type ) =>
        type.IsPrimitive || type.IsEnum
        || type == typeof( string ) || type == typeof( decimal ) || type == typeof( Guid )
        || type == typeof( DateTime ) || type == typeof( DateTimeOffset ) || type == typeof( TimeSpan )
        || type == typeof( DateOnly ) || type == typeof( TimeOnly ) || type == typeof( Uri )
        || type == typeof( Version ) || typeof( Delegate ).IsAssignableFrom( type );
}
