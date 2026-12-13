#region Usings
using Asp.Versioning;
using Microsoft.AspNetCore.OpenApi;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>
/// The singleton registration state: resolved options plus everything the transformers,
/// mapping and generation read. Registered once by the builder; its presence is also the
/// idempotence marker (a second Build over the same services is a no-op).
/// </summary>
internal sealed class OpenApiBasicsState : IDisposable
{
    public OpenApiBasicsState( OpenApiBasicsOptions options ) => Options = options;


    public OpenApiBasicsOptions Options { get; }

    public IApiVersionReader? ApiVersionReader { get; set; }

    public List<SecuritySchemeDefinition> SecuritySchemes { get; } = [];

    public List<ExampleDefinition> DtoExamples { get; } = [];

    public List<Action<OpenApiOptions>> ConfigureActions { get; } = [];

    /// <summary>Document names in version order, filled at Build time.</summary>
    public List<string> DocumentNames { get; } = [];

    private readonly SemaphoreSlim _schemesGate = new( 1, 1 );
    private bool _schemesResolved;


    /// <summary>
    /// The effective security schemes: explicit verbs plus, once, the schemes derived from
    /// the registered authentication configuration.
    /// </summary>
    public async Task<IReadOnlyList<SecuritySchemeDefinition>> ResolveSecuritySchemesAsync( IServiceProvider services,
                                                                                            CancellationToken cancellationToken )
    {
        if ( _schemesResolved || !Options.SecurityFromAuthentication )
        {
            return SecuritySchemes;
        }

        await _schemesGate.WaitAsync( cancellationToken ).ConfigureAwait( false );
        try
        {
            if ( !_schemesResolved )
            {
                _schemesResolved = true;
                await AddAuthenticationSchemesAsync( services ).ConfigureAwait( false );
            }
        }
        finally
        {
            _schemesGate.Release();
        }

        return SecuritySchemes;
    }


    public void Dispose() => _schemesGate.Dispose();


    private async Task AddAuthenticationSchemesAsync( IServiceProvider services )
    {
        if ( services.GetService( typeof( Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider ) )
                 is not Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider provider )
        {
            return;
        }

        foreach ( var scheme in await provider.GetAllSchemesAsync().ConfigureAwait( false ) )
        {
            var kind = Classify( scheme.Name, scheme.HandlerType?.Name );
            var known = SecuritySchemes.Exists( s => string.Equals( s.Name, scheme.Name, StringComparison.OrdinalIgnoreCase ) );
            if ( kind is not null && !known )
            {
                SecuritySchemes.Add( new SecuritySchemeDefinition( scheme.Name, kind.Value,
                                                                  kind == SecuritySchemeKind.ApiKey ? "X-Api-Key" : null ) );
            }
        }
    }


    private static SecuritySchemeKind? Classify( string schemeName, string? handlerTypeName )
    {
        var text = schemeName + " " + ( handlerTypeName ?? string.Empty );
        if ( text.Contains( "Bearer", StringComparison.OrdinalIgnoreCase ) || text.Contains( "Jwt", StringComparison.OrdinalIgnoreCase ) )
        {
            return SecuritySchemeKind.Bearer;
        }

        if ( text.Contains( "Basic", StringComparison.OrdinalIgnoreCase ) )
        {
            return SecuritySchemeKind.Basic;
        }

        return text.Contains( "ApiKey", StringComparison.OrdinalIgnoreCase ) ? SecuritySchemeKind.ApiKey : null;
    }
}
