#region Usings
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
    public void Generic_ImplicitFromValue_IsSuccessWithResult()
    {
        LayerResponse<int> response = 42;


        Assert.Multiple( () =>
        {
            Assert.That( response.IsSuccess, Is.True );
            Assert.That( response.Result,    Is.EqualTo( 42 ) );
            Assert.That( (int)response,      Is.EqualTo( 42 ) );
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

    [ TestCase( null, true ) ]
    [ TestCase( new int[ 0 ], true ) ]
    [ TestCase( new[] { 1 }, false ) ]
    public void IsFailureOrEmpty_OnSuccess_DependsOnResult( int[]? result, bool expected )
        => Assert.That( LayerResponse<int[]>.Success( result ).IsFailureOrEmpty, Is.EqualTo( expected ) );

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
            Assert.That( JsonSerializer.Deserialize<Error>( json.Replace( "\"Severity\":\"Unknown\"", "\"Severity\":\"\"" ) )!.Severity,
                         Is.EqualTo( Severity.Unknown ) );
        } );
    }

    [ Test ]
    public void NotifyEnums_KeepOldIndexes()
        => Assert.Multiple( () =>
        {
            Assert.That( (int)NotifyMode.WhatsApp,    Is.EqualTo( 3 ) );
            Assert.That( (int)NotifyPriority.Unknown, Is.EqualTo( 100 ) );
        } );
}
