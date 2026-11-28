# ZhEaIsNsAaBn — What we agreed (Essentials repo copy)

> **Source:** the NuGet / Essentials chats, 2026-11-27–28, decided by Hassan.
> This is an extract of the agreed items that apply to this repo only. Do not edit the agreed items here;
> change them in the chat first, then re-copy.

---

## 1. The repo

- One thin bundle repo for any .NET app (library, console, MAUI, web): **`ZhEaIsNsAaBn.Essentials`**, private,
  MIT, `Dev` → `UAT` → `Prod`, feature branches with a PR to `Dev`.
- Folders just like Libraries V1: `src/Core/`, `src/AspNetCore/`, `src/Serilog/`, `tests/` mirroring `src/`.
- Rejected names: `ZhEaIsNsAaBn.Responses` (too narrow — it says nothing about Logging or OpenAPI),
  `ZhEaIsNsAaBn.AspNetCore` (wrong — `LayerResponse` and Serilog logging are not web-tied).
- **Split-later rule:** if a bundle grows into a product of its own, it moves to its own repo, like
  `ZhEaIsNsAaBn.Sql` did. Until then, one repo, one CI, one version story.

## 2. Packages

| Package | Contents | First publish |
|---|---|---|
| `ZhEaIsNsAaBn.LayerResponse` | `LayerResponse` / `LayerResponse<T>`, coded localizable `Error` records | **0.9.0, first** |
| `ZhEaIsNsAaBn.AspNetCore.APIResponses` | Maps `LayerResponse` to HTTP responses (Swagger folded in) | Later, as a set |
| `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` | Catch-all handlers, including the EFCore variant | Later, as a set |
| `ZhEaIsNsAaBn.OpenAPI.Basics` | Basic OpenAPI setup (Swagger rebrand, capital B) | Later |
| `ZhEaIsNsAaBn.Serilog.BasicLog` | Serilog defaults with a **Builder** for registration, so each app uses its own sinks/levels/config | Later |

- **Not taken:** `ValidationResponses` — duplicates `LayerResponse`, do not publish it.
- `LayerResponse` is thin and safe, so it goes first: it unblocks `DbSeeder` and `Sql`, and it proves the
  NuGet prefix reservation works in practice (verified badge).
- `LayerResponse` was renamed from `ZhEaIsNsAaBn.Utilities.LayerResponse` (drop `Utilities` — it means nothing;
  every package could be a utility). Correct spelling is **LayerResponse**, not `LayerRespone` — a published
  package ID can never be renamed or deleted.

## 3. Removed for now

- **`LayerResponseAsync` / `LayerResponseAsync<T>` (paused state) — removed 2026-11-28, deferred.** The
  `Pause()` factories go with them. Do not re-add without a decision.
- Types still live in the `ZhEaIsNsAaBn.Utilities` namespace (renaming it would hide the `LayerResponse` type,
  CS0118) — only the package ID, assembly name, folder, and project file were renamed.

## 4. JSON

- `Severity` serializes as a plain string (`"Severity":"High"`), not an object (`{"Value":"High"}`).
  `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`.

## 5. NuGet prefixes

- Prefixes `ZhEaIsNsAaBn` and `hassanragai` are reserved on nuget.org for account `ZhEaIsNsAaBn`
  (approved 2026-11-28, rep 80c2ec86). Packages from the owner get the verified badge; anyone else
  trying the same ID gets a 409.

## 6. CI, SonarQube, BuildReports

- CI (`.github/workflows/ci.yml`, adapted from Libraries V1, simplified: whole solution every run, no
  affected-projects diff, no Allure) builds, tests, runs the SonarQube gate on Dev, packs, publishes
  Dev/UAT to GitHub Packages, and publishes reports to `https://hassanragai.dev/BuildReports/essentials/`
  (slug `essentials`). nuget.org publishing on Prod stays commented out until 0.9.0 is ready to go public.
- SonarQube project key: `ZHEAISNSAABN_ZhEaIsNsAaBn.Essentials_6fddd706-bbe2-4a3b-9c69-458eb7f6a275`
  (no project on the server yet as of 2026-11-28; the first Dev analysis creates it).
- Documentation: `docs/` in this repo, like `ZhEaIsNsAaBn.Sql` (`docs/STYLE_GUIDE.md` + this file).
  The DocFX site is built, not planned: `docs/docfx/` generates the per-package API reference from
  the XML docs, themed with the UiKit Sunset theme, published to
  `https://hassanragai.dev/Documentations/` (Cloudflare Pages project `zheaisnsaabn-docs`,
  one page per package: `Documentations/<PackageId>/`). The Worker route for
  `hassanragai.dev/Documentations/*` is a one-time manual setup (like `uikit-proxy`).
- **No per-run toolchain install or NuGet cache in CI (2026-11-28, from Hassan):** the runner is ours
  (self-hosted, persistent), so `actions/setup-dotnet` and the `actions/cache` NuGet step were removed
  from `.github/workflows/ci.yml`. Its post steps ("Post Setup .NET" — a no-op cache-save, the cache
  input was off — and "Post NuGet cache") were pure overhead. The workflow now puts the .NET already
  in the runner tool cache on PATH (`Use the runner's .NET` step); a dotnet only sees runtimes in its
  own root, so the step links the 8.0 runtime from the tool cache into the 10.x SDK's shared folder
  for the net8.0 tests. If the runner is ever wiped, the step fails loudly — run setup-dotnet once
  (or install the .NET 10 SDK + 8.0 runtime on the runner) to refill the tool cache.

## 7. Build fix (2026-11-28)

- The moved tests did not build: every test method name has underscores (the house Given_When_Then
  style), and CA1707 forbids underscores, with `TreatWarningsAsErrors` on — 50 errors, and the first
  CI run on PR #1 failed on the Build step for exactly this. Fixed in Essentials with
  `tests/Directory.Build.targets` suppressing CA1707 for test projects only. The same failure exists
  in Libraries V1 (its Dev CI runs were failing on 2026-11-25 for the same reason) — that repo needs
  the same one-file fix, it is not fixed by this PR.
