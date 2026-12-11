using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.Utilities.Tests;

/// Lookup order: wanted culture -> its parents (app sources in order, then built-in CommonErrors resources) -> neutral source -> Message.
[ TestFixture ]
public class ErrorLocalizerTests
{
    private static readonly Error _notFound = new( "NotFound", "The item was not found" );


    [ Test ]
    public void Localize_NoSourcesArabic_UsesBuiltInCommonErrorsText()
    {
        var localizer = new ErrorLocalizer( [] );


        var result = localizer.Localize( _notFound, Culture( "ar" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "ar", "العنصر المطلوب غير موجود." ) ) );
    }

    [ Test ]
    public void Localize_NoSourcesFrench_UsesBuiltInCommonErrorsText()
    {
        var localizer = new ErrorLocalizer( [] );


        var result = localizer.Localize( _notFound, Culture( "fr" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "fr", "L'élément demandé est introuvable." ) ) );
    }

    [ Test ]
    public void Localize_UnknownCodeFrench_FallsBackToEnglishMessage()
    {
        var localizer = new ErrorLocalizer( [] );
        var error     = new Error( "CustomMissing", "Custom message" );


        var result = localizer.Localize( error, Culture( "fr" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "en", "Custom message" ) ) );
    }

    [ Test ]
    public void Localize_SourceHasFrench_ReturnsFrench()
    {
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "NotFound", "fr", "Élément introuvable" ) ) ] );


        var result = localizer.Localize( _notFound, Culture( "fr" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "fr", "Élément introuvable" ) ) );
    }

    [ Test ]
    public void Localize_SourceHasArabic_WinsOverBuiltInText()
    {
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "NotFound", "ar", "لم يتم العثور على العنصر" ) ) ] );


        var result = localizer.Localize( _notFound, Culture( "ar" ) );


        Assert.That( result.Message, Is.EqualTo( "لم يتم العثور على العنصر" ) );
    }

    [ Test ]
    public void Localize_SpecificCulture_ReportsTheParentItMatched()
    {
        var localizer = new ErrorLocalizer( [] );


        var result = localizer.Localize( _notFound, Culture( "ar-EG" ) );


        Assert.That( result.Locale, Is.EqualTo( "ar" ) );
    }

    [ Test ]
    public void Localize_SpecificCultureInSource_ReportsTheSpecificCulture()
    {
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "NotFound", "fr-CA", "Introuvable (CA)" ), ( "NotFound", "fr", "Introuvable" ) ) ] );


        var result = localizer.Localize( _notFound, Culture( "fr-CA" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "fr-CA", "Introuvable (CA)" ) ) );
    }

    [ Test ]
    public void Localize_TwoSources_FirstWins()
    {
        var app       = new DictionarySource( ( "NotFound", "fr", "App" ) );
        var package   = new DictionarySource( ( "NotFound", "fr", "Package" ) );
        var localizer = new ErrorLocalizer( [ app, package ] );


        var result = localizer.Localize( _notFound, Culture( "fr" ) );


        Assert.That( result.Message, Is.EqualTo( "App" ) );
    }

    [ Test ]
    public void Localize_OnlyNeutralSourceText_UsesItBeforeMessage()
    {
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "CustomMissing", "", "Nothing here" ) ) ] );
        var error     = new Error( "CustomMissing", "Custom message" );


        var result = localizer.Localize( error, Culture( "fr" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "en", "Nothing here" ) ) );
    }

    [ Test ]
    public void Localize_RoundTrippedNumericArgument_FormatsWithCulture()
    {
        var error = new Error( "Ratio", "Ratio is {Ratio}" ) { Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Ratio" ] = 1.5 } };
        var copy  = JsonSerializer.Deserialize<Error>( JsonSerializer.Serialize( error ) );


        var result = new ErrorLocalizer( [] ).Localize( copy!, Culture( "de-DE" ) );


        Assert.That( result.Message, Is.EqualTo( "Ratio is 1,5" ) );
    }

    [ Test ]
    public void Localize_WithArguments_FillsKnownPlaceholdersOnly()
    {
        var error = new Error( "TooLong", "{Field} is longer than {Max} {Unit}" )
                        {
                            Arguments = new Dictionary<string, object?>( StringComparer.Ordinal ) { [ "Field" ] = "Email", [ "Max" ] = 10 },
                        };
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "TooLong", "ar", "{Field} أطول من {Max}" ) ) ] );


        var english = localizer.Localize( error, Culture( "en" ) );
        var arabic  = localizer.Localize( error, Culture( "ar" ) );


        Assert.Multiple( () =>
        {
            Assert.That( english.Message, Is.EqualTo( "Email is longer than 10 {Unit}" ) );
            Assert.That( arabic.Message, Is.EqualTo( "Email أطول من 10" ) );
        } );
    }

    [ Test ]
    public void Localize_NoArguments_LeavesPlaceholders()
    {
        var error     = new Error( "TooLong", "{Field} is too long" );
        var localizer = new ErrorLocalizer( [] );


        var result = localizer.Localize( error, Culture( "en" ) );


        Assert.That( result.Message, Is.EqualTo( "{Field} is too long" ) );
    }

    [ Test ]
    [ SuppressMessage( "Globalization", "CA1304:Specify CultureInfo", Justification = "The test checks the overload without a culture falls back to CurrentUICulture." ) ]
    [ SuppressMessage( "Globalization", "MA0011:Use an overload of 'Localize' that has a 'System.Globalization.CultureInfo' parameter", Justification = "The test pins the culture-less overload's CurrentUICulture fallback; passing a culture would test the other overload." ) ]
    public void Localize_NoCulture_UsesCurrentUICulture()
    {
        var localizer = new ErrorLocalizer( [] );
        var previous  = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = Culture( "ar" );


            var result = localizer.Localize( _notFound );


            Assert.That( result.Locale, Is.EqualTo( "ar" ) );
        }
        finally { CultureInfo.CurrentUICulture = previous; }
    }

    [ Test ]
    public void Serialize_WithoutLocalizedMessageOrArguments_OmitsThem()
    {
        var json = JsonSerializer.Serialize( _notFound );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Not.Contain( nameof( Error.LocalizedMessage ) ) );
            Assert.That( json, Does.Not.Contain( nameof( Error.Arguments ) ) );
            Assert.That( json, Does.Not.Contain( "MessageAR" ) );
        } );
    }

    [ Test ]
    public void Serialize_WithLocalizedMessage_WritesLocaleAndMessage()
    {
        var error = _notFound with { LocalizedMessage = new LocalizedMessage( "fr", "Introuvable" ) };


        var json = JsonSerializer.Serialize( error );


        Assert.That( json, Does.Contain( "\"LocalizedMessage\":{\"Locale\":\"fr\",\"Message\":\"Introuvable\"}" ) );
    }


    private static CultureInfo Culture( string name ) => CultureInfo.GetCultureInfo( name );


    /// Messages keyed by (code, exact culture name); "" = neutral.
    private sealed class DictionarySource : IErrorMessageSource
    {
        private readonly Dictionary<(string Code, string Culture), string> _messages;


        public DictionarySource( params (string Code, string Culture, string Message)[] messages )
            => _messages = messages.ToDictionary( m => ( m.Code, m.Culture ), m => m.Message );


        public string? Find( string code, CultureInfo culture ) => _messages.GetValueOrDefault( ( code, culture.Name ) );
    }
}
