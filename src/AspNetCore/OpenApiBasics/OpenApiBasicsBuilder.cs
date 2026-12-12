#region Usings
using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using ZhEaIsNsAaBn.OpenAPI.Basics.Internal;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics;

/// <summary>
/// Fluent registration for OpenApiBasics, in the same grammar as BasicLog: chain verbs,
/// then <see cref="Build"/>. With no verbs, <see cref="Build"/> registers the defaults -
/// one document for API version 1.0, security schemes derived from authentication, envelope
/// error responses, Scalar UI mapped dev-only by <c>MapOpenApiBasics</c>, JSON documents.
/// Configuration (the <c>OpenApiBasics</c> section) binds first; verbs override it.
/// The builder is not thread-safe; <see cref="Build"/> is idempotent - a second build over
/// the same services is a no-op, so registration can never double up.
/// </summary>
/// <example>
/// <code>
/// builder.Services.AddOpenApiBasics()
///        .WithApiName( "General Claims Online Services API" )
///        .WithApiDescription( "Online submission and tracking of claim requests" )
///        .WithBearerAuth()
///        .WithDefaultApiVersion( new ApiVersion( 1, 0 ) )
///        .Build();
///
/// app.MapOpenApiBasics();
/// </code>
/// </example>
public sealed class OpenApiBasicsBuilder
{
    private readonly IServiceCollection _services;
    private readonly WebApplicationBuilder? _webBuilder;
    private readonly List<Action<OpenApiBasicsOptions>> _optionActions = [];
    private readonly List<SecuritySchemeDefinition> _securitySchemes = [];
    private readonly List<ExampleDefinition> _dtoExamples = [];
    private readonly List<Action<OpenApiOptions>> _configureActions = [];
    private IConfiguration? _configuration;
    private IApiVersionReader? _apiVersionReader;


    internal OpenApiBasicsBuilder( IServiceCollection services, WebApplicationBuilder? webBuilder )
    {
        _services   = services;
        _webBuilder = webBuilder;
    }


    /// <summary>Binds the <c>OpenApiBasics</c> configuration section; verbs override it.</summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder ReadFromConfiguration( IConfiguration configuration )
    {
        ArgumentNullException.ThrowIfNull( configuration );
        _configuration = configuration;
        return this;
    }

