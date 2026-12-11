#region Usings
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;
using System.Text.Json;
using System.Text.RegularExpressions;
#endregion

namespace ZhEaIsNsAaBn.Utilities;

/// <summary>
/// The default <see cref="IErrorLocalizer"/>. For each culture from the wanted one up to its neutral parent (<c>ar-EG</c> ->
/// <c>ar</c>) it asks every app <see cref="IErrorMessageSource"/> in order, then the built-in <see cref="CommonErrors"/>
/// resources; then the sources' neutral (English) text; then <see cref="Error.Message"/>. Named placeholders
/// (<c>{Field}</c>) are filled from <see cref="Error.Arguments"/>, formatted for the wanted culture; unknown ones stay
/// as written.
/// </summary>
/// <remarks>
/// Built-in resources cover <see cref="CommonErrors"/> and <see cref="Error.Unknown(Exception, IReadOnlyDictionary{string, object})"/>
/// in English, Arabic, German, Spanish, French and Portuguese. App sources always win, so an app can reword any
/// built-in text or add its own codes and languages without forking the package.
/// </remarks>
/// <example>
/// <code>
/// var localizer = new ErrorLocalizer( [] );
/// var text = localizer.Localize( CommonErrors.NotFound, CultureInfo.GetCultureInfo( "ar" ) );
/// // text.Locale is "ar"; text.Message is the Arabic built-in text.
/// </code>
/// </example>
public sealed partial class ErrorLocalizer : IErrorLocalizer
{
    /// <summary>The language of neutral resources and of <see cref="Error.Message"/>.</summary>
    public const string NeutralLocale = "en";

    private static readonly ResourceErrorMessageSource _commonErrors =
        new ResourceErrorMessageSource( new ResourceManager( "ZhEaIsNsAaBn.Utilities.CommonErrors", typeof( CommonErrors ).Assembly ) );

    private readonly IErrorMessageSource[] _sources;


    /// <summary>Creates the localizer.</summary>
    /// <param name="sources">The app message sources, highest priority first. May be empty; built-in CommonErrors resources still apply.</param>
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


        return _commonErrors.Find( code, culture ) is { Length: > 0 } builtIn ? builtIn : null;
    }

    private static string Fill( string template, IReadOnlyDictionary<string, object?>? arguments, CultureInfo culture )
    {
        if ( arguments is not { Count: > 0 } ) { return template; }


        return Placeholder().Replace( template, match => arguments.TryGetValue( match.Groups[ "name" ].Value, out var value ) ? Format( value, culture ) : match.Value );
    }

    private static string Format( object? value, CultureInfo culture )
        => value switch
               {
                   null              => string.Empty,
                   // A value read back from JSON arrives as a JsonElement, which is not IFormattable;
                   // unwrap it so numbers still get the wanted culture's formatting.
                   JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? string.Empty,
                   JsonElement { ValueKind: JsonValueKind.Number } e => e.TryGetDecimal( out var number ) ? number.ToString( format: null, culture ) : e.GetRawText(),
                   JsonElement { ValueKind: JsonValueKind.True }     => true.ToString(),
                   JsonElement { ValueKind: JsonValueKind.False }    => false.ToString(),
                   JsonElement e                                     => e.GetRawText(),
                   IFormattable text                                 => text.ToString( format: null, culture ),
                   _                                                 => value.ToString() ?? string.Empty,
               };


    [ SuppressMessage( "Meziantou.Analyzer", "MA0190:Use partial property instead of partial method for GeneratedRegex",
        Justification = "GeneratedRegex partial properties are not available on the net8.0 target (CS0592/CS9248); revisit when net8.0 drops." ) ]
    [ GeneratedRegex( @"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000 ) ]
    private static partial Regex Placeholder();
}
