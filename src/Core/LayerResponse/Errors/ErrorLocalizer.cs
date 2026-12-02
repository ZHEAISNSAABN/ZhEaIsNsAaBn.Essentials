#region Usings
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The default <see cref="IErrorLocalizer"/>. For each culture from the wanted one up to its neutral parent (<c>ar-EG</c> ->
/// <c>ar</c>) it asks every <see cref="IErrorMessageSource"/> in order (the app's first, so apps can override package texts); then the
/// sources' neutral (English) text; then <see cref="Error.Message"/>. Named placeholders (<c>{Field}</c>) are filled from
/// <see cref="Error.Arguments"/>, formatted for the wanted culture; unknown ones stay as written.
/// </summary>
/// <remarks>
/// <b>Transitional:</b> while error catalogs still carry <see cref="Error.MessageAR"/>, it is used as the <c>ar</c> text when no source
/// has one.
/// </remarks>
public sealed partial class ErrorLocalizer : IErrorLocalizer
{
    /// <summary>The language of neutral resources and of <see cref="Error.Message"/>.</summary>
    public const string NeutralLocale = "en";

    private const string ArabicLocale = "ar";

    private readonly IErrorMessageSource[] _sources;


    /// <summary>Creates the localizer.</summary>
    /// <param name="sources">The message sources, highest priority first. May be empty.</param>
    /// <exception cref="ArgumentNullException"><paramref name="sources"/> is <see langword="null"/>.</exception>
    public ErrorLocalizer( IEnumerable<IErrorMessageSource> sources )
    {
        ArgumentNullException.ThrowIfNull( sources );

        _sources = [ ..sources ];
    }


    /// <inheritdoc />
    public LocalizedMessage Localize( Error layerError ) => Localize( layerError, CultureInfo.CurrentUICulture );

    /// <inheritdoc />
    public LocalizedMessage Localize( Error layerError, CultureInfo culture )
    {
        ArgumentNullException.ThrowIfNull( layerError );
        ArgumentNullException.ThrowIfNull( culture );

        for ( var current = culture; !Equals( current, CultureInfo.InvariantCulture ); current = current.Parent )
        {
            if ( Find( layerError.Code, current ) is { } template ) { return new LocalizedMessage( current.Name, Fill( template, layerError.Arguments, culture ) ); }


            if ( string.Equals( current.Name, ArabicLocale, StringComparison.OrdinalIgnoreCase ) && !string.IsNullOrEmpty( layerError.MessageAR ) )
            {
                return new LocalizedMessage( ArabicLocale, Fill( layerError.MessageAR, layerError.Arguments, culture ) );
            }
        }


        var neutral = Find( layerError.Code, CultureInfo.InvariantCulture ) ?? layerError.Message;


        return new LocalizedMessage( NeutralLocale, Fill( neutral, layerError.Arguments, culture ) );
    }


    private string? Find( string code, CultureInfo culture )
    {
        if ( string.IsNullOrEmpty( code ) ) { return null; }


        foreach ( var source in _sources )
        {
            if ( source.Find( code, culture ) is { Length: > 0 } message ) { return message; }
        }


        return null;
    }

    private static string Fill( string template, IReadOnlyDictionary<string, object?>? arguments, CultureInfo culture )
    {
        if ( arguments is not { Count: > 0 } ) { return template; }


        return Placeholder().Replace( template, match => arguments.TryGetValue( match.Groups[ 1 ].Value, out var value ) ? Format( value, culture ) : match.Value );
    }

    private static string Format( object? value, CultureInfo culture )
        => value switch
               {
                   null              => string.Empty,
                   // A value read back from JSON arrives as a JsonElement, which is not IFormattable;
                   // unwrap it so numbers still get the wanted culture's formatting.
                   JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? string.Empty,
                   JsonElement { ValueKind: JsonValueKind.Number } e => e.TryGetDecimal( out var number ) ? number.ToString( null, culture ) : e.GetRawText(),
                   JsonElement { ValueKind: JsonValueKind.True }     => true.ToString(),
                   JsonElement { ValueKind: JsonValueKind.False }    => false.ToString(),
                   JsonElement e                                     => e.GetRawText(),
                   IFormattable text                                 => text.ToString( null, culture ),
                   _                                                 => value.ToString() ?? string.Empty
               };


    [ GeneratedRegex( @"\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant ) ]
    private static partial Regex Placeholder();
}
