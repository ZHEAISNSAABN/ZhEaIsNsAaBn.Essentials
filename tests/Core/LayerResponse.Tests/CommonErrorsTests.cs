#region Usings
using System.Globalization;
using System.Text.Json;
using NUnit.Framework;
#endregion

namespace ZhEaIsNsAaBn.Utilities.Tests;

/// The lean CommonErrors catalog: eight stable codes, built-in texts in six languages, app sources override.
[ TestFixture ]
public class CommonErrorsTests
{
    [ Test ]
    public void Catalog_HasEightErrorsWithStableCodesAndTypes()
        => Assert.Multiple( () =>
        {
            Assert.That( CommonErrors.NotFound.Code,                 Is.EqualTo( "NotFound" ) );
            Assert.That( CommonErrors.NotFound.Type,                 Is.EqualTo( "General" ) );
            Assert.That( CommonErrors.OperationHasBeenCanceled.Code, Is.EqualTo( "OperationHasBeenCanceled" ) );
            Assert.That( CommonErrors.Undocumented.Code,             Is.EqualTo( "Undocumented" ) );
            Assert.That( CommonErrors.ValidationFailed.Type,         Is.EqualTo( "Validation" ) );
            Assert.That( CommonErrors.Unauthorized.Type,             Is.EqualTo( "Security" ) );
            Assert.That( CommonErrors.Forbidden.Type,                Is.EqualTo( "Security" ) );
            Assert.That( CommonErrors.Conflict.Type,                 Is.EqualTo( "Conflict" ) );
            Assert.That( CommonErrors.Unavailable.Type,              Is.EqualTo( "Availability" ) );
        } );

    [ Test ]
    public void Localize_BuiltInLanguages_ReturnsResourceText()
    {
        var localizer = new ErrorLocalizer( [] );


        Assert.Multiple( () =>
        {
            Assert.That( localizer.Localize( CommonErrors.NotFound, Culture( "de" ) ),         Is.EqualTo( new LocalizedMessage( "de", "Das angeforderte Element wurde nicht gefunden." ) ) );
            Assert.That( localizer.Localize( CommonErrors.ValidationFailed, Culture( "es" ) ), Is.EqualTo( new LocalizedMessage( "es", "La validación falló." ) ) );
            Assert.That( localizer.Localize( CommonErrors.Unauthorized, Culture( "fr" ) ),     Is.EqualTo( new LocalizedMessage( "fr", "Une authentification est requise." ) ) );
            Assert.That( localizer.Localize( CommonErrors.Unavailable, Culture( "pt" ) ),      Is.EqualTo( new LocalizedMessage( "pt", "O serviço está temporariamente indisponível." ) ) );
            Assert.That( localizer.Localize( CommonErrors.Conflict, Culture( "ar" ) ),         Is.EqualTo( new LocalizedMessage( "ar", "حدث تعارض مع الحالة الحالية." ) ) );
        } );
    }

    [ Test ]
    public void Localize_SpecificCultures_FallBackToNeutralLanguage()
    {
        var localizer = new ErrorLocalizer( [] );


        Assert.Multiple( () =>
        {
            Assert.That( localizer.Localize( CommonErrors.NotFound, Culture( "pt-BR" ) ).Locale, Is.EqualTo( "pt" ) );
            Assert.That( localizer.Localize( CommonErrors.NotFound, Culture( "fr-CA" ) ).Locale, Is.EqualTo( "fr" ) );
            Assert.That( localizer.Localize( CommonErrors.NotFound, Culture( "de-AT" ) ).Locale, Is.EqualTo( "de" ) );
            Assert.That( localizer.Localize( CommonErrors.NotFound, Culture( "ar-EG" ) ).Locale, Is.EqualTo( "ar" ) );
        } );
    }

    [ Test ]
    public void Localize_UnsupportedCulture_FallsBackToEnglish()
    {
        var localizer = new ErrorLocalizer( [] );


        var result = localizer.Localize( CommonErrors.Forbidden, Culture( "ja" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "en", "This action is not allowed." ) ) );
    }

    [ Test ]
    public void Localize_AppSource_WinsOverBuiltInText()
    {
        var localizer = new ErrorLocalizer( [ new DictionarySource( ( "NotFound", "fr", "App French" ) ) ] );


        var result = localizer.Localize( CommonErrors.NotFound, Culture( "fr" ) );


        Assert.That( result.Message, Is.EqualTo( "App French" ) );
    }

    [ Test ]
    public void Localize_UnknownError_UsesBuiltInText()
    {
        var localizer = new ErrorLocalizer( [] );
        var error     = Error.Unknown( new InvalidOperationException( "boom" ) );


        var result = localizer.Localize( error, Culture( "ar" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "ar", "حدث خطأ غير معروف." ) ) );
    }

    [ Test ]
    public void Serialize_CommonError_HasNoMessageAR()
    {
        var json = JsonSerializer.Serialize( CommonErrors.ValidationFailed );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Contain( "\"Code\":\"ValidationFailed\"" ) );
            Assert.That( json, Does.Not.Contain( "MessageAR" ) );
        } );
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
