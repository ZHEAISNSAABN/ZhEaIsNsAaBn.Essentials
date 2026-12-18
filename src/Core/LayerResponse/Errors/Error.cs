#region Usings
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// A coded error carried by <see cref="LayerResponse"/>. <see cref="Code"/> is the stable key clients read; <see cref="Message"/> is
/// English for developers and logs. Text for users comes from <see cref="LocalizedMessage"/>, which the API edge fills in the request's
/// language (<see cref="IErrorLocalizer"/>). <see cref="Exception"/> and <see cref="AdditionalData"/> are kept for logs only.
/// Two errors are equal when <see cref="Code"/>, <see cref="Type"/> and <see cref="Arguments"/> match; message text, severity,
/// localization, exception and additional data do not take part, so a localized or round-tripped copy still equals the original.
/// Argument values compare by their invariant text form - the text they render as - so <c>10</c>, <c>10L</c> and <c>"10"</c> are the
/// same argument, and a value read back from JSON (a <see cref="JsonElement"/>) matches the value that was written.
/// </summary>
/// <remarks>
/// Clients branch on <see cref="Code"/>, never on message text. <see cref="Message"/> is serialized, so it must never
/// carry secrets or internal detail; text written for users belongs in <see cref="LocalizedMessage"/>, filled by the
/// API edge through <see cref="IErrorLocalizer"/>. User texts live in message sources (resources keyed by
/// <see cref="Code"/>), not on the error itself.
/// </remarks>
/// <example>
/// <code>
/// var error = new Error( "OrderNotFound", "Order {OrderId} was not found." )
/// {
///     Arguments = new Dictionary&lt;string, object?&gt; { [ "OrderId" ] = 42 }
/// };
/// LayerResponse&lt;Order&gt; response = error;
/// </code>
/// </example>
[ SuppressMessage( "Naming", "CA1716:Identifiers should not match keywords",
                   Justification = "Error is the house name for the result error type (STYLE_GUIDE section 6); C# consumers only." ) ]
public sealed record Error
{
    private static readonly IReadOnlyDictionary<string, object> EmptyData =
        new ReadOnlyDictionary<string, object>( new Dictionary<string, object>( StringComparer.Ordinal ) );

    private readonly string _code = string.Empty;
    private readonly IReadOnlyDictionary<string, object?>? _arguments;
    private readonly IReadOnlyDictionary<string, object?>? _details;
    private readonly IReadOnlyDictionary<string, object> _additionalData = EmptyData;


    /// <summary>The "no error" value used by successful responses. The only error with an empty <see cref="Code"/>.</summary>
    public static readonly Error None = new( string.Empty, string.Empty, string.Empty, Severity.Unknown );


    /// <summary>Creates an error with the default <see cref="Type"/> (<c>General</c>).</summary>
    /// <param name="code">Stable error code, usually from <c>nameof(...)</c>.</param>
    /// <param name="message">English message for developers and logs; also the last fallback for users. May hold named placeholders such as <c>{Field}</c>.</param>
    /// <param name="severity">Severity. Default: <see cref="Severity.Medium"/>.</param>
    /// <param name="exception">The exception behind the error, if any. Never serialized.</param>
    /// <param name="additionalData">Extra values for logs. Never serialized. Default: empty. Copied: later changes to the caller's dictionary do not reach the error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or whitespace: clients branch on the code, and only <see cref="None"/> has none.</exception>
    public Error(
            string code,
            string message,
            Severity? severity = null,
            Exception? exception = null,
            IReadOnlyDictionary<string, object>? additionalData = null
        )
        : this( code, type: null, message, severity, exception, additionalData ) { }

