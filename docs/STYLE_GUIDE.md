# ZhEaIsNsAaBn.Essentials - Style Guide

This project adopts the Generalized Style Guide v2.3.2. Project rules below
are this repo's facts and local decisions; override and bypass tags live in
"Generalized guide overrides" and nowhere else. Enforcement: editorconfig
pack severities in `.editorconfig` (tests relaxations in
`tests/.editorconfig`), `zh` checks from the pinned `slopthreshold` package (pin in
`requirements-tools.txt`, run via `scripts/zh.sh`) (tags, chars, ci, health,
drift), git hooks in `.githooks/`, AI edit hooks (`.claude/`, `.codex/`,
`.cursor/`), SonarQube quality gate in CI. Run `scripts/zh.sh pr` (install once
with `bash scripts/install-tools.sh`) before pushing. Where a local rule below conflicts with a generalized
REQUIRED rule, the generalized rule wins unless a tag below says otherwise.

## Generalized guide overrides

- OVERRIDE ST-FMT-15: localized error texts are product data in `.resx` resources and tests (scope: src/Core/LayerResponse/Errors/**, tests/**) — built-in CommonErrors texts ship as resources in English, Arabic, German, Spanish, French and Portuguese, and zh.json chars_allow mirrors this scope.
- OVERRIDE ST-DEP-03: Microsoft.SourceLink.GitHub stays on the SDK-coupled 10.0.403 line despite 63 open PRs — the version follows the .NET SDK servicing line, not the standalone latest.
- BYPASS ST-ERR-05: the implicit Exception conversion (`return ex;`) stays as the S3 idiom — it converts at the explicit return site, never deep in the stack, and OperationCanceledException is rethrown via ExceptionDispatchInfo so cancellation always propagates — approved: Hassan, review: 2027-06-01
- BYPASS ST-NAME-13: the namespace is ZhEaIsNsAaBn.Utilities, not project-plus-folder — a ZhEaIsNsAaBn.LayerResponse namespace would hide the LayerResponse type (CS0118) — approved: Hassan, review: 2027-06-01
- OVERRIDE ST-CI-10: locked restore (--locked-mode) plus zh health advisory checks and the SonarQube gate — dependency review is unavailable on a private repo without GHAS.
- OVERRIDE ST-SEC-16: SonarQube taint/security rules in the CI gate, plus gitleaks and zizmor steps — CodeQL is unavailable under private repo licensing.
- decision: NUnit3TestAdapter 6.3.1 (ST-DEP-03); 6.4.0 released 2026-12-02, bump evaluated with the NUnit 5 move - review: 2027-03-01
- Local pins kept from before adoption: S101 and S1135 severities are `none` in `.editorconfig` (TODO tracking is handled by the Sonar multicriteria ignore in CI); the Sonar server profile still analyses both.
- Local pin (guide v2.3.2 adoption, 2026-12-11): MA0048 (file name must match type name) is `none` for `*OfT*.cs` files in `.editorconfig` — generic house types live in `LayerResponseOfTResult.cs` / `BaseResponseOfT.cs`, where the OfT suffix distinguishes the generic type's file from the non-generic one.
- Local pin (branch-gate fix, 2026-12-11): MA0018 (static members on generic types) is `none` for `*OfT*.cs` files in `.editorconfig` — the rule is deprecated in favour of CA1000, which APIResponses already suppresses with the wire-envelope rationale, and the named static factories (`Success`, `Failure`, `Ok`, `BadRequest`, ...) on `LayerResponse<TResult>` / `BaseResponse<T>` are the API surface, not an accident. RCS1158 on `LayerResponse<TResult>.ToLayerResponse` is suppressed on the member with the same justification. MA0190 (GeneratedRegex partial property) is suppressed on `ErrorLocalizer.Placeholder` because partial-property GeneratedRegex does not compile on the net8.0 target (CS0592/CS9248); revisit when net8.0 drops. Approver: Hassan; review: 2027-06-01.
- Multi-target `net8.0;net10.0` stays until no consuming app is on .NET 8 (project fact below); the generalized guide's net10 default applies to new packages.

## Project facts

- **Purpose:** the thin, essential building blocks for any .NET app - result types, API responses, exception handling, Serilog logging, OpenAPI basics, and domain entity contracts.
- **Stack:** .NET 8 + .NET 10 class libraries; no database, no frontend. `ZhEaIsNsAaBn.OpenAPI.Basics` is net10.0-only: the native OpenAPI generator, Scalar.AspNetCore and Asp.Versioning 10.x ship no net8.0 asset (Hassan, 2026-12-12).
- **Deployment:** NuGet packages only - no runtime deployment, and library code handles no user data (ST-PRIV-03).
- **Auth:** not applicable - the libraries do not authenticate; the ASP.NET Core packages only shape and localize error responses (ST-SEC-13).
- **Tenancy:** not applicable - stateless building blocks, no tenant data.

## Project rules (generalized-guide prompts)

- **Transport (ST-MSG-04):** none - no messaging in this repo.
- **API versioning (ST-API-05):** package SemVer; public API changes follow the versioning rules in section 9.
- **Caching (ST-PAT-07):** none - no caches in library code.
- **Money (ST-MONEY-02):** no money handling.
- **Time (ST-TIME-03):** instants only; no calendar recurrence.

## Working in adopted code

- Touchpoints on grandfathered code are additive-only. Reuse by duplication first; extracting shared code from grandfathered files needs explicit approval recorded here.
- Mirrored copies (for example a copied test project beside the original) carry a byte-parity assertion test, or they drift.
- Package versions live in `Directory.Packages.props` (central management, section 0). Inline `PackageReference` versions are migration debt: `zh adopt --migrate-cpm` centralizes them.

> **Single source of truth** for this repo. If code and this guide disagree, the guide wins.
> Decisions that shape this guide are recorded in the pull requests that made them.
>
> **What this repo is:** the thin, essential building blocks for any .NET app - result types, API responses,
> exception handling, Serilog logging, OpenAPI basics, and domain entity contracts. A package here must be usable in a library, a console
> app, MAUI, or a web app, unless its folder says otherwise (`src/AspNetCore/`, `src/Serilog/`).

**Scope:** `ZhEaIsNsAaBn.LayerResponse` and, as they move here, `ZhEaIsNsAaBn.AspNetCore.APIResponses`,
`ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers`, `ZhEaIsNsAaBn.OpenAPI.Basics`, `ZhEaIsNsAaBn.Serilog.BasicLog`,
`ZhEaIsNsAaBn.Domain` (contracts and attributes only, zero dependencies - Hassan, 2026-12-12) - and their tests.
**Target:** **`net8.0;net10.0`** for every package unless a package says otherwise. `Nullable` + `ImplicitUsings`
enabled, `TreatWarningsAsErrors` on.
**Quality:** every `Dev` push and every PR to `Dev` is analysed by **SonarQube** (S13). A red quality gate = not done.
**Deployment:** this is a library - no cloud SDKs, no Azure/AWS/GCP dependencies in library code.

## 0. Dependencies - only what a package needs

**`LayerResponse` depends on nothing but .NET.** No driver, no EF, no other `ZhEaIsNsAaBn.*` package.
A new package here adds only the dependencies it actually uses, with their versions in
`Directory.Packages.props` (central package management; transitive pinning on).

**Do NOT use in this repo**

- No AutoMapper; no MediatR; no Syncfusion (no vendor-licensed dependency).
- No web-only dependency in a `src/Core/` package - Core packages must work in a library, console app, and MAUI.

## 1. Naming

| Rule | Example |
|---|---|
| Package / project name: brand + what it is, no bucket words (`Utilities` says nothing) | `ZhEaIsNsAaBn.LayerResponse`, not `ZhEaIsNsAaBn.Utilities.LayerResponse` |
| No brand in type names | `LayerResponse`, not `ZhEaIsNsAaBnLayerResponse` |
| **Private** fields - instance and static - `_camelCase`, `readonly` where possible | `private readonly ISqlDialect _dialect;` |
| **No public or protected fields** - expose a property | `protected ISqlDialect Dialect { get; }` |
| Constants (any accessibility): `PascalCase` | `private const int DefaultTimeoutSeconds = 30;` |
| Parameters & locals: `camelCase` | `ISqlDialect dialect` |
| Interfaces: `I` prefix | `IErrorLocalizer` |
| Generic params: descriptive `T*` | `TResult` |
| **Every** `Task`/`ValueTask` method ends in `Async` - suffix always **last** | `ExecuteAsync`, `ToListAsync` |

## 2. Namespaces

Types live in `ZhEaIsNsAaBn.Utilities` for the Core result types - **exception:** a
`ZhEaIsNsAaBn.LayerResponse` namespace would hide the `LayerResponse` type (CS0118), so the package
name and the namespace deliberately differ (decided 2026-11-08, kept on the move to this repo).
New packages use a namespace that matches their package name, unless the same hiding problem applies.

## 3. The result type

- Every fallible call returns `LayerResponse` / `LayerResponse<T>` - never a bare value, never `null`, never an
  exception for an expected failure.
- `Errors` is never `null` and is **empty on success**. It is an `IReadOnlyList<Error>`; the response owns its
  copy, so mutating the list a failure was built from cannot change the response, and a success cannot be given
  an error after the fact.
- Static factories on `LayerResponse<TResult>` (`Success`, `Failure`) are the house pattern (CA1000 exception).
  `Failure` takes any `IReadOnlyList<Error>` (a `List<Error>`, an array, another response's `Errors`).
- Reading the value: `TryGetResult( out var value )` or deconstruction - `var ( ok, value, errors ) = response;`.
  There is **no implicit conversion from a response to its value**: a failed response read as a value would
  silently become `default`, so the failure must stay visible. The in-conversions stay (`return value;`,
  `return error;`, `return ex;`), as does the conversion to the first `Error`. The exception conversion never
  wraps cancellation: an `OperationCanceledException` is rethrown (BYPASS ST-ERR-05 above), so `return ex;` in a
  catch block cannot stop cancellation from propagating.
- `IsFailureOrEmpty` means failure, or success with **no value**: `null`, an empty string, or an empty
  collection/sequence. A default value such as `0` or `false` is a real answer and does **not** count as empty.
  It never executes an `IQueryable` result (a queryable counts as not empty) - a property must not run a query.
- A response round-trips through JSON: both response types have a `[JsonConstructor]` (protected - factories
  stay the only public way in) that re-checks the invariants, so invalid wire data (success with errors, a
  failure with none) is rejected on read. The computed `IsFailure` / `IsFailureOrEmpty` are `[JsonIgnore]`:
  serializing a response must never run the empty check, which can enumerate the result.
- There is **no paused state** in 0.9.0: `LayerResponseAsync` / `LayerResponseAsync<T>` and their `Pause()`
  factories were removed (deferred). Do not re-add them without a decision.

## 4. Errors

- `Error` is a sealed record: `Code` (stable key clients read), `Type`, `Message` (English, for developers and
  last fallback), `Severity`, `Arguments`, `LocalizedMessage` (resolved user text, set at the edge). User texts live
  in message sources keyed by `Code`, never in per-language properties on the error.
- Two errors are equal when `Code`, `Type` and `Arguments` match - message text, severity, localization,
  exception and additional data do not take part, so a localized or JSON-round-tripped copy still equals the
  original, and a `HashSet<Error>` dedups. `null` arguments and an empty argument set mean the same thing.
  Argument values compare (and hash) by their invariant text form - the text they render as - because a JSON
  round-trip turns them into `JsonElement`s: `10`, `10L` and `"10"` are the same argument. For the same reason
  `ErrorLocalizer` unwraps `JsonElement` values before formatting, so a round-tripped number keeps the wanted
  culture's formatting.
- `Exception` and `AdditionalData` are **never serialized** - logs only.
- An `Error` owns its `Arguments` and `AdditionalData`: both are copied on construction (and on `with`), so
  mutating the caller's dictionary afterwards cannot change the error or move its hash inside a `HashSet<Error>`.
- `Code` is never empty or whitespace - clients branch on it, and only `Error.None` has no code. Construction
  and `with` reject empty codes; `None`'s all-empty JSON shape is the one read-back exception.
- `Message` is serialized with the error (developer text and last user fallback), so it must never carry secrets
  or internal detail. Text written for users goes through `LocalizedMessage`, filled by the API edge.
- `CommonErrors` holds the lean predefined catalog (eight codes): `NotFound`, `OperationHasBeenCanceled`,
  `Undocumented` (`Type` `General`), `ValidationFailed` (`Validation`), `Unauthorized` and `Forbidden`
  (`Security`), `Conflict` (`Conflict`), `Unavailable` (`Availability`). Built-in texts ship as `.resx` resources
  in English, Arabic, German, Spanish, French and Portuguese; app sources override them. A new common error must
  be universal, an expected failure, client-branchable, free of domain nouns, and mappable at the API edge; the
  catalog stays at eight until a distinct client action proves another code. There is exactly one "unknown"
  error: `Error.Unknown( exception )`, code `Unknown`, localized from the same built-in resources.

## 5. JSON

- `Severity` serializes as a **plain string** (`"Severity":"High"`), not an object (`{"Value":"High"}`).
  It is a single-value record, so the default serializer shape is wrong for clients; see
  `Severity.SeverityJsonConverter`. `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`;
  names match case-insensitively (`"high"` reads as `High`).
- `LocalizedMessage` serializes as an object (`Locale` + `Message`) - it has two fields, so the object shape is right.
- `NotifyMode` / `NotifyPriority` are enums and serialize as numbers; their numeric values are frozen
  (old indexes) - never renumber them.

## 6. Error localization

- Message text for users comes from `IErrorLocalizer` / `ErrorLocalizer` at the API edge, in the request's language.
- `Error.Message` stays the English developer text; `LocalizedMessage` is set at the edge, `null` inside the application.
- Resource name = error code (`.resx` via `ResourceErrorMessageSource`); culture chain `ar-EG` -> `ar` -> English.

## 7. XML docs

- XML docs on **every public member** (`GenerateDocumentationFile` is on for packable projects; CS1591 = error).
- Docs are the source for the DocFX documentation site at `https://hassanragai.dev/Documentations/`
  (`docs/docfx/`, per package, themed with the UiKit brand kit). A missing doc on a public member
  breaks the build twice over: CS1591 in `dotnet build`, and a DocFX warning in CI.

## 8. Tests

- NUnit, one test project per package, mirroring `src/` folders under `tests/`.
- A test names the behaviour it proves (`Success_HasNoErrors_AndConvertsToErrorNone`), not the method it calls.
  Test names use underscores (Given_When_Then style), so CA1707 (no underscores in identifiers) is
  suppressed for test projects only, in `tests/Directory.Build.targets` - library code keeps it.
- JSON shape is tested, not assumed: if a type changes its serialized form, a test pins the new form
  (see `Severity_Serializes_AsPlainString_NotValueObject`).
- Coverage is collected in CI (coverlet, `tests/coverage.runsettings`); the SonarQube gate on new code is
  coverage ≥ 80%, duplication ≤ 3%, no new issues.

## 9. Packaging and versioning

- Each `src/` project sets `<VersionPrefix>`; CI adds the suffix: `-dev-NNNN` (Dev), `-rc.N` (UAT), nothing (Prod).
  Local builds get `-dev-0001`.
- First publish of a package is **0.9.0**, never 1.0.0 - a published version can never be unpublished.
- Each package ships its own `README.md` (packed as the NuGet readme) and `CHANGELOG.md`.
- `PackageId` is the public name and can never be renamed after publishing - check the spelling before the
  first publish (`LayerResponse`, not `LayerRespone`).

## 10. Branches and releases

`Dev` -> `UAT` -> `Prod`, one way only. Every change is a feature branch with a PR to `Dev` - no direct pushes
to `Dev`. Branch names are `feature/<thing>` - `Dev/feature/...` is impossible in Git, because `Dev` is
already a branch.

## 11. CI

`.github/workflows/ci.yml` runs the SlopThreshold `zh check` gate (tags, chars, ci, drift; metrics/health advisory), builds and tests the whole solution on every push / PR, runs the SonarQube
analysis and quality gate on Dev pushes and on PRs to Dev, packs on push, publishes Dev/UAT packages to GitHub Packages,
and publishes reports to `https://hassanragai.dev/BuildReports/essentials/` (slug `essentials`).
Prod publishes to nuget.org through **trusted publishing** (OIDC): the `publish-nuget` job logs in with
`NuGet/login` (`id-token: write`, `NUGET_USER` secret) and pushes with the short-lived key - no stored
nuget.org API key. The job runs in the `nuget-org` environment, which
requires a manual approval: a merge to Prod never publishes on its own, because published versions cannot
be deleted. The nuget.org policy must name that environment.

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

`SONAR_TOKEN` / `SONAR_HOST_URL` are env vars / GitHub Secrets - never in code or chat.
