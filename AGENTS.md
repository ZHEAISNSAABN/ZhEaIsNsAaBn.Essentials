# AGENTS.md

Instructions for AI coding agents working in this repository. This is the
single instruction file; tool-specific hook wiring (.claude/, .codex/) only
executes the checks named here.

## First setup

Run `bash scripts/install-tools.sh` once. It installs the pinned zh CLI
(requirements-tools.txt, hash-verified) into .venv-tools. The .NET SDK is
pinned by global.json (rollForward: disable); build with that SDK only.

## Source of truth

- `docs/STYLE_GUIDE.md` is the adopted SlopThreshold guide (v2.3.2) and the
  single source of truth for style and architecture rules. Recorded
  OVERRIDE/BYPASS pins in it are deliberate decisions with review dates;
  never drop one silently.
- Deterministic checks outrank style preferences: when a check and an
  opinion disagree, the check wins.

## Enforcement loop

- After editing any file, run `bash scripts/zh.sh hook <edited-files>` and
  fix every finding before continuing.
- Before finishing a task, run `bash scripts/zh.sh check --skip drift`.
- Build: `dotnet build ZhEaIsNsAaBn.Essentials.slnx -c Release`.
  Tests run in CI (360 tests); keep them green.
- CI is the hard gate: the zh gate, build/test, SonarQube, and CodeQL must
  all pass. A green PR gate is not a green branch gate when analyzers
  change - the full build log must show zero analyzer diagnostics.

## Repository rules

- Branches: Dev, UAT, Prod only. Changes land via feature/fix/chore/docs
  branches with pull requests to Dev. Never commit to Dev directly.
- Packages: ZhEaIsNsAaBn.LayerResponse (src/Core), AspNetCore.APIResponses
  and AspNetCore.ExceptionHandlers (src/AspNetCore). Package content
  changes require a version bump in the same change: Prod publishing
  decides from nuget.org and refuses changed content at a published
  version.
- RootNamespace for LayerResponse types is ZhEaIsNsAaBn.Utilities; do not
  change it (CS0118).
- Lock files (packages.lock.json) regenerate with the pinned SDK only.
- Code files are ASCII-only; user-facing texts live in resx resources
  (en/ar/de/es/fr/pt). Error.Message is developer text and the last
  fallback; Error.LocalizedMessage is the resolved user text.
- Do not add FluentValidation, Swagger, or new packages without a recorded
  decision in the pull request.

<!-- zh-hooks:start -->
## SlopThreshold agent wiring (managed by `zh hooks install` - do not edit inside these markers)

- Setup first: if `bash scripts/zh.sh doctor` fails or zh is missing, run
  `bash scripts/install-tools.sh` (installs the pinned zh and recreates the
  agent wiring), then `git config core.hooksPath .githooks`.
- Pin discipline: `requirements-tools.txt` carries the exact zh pin; the
  wiring and this block ride that pin. Never hand-edit generated wiring -
  change the pin and rerun `bash scripts/install-tools.sh`.
- After editing any file, run `bash scripts/zh.sh hook <edited-files>` and
  fix every finding before continuing. Findings carry guide rule IDs
  (ST-FMT-13 human characters, ST-SEC-15 CI config, ST-DEP package health).
- Before finishing a task, run `bash scripts/zh.sh check --diff --skip drift`.
  Local hooks are the fast loop; CI is the hard gate.
- The style guide (docs/style-guide.md or the project STYLE_GUIDE.md) is the
  source of truth; deterministic checks outrank style preferences.
- The wiring files (.claude/settings.json, .codex/hooks.json) are generated
  from the pinned zh templates and are gitignored on purpose: recreate them
  with `zh hooks install`, never hand-edit them. Personal Claude Code
  settings belong in .claude/settings.local.json.
<!-- zh-hooks:end -->