    /// <summary>Creates an error with an explicit <see cref="Type"/>.</summary>
    /// <param name="code">Stable error code, usually from <c>nameof(...)</c>.</param>
    /// <param name="type">Error category. Default: <c>General</c>.</param>
    /// <param name="message">English message for developers and logs; also the last fallback for users. May hold named placeholders such as <c>{Field}</c>.</param>
    /// <param name="severity">Severity. Default: <see cref="Severity.Medium"/>.</param>
    /// <param name="exception">The exception behind the error, if any. Never serialized.</param>
    /// <param name="additionalData">Extra values for logs. Never serialized. Default: empty. Copied: later changes to the caller's dictionary do not reach the error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or whitespace (the all-empty shape of <see cref="None"/> read back from JSON is the one exception).</exception>
    [ JsonConstructor ]
    public Error(
            string code,
            string? type,
            string message,
            Severity? severity = null,
            Exception? exception = null,
            IReadOnlyDictionary<string, object>? additionalData = null
        )
    {
        ArgumentNullException.ThrowIfNull( code );
        ArgumentNullException.ThrowIfNull( message );


        // Only None has no code. Its JSON shape (empty code, type and messages) reads back
        // as None; any other empty or whitespace code is a caller bug clients cannot branch on.
        var isNoneShape = code.Length == 0 && type is "" && message.Length == 0;
        if ( !isNoneShape && string.IsNullOrWhiteSpace( code ) )
        {
            throw new ArgumentException( "An error code must not be empty or whitespace; only Error.None has no code.", nameof( code ) );
        }


        _code           = code;
        Type            = type ?? "General";
        Message         = message;
        Severity        = severity ?? Severity.Medium;
        Exception       = exception;
        _additionalData = Snapshot( additionalData );
    }


    /// <summary>Stable error code, e.g. <c>NotFound</c>. Empty only on <see cref="None"/>.</summary>
    /// <exception cref="ArgumentException">The value is empty or whitespace.</exception>
    [ SuppressMessage( "Usage", "MA0015:Specify the parameter name in ArgumentException",
                       Justification = "An init setter has no named parameter; nameof(Code) names the property being initialized so callers see which member rejected the value." ) ]
    public string Code
    {
        get => _code;
        init
        {
            ArgumentNullException.ThrowIfNull( value );


            if ( string.IsNullOrWhiteSpace( value ) )
            {
                throw new ArgumentException( "An error code must not be empty or whitespace; only Error.None has no code.", nameof( Code ) );
            }


            _code = value;
        }
    }

    /// <summary>Error category. Default: <c>General</c>.</summary>
    public string Type { get; init; }

    /// <summary>
    /// English message for developers and logs; also the last fallback for users. May hold named placeholders such as
    /// <c>{Field}</c>, filled from <see cref="Arguments"/>. Serialized with the error, so it must never carry secrets or
    /// internal detail a caller should not see - text written for users belongs in <see cref="LocalizedMessage"/>, which
    /// the API edge fills in the request's language.
    /// </summary>
    public string Message { get; init; }

