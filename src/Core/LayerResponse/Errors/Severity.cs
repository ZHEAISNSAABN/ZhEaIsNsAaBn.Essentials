#region Usings
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>How serious an <see cref="Error"/> is. Compared by <see cref="Value"/>.</summary>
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


    [ JsonConstructor ]
    private Severity( string value ) => Value = value;


    /// <summary>The severity name: <c>High</c>, <c>Medium</c>, <c>Low</c>, or empty for <see cref="Unknown"/>.</summary>
    public string Value { get; init; }


    /// <summary>Gets the severity name.</summary>
    /// <param name="value">Receives <see cref="Value"/>.</param>
    public void Deconstruct( out string value ) => value = Value;
}
