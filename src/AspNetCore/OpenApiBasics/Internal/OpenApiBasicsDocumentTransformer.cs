#region Usings
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics.Internal;

/// <summary>Document transformer: info, security schemes and envelope component schemas.</summary>
internal sealed class OpenApiBasicsDocumentTransformer : IOpenApiDocumentTransformer
{
    private readonly OpenApiBasicsState _state;
    private readonly string _version;


    public OpenApiBasicsDocumentTransformer( OpenApiBasicsState state, string version )
    {
        _state   = state;
        _version = version;
    }


    public async Task TransformAsync( OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken )
    {
        document.Info = new OpenApiInfo
        {
            Title       = _state.Options.ApiName,
            Description = _state.Options.ApiDescription,
            Version     = _version,
        };

        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>( StringComparer.Ordinal );
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>( StringComparer.Ordinal );

        var schemes = await _state.ResolveSecuritySchemesAsync( context.ApplicationServices, cancellationToken ).ConfigureAwait( false );
        foreach ( var scheme in schemes )
        {
            document.Components.SecuritySchemes.TryAdd( scheme.Name, ToOpenApiScheme( scheme ) );
        }

        EnvelopeSchemas.Ensure( document );
    }


    internal static OpenApiSecurityScheme ToOpenApiScheme( SecuritySchemeDefinition scheme ) => scheme.Kind switch
    {
        SecuritySchemeKind.Bearer => new OpenApiSecurityScheme
        {
            Type         = SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            Description  = "Bearer token authentication.",
        },
        SecuritySchemeKind.Basic => new OpenApiSecurityScheme
        {
            Type        = SecuritySchemeType.Http,
            Scheme      = "basic",
            Description = "Basic authentication.",
        },
        _ => new OpenApiSecurityScheme
        {
            Type        = SecuritySchemeType.ApiKey,
            Name        = scheme.HeaderName ?? "X-Api-Key",
            In          = ParameterLocation.Header,
            Description = "API key authentication.",
        },
    };
}
