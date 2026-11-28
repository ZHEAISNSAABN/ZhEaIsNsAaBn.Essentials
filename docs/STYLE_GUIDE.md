# ZhEaIsNsAaBn.Essentials — Style Guide

> **Single source of truth** for this repo. If code and this guide disagree, the guide wins.
> The agreed decisions behind this repo live in `docs/AGREED_DECISIONS.md` — that file is the rules; this file is how the
> code follows them.
>
> **What this repo is:** the thin, essential building blocks for any .NET app — result types, API responses,
> exception handling, Serilog logging, and OpenAPI basics. A package here must be usable in a library, a console
> app, MAUI, or a web app, unless its folder says otherwise (`src/AspNetCore/`, `src/Serilog/`).

**Scope:** `ZhEaIsNsAaBn.LayerResponse` and, as they move here, `ZhEaIsNsAaBn.AspNetCore.APIResponses`,
`ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers`, `ZhEaIsNsAaBn.OpenAPI.Basics`, `ZhEaIsNsAaBn.Serilog.BasicLog` — and their tests.
**Target:** **`net8.0;net10.0`** for every package unless a package says otherwise. `Nullable` + `ImplicitUsings`
enabled, `TreatWarningsAsErrors` on.
**Quality:** every `Dev` push and every PR to `Dev` is analysed by **SonarQube** (§13). A red quality gate = not done.
**Deployment:** this is a library — no cloud SDKs, no Azure/AWS/GCP dependencies in library code.

## 0. Dependencies — only what a package needs

**`LayerResponse` depends on nothing but .NET.** No driver, no EF, no other `ZhEaIsNsAaBn.*` package.
A new package here adds only the dependencies it actually uses, with their versions in
`Directory.Packages.props` (central package management; transitive pinning on).

**Do NOT use in this repo**

- No AutoMapper; no MediatR; no Syncfusion (no vendor-licensed dependency).
- No web-only dependency in a `src/Core/` package — Core packages must work in a library, console app, and MAUI.

## 1. Naming

| Rule | Example |
|---|---|
| Package / project name: brand + what it is, no bucket words (`Utilities` says nothing) | `ZhEaIsNsAaBn.LayerResponse`, not `ZhEaIsNsAaBn.Utilities.LayerResponse` |
| No brand in type names | `LayerResponse`, not `ZhEaIsNsAaBnLayerResponse` |
| **Private** fields — instance and static — `_camelCase`, `readonly` where possible | `private readonly ISqlDialect _dialect;` |
| **No public or protected fields** — expose a property | `protected ISqlDialect Dialect { get; }` |
| Constants (any accessibility): `PascalCase` | `private const int DefaultTimeoutSeconds = 30;` |
| Parameters & locals: `camelCase` | `ISqlDialect dialect` |
| Interfaces: `I` prefix | `IErrorLocalizer` |
| Generic params: descriptive `T*` | `TResult` |
| **Every** `Task`/`ValueTask` method ends in `Async` — suffix always **last** | `ExecuteAsync`, `ToListAsync` |

## 2. Namespaces

Types live in `ZhEaIsNsAaBn.Utilities` for the Core result types — **exception:** a
`ZhEaIsNsAaBn.LayerResponse` namespace would hide the `LayerResponse` type (CS0118), so the package
name and the namespace deliberately differ (decided 2026-11-08, kept on the move to this repo).
New packages use a namespace that matches their package name, unless the same hiding problem applies.

## 3. The result type

- Every fallible call returns `LayerResponse` / `LayerResponse<T>` — never a bare value, never `null`, never an
  exception for an expected failure.
- `Errors` is never `null` and is **empty on success**.
- Static factories on `LayerResponse<TResult>` (`Success`, `Failure`) are the house pattern (CA1000 exception).
- There is **no paused state** in 0.9.0: `LayerResponseAsync` / `LayerResponseAsync<T>` and their `Pause()`
  factories were removed (deferred, see `docs/AGREED_DECISIONS.md`). Do not re-add them without a decision.

## 4. Errors

- `Error` is a sealed record: `Code` (stable key clients read), `Type`, `Message` (English, for developers),
  `MessageAR` (transitional — removed once every error catalog ships `.resx` files), `Severity`, `Arguments`.
- `Exception` and `AdditionalData` are **never serialized** — logs only.
- `CommonErrors` holds the predefined catalog: `NotFound`, `OperationHasBeenCanceled`, `UNDOCUMENTED`, `UnknownError`.

