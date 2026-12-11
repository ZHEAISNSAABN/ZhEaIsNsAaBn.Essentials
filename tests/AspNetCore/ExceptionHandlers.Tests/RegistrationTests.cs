using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.Tests;

/// The builder (STYLE_GUIDE S3, B1): With* only records; Build() registers built-ins, extras in call order, then the fallback last.
[ TestFixture ]
public class RegistrationTests
{
    private static readonly Type[] _builtInsThenFallback =
    [
        typeof( JsonExceptionHandler ), typeof( BusinessExceptionHandler ), typeof( ExternalServiceExceptionHandler ),
        typeof( FallbackExceptionHandler ),
    ];

    private static readonly Type[] _withExtrasInCallOrder =
    [
        typeof( JsonExceptionHandler ), typeof( BusinessExceptionHandler ), typeof( ExternalServiceExceptionHandler ),
        typeof( TeapotHandler ), typeof( OtherHandler ), typeof( FallbackExceptionHandler ),
    ];


    [ Test ]
    public void BeforeBuild_NothingIsRegistered()
    {
        var services = new ServiceCollection();

        services.AddCustomExceptionHandlers().WithHandler<TeapotHandler>().WithHandler<OtherHandler>();

        Assert.That( services, Is.Empty );
    }

    [ Test ]
    public void Build_WithoutExtras_RegistersBuiltInsThenFallback()
    {
        var services = new ServiceCollection();

        services.AddCustomExceptionHandlers().Build();

        Assert.That( HandlerTypes( services ), Is.EqualTo( _builtInsThenFallback ) );
    }

    [ Test ]
    public void Build_ExtrasInCallOrder_FallbackLast_DuplicatesOnce()
    {
        var services = new ServiceCollection();

        services.AddCustomExceptionHandlers()
                .WithHandler<TeapotHandler>()
                .WithHandler<OtherHandler>()
                .WithHandler<TeapotHandler>()            // duplicate
                .WithHandler<JsonExceptionHandler>()     // built-in
                .WithHandler<FallbackExceptionHandler>() // recorded last, still not moved
                .Build();

        Assert.That( HandlerTypes( services ), Is.EqualTo( _withExtrasInCallOrder ) );
    }

    [ Test ]
    public void Build_Twice_AddsNothingNew()
    {
        var services = new ServiceCollection();
        var builder  = services.AddCustomExceptionHandlers().WithHandler<TeapotHandler>();

        builder.Build();
        var count = services.Count;
        builder.Build();

        Assert.That( services, Has.Count.EqualTo( count ) );
    }

    [ Test ]
    public void WithHandler_AfterBuild_Throws()
    {
        var builder = new ServiceCollection().AddCustomExceptionHandlers();

        builder.Build();

        Assert.That( () => builder.WithHandler<TeapotHandler>(), Throws.InvalidOperationException.With.Message.Contains( nameof( TeapotHandler ) ) );
    }

    [ Test ]
    public async Task Extra_RunsBeforeTheFallback()
    {
        await using var app = await TestApp.StartAsync( new NotSupportedException( "teapot" ), handlers: b => b.WithHandler<TeapotHandler>() );

        var (status, _) = await app.GetAsync();

        Assert.That( status, Is.EqualTo( StatusCodes.Status418ImATeapot ) );
    }

    [ Test ]
    public async Task WithoutTheExtra_FallbackAnswers500Unknown()
    {
        await using var app = await TestApp.StartAsync( new NotSupportedException( "teapot" ) );

        var (status, body) = await app.GetAsync();

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( TestApp.Json( body ).GetProperty( "errors" )[ 0 ].GetProperty( "code" ).GetString(), Is.EqualTo( "Unknown" ) );
        } );
    }


    private static Type?[] HandlerTypes( IServiceCollection services )
        => [ ..services.Where( d => d.ServiceType == typeof( IExceptionHandler ) ).Select( d => d.ImplementationType ) ];


    /// Answers 418 for NotSupportedException.
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection through WithHandler<TeapotHandler>()." ) ]
    private sealed class TeapotHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
        {
            if ( exception is not NotSupportedException ) { return false; }

            httpContext.Response.StatusCode = StatusCodes.Status418ImATeapot;
            await httpContext.Response.WriteAsync( "{}", cancellationToken );

            return true;
        }
    }

    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection through WithHandler<OtherHandler>()." ) ]
    private sealed class OtherHandler : IExceptionHandler
    {
        public ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken ) => ValueTask.FromResult( false );
    }
}
