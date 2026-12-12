# Changelog

## 0.9.0

First release. Targets `net10.0` only: the native OpenAPI generator, Scalar.AspNetCore and Asp.Versioning 10.x ship no `net8.0` asset.

- Fluent builder registration: `AddOpenApiBasics()` returns a builder - no verbs registers the defaults (API version 1.0 document, security schemes derived from authentication, envelope error responses, Scalar UI dev-only, JSON documents); verbs cover name/description, Bearer/Basic/ApiKey security, default and listed API versions, group-name format, URL substitution, version reporting, default-version assumption, version reader (URL segment by default), YAML documents, OpenAPI 3.0 escape hatch, Scalar UI path or no UI, UI outside Development, document path, DTO-level examples, document generation paths, and a `ConfigureOpenApi` escape hatch. Configuration (the `OpenApiBasics` section) binds first; verbs override it. `Build()` is idempotent.
- Per-version documents on the native `Microsoft.AspNetCore.OpenApi` generator with Asp.Versioning; no Swashbuckle types anywhere. OpenAPI 3.1 by default, 3.0 via `WithOpenApi30()`.
- Security schemes wired from the registered authentication configuration (Bearer/Basic/ApiKey) plus explicit verbs; operations carry the requirement unless marked `AllowAnonymous`.
- Envelope value-add: `BaseResponse`/`Error` component schemas as the real wire shape; missing error responses (400/401/403/404/409/500, auth pair only when security exists) filled as `application/problem+json` with an envelope example carrying `traceId`/`transId`.
- Three example layers: endpoint-local `WithExample(name, instance)` / `WithResponseExample(status, name, instance)` Minimal API verbs (multiple named examples render as the Examples dropdown), controller `[OpenApiExample]` / `[OpenApiResponseExample]` attributes with static factories, and property-level `[OpenApiExample(value)]` schema examples serialized with the correct JSON type and registered by default. DTO-level builder examples fill in behind endpoint-local ones; typed instances serialize with the application's JSON options.
- Scalar UI mapped by `MapOpenApiBasics()` together with the document endpoints, Development-only by default.
- Build-time generation: `WithDocumentGeneration(specPath, httpPath)` plus `GenerateOpenApiBasicsDocumentsAsync()` writes the spec (JSON default, YAML opt-in) and a runnable `.http` file (named examples as request variants, host/credentials as variables) for committing under a CI drift gate.
