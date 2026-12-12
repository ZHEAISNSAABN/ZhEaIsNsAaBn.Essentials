#region Usings
using Asp.Versioning;
#endregion

namespace ZhEaIsNsAaBn.OpenAPI.Basics;

/// <summary>
/// The resolved OpenApiBasics settings. The fluent builder
/// (<see cref="OpenApiBasicsBuilder"/>) is the registration surface; this type is the
/// configuration-binding model (the <c>OpenApiBasics</c> section) and the singleton the
/// mapping and generation extensions read at runtime. Builder verbs override configuration.
/// </summary>
public sealed class OpenApiBasicsOptions
{
    /// <summary>The API title written to every document's <c>info.title</c>.</summary>
    public string ApiName { get; set; } = "API";

    /// <summary>The API description written to every document's <c>info.description</c>, when set.</summary>
    public string? ApiDescription { get; set; }

    /// <summary>The document format. JSON unless <see cref="OpenApiBasicsBuilder.WithYaml"/> was called.</summary>
    public OpenApiBasicsDocumentFormat DocumentFormat { get; set; } = OpenApiBasicsDocumentFormat.Json;

    /// <summary>The specification version. OpenAPI 3.1 unless the 3.0 escape hatch was chosen.</summary>
    public OpenApiBasicsSpecVersion SpecVersion { get; set; } = OpenApiBasicsSpecVersion.V31;

    /// <summary>Whether the Scalar UI is mapped by <c>MapOpenApiBasics</c>.</summary>
    public bool UiEnabled { get; set; } = true;

    /// <summary>The Scalar UI path.</summary>
    public string UiPath { get; set; } = "/scalar";

    /// <summary>
    /// Whether the document endpoints and UI map only in the Development environment
    /// (the default). Turn off explicitly to expose them elsewhere.
    /// </summary>
    public bool DevOnly { get; set; } = true;

    /// <summary>
    /// The document endpoint pattern. <c>{documentName}</c> is replaced per version;
    /// the extension follows <see cref="DocumentFormat"/> unless a custom pattern is set.
    /// </summary>
    public string? DocumentPathPattern { get; set; }

    /// <summary>The default API version, assumed when a request specifies none (when enabled).</summary>
    public ApiVersion DefaultApiVersion { get; set; } = new( 1, 0 );

    /// <summary>The API versions that get their own document. Empty means just <see cref="DefaultApiVersion"/>.</summary>
    public IList<ApiVersion> ApiVersions { get; } = [];

    /// <summary>The Asp.Versioning group-name format; the group name is the document name.</summary>
    public string GroupNameFormat { get; set; } = "'v'VVV";

    /// <summary>Whether the version placeholder in URLs is substituted in the document paths.</summary>
    public bool SubstituteApiVersionInUrl { get; set; } = true;

    /// <summary>Whether responses report the supported and deprecated API versions.</summary>
    public bool ReportApiVersions { get; set; } = true;

    /// <summary>Whether a request without a version is treated as <see cref="DefaultApiVersion"/>.</summary>
    public bool AssumeDefaultVersionWhenUnspecified { get; set; } = true;

    /// <summary>
    /// Whether security schemes are also derived from the registered authentication schemes
    /// (Bearer/Basic/ApiKey), in addition to any explicit builder verbs.
    /// </summary>
    public bool SecurityFromAuthentication { get; set; } = true;

    /// <summary>
    /// Whether missing error responses (400/401/403/404/409/500) are filled in with the
    /// <c>BaseResponse</c> envelope as <c>application/problem+json</c> plus an example.
    /// </summary>
    public bool ErrorResponsesEnabled { get; set; } = true;

    /// <summary>Where build-time generation writes the spec, when configured.</summary>
    public string? GenerationSpecPath { get; set; }

    /// <summary>Where build-time generation writes the <c>.http</c> file, when configured.</summary>
    public string? GenerationHttpPath { get; set; }
}
