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
  A DocFX site from the XML docs, themed with the UiKit brand kit, is planned — not built yet.