    /// <summary>Sets the API title written to every document.</summary>
    /// <param name="apiName">The API name.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="apiName"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithApiName( string apiName )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( apiName );
        _optionActions.Add( o => o.ApiName = apiName );
        return this;
    }

    /// <summary>Sets the API description written to every document.</summary>
    /// <param name="apiDescription">The API description.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="apiDescription"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder WithApiDescription( string apiDescription )
    {
        ArgumentNullException.ThrowIfNull( apiDescription );
        _optionActions.Add( o => o.ApiDescription = apiDescription );
        return this;
    }

    /// <summary>Declares a Bearer (JWT) security scheme.</summary>
    /// <param name="schemeName">The scheme name in the document.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithBearerAuth( string schemeName = "Bearer" ) => AddScheme( schemeName, SecuritySchemeKind.Bearer, headerName: null );

    /// <summary>Declares a Basic security scheme.</summary>
    /// <param name="schemeName">The scheme name in the document.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithBasicAuth( string schemeName = "Basic" ) => AddScheme( schemeName, SecuritySchemeKind.Basic, headerName: null );

    /// <summary>Declares an API-key security scheme carried in a header.</summary>
    /// <param name="headerName">The header that carries the key.</param>
    /// <param name="schemeName">The scheme name in the document.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="headerName"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithApiKeyAuth( string headerName = "X-Api-Key", string schemeName = "ApiKey" )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( headerName );
        return AddScheme( schemeName, SecuritySchemeKind.ApiKey, headerName );
    }

    /// <summary>Stops deriving security schemes from the registered authentication configuration.</summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithoutSecurityFromAuthentication()
    {
        _optionActions.Add( o => o.SecurityFromAuthentication = false );
        return this;
    }

    /// <summary>Sets the default API version.</summary>
    /// <param name="version">The default version.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="version"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder WithDefaultApiVersion( ApiVersion version )
    {
        ArgumentNullException.ThrowIfNull( version );
        _optionActions.Add( o => o.DefaultApiVersion = version );
        return this;
    }

    /// <summary>Declares the API versions that each get their own document.</summary>
    /// <param name="versions">The versions, in document order.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="versions"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder WithApiVersions( params ApiVersion[] versions )
    {
        ArgumentNullException.ThrowIfNull( versions );
        _optionActions.Add( o =>
        {
            o.ApiVersions.Clear();
            foreach ( var version in versions )
            {
                o.ApiVersions.Add( version );
            }
        } );
        return this;
    }

    /// <summary>Sets the Asp.Versioning group-name format; the group name is the document name.</summary>
    /// <param name="format">The format, e.g. <c>'v'VVV</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="format"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithGroupNameFormat( string format )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( format );
        _optionActions.Add( o => o.GroupNameFormat = format );
        return this;
    }

    /// <summary>Substitutes the version placeholder in document paths (the default).</summary>
    /// <param name="substitute">Whether to substitute.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithSubstituteApiVersionInUrl( bool substitute = true )
    {
        _optionActions.Add( o => o.SubstituteApiVersionInUrl = substitute );
        return this;
    }

    /// <summary>Reports supported and deprecated API versions in responses (the default).</summary>
    /// <param name="report">Whether to report.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithReportApiVersions( bool report = true )
    {
        _optionActions.Add( o => o.ReportApiVersions = report );
        return this;
    }

    /// <summary>Treats a request without a version as the default version (the default).</summary>
    /// <param name="assume">Whether to assume the default version.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithAssumeDefaultVersionWhenUnspecified( bool assume = true )
    {
        _optionActions.Add( o => o.AssumeDefaultVersionWhenUnspecified = assume );
        return this;
    }

    /// <summary>
    /// Sets how the API version is read from requests. The default is the URL segment
    /// (<see cref="UrlSegmentApiVersionReader"/>).
    /// </summary>
    /// <param name="reader">The version reader.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder WithApiVersionReader( IApiVersionReader reader )
    {
        ArgumentNullException.ThrowIfNull( reader );
        _apiVersionReader = reader;
        return this;
    }

    /// <summary>Serves and generates YAML documents instead of the JSON default.</summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithYaml()
    {
        _optionActions.Add( o => o.DocumentFormat = OpenApiBasicsDocumentFormat.Yaml );
        return this;
    }

    /// <summary>Emits OpenAPI 3.0 documents instead of the 3.1 default.</summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithOpenApi30()
    {
        _optionActions.Add( o => o.SpecVersion = OpenApiBasicsSpecVersion.V30 );
        return this;
    }

    /// <summary>Maps the Scalar UI at <paramref name="path"/> (the default UI).</summary>
    /// <param name="path">The UI path.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithScalarUi( string path = "/scalar" )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( path );
        _optionActions.Add( o =>
        {
            o.UiEnabled = true;
            o.UiPath    = path;
        } );
        return this;
    }

    /// <summary>Maps the document endpoints without any UI.</summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithoutUi()
    {
        _optionActions.Add( o => o.UiEnabled = false );
        return this;
    }

    /// <summary>
    /// Exposes the document endpoints and UI outside Development too. The default maps
    /// them in Development only.
    /// </summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithUiOutsideDevelopment()
    {
        _optionActions.Add( o => o.DevOnly = false );
        return this;
    }

    /// <summary>Sets the document endpoint pattern (<c>{documentName}</c> is replaced per version).</summary>
    /// <param name="pattern">The pattern, e.g. <c>/openapi/{documentName}.json</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="pattern"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithDocumentPath( string pattern )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( pattern );
        _optionActions.Add( o => o.DocumentPathPattern = pattern );
        return this;
    }

    /// <summary>
    /// Configures build-time generation: where the spec and the <c>.http</c> file are
    /// written by <c>GenerateOpenApiBasicsDocumentsAsync</c>. Either path may be omitted.
    /// </summary>
    /// <param name="specPath">The spec output path, or <see langword="null"/> to skip the spec.</param>
    /// <param name="httpPath">The <c>.http</c> output path, or <see langword="null"/> to skip it.</param>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithDocumentGeneration( string? specPath = null, string? httpPath = null )
    {
        _optionActions.Add( o =>
        {
            o.GenerationSpecPath = specPath;
            o.GenerationHttpPath = httpPath;
        } );
        return this;
    }

    /// <summary>
    /// Registers a DTO-level named request example, applied to every operation taking
    /// <typeparamref name="TRequest"/> that does not declare an example with the same name
    /// endpoint-locally (endpoint-local wins).
    /// </summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="instance">The example instance, serialized with the application's JSON options.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithExample<TRequest>( string name, TRequest instance )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( name );
        _dtoExamples.Add( new ExampleDefinition( name, typeof( TRequest ), instance, IsResponse: false, StatusCode: 0 ) );
        return this;
    }

    /// <summary>Registers a DTO-level named response example; see <see cref="WithExample{TRequest}"/>.</summary>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="statusCode">The HTTP status code the example belongs to.</param>
    /// <param name="name">The example name shown in the Examples dropdown.</param>
    /// <param name="instance">The example instance.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    public OpenApiBasicsBuilder WithResponseExample<TResponse>( int statusCode, string name, TResponse instance )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( name );
        _dtoExamples.Add( new ExampleDefinition( name, typeof( TResponse ), instance, IsResponse: true, statusCode ) );
        return this;
    }

    /// <summary>Stops filling in missing envelope error responses.</summary>
    /// <returns>This builder.</returns>
    public OpenApiBasicsBuilder WithoutErrorResponses()
    {
        _optionActions.Add( o => o.ErrorResponsesEnabled = false );
        return this;
    }

    /// <summary>
    /// The escape hatch: raw access to each document's native
    /// <see cref="OpenApiOptions"/> (extra transformers, schema reference ids, ...),
    /// applied after the built-in transformers.
    /// </summary>
    /// <param name="configure">The configuration action.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public OpenApiBasicsBuilder ConfigureOpenApi( Action<OpenApiOptions> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );
        _configureActions.Add( configure );
        return this;
    }

    /// <summary>Registers everything the verbs selected. Idempotent.</summary>
    /// <returns>The service collection.</returns>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Reliability", "CA2000",
                                                       Justification = "The state is a container-owned singleton; the service provider disposes it at shutdown." ) ]
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Reliability", "CA2000:Dispose objects before losing scope",
        Justification = "The state is a container-owned singleton; the service provider disposes it at shutdown." )]
    public IServiceCollection Build()
    {
        if ( _services.Any( d => d.ServiceType == typeof( OpenApiBasicsState ) ) )
        {
            return _services;
        }

        var options = ResolveOptions();
        var state   = CreateState( options );
        RegisterVersioning( options, state );
        return _services;
    }


    private OpenApiBasicsOptions ResolveOptions()
    {
        var options       = new OpenApiBasicsOptions();
        var configuration = _configuration ?? _webBuilder?.Configuration;
        configuration?.GetSection( "OpenApiBasics" ).Bind( options );
        foreach ( var action in _optionActions )
        {
            action( options );
        }

        if ( options.ApiVersions.Count == 0 )
        {
            options.ApiVersions.Add( options.DefaultApiVersion );
        }

        return options;
    }


    private OpenApiBasicsState CreateState( OpenApiBasicsOptions options )
    {
        var state = new OpenApiBasicsState( options )
        {
            ApiVersionReader = _apiVersionReader,
        };
        state.SecuritySchemes.AddRange( _securitySchemes );
        state.DtoExamples.AddRange( _dtoExamples );
        state.ConfigureActions.AddRange( _configureActions );
        foreach ( var version in options.ApiVersions )
        {
            state.DocumentNames.Add( OpenApiBasicsHelpers.FormatGroupName( options.GroupNameFormat, version ) );
        }

        _services.AddSingleton( _ => state );
        _services.TryAddSingleton( options );
        return state;
    }


    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "ApiVersioning", "AV0029:AddApiVersioning().AddOpenApi() registers the OpenAPI services that describe API versions",
        Justification = "AddOpenApi(name) only registers the keyed IOpenApiDocumentProvider used by build-time generation; versioned documents come from AddApiVersioning().AddOpenApi()." )]
    private void RegisterVersioning( OpenApiBasicsOptions options, OpenApiBasicsState state )
    {
        _services.AddApiVersioning( versioning =>
                  {
                      versioning.DefaultApiVersion                   = options.DefaultApiVersion;
                      versioning.AssumeDefaultVersionWhenUnspecified = options.AssumeDefaultVersionWhenUnspecified;
                      versioning.ReportApiVersions                   = options.ReportApiVersions;
                      versioning.ApiVersionReader                    = _apiVersionReader ?? new UrlSegmentApiVersionReader();
                  } )
                 .AddMvc()
                 .AddApiExplorer( explorer =>
                  {
                      explorer.GroupNameFormat           = options.GroupNameFormat;
                      explorer.SubstituteApiVersionInUrl = options.SubstituteApiVersionInUrl;
                  } )
                 .AddOpenApi( versioned => ConfigureDocument( versioned, options, state ) );

        // Keyed document providers for build-time generation: the versioned registration
        // above configures the documents, but only AddOpenApi(name) registers an
        // IOpenApiDocumentProvider per document name.
        foreach ( var documentName in state.DocumentNames )
        {
            _services.AddOpenApi( documentName );
        }
    }


    private static void ConfigureDocument( Asp.Versioning.OpenApi.VersionedOpenApiOptions versioned,
                                           OpenApiBasicsOptions options,
                                           OpenApiBasicsState state )
    {
        var openApi = versioned.Document;
        openApi.OpenApiVersion = options.SpecVersion == OpenApiBasicsSpecVersion.V30
                                     ? OpenApiSpecVersion.OpenApi3_0
                                     : OpenApiSpecVersion.OpenApi3_1;
        var version = versioned.Description.ApiVersion;
        var text    = string.Create( CultureInfo.InvariantCulture, $"{version.MajorVersion ?? 0}.{version.MinorVersion ?? 0}" );
        openApi.AddDocumentTransformer( new OpenApiBasicsDocumentTransformer( state, text ) );
        openApi.AddOperationTransformer( new OpenApiBasicsOperationTransformer( state ) );
        openApi.AddSchemaTransformer( new OpenApiBasicsSchemaTransformer() );
        foreach ( var configure in state.ConfigureActions )
        {
            configure( openApi );
        }
    }


    private OpenApiBasicsBuilder AddScheme( string schemeName, SecuritySchemeKind kind, string? headerName )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( schemeName );
        _securitySchemes.Add( new SecuritySchemeDefinition( schemeName, kind, headerName ) );
        return this;
    }
}
