# ZhEaIsNsAaBn.Essentials

Essential building blocks for any .NET app — result types, API responses, exception handling, Serilog logging, and OpenAPI basics.

Reusable `ZhEaIsNsAaBn.*` NuGet packages for .NET 8 and .NET 10.

## Packages

| Package | Contents |
|---|---|
| `ZhEaIsNsAaBn.LayerResponse` | `LayerResponse` / `LayerResponse<T>` result type with coded, localizable `Error` records |

More packages move here from `ZhEaIsNsAaBn.Libraries.V1` as they are ready: `APIResponses`, `ExceptionHandlers`, `OpenAPI.Basics`, `Serilog.BasicLog`.

## Layout

| Folder | Contents |
|---|---|
| `src/Core/` | Shared result types, usable in any .NET app (library, console, MAUI, web) |
| `src/AspNetCore/` | ASP.NET Core packages (planned) |
| `src/Serilog/` | Serilog packages (planned) |
| `tests/<Folder>/` | Test projects, same folders as `src/` |

## Rules

- Code style, naming and packaging: same house style as `ZhEaIsNsAaBn.Libraries.V1` (`Directory.Build.props`, `Directory.Packages.props`).
- Branches: `Dev` → `UAT` → `Prod`. All work happens on feature branches with a PR to `Dev`.
- Versions: each package sets `<VersionPrefix>`; CI adds `-dev-NNNN` (Dev), `-rc.N` (UAT) or nothing (Prod). Local builds get `-dev-0001`.
- Split-later rule: if a bundle grows into a product of its own, it moves to its own repo, like `ZhEaIsNsAaBn.Sql` did.
