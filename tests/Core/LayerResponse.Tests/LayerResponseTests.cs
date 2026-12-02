#region Usings
using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using NUnit.Framework;
#endregion

namespace ZhEaIsNsAaBn.Utilities.Tests;

[ TestFixture ]
public class LayerResponseTests
{
    [ Test ]
    public void Success_HasNoErrors_AndConvertsToErrorNone()
    {
        var response = LayerResponse.Success();


        Assert.Multiple( () =>
        {
            Assert.That( response.IsSuccess, Is.True );
            Assert.That( response.Errors,    Is.Empty );
            Assert.That( (Error)response,    Is.EqualTo( Error.None ) );
        } );
    }

    [ Test ]
    public void ImplicitFromError_IsFailureWithThatError()
    {
        LayerResponse response = CommonErrors.NotFound;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure, Is.True );
            Assert.That( response.Errors,    Is.EqualTo( new[] { CommonErrors.NotFound } ) );
        } );
    }

    [ Test ]
    public void Failure_WithEmptyList_Throws()
        => Assert.Throws<InvalidOperationException>( () => LayerResponse.Failure( [] ) );

    [ Test ]
    public void Failure_WithErrorNone_Throws()
        => Assert.Throws<InvalidOperationException>( () => LayerResponse.Failure( Error.None ) );

    [ Test ]
    public void Failure_WithErrorNoneInList_Throws()
        => Assert.Throws<InvalidOperationException>( () => LayerResponse.Failure( [ CommonErrors.NotFound, Error.None ] ) );

    [ Test ]
    public void Failure_CopiesTheErrorList_SoLaterChangesDoNotLeak()
    {
        List<Error> errors = [ CommonErrors.NotFound ];
        var response = LayerResponse.Failure( errors );


        errors.Clear();


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure,    Is.True );
            Assert.That( response.Errors.Count, Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void Failure_FromAnotherResponse_KeepsItsErrors()
    {
        var source   = LayerResponse.Failure( CommonErrors.NotFound );
        var response = LayerResponse<int>.Failure( source );


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure, Is.True );
            Assert.That( response.Errors,    Is.EqualTo( source.Errors ) );
            Assert.That( response.Errors,    Is.Not.SameAs( source.Errors ) );
        } );
    }

    [ Test ]
    public void Failure_FromSuccessfulResponse_Throws()
        => Assert.Throws<InvalidOperationException>( () => LayerResponse<int>.Failure( LayerResponse.Success() ) );

    [ Test ]
    public void Failure_WithNullError_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => LayerResponse.Failure( (Error)null! ) );

    [ Test ]
    public void Failure_WithNullList_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => LayerResponse.Failure( (IReadOnlyList<Error>)null! ) );

    [ Test ]
    public void Failure_WithNullEntry_ThrowsArgument()
    {
        List<Error> errors = [];
        errors.Add( null! );


        Assert.Throws<ArgumentException>( () => LayerResponse.Failure( errors ) );
    }

    [ Test ]
    public void Failure_FromNullResponse_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => LayerResponse<int>.Failure( (LayerResponse)null! ) );

    [ Test ]
    public void ToLayerResponse_WithNull_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => LayerResponse.ToLayerResponse<int>( null! ) );

    [ Test ]
    public void ToLayerResponse_CopiesSuccessAndFailure()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse.ToLayerResponse<int>( LayerResponse.Success() ).IsSuccess, Is.True );
            Assert.That( LayerResponse.ToLayerResponse<int>( LayerResponse.Failure( CommonErrors.NotFound ) ).Errors[ 0 ].Code, Is.EqualTo( "NotFound" ) );
        } );

    [ Test ]
    public void Failure_FromTypedResponse_KeepsErrors()
    {
        var source   = LayerResponse<string>.Failure( CommonErrors.NotFound );
        var response = LayerResponse<int>.Failure( source );


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure,       Is.True );
            Assert.That( response.Errors[ 0 ].Code, Is.EqualTo( "NotFound" ) );
        } );
    }

    [ Test ]
    public void Failure_FromNullTypedResponse_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => LayerResponse<int>.Failure( (LayerResponse<string>)null! ) );

    [ Test ]
    public void Generic_ToLayerResponse_CopiesSuccessAndFailure()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse<int>.ToLayerResponse<string>( LayerResponse.Success() ).IsSuccess, Is.True );
            Assert.That( LayerResponse<int>.ToLayerResponse<string>( LayerResponse.Failure( CommonErrors.NotFound ) ).IsFailure, Is.True );
            Assert.That( LayerResponse<int>.ToLayerResponse( LayerResponse.Success() ).IsSuccess, Is.True );
            Assert.That( LayerResponse<int>.ToLayerResponse( LayerResponse.Failure( CommonErrors.NotFound ) ).IsFailure, Is.True );
        } );

    [ Test ]
    public void Generic_ToLayerResponse_WithNull_ThrowsArgumentNull()
        => Assert.Multiple( () =>
        {
            Assert.Throws<ArgumentNullException>( () => LayerResponse<int>.ToLayerResponse<string>( null! ) );
            Assert.Throws<ArgumentNullException>( () => LayerResponse<int>.ToLayerResponse( null! ) );
        } );

    [ Test ]
    public void Generic_ImplicitFromError_IsFailureWithThatError()
    {
        LayerResponse<int> response = CommonErrors.NotFound;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure, Is.True );
            Assert.That( (Error)response,    Is.EqualTo( CommonErrors.NotFound ) );
            Assert.That( (Error)LayerResponse<int>.Success( 1 ), Is.EqualTo( Error.None ) );
        } );
    }

    [ Test ]
    public void Generic_ImplicitFromValue_IsSuccessWithResult()
    {
        LayerResponse<int> response = 42;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsSuccess, Is.True );
            Assert.That( response.Result,    Is.EqualTo( 42 ) );
        } );
    }

    [ Test ]
    public void Generic_ImplicitFromException_IsUnknownErrorKeepingException()
    {
        var exception = new InvalidOperationException( "boom" );


        LayerResponse<int> response = exception;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure,             Is.True );
            Assert.That( response.Errors[ 0 ].Code,      Is.EqualTo( nameof( Error.Unknown ) ) );
            Assert.That( response.Errors[ 0 ].Exception, Is.SameAs( exception ) );
        } );
    }

    [ Test ]
    public void TryGetResult_OnSuccess_ReturnsTrueAndValue()
    {
        var response = LayerResponse<int>.Success( 42 );


        var got = response.TryGetResult( out var value );


        Assert.Multiple( () =>
        {
            Assert.That( got,   Is.True );
            Assert.That( value, Is.EqualTo( 42 ) );
        } );
    }

    [ Test ]
    public void TryGetResult_OnFailure_ReturnsFalse()
    {
        var response = LayerResponse<int>.Failure( CommonErrors.NotFound );


        var got = response.TryGetResult( out _ );


        Assert.That( got, Is.False );
    }

    [ Test ]
    public void TryGetResult_OnFailureWithValue_ReturnsFalseButResultKeepsValue()
    {
        var response = LayerResponse<int>.Failure( CommonErrors.NotFound, 42 );


        var got = response.TryGetResult( out var value );


        Assert.Multiple( () =>
        {
            Assert.That( got,             Is.False );
            Assert.That( value,           Is.EqualTo( 42 ) );
            Assert.That( response.Result, Is.EqualTo( 42 ) );
        } );
    }

    [ Test ]
    public void Deconstruct_SplitsOutcomeValueAndErrors()
    {
        var ( isSuccess, result, errors ) = LayerResponse<int>.Failure( CommonErrors.NotFound, 7 );


        Assert.Multiple( () =>
        {
            Assert.That( isSuccess,    Is.False );
            Assert.That( result,       Is.EqualTo( 7 ) );
            Assert.That( errors.Count, Is.EqualTo( 1 ) );
        } );
    }

    [ TestCase( null, true ) ]
    [ TestCase( new int[ 0 ], true ) ]
    [ TestCase( new[] { 1 }, false ) ]
    public void IsFailureOrEmpty_OnSuccess_DependsOnResult( int[]? result, bool expected )
        => Assert.That( LayerResponse<int[]>.Success( result ).IsFailureOrEmpty, Is.EqualTo( expected ) );

    [ Test ]
    public void IsFailureOrEmpty_OnSuccessZeroOrFalse_IsFalse()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse<int>.Success( 0 ).IsFailureOrEmpty,           Is.False );
            Assert.That( LayerResponse<bool>.Success( false ).IsFailureOrEmpty,      Is.False );
            Assert.That( LayerResponse<Guid>.Success( Guid.Empty ).IsFailureOrEmpty, Is.False );
        } );

    [ Test ]
    public void IsFailureOrEmpty_OnSuccessEmptyString_IsTrue()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse<string>.Success( "" ).IsFailureOrEmpty,  Is.True );
            Assert.That( LayerResponse<string>.Success( "x" ).IsFailureOrEmpty, Is.False );
        } );

    [ Test ]
    public void IsFailureOrEmpty_OnSuccessEmptyHashSet_IsTrue()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse<HashSet<int>>.Success( [] ).IsFailureOrEmpty,    Is.True );
            Assert.That( LayerResponse<HashSet<int>>.Success( [ 1 ] ).IsFailureOrEmpty, Is.False );
        } );

    [ Test ]
    public void IsFailureOrEmpty_OnSuccessEmptyIterator_IsTrue()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse<IEnumerable<int>>.Success( Enumerable.Empty<int>().Where( x => x > 0 ) ).IsFailureOrEmpty, Is.True );
            Assert.That( LayerResponse<IEnumerable<int>>.Success( Enumerable.Range( 1, 1 ).Where( x => x > 0 ) ).IsFailureOrEmpty,           Is.False );
        } );

    [ Test ]
    public void IsFailureOrEmpty_OnSuccessNull_IsTrue()
        => Assert.That( LayerResponse<int?>.Success( null ).IsFailureOrEmpty, Is.True );

    [ Test ]
    public void IsFailureOrEmpty_OnFailure_IsTrue()
        => Assert.That( LayerResponse<int>.Failure( CommonErrors.NotFound, 5 ).IsFailureOrEmpty, Is.True );

    [ Test ]
    public void Error_WithNullCode_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => new Error( null!, "رسالة", "Message" ) );

    [ Test ]
    public void Error_WithNullMessage_ThrowsArgumentNull()
        => Assert.Multiple( () =>
        {
            Assert.Throws<ArgumentNullException>( () => new Error( "Code1", null!, "Message" ) );
            Assert.Throws<ArgumentNullException>( () => new Error( "Code1", "رسالة", null! ) );
        } );

    [ Test ]
    public void ErrorUnknown_WithNullException_ThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>( () => Error.Unknown( null! ) );

    [ Test ]
    public void ErrorUnknown_HasGeneralType()
        => Assert.That( Error.Unknown( new InvalidOperationException( "boom" ) ).Type, Is.EqualTo( "General" ) );

    [ Test ]
    public void Error_Equality_IgnoresMessageSeverityAndLocalization()
    {
        var plain     = new Error( "Code1", "Type1", "رسالة", "Message", Severity.High );
        var localized = new Error( "Code1", "Type1", "أخرى", "Other", Severity.Low ) { LocalizedMessage = new LocalizedMessage( "fr", "Autre" ) };


        Assert.Multiple( () =>
        {
            Assert.That( localized,                 Is.EqualTo( plain ) );
            Assert.That( localized.GetHashCode(),   Is.EqualTo( plain.GetHashCode() ) );
        } );
    }

    [ Test ]
    public void Error_Equality_DifferentArguments_AreNotEqual()
    {
        var email = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Field" ] = "Email" } };
        var name  = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Field" ] = "Name" } };


        Assert.That( name, Is.Not.EqualTo( email ) );
    }

    [ Test ]
    public void Error_Equality_ArgumentsOrderDoesNotMatter()
    {
        var first  = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Field" ] = "Email", [ "Max" ] = 10 } };
        var second = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Max" ] = 10, [ "Field" ] = "Email" } };


        Assert.Multiple( () =>
        {
            Assert.That( second,               Is.EqualTo( first ) );
            Assert.That( second.GetHashCode(), Is.EqualTo( first.GetHashCode() ) );
        } );
    }

    [ Test ]
    public void Error_Equality_NullAndEmptyArguments_AreEqual()
    {
        var none  = new Error( "Code1", "رسالة", "Message" );
        var empty = new Error( "Code1", "رسالة", "Message" ) { Arguments = new Dictionary<string, object?>() };


        Assert.That( empty, Is.EqualTo( none ) );
    }

    [ Test ]
    public void Error_JsonRoundTrip_StaysEqualAndDedups()
    {
        var error = new Error( "Code1", "Type1", "رسالة", "Message", Severity.High );


        var copy = JsonSerializer.Deserialize<Error>( JsonSerializer.Serialize( error ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy,                              Is.EqualTo( error ) );
            Assert.That( new HashSet<Error> { error, copy! }.Count, Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void Error_JsonRoundTrip_WithArguments_StaysEqualAndDedups()
    {
        var error = new Error( "TooLong", "طويل", "{Field} is longer than {Max}" )
        {
            Arguments = new Dictionary<string, object?> { [ "Field" ] = "Email", [ "Max" ] = 10, [ "Ratio" ] = 1.5, [ "Flag" ] = true }
        };


        var copy = JsonSerializer.Deserialize<Error>( JsonSerializer.Serialize( error ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy,                              Is.EqualTo( error ) );
            Assert.That( copy!.GetHashCode(),               Is.EqualTo( error.GetHashCode() ) );
            Assert.That( new HashSet<Error> { error, copy }.Count, Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void Error_Equality_ArgumentValuesCompareByTextForm()
    {
        var asInt  = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Max" ] = 10 } };
        var asLong = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Max" ] = 10L } };
        var asText = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Max" ] = "10" } };
        var other  = new Error( "TooLong", "طويل", "Too long" ) { Arguments = new Dictionary<string, object?> { [ "Max" ] = 11 } };


        Assert.Multiple( () =>
        {
            Assert.That( asLong, Is.EqualTo( asInt ) );
            Assert.That( asText, Is.EqualTo( asInt ) );
            Assert.That( other,  Is.Not.EqualTo( asInt ) );
        } );
    }

    [ Test ]
    public void Response_Serialize_OmitsComputedBooleans()
    {
        var json = JsonSerializer.Serialize( LayerResponse<int>.Failure( CommonErrors.NotFound ) );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Not.Contain( "IsFailureOrEmpty" ) );
            Assert.That( json, Does.Not.Contain( "\"IsFailure\"" ) );
        } );
    }

    [ Test ]
    public void IsFailureOrEmpty_OnQueryableResult_IsFalseWithoutExecuting()
        => Assert.That( LayerResponse<IQueryable<int>>.Success( new ThrowingQueryable() ).IsFailureOrEmpty, Is.False );


    /// A queryable that fails the test if anything executes it.
    private sealed class ThrowingQueryable : IQueryable<int>
    {
        public Type ElementType => typeof( int );

        public Expression Expression => throw new InvalidOperationException( "A query must not run from a property." );

        public IQueryProvider Provider => throw new InvalidOperationException( "A query must not run from a property." );


        public IEnumerator<int> GetEnumerator() => throw new InvalidOperationException( "A query must not run from a property." );

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [ Test ]
    public void CommonErrors_HaveRealBilingualTexts()
    {
        var localizer = new ErrorLocalizer( [] );


        Assert.Multiple( () =>
        {
            Assert.That( localizer.Localize( CommonErrors.NotFound, CultureInfo.GetCultureInfo( "ar" ) ).Message, Is.EqualTo( "العنصر المطلوب غير موجود." ) );
            Assert.That( localizer.Localize( CommonErrors.NotFound, CultureInfo.GetCultureInfo( "en" ) ).Message, Is.EqualTo( "The requested item was not found." ) );
            Assert.That( localizer.Localize( CommonErrors.OperationHasBeenCanceled, CultureInfo.GetCultureInfo( "ar" ) ).Message, Is.EqualTo( "تم إلغاء العملية." ) );
            Assert.That( CommonErrors.Undocumented.Code, Is.EqualTo( "Undocumented" ) );
            Assert.That( CommonErrors.NotFound.Type,     Is.EqualTo( "General" ) );
        } );
    }

    [ Test ]
    public void Error_Serialize_OmitsExceptionAndAdditionalData()
    {
        var error = Error.Unknown( new InvalidOperationException( "secret" ), new Dictionary<string, object> { [ "ConnectionString" ] = "x" } );


        var json = JsonSerializer.Serialize( error );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Contain( "\"Code\":\"Unknown\"" ) );
            Assert.That( json, Does.Not.Contain( "secret" ) );
            Assert.That( json, Does.Not.Contain( "ConnectionString" ) );
        } );
    }

    [ Test ]
    public void Error_JsonRoundTrip_KeepsPublicFields()
    {
        var error = new Error( "Code1", "Type1", "رسالة", "Message", Severity.High );


        var copy = JsonSerializer.Deserialize<Error>( JsonSerializer.Serialize( error ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy!.Code,     Is.EqualTo( "Code1" ) );
            Assert.That( copy.Type,      Is.EqualTo( "Type1" ) );
            Assert.That( copy.MessageAR, Is.EqualTo( "رسالة" ) );
            Assert.That( copy.Message,   Is.EqualTo( "Message" ) );
            Assert.That( copy.Severity,  Is.EqualTo( Severity.High ) );
        } );
    }

    [ Test ]
    public void Severity_Serializes_AsPlainString_NotValueObject()
    {
        var error = new Error( "Code1", "Type1", "رسالة", "Message", Severity.High );


        var json = JsonSerializer.Serialize( error );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Contain( "\"Severity\":\"High\"" ) );
            Assert.That( json, Does.Not.Contain( "\"Value\"" ) );
            Assert.That( JsonSerializer.Deserialize<Error>( json )!.Severity, Is.EqualTo( Severity.High ) );
        } );
    }

    [ Test ]
    public void Severity_Unknown_Serializes_AsUnknown_AndReadsBack()
    {
        var error = Error.Unknown( new InvalidOperationException( "boom" ) );


        var json = JsonSerializer.Serialize( error );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Contain( "\"Severity\":\"Unknown\"" ) );
            Assert.That( JsonSerializer.Deserialize<Error>( json )!.Severity, Is.EqualTo( Severity.Unknown ) );
            Assert.That( JsonSerializer.Deserialize<Error>( json.Replace( "\"Severity\":\"Unknown\"", "\"Severity\":\"\"", StringComparison.Ordinal ) )!.Severity,
                         Is.EqualTo( Severity.Unknown ) );
        } );
    }

    [ TestCase( "high" ) ]
    [ TestCase( "HIGH" ) ]
    [ TestCase( "High" ) ]
    public void Severity_Deserializes_CaseInsensitively( string text )
    {
        var json = $$"""{"Code":"C","Type":"T","MessageAR":"a","Message":"b","Severity":"{{text}}"}""";


        Assert.That( JsonSerializer.Deserialize<Error>( json )!.Severity, Is.EqualTo( Severity.High ) );
    }

    [ Test ]
    public void Severity_Deserializes_LowAndUnknownNames()
        => Assert.Multiple( () =>
        {
            Assert.That( JsonSerializer.Deserialize<Error>( """{"Code":"C","Type":"T","MessageAR":"a","Message":"b","Severity":"low"}""" )!.Severity, Is.EqualTo( Severity.Low ) );
            Assert.That( JsonSerializer.Deserialize<Error>( """{"Code":"C","Type":"T","MessageAR":"a","Message":"b","Severity":"Banana"}""" )!.Severity.Value, Is.EqualTo( "Banana" ) );
        } );

    [ Test ]
    public void Response_JsonRoundTrip_Success_KeepsResult()
    {
        var copy = JsonSerializer.Deserialize<LayerResponse<int>>( JsonSerializer.Serialize( LayerResponse<int>.Success( 42 ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy!.IsSuccess, Is.True );
            Assert.That( copy.Result,     Is.EqualTo( 42 ) );
            Assert.That( copy.Errors,     Is.Empty );
        } );
    }

    [ Test ]
    public void Response_JsonRoundTrip_Failure_KeepsErrors()
    {
        var copy = JsonSerializer.Deserialize<LayerResponse<int>>( JsonSerializer.Serialize( LayerResponse<int>.Failure( CommonErrors.NotFound ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy!.IsFailure,       Is.True );
            Assert.That( copy.Errors.Count,     Is.EqualTo( 1 ) );
            Assert.That( copy.Errors[ 0 ].Code, Is.EqualTo( "NotFound" ) );
        } );
    }

    [ Test ]
    public void Response_JsonRoundTrip_PlainFailure_KeepsErrors()
    {
        var copy = JsonSerializer.Deserialize<LayerResponse>( JsonSerializer.Serialize( LayerResponse.Failure( CommonErrors.Undocumented ) ) );


        Assert.Multiple( () =>
        {
            Assert.That( copy!.IsFailure,       Is.True );
            Assert.That( copy.Errors[ 0 ].Code, Is.EqualTo( "Undocumented" ) );
        } );
    }

    [ Test ]
    public void Response_Deserialize_SuccessWithErrors_Throws()
    {
        var json = """{"IsSuccess":true,"Errors":[{"Code":"X","Type":"General","MessageAR":"a","Message":"b","Severity":"Medium"}],"Result":5}""";


        Assert.Catch( () => JsonSerializer.Deserialize<LayerResponse<int>>( json ) );
    }

    [ Test ]
    public void NotifyEnums_KeepOldIndexes()
        => Assert.Multiple( () =>
        {
            Assert.That( (int)NotifyMode.WhatsApp,    Is.EqualTo( 3 ) );
            Assert.That( (int)NotifyPriority.Unknown, Is.EqualTo( 100 ) );
        } );
}
