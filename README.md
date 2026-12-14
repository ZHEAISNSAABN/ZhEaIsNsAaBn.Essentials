# ZhEaIsNsAaBn.Essentials

[![CI](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/actions/workflows/ci.yml/badge.svg?branch=Dev)](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/actions/workflows/ci.yml?query=branch%3ADev)
[![Coverage](https://hassanragai.dev/BuildReports/essentials/coverage/badge_linecoverage.svg)](https://hassanragai.dev/BuildReports/essentials/coverage/)
[![SonarQube ](https://hassanragai.dev/BuildReports/essentials/sonar/alert_status.svg)](https://hassanragai.dev/BuildReports/essentials/sonar/)
[![SlopThreshold](https://hassanragai.dev/BuildReports/essentials/badges/slopthreshold.svg)](https://hassanragai.dev/BuildReports/essentials/)

Essential building blocks for any .NET app - result types, API responses, exception handling, Serilog logging, OpenAPI basics, and domain entity contracts.

Reusable `ZhEaIsNsAaBn.*` NuGet packages for .NET 8 and .NET 10.

Full rules: [`docs/STYLE_GUIDE.md`](docs/STYLE_GUIDE.md) - single source of
truth; if code and the guide disagree, the guide wins.

## Packages

| Package | Contents | Docs |
|---|---|---|
| `ZhEaIsNsAaBn.LayerResponse` | `LayerResponse` / `LayerResponse<T>` result type with coded, localizable `Error` records | <https://hassanragai.dev/Documentations/Essentials/LayerResponse/> |
| `ZhEaIsNsAaBn.AspNetCore.APIResponses` | `LayerResponse` results as HTTP responses: `BaseResponse` envelope, status mapping, error localization | <https://hassanragai.dev/Documentations/Essentials/APIResponses/> |
| `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` | Exception handlers answering with the `BaseResponse` envelope, fluent builder, problem details in the same shape | <https://hassanragai.dev/Documentations/Essentials/ExceptionHandlers/> |
| `ZhEaIsNsAaBn.Serilog.BasicLog` | Lean Serilog defaults: console sink, correlation, `[LogIgnore]` redaction, request logging and opt-in request-audit capture into your own store | <https://hassanragai.dev/Documentations/Essentials/BasicLog/> |
| `ZhEaIsNsAaBn.OpenAPI.Basics` | OpenAPI on the native generator (net10.0 only): per-version documents, security from authentication, envelope error examples, three example layers, Scalar UI, spec + `.http` generation | <https://hassanragai.dev/Documentations/Essentials/OpenApiBasics/> |
| `ZhEaIsNsAaBn.Domain` | Entity contracts and role attributes: base, audit, soft-delete and status interfaces with value-type keys; zero dependencies, no EF Core | <https://hassanragai.dev/Documentations/Essentials/Domain/> |

Install: `dotnet add package ZhEaIsNsAaBn.LayerResponse` (likewise for the others).

Parked for now: the FluentValidation handler and the EFCore exception-handler variant.

## Status

`LayerResponse` 0.9.0 is published on nuget.org (2026-12-10). `APIResponses` and
`ExceptionHandlers` 0.9.0 follow in the same bundle. `LayerResponseAsync` /
`LayerResponseAsync<T>` (paused state) were removed for now - deferred, not in 0.9.0.

## History

Essentials is the current form of a library line that has been evolving since 2020. The design did not start here — it was corrected into this shape over six years of production use, and the earlier generations are public so the path is visible:

- **2020 — [ZhEaIsNsAaBn.Exceptions](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Exceptions)** ([2020 history](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Exceptions/tree/history/azure-devops)): the first draft — a hierarchical error taxonomy, chain-of-responsibility exception handlers, and `Try`/`Return<T>`, the original result wrapper that LayerResponse descends from. Alongside it, **[AutoMap](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.AutoMap)**, **[Cache](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Cache)** and **[EFChangeNotification](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.EFChangeNotification)** (SQL Service Broker change push) were built for a real-time market-data system.
- **2021 — [ZhEaIsNsAaBn.Extensions](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Extensions)** ([2021 history](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Extensions/tree/history/azure-devops-2021)): the umbrella generation that unified those libraries and carried their fixes.
- **2026 — ZhEaIsNsAaBn.Libraries.V1**: the mature bundle — LayerResponse, APIResponses, ExceptionHandlers, an EF Core data stack, and a 700+-test suite its CI ran on the home runner. Essentials re-cuts its web core with the defects that generation exposed designed out: immutable error lists, no implicit result extraction, cancellation always propagates, errors carry codes and safe messages only.

The old repositories are archived as-is, defects included — they are the record of how the current design earned its shape.

## Layout

| Folder | Contents |
|---|---|
| `docs/` | `STYLE_GUIDE.md` and the DocFX sites |
| `src/Core/` | Shared result types, usable in any .NET app (library, console, MAUI, web) |
| `src/AspNetCore/` | ASP.NET Core packages (`APIResponses`, `ExceptionHandlers`, `OpenApiBasics`) |
| `src/Serilog/` | Serilog packages (`BasicLog`) |
| `src/Data/` | Data contracts (`Domain`) |
| `tests/<Folder>/` | Test projects, same folders as `src/` |

## Rules

- Code style, naming and packaging: same house style as `ZhEaIsNsAaBn.Libraries.V1` (`Directory.Build.props`, `Directory.Packages.props`).
- Branches: `Dev` -> `UAT` -> `Prod`. All work happens on feature branches with a PR to `Dev`.
- Versions: each package sets `<VersionPrefix>`; CI adds `-dev-NNNN` (Dev), `-rc.N` (UAT) or nothing (Prod). Local builds get `-dev-0001`.
- Split-later rule: if a bundle grows into a product of its own, it moves to its own repo, like `ZhEaIsNsAaBn.Sql` did.

## Build (local)

```bash
# SDK pinned in global.json: 10.0.100, rollForward latestFeature
dotnet build ZhEaIsNsAaBn.Essentials.slnx
dotnet test ZhEaIsNsAaBn.Essentials.slnx
```

## CI

`.github/workflows/ci.yml` (adapted from Libraries V1, simplified for one small solution) builds and tests
the whole solution on every push / PR, runs the SonarQube analysis and quality gate on Dev, UAT and Prod
pushes and on PRs to Dev, packs on push, publishes Dev/UAT packages to GitHub Packages, and publishes
reports to <https://hassanragai.dev/BuildReports/essentials/> (slug `essentials`, bare = Prod).
Prod publishes to nuget.org via trusted publishing (OIDC, no stored API key) - the policy on
nuget.org names this repo and `ci.yml`.

## SonarQube (local check before push)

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

Project: `ZHEAISNSAABN_ZhEaIsNsAaBn.Essentials_46150f9b-9ffd-49a9-96d1-3241c6e39fd0`,
main branch `Dev`. `SONAR_TOKEN` / `SONAR_HOST_URL` are env vars / GitHub Secrets - never in code or chat.
The project already exists on the SonarQube server - first Dev analysis 2026-11-28, gate OK, 0 issues.
UAT and Prod get their own branch analysis (first run creates the branch). PRs to Dev get their own
pull-request analysis (stored per PR, it does not overwrite the Dev branch analysis).

## Reports

Published from every Dev, UAT and Prod run to <https://hassanragai.dev/BuildReports/essentials/>
(bare = Prod, fallback Dev; branches `/dev/`, `/uat/`, `/prod/`; Prod versions `/prod/<version>/`):

- **Coverage** (coverlet + ReportGenerator): `BuildReports/essentials/coverage/`
- **SonarQube** summary and badges: `BuildReports/essentials/sonar/` (pinned to that branch's analysis)

## Documentations

Each package's API reference and guide, built by this repo from its own source, at
<https://hassanragai.dev/Documentations/Essentials/> (bare = Prod; branches `/dev/`,
`/uat/`, `/prod/`; Prod versions `/prod/<version>/`, e.g. `0.9.0`).

Generated with [DocFX](https://dotnet.github.io/docfx/) (one site per package:
`docs/docfx/`, `docs/docfx-apiresponses/`, `docs/docfx-exceptionhandlers/`,
`docs/docfx-basiclog/`, `docs/docfx-openapibasics/`, `docs/docfx-domain/` - metadata
from this repo's own source, `TargetFramework` net10.0), themed with the UiKit Sunset theme
(`hassanragai.dev/uikit/themes/sunset.css`, ribbon logo). CI builds each site when that
package's docs inputs changed (a broken `docfx.json` or a missing XML doc in changed code
fails the build; unchanged packages keep their published snapshot) and deploys each from Dev, UAT
and Prod runs to its own Cloudflare Pages project (`zheaisnsaabn-docs-layerresponse`,
`zheaisnsaabn-docs-apiresponses`, `zheaisnsaabn-docs-exceptionhandlers`,
`zheaisnsaabn-docs-basiclog`, `zheaisnsaabn-docs-openapibasics`,
`zheaisnsaabn-docs-domain`). The hub
(landing + guides for all packages) lives in `ZhEaIsNsAaBn.Documentations`.

The `hassanragai.dev/Documentations/*` route on the `documentations-proxy` Worker exists
(verified 2026-11-28) - the docs sites serve under <https://hassanragai.dev/Documentations/Essentials/>.

## Repo settings

Set on the repo (same pattern as Libraries / Sql) - all verified by the first Dev run, 2026-11-28:

- **Variables:** `SONAR_HOST_URL`, `SONAR_PROJECT_KEY`, `CLOUDFLARE_ACCOUNT_ID`, `REPORTS_KV_ID`, `CLOUDFLARE_KV_DOCS_ID`
- **Secrets:** `SONAR_TOKEN`, `SONAR_BADGE_TOKEN`, `NUGET_PRIVATE_FEED_URL`, `NUGET_PRIVATE_FEED_API_KEY`,
  `NUGET_USER` (the nuget.org profile name, for trusted publishing on Prod)
- **Environment `reports`** (deployment branches: `Dev`, `UAT`, `Prod`): secret `CLOUDFLARE_API_TOKEN`
- **nuget.org trusted publishing policy** (account `ZhEaIsNsAaBn` -> Trusted Publishing): repository
  owner `ZHEAISNSAABN`, repository `ZhEaIsNsAaBn.Essentials`, workflow file `ci.yml`, environment
  `nuget-org`. Permanently active since the first Prod publish (2026-12-10).

The `hassanragai.dev/Documentations/*` Worker route exists (verified 2026-11-28).
