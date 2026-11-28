# ZhEaIsNsAaBn.Essentials

[![CI](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/actions/workflows/ci.yml/badge.svg?branch=Dev)](https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/actions/workflows/ci.yml?query=branch%3ADev)
[![Coverage](https://hassanragai.dev/BuildReports/essentials/coverage/badge_linecoverage.svg)](https://hassanragai.dev/BuildReports/essentials/coverage/)
[![SonarQube ](https://hassanragai.dev/BuildReports/essentials/sonar/alert_status.svg)](https://hassanragai.dev/BuildReports/essentials/sonar/)

Essential building blocks for any .NET app — result types, API responses, exception handling, Serilog logging, and OpenAPI basics.

Reusable `ZhEaIsNsAaBn.*` NuGet packages for .NET 8 and .NET 10.

Full rules: [`docs/STYLE_GUIDE.md`](docs/STYLE_GUIDE.md) — single source of
truth; if code and the guide disagree, the guide wins. The agreed decisions
behind it: [`docs/AGREED_DECISIONS.md`](docs/AGREED_DECISIONS.md).

## Packages

| Package | Contents |
|---|---|
| `ZhEaIsNsAaBn.LayerResponse` | `LayerResponse` / `LayerResponse<T>` result type with coded, localizable `Error` records |

More packages move here from `ZhEaIsNsAaBn.Libraries.V1` as they are ready: `APIResponses`, `ExceptionHandlers`, `OpenAPI.Basics`, `Serilog.BasicLog`.

## Status

`LayerResponse` 0.9.0 is the first package, moved from Libraries V1. `LayerResponseAsync` /
`LayerResponseAsync<T>` (paused state) were removed for now — deferred, not in 0.9.0.

## Layout

| Folder | Contents |
|---|---|
| `docs/` | `STYLE_GUIDE.md`, `AGREED_DECISIONS.md` |
| `src/Core/` | Shared result types, usable in any .NET app (library, console, MAUI, web) |
| `src/AspNetCore/` | ASP.NET Core packages (planned) |
| `src/Serilog/` | Serilog packages (planned) |
| `tests/<Folder>/` | Test projects, same folders as `src/` |

## Rules

- Code style, naming and packaging: same house style as `ZhEaIsNsAaBn.Libraries.V1` (`Directory.Build.props`, `Directory.Packages.props`).
- Branches: `Dev` → `UAT` → `Prod`. All work happens on feature branches with a PR to `Dev`.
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
nuget.org publishing on Prod is commented out in the workflow until 0.9.0 is ready to go public.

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
main branch `Dev`. `SONAR_TOKEN` / `SONAR_HOST_URL` are env vars / GitHub Secrets — never in code or chat.
The project already exists on the SonarQube server — first Dev analysis 2026-11-28, gate OK, 0 issues.
UAT and Prod get their own branch analysis (first run creates the branch). PRs to Dev get their own
pull-request analysis (stored per PR, it does not overwrite the Dev branch analysis).

## Reports

Published from every Dev, UAT and Prod run to <https://hassanragai.dev/BuildReports/essentials/>
(bare = Prod, fallback Dev; branches `/dev/`, `/uat/`, `/prod/`; Prod versions `/prod/<version>/`):

- **Coverage** (coverlet + ReportGenerator): `BuildReports/essentials/coverage/`
- **SonarQube** summary and badges: `BuildReports/essentials/sonar/` (pinned to that branch's analysis)

## Documentations

LayerResponse's API reference and guide, built by this repo from its own source, at
<https://hassanragai.dev/Documentations/LayerResponse/> (bare = Prod; branches `/dev/`,
`/uat/`, `/prod/`; Prod versions `/prod/<version>/`, e.g. `0.9.0`).

Generated with [DocFX](https://dotnet.github.io/docfx/) (`docs/docfx/`, `docfx.json` — metadata
from this repo's own source, `TargetFramework` net10.0), themed with the UiKit Sunset theme
(`hassanragai.dev/uikit/themes/sunset.css`, ribbon logo). CI builds the site on every run
(a broken `docfx.json` or a missing XML doc fails the build) and deploys it from Dev, UAT
and Prod runs to the Cloudflare Pages project `zheaisnsaabn-docs-layerresponse`. The hub
(landing + guides for all packages) lives in `ZhEaIsNsAaBn.Documentations`.

**One-time setup still needed:** a Worker route for `hassanragai.dev/Documentations/*` to the
`documentations-proxy` Worker (same pattern as the `uikit-proxy` Worker for `/uikit/`).
Until that route exists, the site lives at <https://zheaisnsaabn-docs-layerresponse.pages.dev>.

## Repo settings

Set on the repo (same pattern as Libraries / Sql) — all verified by the first Dev run, 2026-11-28:

- **Variables:** `SONAR_HOST_URL`, `SONAR_PROJECT_KEY`, `CLOUDFLARE_ACCOUNT_ID`, `REPORTS_KV_ID`, `CLOUDFLARE_KV_DOCS_ID`
- **Secrets:** `SONAR_TOKEN`, `SONAR_BADGE_TOKEN`, `NUGET_PRIVATE_FEED_URL`, `NUGET_PRIVATE_FEED_API_KEY`
- **Environment `reports`** (deployment branches: `Dev`, `UAT`, `Prod`): secret `CLOUDFLARE_API_TOKEN`
- **Worker route** for `hassanragai.dev/Documentations/*` → `documentations-proxy`
  (one-time manual setup, like `uikit-proxy`); until then the docs site is only on
  <https://zheaisnsaabn-docs-layerresponse.pages.dev>

The only item still open is the Worker route above.
