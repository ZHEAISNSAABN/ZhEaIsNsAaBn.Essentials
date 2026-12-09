#region Usings
using System.Text.Json;
using NUnit.Framework;
#endregion

namespace ZhEaIsNsAaBn.Utilities.Tests;

/// Pre-publish review round 3: cancellation never converts, errors own their dictionaries,
/// empty codes are rejected, and the small public surfaces have tests.
[ TestFixture ]
public class ErrorHardeningTests
{
    [ Test ]
    public void ImplicitFromException_IsUnknownErrorKeepingException()
    {
        var exception = new InvalidOperationException( "boom" );


        LayerResponse response = exception;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsFailure,              Is.True );
            Assert.That( response.Errors[ 0 ].Code,       Is.EqualTo( "Unknown" ) );
            Assert.That( response.Errors[ 0 ].Exception,  Is.SameAs( exception ) );
        } );
    }

    [ Test ]
    public void ImplicitFromCancellation_ThrowsInsteadOfConverting()
    {
        var canceled     = new OperationCanceledException();
        var taskCanceled = new TaskCanceledException();


        Assert.Multiple( () =>
        {
            Assert.Throws<OperationCanceledException>( () => _ = (LayerResponse)canceled );
            Assert.Throws<TaskCanceledException>( () => _ = (LayerResponse<int>)taskCanceled );
        } );
    }

    [ Test ]
    public void ImplicitFromNullException_ThrowsArgumentNull()
    {
        Exception? exception = null;


        Assert.Multiple( () =>
        {
            Assert.Throws<ArgumentNullException>( () => _ = (LayerResponse)exception! );
            Assert.Throws<ArgumentNullException>( () => _ = (LayerResponse<int>)exception! );
        } );
    }

    [ Test ]
    public void Error_WithEmptyOrWhitespaceCode_ThrowsArgument()
        => Assert.Multiple( () =>
        {
            Assert.Throws<ArgumentException>( () => new Error( "", "رسالة", "Message" ) );
            Assert.Throws<ArgumentException>( () => new Error( "   ", "رسالة", "Message" ) );
            Assert.Throws<ArgumentException>( () => new Error( "", "General", "رسالة", "Message" ) );
            Assert.Throws<ArgumentException>( () => _ = CommonErrors.NotFound with { Code = "" } );
            Assert.Throws<ArgumentException>( () => _ = CommonErrors.NotFound with { Code = " " } );
        } );

    [ Test ]
    public void ErrorNone_JsonRoundTrip_StaysNone()
    {
        var json = JsonSerializer.Serialize( Error.None );


        var back = JsonSerializer.Deserialize<Error>( json );


        Assert.That( back, Is.EqualTo( Error.None ) );
    }

    [ Test ]
    public void Error_OwnsItsArgumentsCopy()
    {
        var arguments = new Dictionary<string, object?> { [ "Field" ] = "Email" };
        var error     = new Error( "ValidationFailed", "فشل التحقق", "Validation failed" ) { Arguments = arguments };
        var set       = new HashSet<Error> { error };


        arguments[ "Field" ] = "Name";
        arguments[ "Extra" ] = 1;


        Assert.Multiple( () =>
        {
            Assert.That( error.Arguments,      Has.Count.EqualTo( 1 ) );
            Assert.That( error.Arguments![ "Field" ], Is.EqualTo( "Email" ) );
            Assert.That( set.Contains( error ), Is.True );
        } );
    }

    [ Test ]
    public void Error_OwnsItsAdditionalDataCopy()
    {
        var data  = new Dictionary<string, object> { [ "TraceId" ] = "abc" };
        var error = new Error( "Boom", "خطأ", "Boom", additionalData: data );


        data[ "TraceId" ] = "changed";
        data[ "Extra" ]   = 1;


        Assert.Multiple( () =>
        {
            Assert.That( error.AdditionalData, Has.Count.EqualTo( 1 ) );
            Assert.That( error.AdditionalData[ "TraceId" ], Is.EqualTo( "abc" ) );
        } );
    }

    [ Test ]
    public void Error_WithExpression_AlsoCopiesArguments()
    {
        var arguments = new Dictionary<string, object?> { [ "Field" ] = "Email" };


        var error = CommonErrors.NotFound with { Arguments = arguments };
        arguments.Clear();


        Assert.That( error.Arguments, Has.Count.EqualTo( 1 ) );
    }

    [ Test ]
    public void Error_Deconstruct_SplitsParts()
    {
        var exception = new InvalidOperationException( "boom" );
        var error     = new Error( "Boom", "خطأ", "Boom", Severity.High, exception );


        var ( code, messageAR, message, severity, errorException, additionalData ) = error;


        Assert.Multiple( () =>
        {
            Assert.That( code,           Is.EqualTo( "Boom" ) );
            Assert.That( messageAR,      Is.EqualTo( "خطأ" ) );
            Assert.That( message,        Is.EqualTo( "Boom" ) );
            Assert.That( severity,       Is.EqualTo( Severity.High ) );
            Assert.That( errorException, Is.SameAs( exception ) );
            Assert.That( additionalData, Is.Empty );
        } );
    }

    [ Test ]
    public void Severity_Deconstruct_ReturnsValue()
    {
        Severity.High.Deconstruct( out var value );


        Assert.That( value, Is.EqualTo( "High" ) );
    }

    [ Test ]
    public void SeverityJsonConverter_NonStringValue_ThrowsJsonException()
        => Assert.Multiple( () =>
        {
            Assert.Throws<JsonException>( () => JsonSerializer.Deserialize<Severity>( "42" ) );
            Assert.Throws<JsonException>( () => JsonSerializer.Deserialize<Severity>( "true" ) );
        } );

    [ Test ]
    public void SeverityJsonConverter_NullAndEmpty_ReadAsUnknown()
        => Assert.Multiple( () =>
        {
            Assert.That( JsonSerializer.Deserialize<Severity>( "null" ), Is.EqualTo( Severity.Unknown ) );
            Assert.That( JsonSerializer.Deserialize<Severity>( "\"\"" ), Is.EqualTo( Severity.Unknown ) );
        } );

    [ Test ]
    public void SeverityJsonConverter_CustomValue_RoundTrips()
    {
        var severity = JsonSerializer.Deserialize<Severity>( "\"Critical\"" );


        Assert.That( JsonSerializer.Serialize( severity ), Is.EqualTo( "\"Critical\"" ) );
    }

    [ Test ]
    public void ToError_ReturnsFirstErrorOrNone()
        => Assert.Multiple( () =>
        {
            Assert.That( LayerResponse.ToError( LayerResponse.Failure( CommonErrors.NotFound ) ), Is.EqualTo( CommonErrors.NotFound ) );
            Assert.That( LayerResponse.ToError( LayerResponse.Success() ),                         Is.EqualTo( Error.None ) );
            Assert.That( LayerResponse<int>.FromLayerResponse( LayerResponse<int>.Success( 1 ) ),  Is.EqualTo( Error.None ) );
        } );
}
