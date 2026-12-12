using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using SerilogCore = global::Serilog.Core;
using SerilogEvents = global::Serilog.Events;
using SerilogRoot = global::Serilog;

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Tests;

/// <summary>[LogIgnore] destructuring: omit, mask, nested, collections, class-level, sensitive names.</summary>
[ TestFixture ]
public class DestructuringTests
{
    private sealed class LoginRequest
    {
        public string UserName { get; set; } = "hassan";

        [ LogIgnore( Mode = LogIgnoreMode.Mask ) ]
        public string Password { get; set; } = "s3cret";

        [ LogIgnore ]
        public string InternalNote { get; set; } = "do not log";
    }

    private sealed class Order
    {
        public int          Id    { get; set; } = 42;
        public LoginRequest Buyer { get; set; } = new();
        public string       Token { get; set; } = "abc123";
    }

    [ LogIgnore ]
    private sealed class Vault
    {
        public string Combination { get; set; } = "1234";
    }


    [ Test ]
    public void Destructure_MasksAndOmitsAttributedProperties()
    {
        var structure = Destructure( new LoginRequest() );


        Assert.Multiple( () =>
        {
            Assert.That( Scalar( structure, "UserName" ), Is.EqualTo( "hassan" ) );
            Assert.That( Scalar( structure, "Password" ), Is.EqualTo( "***" ) );
            Assert.That( structure.Properties.Select( property => property.Name ), Does.Not.Contain( "InternalNote" ) );
        } );
    }

    [ Test ]
    public void Destructure_RecursesIntoNestedObjects_AndMasksSensitiveNames()
    {
        var structure = Destructure( new Order() );
        var buyer     = (SerilogEvents.StructureValue) structure.Properties.Single( property => string.Equals( property.Name, "Buyer", StringComparison.Ordinal ) ).Value;


        Assert.Multiple( () =>
        {
            Assert.That( Scalar( structure, "Id" ), Is.EqualTo( 42 ) );
            Assert.That( Scalar( structure, "Token" ), Is.EqualTo( "***" ), "sensitive name masked without the attribute" );
            Assert.That( Scalar( buyer, "Password" ), Is.EqualTo( "***" ) );
            Assert.That( buyer.Properties.Select( property => property.Name ), Does.Not.Contain( "InternalNote" ) );
        } );
    }

    [ Test ]
    public void Destructure_RecursesIntoCollections()
    {
        var sink   = new MemorySink();
        var logger = Logger( sink );

        logger.Information( "Logins {@Logins}", new List<LoginRequest> { new(), new() } );


        var sequence = (SerilogEvents.SequenceValue) sink.Events.Single().Properties[ "Logins" ];
        var first    = (SerilogEvents.StructureValue) sequence.Elements[ 0 ];

        Assert.That( Scalar( first, "Password" ), Is.EqualTo( "***" ) );
    }

    [ Test ]
    public void Destructure_ClassLevelMark_RendersTypeNameOnly()
    {
        var sink   = new MemorySink();
        var logger = Logger( sink );

        logger.Information( "Vault {@Vault}", new Vault() );


        var value = (SerilogEvents.ScalarValue) sink.Events.Single().Properties[ "Vault" ];

        Assert.That( value.Value, Is.EqualTo( nameof( Vault ) ) );
    }

    [ Test ]
    public void DestructuringPiece_AloneWithoutUmbrella_StripsAttributedProperties()
    {
        // Only the destructuring piece, applied to the application's own logger configuration.
        var structure = Destructure( new LoginRequest() );

        Assert.That( Scalar( structure, "Password" ), Is.EqualTo( "***" ) );
    }


    private static SerilogEvents.StructureValue Destructure( object value )
    {
        var sink = new MemorySink();

        Logger( sink ).Information( "Value {@Value}", value );

        return (SerilogEvents.StructureValue) sink.Events.Single().Properties[ "Value" ];
    }

    private static SerilogCore.Logger Logger( MemorySink sink )
    {
        var builder = WebApplication.CreateBuilder();

        builder.AddBasicLogDestructuring( options => options.InstallHostIntegration = false );

        using var provider = builder.Services.BuildServiceProvider();

        return new SerilogRoot.LoggerConfiguration()
               .ApplyBasicLogPieces( provider )
               .WriteTo.Sink( sink )
               .CreateLogger();
    }

    private static object? Scalar( SerilogEvents.StructureValue structure, string name ) =>
        ( (SerilogEvents.ScalarValue) structure.Properties.Single( property => string.Equals( property.Name, name, StringComparison.Ordinal ) ).Value ).Value;
}
