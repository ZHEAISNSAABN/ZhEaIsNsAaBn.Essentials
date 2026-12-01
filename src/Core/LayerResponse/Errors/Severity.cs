#region Usings
using System.Text.Json;
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>How serious an <see cref="Error"/> is. Compared by <see cref="Value"/>.</summary>
/// <remarks>
/// JSON: a plain string, e.g. <c>"High"</c> — not <c>{"Value":"High"}</c> (the default for a
/// single-property record). <see cref="Unknown"/> writes as <c>"Unknown"</c> and reads back from
/// <c>"Unknown"</c> or <c>""</c>; names match case-insensitively. Its in-memory <see cref="Value"/> stays an empty string.
/// </remarks>
[ JsonConverter( typeof( SeverityJsonConverter ) ) ]
public sealed record Severity
{
    /// <summary>Serious; needs attention.</summary>
    public static readonly Severity High = new( nameof( High ) );

    /// <summary>Minor.</summary>
    public static readonly Severity Low = new( nameof( Low ) );

    /// <summary>Normal; the default for new errors.</summary>
    public static readonly Severity Medium = new( nameof( Medium ) );

    /// <summary>Not set. <see cref="Value"/> is an empty string.</summary>
    public static readonly Severity Unknown = new( string.Empty );


    private Severity( string value ) => Value = value;


    /// <summary>The severity name: <c>High</c>, <c>Medium</c>, <c>Low</c>, or empty for <see cref="Unknown"/>.</summary>
    public string Value { get; }


    /// <summary>Gets the severity name.</summary>
    /// <param name="value">Receives <see cref="Value"/>.</param>
    public void Deconstruct( out string value ) => value = Value;


    /// <summary>Reads/writes a <see cref="Severity"/> as a plain JSON string.</summary>
    public sealed class SeverityJsonConverter : JsonConverter<Severity>
    {
        /// <summary>Reads a plain JSON string into the matching severity.</summary>
        /// <param name="reader">The JSON reader, positioned on the severity value.</param>
        /// <param name="typeToConvert">Always <see cref="Severity"/>.</param>
        /// <param name="options">The serializer options.</param>
        /// <returns>The matching severity; <see cref="Unknown"/> for <c>null</c>, <c>""</c> or <c>"Unknown"</c>. Names match case-insensitively.</returns>
        /// <exception cref="JsonException">The JSON value is not a string.</exception>
        public override Severity? Read( ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options )
        {
            if ( reader.TokenType is JsonTokenType.Null ) { return Unknown; }

            if ( reader.TokenType is not JsonTokenType.String )
            {
                throw new JsonException( "Severity must be a JSON string, e.g. \"High\"." );
            }

            var text = reader.GetString();


            if ( string.IsNullOrEmpty( text ) || string.Equals( text, nameof( Unknown ), StringComparison.OrdinalIgnoreCase ) ) { return Unknown; }


            if ( string.Equals( text, nameof( High ), StringComparison.OrdinalIgnoreCase ) ) { return High; }


            if ( string.Equals( text, nameof( Medium ), StringComparison.OrdinalIgnoreCase ) ) { return Medium; }


            if ( string.Equals( text, nameof( Low ), StringComparison.OrdinalIgnoreCase ) ) { return Low; }


            return new Severity( text );
        }

        /// <summary>Writes a severity as a plain JSON string.</summary>
        /// <param name="writer">The JSON writer.</param>
        /// <param name="value">The severity to write; <see cref="Unknown"/> writes as <c>"Unknown"</c>.</param>
        /// <param name="options">The serializer options.</param>
        public override void Write( Utf8JsonWriter writer, Severity value, JsonSerializerOptions options )
            => writer.WriteStringValue( value.Value.Length == 0 ? nameof( Unknown ) : value.Value );
    }
}
