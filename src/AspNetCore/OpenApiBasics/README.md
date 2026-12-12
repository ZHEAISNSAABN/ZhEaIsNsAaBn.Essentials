# ZhEaIsNsAaBn.OpenAPI.Basics

OpenAPI basics for ASP.NET Core on the native `Microsoft.AspNetCore.OpenApi` generator - no Swashbuckle: fluent builder registration, per-version documents, security schemes wired from your authentication, the `BaseResponse`/`Error` envelope documented as the real wire shape with auto-generated error examples, three example layers, Scalar UI dev-only by default, JSON documents by default (YAML opt-in), and build-time spec plus `.http` file generation.

## Key features

- **Fluent builder, sensible defaults** - `AddOpenApiBasics().Build()` registers a version 1.0 document; verbs name, describe, secure and version the API. Configuration binds first, verbs override. `Build()` is idempotent.
- **Per-version documents** - Asp.Versioning URL-segment versioning by default; one document per API version (`/openapi/v1.json`, `/openapi/v2.json`).
- **Security from authentication** - Bearer/Basic/ApiKey schemes are derived from the registered authentication schemes, or declared with `WithBearerAuth()` / `WithBasicAuth()` / `WithApiKeyAuth()`. Operations require them unless marked `AllowAnonymous`.
- **Envelope-aware** - `BaseResponse` and `Error` component schemas, missing error responses (400/401/403/404/409/500) filled as `application/problem+json` with the envelope and an example carrying `traceId`/`transId`.
- **Three example layers** - endpoint-local `.WithExample(name, instance)` / `.WithResponseExample(status, name, instance)` on Minimal APIs (multiple named examples render as the Examples dropdown), controller attributes, and property-level `[OpenApiExample(value)]` schema examples with the correct JSON type. DTO-level builder examples fill in behind endpoint-local ones.
- **Scalar UI, dev-only by default** - documents and UI map in Development only unless `WithUiOutsideDevelopment()` says otherwise.
- **`.http` generation** - every operation becomes a runnable request; named examples become request variants; host and credentials stay variables, never literals. Generate at build time, commit the file, let CI fail on drift.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.OpenAPI.Basics
```

**Targets `net10.0` only.** The native OpenAPI generator, Scalar.AspNetCore and Asp.Versioning 10.x ship no `net8.0` asset, and .NET 8 left support on 2026-11-10. Depends on `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `Asp.Versioning.Http`, `Asp.Versioning.Mvc`, `Asp.Versioning.Mvc.ApiExplorer` and `ZhEaIsNsAaBn.AspNetCore.APIResponses`.

## How to use

```csharp
builder.Services.AddOpenApiBasics()
       .WithApiName( "General Claims Online Services API" )
       .WithApiDescription( "Online submission and tracking of claim requests" )
       .WithBearerAuth()
       .WithDefaultApiVersion( new ApiVersion( 1, 0 ) )
       .Build();

var app = builder.Build();
app.MapOpenApiBasics();   // /openapi/v1.json + Scalar UI at /scalar (Development only)
```

Named examples, endpoint-local:

```csharp
app.MapPost( "/api/v{version:apiVersion}/claims", CreateClaim )
   .WithExample( "Valid claim", new CreateClaimRequest { PolicyNumber = "POL-1001", Amount = 1500 } )
   .WithExample( "Travel claim", new CreateClaimRequest { PolicyNumber = "POL-2002", Amount = 300 } )
   .WithResponseExample( 201, "Created", BaseResponse<ClaimDto>.Ok( sample ) );
```

Property schema examples:

```csharp
public sealed class CreateClaimRequest
{
    [ OpenApiExample( "POL-1001" ) ]
    public string PolicyNumber { get; set; } = "";

    [ OpenApiExample( 1500 ) ]   // serialized as the JSON number 1500, never "1500"
    public int Amount { get; set; }
}
```

Build-time generation (spec + `.http`), committed next to the code:

```csharp
builder.Services.AddOpenApiBasics()
       .WithDocumentGeneration( specPath: "openapi.json", httpPath: "api.http" )
       .Build();

// in Program.cs, before app.Run():
if ( args.Contains( "--generate-openapi" ) )
{
    await app.GenerateOpenApiBasicsDocumentsAsync();
    return;
}
```

CI drift gate: run the generation flag, then `git diff --exit-code openapi.json api.http`.

## Configuration

The `OpenApiBasics` section binds first; builder verbs override it:

```json
{
  "OpenApiBasics": {
    "ApiName": "General Claims Online Services API",
    "UiPath": "/scalar",
    "DevOnly": true
  }
}
```
