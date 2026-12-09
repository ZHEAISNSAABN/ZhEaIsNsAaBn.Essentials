#region Usings
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>How serious an <see cref="Error"/> is. Compared by <see cref="Value"/>.</summary>
/// <remarks>
/// JSON: a plain string, e.g. <c>"High"</c> - not <c>{"Value":"High"}</c> (the default for a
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

    /// <summary>Creates a severity from a raw value (converter and tests).</summary>
    /// <param name="value">The severity name.</param>
    /// <returns>The severity.</returns>
    internal static Severity FromValue( string value ) => new( value );


    /// <summary>The severity name: <c>High</c>, <c>Medium</c>, <c>Low</c>, or empty for <see cref="Unknown"/>.</summary>
    public string Value { get; }


    /// <summary>Gets the severity name.</summary>
    /// <param name="value">Receives <see cref="Value"/>.</param>
    public void Deconstruct( out string value ) => value = Value;


}
