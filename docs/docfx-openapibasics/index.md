# ZhEaIsNsAaBn.OpenAPI.Basics

OpenAPI basics for ASP.NET Core on the native `Microsoft.AspNetCore.OpenApi` generator - no Swashbuckle: fluent builder registration, per-version documents, security schemes wired from your authentication, the `BaseResponse`/`Error` envelope documented as the real wire shape with auto-generated error examples, three example layers, Scalar UI dev-only by default, JSON documents by default (YAML opt-in), and build-time spec plus `.http` file generation.

## Install

```bash
dotnet add package ZhEaIsNsAaBn.OpenAPI.Basics
```

Targets **`net10.0` only**: the native OpenAPI generator, Scalar.AspNetCore and Asp.Versioning 10.x ship no `net8.0` asset, and .NET 8 left support on 2026-11-10.

## Quick start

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

Named examples live next to the endpoint and render as the Examples dropdown:

```csharp
app.MapPost( "/api/v{version:apiVersion}/claims", CreateClaim )
   .WithExample( "Valid claim", new CreateClaimRequest { PolicyNumber = "POL-1001", Amount = 1500 } )
   .WithExample( "Travel claim", new CreateClaimRequest { PolicyNumber = "POL-2002", Amount = 300 } )
   .WithResponseExample( 201, "Created", BaseResponse<ClaimDto>.Ok( sample ) );
```

See [Getting started](getting-started.md) for the builder verbs, the three example layers, security, and build-time generation.