## 5. JSON

- `Severity` serializes as a **plain string** (`"Severity":"High"`), not an object (`{"Value":"High"}`).
  It is a single-value record, so the default serializer shape is wrong for clients; see
  `Severity.SeverityJsonConverter`. `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`.
- `LocalizedMessage` serializes as an object (`Locale` + `Message`) — it has two fields, so the object shape is right.
- `NotifyMode` / `NotifyPriority` are enums and serialize as numbers; their numeric values are frozen
  (old indexes) — never renumber them.

## 6. Error localization

- Message text for users comes from `IErrorLocalizer` / `ErrorLocalizer` at the API edge, in the request's language.
- `Error.Message` stays the English developer text; `LocalizedMessage` is set at the edge, `null` inside the application.
- Resource name = error code (`.resx` via `ResourceErrorMessageSource`); culture chain `ar-EG` → `ar` → English.

## 7. XML docs

- XML docs on **every public member** (`GenerateDocumentationFile` is on for packable projects; CS1591 = error).
- Docs are the source for the DocFX documentation site at `https://hassanragai.dev/Documentations/`
  (`docs/docfx/`, per package, themed with the UiKit brand kit). A missing doc on a public member
  breaks the build twice over: CS1591 in `dotnet build`, and a DocFX warning in CI.

## 8. Tests

- NUnit, one test project per package, mirroring `src/` folders under `tests/`.
- A test names the behaviour it proves (`Success_HasNoErrors_AndConvertsToErrorNone`), not the method it calls.
  Test names use underscores (Given_When_Then style), so CA1707 (no underscores in identifiers) is
  suppressed for test projects only, in `tests/Directory.Build.targets` — library code keeps it.
- JSON shape is tested, not assumed: if a type changes its serialized form, a test pins the new form
  (see `Severity_Serializes_AsPlainString_NotValueObject`).
- Coverage is collected in CI (coverlet, `tests/coverage.runsettings`); the SonarQube gate on new code is
  coverage ≥ 80%, duplication ≤ 3%, no new issues.

## 9. Packaging and versioning

- Each `src/` project sets `<VersionPrefix>`; CI adds the suffix: `-dev-NNNN` (Dev), `-rc.N` (UAT), nothing (Prod).
  Local builds get `-dev-0001`.
- First publish of a package is **0.9.0**, never 1.0.0 — a published version can never be unpublished.
- Each package ships its own `README.md` (packed as the NuGet readme) and `CHANGELOG.md`.
- `PackageId` is the public name and can never be renamed after publishing — check the spelling before the
  first publish (`LayerResponse`, not `LayerRespone`).

## 10. Branches and releases

`Dev` → `UAT` → `Prod`, one way only. Every change is a feature branch with a PR to `Dev` — no direct pushes
to `Dev`. Branch names are `feature/<thing>` — `Dev/feature/...` is impossible in Git, because `Dev` is
already a branch.

## 11. CI

`.github/workflows/ci.yml` builds and tests the whole solution on every push / PR, runs the SonarQube
analysis and quality gate on Dev pushes and on PRs to Dev, packs on push, publishes Dev/UAT packages to GitHub Packages,
and publishes reports to `https://hassanragai.dev/BuildReports/essentials/` (slug `essentials`).
nuget.org publishing on Prod is commented out in the workflow until the first public release is ready.

## 12. SonarQube

Project key in `sonar-project.properties` (main branch `Dev`). PRs to Dev get their own pull-request
analysis (stored per PR, it does not overwrite the Dev branch analysis); the gate must be green
before merging. Local check before push:

```bash
dotnet tool restore
dotnet sonarscanner begin -k:"$SONAR_PROJECT_KEY" \
  -d:sonar.host.url="$SONAR_HOST_URL" -d:sonar.token="$SONAR_TOKEN" \
  -d:sonar.cs.opencover.reportsPaths="**/TestResults/**/coverage.opencover.xml" \
  -d:sonar.qualitygate.wait=true
dotnet build ZhEaIsNsAaBn.Essentials.slnx --no-incremental
dotnet test ZhEaIsNsAaBn.Essentials.slnx --no-build --collect:"XPlat Code Coverage;Format=opencover"
dotnet sonarscanner end -d:sonar.token="$SONAR_TOKEN"
```

`SONAR_TOKEN` / `SONAR_HOST_URL` are env vars / GitHub Secrets — never in code or chat.
