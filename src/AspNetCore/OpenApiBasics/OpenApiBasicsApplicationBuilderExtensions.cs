#region Usings
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using ZhEaIsNsAaBn.OpenAPI.Basics;
using ZhEaIsNsAaBn.OpenAPI.Basics.Internal;
#endregion

// ReSharper disable once CheckNamespace
namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Maps the OpenApiBasics document endpoints and Scalar UI, and runs build-time
/// spec plus <c>.http</c> generation.
/// </summary>
public static class OpenApiBasicsApplicationBuilderExtensions
{
    /// <summary>
    /// Maps one document endpoint per API version and, unless disabled, the Scalar UI.
    /// By default both map in the Development environment only
    /// (<see cref="OpenApiBasicsBuilder.WithUiOutsideDevelopment"/> exposes them elsewhere).
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The application, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">OpenApiBasics was not registered.</exception>
    /// <example>
    /// <code>
    /// var app = builder.Build();
    /// app.MapOpenApiBasics();
    /// app.MapControllers();
    /// app.Run();
    /// </code>
    /// </example>
    public static WebApplication MapOpenApiBasics( this WebApplication app )
    {
        ArgumentNullException.ThrowIfNull( app );
        var state = State( app.Services );
        if ( state.Options.DevOnly && !app.Environment.IsDevelopment() )
        {
            return app;
        }

        var pattern = DocumentPattern( state.Options );
        app.MapOpenApi( pattern ).WithDocumentPerVersion();

        if ( state.Options.UiEnabled )
        {
            app.MapScalarApiReference( state.Options.UiPath, scalar =>
            {
                scalar.WithTitle( state.Options.ApiName );
                scalar.WithOpenApiRoutePattern( pattern );
                foreach ( var documentName in DocumentNames( app.Services, state ) )
                {
                    scalar.AddDocument( documentName, documentName );
                }
            } );
        }

        return app;
    }

    /// <summary>
    /// Writes the generated artifacts configured with
    /// <see cref="OpenApiBasicsBuilder.WithDocumentGeneration"/>: the spec (JSON by
    /// default, YAML with <see cref="OpenApiBasicsBuilder.WithYaml"/>) and the
    /// <c>.http</c> file, one pair per API version when several versions exist
    /// (the version name is inserted before the extension). Commit the outputs and let
    /// CI fail on regeneration drift. Typical build-time pattern:
    /// <code>
    /// if ( args.Contains( "--generate-openapi" ) )
    /// {
    ///     await app.GenerateOpenApiBasicsDocumentsAsync();
    ///     return;
    /// }
    /// </code>
    /// </summary>
    /// <param name="app">The application.</param>
    /// <param name="cancellationToken">Cancels generation.</param>
    /// <returns>A task that completes when the files are written.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">OpenApiBasics was not registered, or no generation paths are configured.</exception>
    public static async Task GenerateOpenApiBasicsDocumentsAsync( this WebApplication app, CancellationToken cancellationToken = default )
    {
        ArgumentNullException.ThrowIfNull( app );
        var state = State( app.Services );
        if ( state.Options.GenerationSpecPath is null && state.Options.GenerationHttpPath is null )
        {
            throw new InvalidOperationException(
                "No generation paths configured. Call WithDocumentGeneration(specPath, httpPath) on the AddOpenApiBasics builder." );
        }

        var documentNames = DocumentNames( app.Services, state );
        foreach ( var documentName in documentNames )
        {
            var provider = app.Services.GetKeyedService<IOpenApiDocumentProvider>( documentName )
                           ?? throw new InvalidOperationException( "No OpenAPI document provider for '" + documentName + "'." );
            var document    = await provider.GetOpenApiDocumentAsync( cancellationToken ).ConfigureAwait( false );
            var specVersion = state.Options.SpecVersion == OpenApiBasicsSpecVersion.V30
                                  ? OpenApiSpecVersion.OpenApi3_0
                                  : OpenApiSpecVersion.OpenApi3_1;

            if ( state.Options.GenerationSpecPath is not null )
            {
                var path = VersionedPath( state.Options.GenerationSpecPath, documentName, documentNames.Count );
                EnsureDirectory( path );
                var text = state.Options.DocumentFormat == OpenApiBasicsDocumentFormat.Yaml
                               ? await document.SerializeAsYamlAsync( specVersion, cancellationToken ).ConfigureAwait( false )
                               : await document.SerializeAsJsonAsync( specVersion, cancellationToken ).ConfigureAwait( false );
                await File.WriteAllTextAsync( path, text, cancellationToken ).ConfigureAwait( false );
            }

            if ( state.Options.GenerationHttpPath is not null )
            {
                var path = VersionedPath( state.Options.GenerationHttpPath, documentName, documentNames.Count );
                EnsureDirectory( path );
                await File.WriteAllTextAsync( path, OpenApiHttpFileGenerator.Generate( document ), cancellationToken ).ConfigureAwait( false );
            }
        }
    }


    private static List<string> DocumentNames( IServiceProvider services, OpenApiBasicsState state )
    {
        var provider = services.GetService<Asp.Versioning.ApiExplorer.IApiVersionDescriptionProvider>();
        var names    = provider?.ApiVersionDescriptions
                                .Select( d => d.GroupName )
                                .Distinct( StringComparer.OrdinalIgnoreCase )
                                .ToList();
        return names is { Count: > 0 } ? names : [ ..state.DocumentNames ];
    }


    private static OpenApiBasicsState State( IServiceProvider services ) =>
        services.GetService<OpenApiBasicsState>()
        ?? throw new InvalidOperationException( "OpenApiBasics is not registered. Call builder.Services.AddOpenApiBasics().Build() first." );


    private static string DocumentPattern( OpenApiBasicsOptions options ) =>
        options.DocumentPathPattern
        ?? ( options.DocumentFormat == OpenApiBasicsDocumentFormat.Yaml
                 ? "/openapi/{documentName}.yaml"
                 : "/openapi/{documentName}.json" );


    private static string VersionedPath( string path, string documentName, int documentCount )
    {
        if ( documentCount <= 1 )
        {
            return path;
        }

        var directory = Path.GetDirectoryName( path ) ?? string.Empty;
        var name      = Path.GetFileNameWithoutExtension( path ) + "." + documentName + Path.GetExtension( path );
        return directory.Length == 0 ? name : Path.Combine( directory, name );
    }


    private static void EnsureDirectory( string path )
    {
        var directory = Path.GetDirectoryName( Path.GetFullPath( path ) );
        if ( directory is not null )
        {
            Directory.CreateDirectory( directory );
        }
    }
}
