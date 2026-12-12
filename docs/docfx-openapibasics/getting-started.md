# Getting started

## The builder

`AddOpenApiBasics()` returns a fluent builder in the same grammar as BasicLog. No verbs registers the defaults: an API version 1.0 document, security schemes derived from authentication, envelope error responses, Scalar UI mapped dev-only, JSON documents. Configuration (the `OpenApiBasics` section) binds first; verbs override it. `Build()` is idempotent.

| Verb | What it does |
| --- | --- |
| `WithApiName(name)` / `WithApiDescription(text)` | Document `info.title` / `info.description` |
| `WithBearerAuth()` / `WithBasicAuth()` / `WithApiKeyAuth(header)` | Declare a security scheme |
| `WithoutSecurityFromAuthentication()` | Stop deriving schemes from authentication |
| `WithDefaultApiVersion(version)` / `WithApiVersions(...)` | Default version; versions that each get a document |
| `WithGroupNameFormat(format)` | Asp.Versioning group-name format (document name), default `'v'VVV` |
| `WithSubstituteApiVersionInUrl()` / `WithReportApiVersions()` / `WithAssumeDefaultVersionWhenUnspecified()` | Versioning behaviour |
| `WithApiVersionReader(reader)` | How the version is read (URL segment by default) |
| `WithYaml()` | YAML documents instead of the JSON default |
| `WithOpenApi30()` | OpenAPI 3.0 instead of the 3.1 default |
| `WithScalarUi(path)` / `WithoutUi()` / `WithUiOutsideDevelopment()` | UI selection and exposure |
| `WithDocumentPath(pattern)` | Document endpoint pattern |
| `WithExample<T>(name, instance)` / `WithResponseExample<T>(status, name, instance)` | DTO-level named examples |
| `WithDocumentGeneration(specPath, httpPath)` | Build-time generation outputs |
| `WithoutErrorResponses()` | Stop filling envelope error responses |
| `ConfigureOpenApi(configure)` | Escape hatch: raw native `OpenApiOptions` per document |
| `ReadFromConfiguration(configuration)` | Bind the `OpenApiBasics` section (automatic on the `WebApplicationBuilder` overload) |

`app.MapOpenApiBasics()` maps one document endpoint per version plus the Scalar UI. Both map in Development only by default.

## Security

Schemes come from two places: explicit verbs, and derivation from the registered authentication schemes (Bearer/Basic/ApiKey handler names). Every operation carries the requirement unless it is marked `AllowAnonymous`.

## Envelope and error responses

`BaseResponse` and `Error` component schemas document the real wire shape. Missing error responses (400, 404, 409, 500, plus 401/403 when security exists) are filled as `application/problem+json` with the envelope schema and an example carrying `traceId`/`transId`, using the APIResponses status mapping.

## Examples: three layers

1. **Endpoint-local (Minimal APIs, primary):** `.WithExample(name, instance)` and `.WithResponseExample(status, name, instance)` chained on the endpoint. Multiple named examples render as the Examples dropdown in Scalar and Swagger UI.
2. **Controller attributes:** `[OpenApiExample(name, type, factory)]` and `[OpenApiResponseExample(status, name, type, factory)]` with parameterless public static factory methods.
3. **Property schema examples:** `[OpenApiExample(value)]` on DTO properties, serialized with the correct JSON type (`1500` stays a number). Registered by default - the attribute cannot silently do nothing.

DTO-level builder examples fill in behind endpoint-local ones; endpoint-local wins a name clash. Typed instances serialize with the application's JSON options, so examples cannot drift from the DTO.

## Build-time generation

```csharp
builder.Services.AddOpenApiBasics()
       .WithDocumentGeneration( specPath: "openapi.json", httpPath: "api.http" )
       .Build();

if ( args.Contains( "--generate-openapi" ) )
{
    await app.GenerateOpenApiBasicsDocumentsAsync();
    return;
}
```

With several API versions, the version name is inserted before the extension (`openapi.v1.json`, `api.v2.http`). The `.http` file turns every operation into a runnable request (Visual Studio, Rider, VS Code REST Client); named examples become request variants, and host/credentials stay variables (`@host`, `@token`, `@apiKey`), never literals. Commit both outputs and gate CI on drift:

```bash
dotnet run -- --generate-openapi
git diff --exit-code openapi.json api.http
```

## Configuration

```json
{
  "OpenApiBasics": {
    "ApiName": "General Claims Online Services API",
    "UiPath": "/scalar",
    "DevOnly": true
  }
}
```
