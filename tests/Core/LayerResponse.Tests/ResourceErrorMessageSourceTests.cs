#region Usings
using System.Globalization;
using System.Resources;
using NUnit.Framework;
#endregion

namespace ZhEaIsNsAaBn.Utilities.Tests;

/// The production localization path: exact-culture resource sets, no parent walk and no neutral
/// fallback inside the source (ErrorLocalizer owns the fallback chain).
[ TestFixture ]
public class ResourceErrorMessageSourceTests
{
    private static readonly ResourceManager _resources =
        new( "ZhEaIsNsAaBn.Utilities.Tests.TestErrors", typeof( ResourceErrorMessageSourceTests ).Assembly );


    [ Test ]
    public void Find_Arabic_ReturnsSatelliteText()
    {
        var source = new ResourceErrorMessageSource( _resources );


        var text = source.Find( "NotFound", Culture( "ar" ) );


        Assert.That( text, Is.EqualTo( "العنصر غير موجود (مورد)." ) );
    }

    [ Test ]
    public void Find_InvariantCulture_ReturnsNeutralText()
    {
        var source = new ResourceErrorMessageSource( _resources );


        var text = source.Find( "NotFound", CultureInfo.InvariantCulture );


        Assert.That( text, Is.EqualTo( "The item was not found (resource)." ) );
    }

    [ Test ]
    public void Find_CultureWithoutSatellite_ReturnsNullNotNeutralText()
    {
        var source = new ResourceErrorMessageSource( _resources );


        // tryParents: false - a missing satellite yields null, never the neutral (English)
        // text, so English can never be labelled with the requested locale.
        Assert.Multiple( () =>
        {
            Assert.That( source.Find( "NotFound", Culture( "fr" ) ),    Is.Null );
            Assert.That( source.Find( "NotFound", Culture( "en" ) ),    Is.Null );
            Assert.That( source.Find( "NotFound", Culture( "ar-EG" ) ), Is.Null );
        } );
    }

    [ Test ]
    public void Find_MissingCode_ReturnsNull()
    {
        var source = new ResourceErrorMessageSource( _resources );


        Assert.That( source.Find( "NoSuchCode", Culture( "ar" ) ), Is.Null );
    }

    [ Test ]
    public void Find_NullArguments_ThrowArgumentNull()
    {
        var source = new ResourceErrorMessageSource( _resources );


        Assert.Multiple( () =>
        {
            Assert.Throws<ArgumentNullException>( () => source.Find( null!, Culture( "ar" ) ) );
            Assert.Throws<ArgumentNullException>( () => source.Find( "NotFound", null! ) );
        } );
    }

    [ Test ]
    public void Constructor_NullResourceManager_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => new ResourceErrorMessageSource( null! ) );

    [ Test ]
    public void Localize_ThroughResourceSource_UnsupportedCultureFallsBackToEnglishWithEnglishLocale()
    {
        var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( _resources ) ] );
        var error     = new Error( "NotFound", "The item was not found" );


        var result = localizer.Localize( error, Culture( "ja" ) );


        // No Japanese satellite and no built-in Japanese text: the neutral resource text answers,
        // labelled "en" - English text is never reported under the requested locale.
        Assert.That( result, Is.EqualTo( new LocalizedMessage( "en", "The item was not found (resource)." ) ) );
    }

    [ Test ]
    public void Localize_ThroughResourceSource_AppArabicWinsOverBuiltInText()
    {
        var localizer = new ErrorLocalizer( [ new ResourceErrorMessageSource( _resources ) ] );
        var error     = new Error( "NotFound", "The item was not found" );


        var result = localizer.Localize( error, Culture( "ar-EG" ) );


        Assert.That( result, Is.EqualTo( new LocalizedMessage( "ar", "العنصر غير موجود (مورد)." ) ) );
    }


    private static CultureInfo Culture( string name ) => new( name );
}
