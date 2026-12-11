using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>Reads/writes a <see cref="Severity"/> as a plain JSON string.</summary>
public sealed class SeverityJsonConverter : JsonConverter<Severity>
{
    /// <inheritdoc />
    public override bool HandleNull => true;
    /// <summary>Reads a plain JSON string into the matching severity.</summary>
    /// <param name="reader">The JSON reader, positioned on the severity value.</param>
    /// <param name="typeToConvert">Always <see cref="Severity"/>.</param>
    /// <param name="options">The serializer options.</param>
    /// <returns>The matching severity; <see cref="Severity.Unknown"/> for <see langword="null"/>, <c>""</c> or <c>"Unknown"</c>. Names match case-insensitively.</returns>
    /// <exception cref="JsonException">The JSON value is not a string.</exception>
    public override Severity? Read( ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options )
    {
        if ( reader.TokenType is JsonTokenType.Null ) { return Severity.Unknown; }

        if ( reader.TokenType is not JsonTokenType.String )
        {
            throw new JsonException( "Severity must be a JSON string, e.g. \"High\"." );
        }

        var text = reader.GetString();


        if ( string.IsNullOrEmpty( text ) || string.Equals( text, nameof( Severity.Unknown ), StringComparison.OrdinalIgnoreCase ) ) { return Severity.Unknown; }


        if ( string.Equals( text, nameof( Severity.High ), StringComparison.OrdinalIgnoreCase ) ) { return Severity.High; }


        if ( string.Equals( text, nameof( Severity.Medium ), StringComparison.OrdinalIgnoreCase ) ) { return Severity.Medium; }


        if ( string.Equals( text, nameof( Severity.Low ), StringComparison.OrdinalIgnoreCase ) ) { return Severity.Low; }


        return Severity.FromValue( text );
    }

    /// <summary>Writes a severity as a plain JSON string.</summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="value">The severity to write; <see cref="Severity.Unknown"/> writes as <c>"Unknown"</c>.</param>
    /// <param name="options">The serializer options.</param>
    public override void Write( Utf8JsonWriter writer, Severity value, JsonSerializerOptions options )
        {
        ArgumentNullException.ThrowIfNull( writer );
        ArgumentNullException.ThrowIfNull( value );
        writer.WriteStringValue( value.Value.Length == 0 ? nameof( Severity.Unknown ) : value.Value );
    }
}
