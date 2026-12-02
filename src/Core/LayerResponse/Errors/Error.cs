#region Usings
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
/// Argument values compare by their invariant text form — the text they render as — so <c>10</c>, <c>10L</c> and <c>"10"</c> are the
/// same argument, and a value read back from JSON (a <see cref="JsonElement"/>) matches the value that was written.
/// </summary>
[ SuppressMessage( "Naming", "CA1716:Identifiers should not match keywords",
                   Justification = "Error is the house name for the result error type (STYLE_GUIDE §6); C# consumers only." ) ]
public sealed record Error
{
    /// <summary>The "no error" value used by successful responses.</summary>
    public static readonly Error None = new( string.Empty, string.Empty, string.Empty, string.Empty, Severity.Unknown );


    /// <summary>Creates an error with the default <see cref="Type"/> (<c>General</c>).</summary>
    /// <param name="code">Stable error code, usually from <c>nameof(...)</c>.</param>
    /// <param name="messageAr">Arabic message for users.</param>
    /// <param name="message">English message for users.</param>
    /// <param name="severity">Severity. Default: <see cref="Severity.Medium"/>.</param>
    /// <param name="exception">The exception behind the error, if any. Never serialized.</param>
    /// <param name="additionalData">Extra values for logs. Never serialized. Default: empty.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/>, <paramref name="messageAr"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    public Error(
            string code,
            string messageAr,
            string message,
            Severity? severity = null,
            Exception? exception = null,
            IReadOnlyDictionary<string, object>? additionalData = null
        )
        : this( code, null, messageAr, message, severity, exception, additionalData ) { }

    /// <summary>Creates an error with an explicit <see cref="Type"/>.</summary>
    /// <param name="code">Stable error code, usually from <c>nameof(...)</c>.</param>
    /// <param name="type">Error category. Default: <c>General</c>.</param>
    /// <param name="messageAr">Arabic message for users.</param>
    /// <param name="message">English message for users.</param>
    /// <param name="severity">Severity. Default: <see cref="Severity.Medium"/>.</param>
    /// <param name="exception">The exception behind the error, if any. Never serialized.</param>
    /// <param name="additionalData">Extra values for logs. Never serialized. Default: empty.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/>, <paramref name="messageAr"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    [ JsonConstructor ]
    public Error(
            string code,
            string? type,
            string messageAr,
            string message,
            Severity? severity = null,
            Exception? exception = null,
            IReadOnlyDictionary<string, object>? additionalData = null
        )
    {
        ArgumentNullException.ThrowIfNull( code );
        ArgumentNullException.ThrowIfNull( messageAr );
        ArgumentNullException.ThrowIfNull( message );


        Code           = code;
        Type           = type ?? "General";
        MessageAR      = messageAr;
        Message        = message;
        Severity       = severity ?? Severity.Medium;
        Exception      = exception;
        AdditionalData = additionalData ?? new Dictionary<string, object>();
    }


    /// <summary>Stable error code, e.g. <c>NotFound</c>.</summary>
    public string Code { get; init; }

    /// <summary>Error category. Default: <c>General</c>.</summary>
    public string Type { get; init; }

    /// <summary>
    /// Arabic message. <b>Transitional:</b> <see cref="ErrorLocalizer"/> uses it as the <c>ar</c> text when no resource has one. It is
    /// removed once every error catalog ships its own <c>.resx</c> files.
    /// </summary>
    public string MessageAR { get; init; }

    /// <summary>
    /// English message for developers and logs; also the last fallback for users. May hold named placeholders such as
    /// <c>{Field}</c>, filled from <see cref="Arguments"/>.
    /// </summary>
    public string Message { get; init; }

    /// <summary>
    /// Values for the named placeholders in the message, e.g. <c>Field</c> → <c>"Email"</c>. Serialized, so a client that translates
    /// codes itself can fill them too — put only values that are safe to show the caller. <see langword="null"/> when not set.
    /// </summary>
    [ JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull ) ]
    public IReadOnlyDictionary<string, object?>? Arguments { get; init; }

    /// <summary>
    /// The message for users in the request's language. Set by the API edge (<see cref="IErrorLocalizer"/>); <see langword="null"/>
    /// inside the application.
    /// </summary>
    [ JsonIgnore( Condition = JsonIgnoreCondition.WhenWritingNull ) ]
    public LocalizedMessage? LocalizedMessage { get; init; }

    /// <summary>How serious the error is.</summary>
    public Severity Severity { get; init; }

    /// <summary>The exception behind the error, for logs. Never serialized (STYLE_GUIDE §6).</summary>
    [ JsonIgnore ]
    public Exception? Exception { get; init; }

    /// <summary>Extra values for logs. Never serialized. Empty when not set.</summary>
    [ JsonIgnore ]
    public IReadOnlyDictionary<string, object> AdditionalData { get; init; }


    /// <summary>Creates the generic "unknown error" with fixed bilingual text, keeping the exception for logs.</summary>
    /// <param name="exception">The exception that was caught.</param>
    /// <param name="additionalData">Extra values for logs, if any.</param>
    /// <returns>An error with code <c>Unknown</c> and <see cref="Severity.Unknown"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static Error Unknown( Exception exception, IReadOnlyDictionary<string, object>? additionalData = null )
    {
        ArgumentNullException.ThrowIfNull( exception );


        return new( nameof( Unknown ), null, "حدث خطأ غير معروف", "An unknown error occurred", Severity.Unknown, exception, additionalData );
    }


    /// <summary>Whether <paramref name="other"/> is the same error: same <see cref="Code"/>, <see cref="Type"/> and <see cref="Arguments"/>.</summary>
    /// <param name="other">The error to compare with.</param>
    /// <returns><see langword="true"/> when code, type and arguments match.</returns>
    public bool Equals( Error? other )
        => other is not null
           && Code == other.Code
           && Type == other.Type
           && ArgumentsEqual( Arguments, other.Arguments );

    /// <summary>The hash of <see cref="Code"/>, <see cref="Type"/> and <see cref="Arguments"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add( Code );
        hash.Add( Type );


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


    /// The invariant text form of an argument value: what it renders as, whichever type carries it.
    /// A JSON round-trip turns values into <see cref="JsonElement"/>s, so both sides go through here.
    private static string? Normalize( object? value ) => value switch
    {
        null                                              => null,
        string text                                       => text,
        bool flag                                         => flag ? "true" : "false",
        JsonElement { ValueKind: JsonValueKind.String } e => e.GetString(),
        JsonElement e                                     => e.GetRawText(),
        IFormattable formattable                          => formattable.ToString( null, CultureInfo.InvariantCulture ),
        _                                                 => value.ToString()
    };

    /// <summary>Splits the error into its parts.</summary>
    /// <param name="code">Receives <see cref="Code"/>.</param>
    /// <param name="messageAR">Receives <see cref="MessageAR"/>.</param>
    /// <param name="message">Receives <see cref="Message"/>.</param>
    /// <param name="severity">Receives <see cref="Severity"/>.</param>
    /// <param name="exception">Receives <see cref="Exception"/>.</param>
    /// <param name="additionalData">Receives <see cref="AdditionalData"/>.</param>
    public void Deconstruct(
            out string code,
            out string messageAR,
            out string message,
            out Severity severity,
            out Exception? exception,
            out IReadOnlyDictionary<string, object> additionalData
        )
    {
        code           = Code;
        messageAR      = MessageAR;
        message        = Message;
        severity       = Severity;
        exception      = Exception;
        additionalData = AdditionalData;
    }
}