    /// <summary>
    /// Values for the named placeholders in the message, e.g. <c>Field</c> -&gt; <c>"Email"</c>. Serialized, so a client that translates
    /// codes itself can fill them too - put only values that are safe to show the caller. <see langword="null"/> when not set.
    /// The error owns a copy: later changes to the caller's dictionary do not reach it, so its hash never moves.
    /// </summary>
    [ JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull ) ]
    public IReadOnlyDictionary<string, object?>? Arguments
    {
        get => _arguments;
        init => _arguments = value is null ? null : SnapshotArguments( value );
    }

    /// <summary>
    /// The message for users in the request's language. Set by the API edge (<see cref="IErrorLocalizer"/>); <see langword="null"/>
    /// inside the application.
    /// </summary>
    [ JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull ) ]
    public LocalizedMessage? LocalizedMessage { get; init; }

    /// <summary>
    /// Machine-readable details for the caller, e.g. <c>rule</c> -&gt; <c>"destination_allowlist"</c>: serialized inside the
    /// error entry as <c>details</c>, so put only values that are safe to show the caller. Unlike <see cref="Arguments"/>
    /// these fill no message placeholders, and unlike <see cref="AdditionalData"/> (logs only, never serialized) they are
    /// part of the wire contract. <see langword="null"/> when not set; the error owns a copy. Not part of equality.
    /// </summary>
    [ JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull ) ]
    public IReadOnlyDictionary<string, object?>? Details
    {
        get => _details;
        init => _details = value is null ? null : SnapshotArguments( value );
    }

    /// <summary>How serious the error is.</summary>
    public Severity Severity { get; init; }

    /// <summary>The exception behind the error, for logs. Never serialized (STYLE_GUIDE section 6).</summary>
    [ JsonIgnore ]
    public Exception? Exception { get; init; }

    /// <summary>Extra values for logs. Never serialized. Empty when not set. The error owns a copy.</summary>
    [ JsonIgnore ]
    public IReadOnlyDictionary<string, object> AdditionalData
    {
        get => _additionalData;
        init => _additionalData = Snapshot( value );
    }


    /// <summary>Creates the generic "unknown error", keeping the exception for logs. Its user text localizes from the built-in resources.</summary>
    /// <param name="exception">The exception that was caught.</param>
    /// <param name="additionalData">Extra values for logs, if any.</param>
    /// <returns>An error with code <c>Unknown</c> and <see cref="Severity.Unknown"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static Error Unknown( Exception exception, IReadOnlyDictionary<string, object>? additionalData = null )
    {
        ArgumentNullException.ThrowIfNull( exception );


        return new( nameof( Unknown ), type: null, "An unknown error occurred.", Severity.Unknown, exception, additionalData );
    }


    /// <summary>Whether <paramref name="other"/> is the same error: same <see cref="Code"/>, <see cref="Type"/> and <see cref="Arguments"/>.</summary>
    /// <param name="other">The error to compare with.</param>
    /// <returns><see langword="true"/> when code, type and arguments match.</returns>
    public bool Equals( Error? other )
        => other is not null
           && string.Equals( Code, other.Code, StringComparison.Ordinal )
           && string.Equals( Type, other.Type, StringComparison.Ordinal )
           && ArgumentsEqual( Arguments, other.Arguments );

    /// <summary>The hash of <see cref="Code"/>, <see cref="Type"/> and <see cref="Arguments"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add( Code, StringComparer.Ordinal );
        hash.Add( Type, StringComparer.Ordinal );


        if ( Arguments is { Count: > 0 } )
        {
            // Order-insensitive: XOR of per-entry hashes, so entry order does not matter.
            var argumentsHash = 0;


            foreach ( var ( key, value ) in Arguments ) { argumentsHash ^= HashCode.Combine( key, Normalize( value ) ); }


            hash.Add( argumentsHash );
        }


        return hash.ToHashCode();
    }


    private static bool ArgumentsEqual( IReadOnlyDictionary<string, object?>? left, IReadOnlyDictionary<string, object?>? right )
    {
        if ( ReferenceEquals( left, right ) ) { return true; }


        // No arguments and an empty set of arguments mean the same thing.
        if ( left is null || right is null ) { return ( left is null || left.Count == 0 ) && ( right is null || right.Count == 0 ); }


        if ( left.Count != right.Count ) { return false; }


        foreach ( var ( key, value ) in left )
        {
            if ( !right.TryGetValue( key, out var other ) || !string.Equals( Normalize( value ), Normalize( other ), StringComparison.Ordinal ) ) { return false; }
        }


        return true;
    }


    /// <summary>A read-only copy of the caller's dictionary: the error owns its values, so its hash cannot move after creation.</summary>
    private static IReadOnlyDictionary<string, object> Snapshot( IReadOnlyDictionary<string, object>? source )
        => source is null || source.Count == 0
               ? EmptyData
               : new ReadOnlyDictionary<string, object>( new Dictionary<string, object>( source, StringComparer.Ordinal ) );

    private static ReadOnlyDictionary<string, object?> SnapshotArguments( IReadOnlyDictionary<string, object?> source )
        => new ReadOnlyDictionary<string, object?>( new Dictionary<string, object?>( source, StringComparer.Ordinal ) );


    /// <summary>
    /// The invariant text form of an argument value: what it renders as, whichever type carries it.
    /// A JSON round-trip turns values into <see cref="JsonElement"/>s, so both sides go through here.
    /// </summary>
    private static string? Normalize( object? value ) => value switch
    {
        null                                              => null,
        string text                                       => text,
        bool flag                                         => flag ? "true" : "false",
        JsonElement { ValueKind: JsonValueKind.String } e => e.GetString(),
        JsonElement e                                     => e.GetRawText(),
        IFormattable formattable                          => formattable.ToString( format: null, CultureInfo.InvariantCulture ),
        _                                                 => value.ToString(),
    };

    /// <summary>Splits the error into its parts.</summary>
    /// <param name="code">Receives <see cref="Code"/>.</param>
    /// <param name="message">Receives <see cref="Message"/>.</param>
    /// <param name="severity">Receives <see cref="Severity"/>.</param>
    /// <param name="exception">Receives <see cref="Exception"/>.</param>
    /// <param name="additionalData">Receives <see cref="AdditionalData"/>.</param>
    public void Deconstruct(
            out string code,
            out string message,
            out Severity severity,
            out Exception? exception,
            out IReadOnlyDictionary<string, object> additionalData
        )
    {
        code           = Code;
        message        = Message;
        severity       = Severity;
        exception      = Exception;
        additionalData = AdditionalData;
    }
}
