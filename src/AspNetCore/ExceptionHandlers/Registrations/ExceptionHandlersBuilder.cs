#region Usings
using System.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
#endregion

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers;

/// <summary>Records the extra handlers; <see cref="Build"/> registers everything in the fixed order.</summary>
internal sealed class ExceptionHandlersBuilder : IExceptionHandlersBuilder
{
    // Registered first, in this order, by every Build(); the fallback always goes last.
    private static readonly Type[] BuiltIns =
        [ typeof( JsonExceptionHandler ), typeof( BusinessExceptionHandler ), typeof( ExternalServiceExceptionHandler ) ];

    private readonly List<Action<IServiceCollection>> _extras = [];
    private readonly HashSet<Type>                    _types  = [ ..BuiltIns, typeof( FallbackExceptionHandler ) ];
    private readonly IServiceCollection               _services;
    private          bool                             _built;


    internal ExceptionHandlersBuilder( IServiceCollection services )
    {
        ArgumentNullException.ThrowIfNull( services );

        _services = services;
    }


    public IExceptionHandlersBuilder WithHandler< THandler >()
        where THandler : class, IExceptionHandler
    {
        // After Build() the fallback is already registered; a late handler would run after it, i.e. never.
        if ( _built ) { throw new InvalidOperationException( $"{typeof( THandler ).Name} was recorded after Build(); record every handler before Build()." ); }

        if ( _types.Add( typeof( THandler ) ) ) { _extras.Add( services => services.AddExceptionHandler<THandler>() ); }

        return this;
    }

    public IServiceCollection Build()
    {
        if ( _built ) { return _services; }

        _built = true;


        _services.AddAPIResponses();

        _services.AddExceptionHandler<JsonExceptionHandler>();
        _services.AddExceptionHandler<BusinessExceptionHandler>();
        _services.AddExceptionHandler<ExternalServiceExceptionHandler>();

        foreach ( var extra in _extras ) { extra( _services ); }

        _services.AddExceptionHandler<FallbackExceptionHandler>();


        // This package's texts (InvalidJson, BadGateway, GatewayTimeout), so AddErrorLocalization() localizes handler errors.
        _services.TryAddEnumerable( ServiceDescriptor.Singleton<IErrorMessageSource>(
                                        new ResourceErrorMessageSource( new ResourceManager( "ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.ExceptionHandlers", typeof( ExceptionHandlersBuilder ).Assembly ) ) ) );

        // Before AddProblemDetails, so it is asked ahead of the default writer.
        _services.TryAddEnumerable( ServiceDescriptor.Singleton<IProblemDetailsWriter, BaseResponseProblemDetailsWriter>() );
        _services.AddProblemDetails();


        return _services;
    }
}
