# ZhEaIsNsAaBn - What we agreed (Essentials repo copy)

> **Source:** the NuGet / Essentials chats, 2026-11-27-28, decided by Hassan.
> This is an extract of the agreed items that apply to this repo only. Do not edit the agreed items here;
> change them in the chat first, then re-copy.

---

## 1. The repo

- One thin bundle repo for any .NET app (library, console, MAUI, web): **`ZhEaIsNsAaBn.Essentials`**, private,
  MIT, `Dev` -> `UAT` -> `Prod`, feature branches with a PR to `Dev`.
- Folders just like Libraries V1: `src/Core/`, `src/AspNetCore/`, `src/Serilog/`, `tests/` mirroring `src/`.
- Rejected names: `ZhEaIsNsAaBn.Responses` (too narrow - it says nothing about Logging or OpenAPI),
  `ZhEaIsNsAaBn.AspNetCore` (wrong - `LayerResponse` and Serilog logging are not web-tied).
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

- **Not taken:** `ValidationResponses` - duplicates `LayerResponse`, do not publish it.
- `LayerResponse` is thin and safe, so it goes first: it unblocks `DbSeeder` and `Sql`, and it proves the
  NuGet prefix reservation works in practice (verified badge).
- `LayerResponse` was renamed from `ZhEaIsNsAaBn.Utilities.LayerResponse` (drop `Utilities` - it means nothing;
  every package could be a utility). Correct spelling is **LayerResponse**, not `LayerRespone` - a published
  package ID can never be renamed or deleted.

## 3. Removed for now

- **`LayerResponseAsync` / `LayerResponseAsync<T>` (paused state) - removed 2026-11-28, deferred.** The
  `Pause()` factories go with them. Do not re-add without a decision.
- Types still live in the `ZhEaIsNsAaBn.Utilities` namespace (renaming it would hide the `LayerResponse` type,
  CS0118) - only the package ID, assembly name, folder, and project file were renamed.

## 4. JSON

- `Severity` serializes as a plain string (`"Severity":"High"`), not an object (`{"Value":"High"}`).
  `Unknown` writes as `"Unknown"` and reads back from `"Unknown"` or `""`.

## 5. NuGet prefixes

- Prefixes `ZhEaIsNsAaBn` and `hassanragai` are reserved on nuget.org for account `ZhEaIsNsAaBn`
  (approved 2026-11-28, rep 80c2ec86). Packages from the owner get the verified badge; anyone else
  trying the same ID gets a 409.

## 6. CI, SonarQube, BuildReports

- CI (`.github/workflows/ci.yml`, adapted from Libraries V1, simplified: whole solution every run, no
  affected-projects diff, no Allure) builds, tests, runs the SonarQube gate on Dev and on PRs to Dev,
  packs, publishes Dev/UAT to GitHub Packages, and publishes reports to
  `https://hassanragai.dev/BuildReports/essentials/` (slug `essentials`). nuget.org publishing on Prod
  stays commented out until 0.9.0 is ready to go public.
- SonarQube project key: `ZHEAISNSAABN_ZhEaIsNsAaBn.Essentials_46150f9b-9ffd-49a9-96d1-3241c6e39fd0`
  (project already on the server - first Dev analysis 2026-11-28, gate OK, 0 bugs / vulnerabilities /
  code smells, coverage 69.9%). The key first written in the repo (`..._6fddd706-...`) was a made-up
  GUID the server never saw; the live key is the one the repo variable `SONAR_PROJECT_KEY` holds.
- **SonarQube runs on PRs too (2026-11-28, from Hassan):** PRs to Dev get a pull-request analysis
  (`sonar.pullrequest.key/branch/base`) - stored per PR in SonarQube, it does not overwrite the Dev
  branch analysis, and the gate must be green before merging. The deploy job stays Dev-only, so a PR
  run never deploys or registers itself in the reports index.
- **Docs Pages project is created by CI (2026-11-28):** the first Dev run failed on "Deploy docs to
  Cloudflare Pages" because `wrangler pages deploy` does NOT create a project
  ("The Pages project `zheaisnsaabn-docs` does not exist"). The deploy job now runs
  `wrangler pages project create zheaisnsaabn-docs --production-branch Dev` first, via the
  wrangler-action (not npx - SonarQube `githubactions:S6505` flags npx on-demand installs, and it
  failed PR #2's gate), with the already-exists failure ignored on later runs.
- **No `${{ }}` interpolation into `run:` blocks (2026-11-28, SonarQube `githubactions:S7630`):**
  `github.event.pull_request.head.ref` is user-controlled (a PR author picks the branch name), so
  interpolating it into a script is script injection - it failed PR #2's gate as a BLOCKER. Pass
  PR values as environment variables instead; the shell then treats them as data, never code.
- Documentation: `docs/` in this repo, like `ZhEaIsNsAaBn.Sql` (`docs/STYLE_GUIDE.md` + this file).
  The DocFX site is built, not planned: `docs/docfx/` generates the per-package API reference from
  the XML docs, themed with the UiKit Sunset theme, published to
  `https://hassanragai.dev/Documentations/` (Cloudflare Pages project `zheaisnsaabn-docs`,
  one page per package: `Documentations/<PackageId>/`). The Worker route for
  `hassanragai.dev/Documentations/*` is a one-time manual setup (like `uikit-proxy`).
- **No NuGet cache step in CI (2026-11-28, from Hassan):** the `actions/cache` NuGet step was removed
  from `.github/workflows/ci.yml` - its post step ("Post NuGet cache") is gone with it. Restore just
  downloads from nuget.org now; harmless for this small solution.
- **setup-dotnet stays (2026-11-28):** removing it was tried the same day and broke the build - the
  runner tool cache does NOT persist between runs (proven: `/opt/hostedtoolcache/dotnet` was empty at
  the start of run 46096678538, minutes after a green run had installed the SDK there), so
  setup-dotnet re-installs the SDK and the 8.0 runtime on every run. Its post step ("Post Setup .NET")
  is a no-op cache-save (the cache input is off), but the action itself cannot be removed without
  breaking the build, so the post step stays with it.
- **One Pages project per repo for BuildReports (2026-11-28, from Hassan):** Libraries V1 and Essentials
  shared Cloudflare Pages project `zheaisnsaabn-reports` (same branch Dev) - one project holds one
  production deployment, so the first Essentials Dev run overwrote the Libraries site:
  `/BuildReports/library/` served Essentials and the Libraries Allure page was gone. Essentials now
  deploys to its own project `zheaisnsaabn-reports-essentials` (created by CI on the first Dev run,
  same pattern as the docs project); Libraries keeps `zheaisnsaabn-reports` and gets its site + Allure
  back on its next Dev run - no Libraries code change, just re-run its Dev workflow after this merges.
- **No Allure for Essentials (2026-11-28, from Hassan - asked, decided no for now):** the reports page
  stays Coverage + SonarQube only. The suite is one small package; the trx is already kept on failed
  runs and coverage + the quality gate carry the signals that matter. Allure's real value (trend history
  across runs, per-test drill-down) needs history plumbing that is not worth it yet - revisit when more
  packages land here.

## 8. Per-branch reports, SonarQube on UAT/Prod, per-package docs (2026-11-28, from Hassan)

- **Bare BuildReports URL = Prod (2026-11-28):** `/BuildReports/essentials/` serves the Prod reports,
  falling back to Dev until the first Prod run. Branches at `/dev/`, `/uat/`, `/prod/`; Prod versions
  at `/prod/<version>/` (the package version, e.g. `0.9.0`, deployed as Pages branch `v0-9-0`).
  The reports landing page (`build/pages/index.html`) carries a branch switcher (Dev/UAT/Prod +
  "All versions" to the root index, which lists the versions); the tool-generated sub-pages
  (coverage/sonar) stay link-free. The branch name is stamped into the page at build time.
- **SonarQube on UAT and Prod too (2026-11-28):** the analysis runs on Dev, UAT and Prod pushes
  (branch analysis per branch - UAT/Prod get their own branch in SonarQube on first analysis) and
  on PRs to Dev (pull-request analysis, unchanged). The badges + summary on each branch's reports
  page are pinned to that branch. The Prod page is only complete because of this - without it,
  Prod would show coverage but no SonarQube card.
- **Per-package docs (2026-11-28):** each package repo builds its own API docs + guide from its
  own source and pushes them to its own docs Pages project - the same shape as BuildReports.
  Essentials' site is LayerResponse only (`docs/docfx/`, Pages project
  `zheaisnsaabn-docs-layerresponse`), served at `/Documentations/LayerResponse/`. The hub
  (landing + guides for all packages) lives in `ZhEaIsNsAaBn.Documentations`. No repo reads
  another repo - there is no `GH_PAT` anywhere. The old full-docs site that lived in
  `docs/docfx/` (landing + `ZhEaIsNsAaBn.LayerResponse/` guide folder) is replaced by the
  package site: the guide is now the site root (`docs/docfx/index.md`), the API reference
  stays at `api/ZhEaIsNsAaBn.LayerResponse/`, and the template is the fixed one from the
  docs repo (local 64px ribbon + favicon, dark sidebar, readable code).
- **Short package names in docs URLs (2026-11-28):** `/Documentations/LayerResponse/`, not
  `/Documentations/ZhEaIsNsAaBn.LayerResponse/` - the `ZhEaIsNsAaBn.` prefix is constant noise;
  the full package id still shows on the package's own pages and in NuGet. Only the docs path
  changes, never the package id, namespace or code. Rule: strip the `ZhEaIsNsAaBn.` prefix,
  keep the rest. The Worker matches the short name case-insensitively.
- **Docs versions live on the package sites (2026-11-28):** the hub has no version snapshots.
  A Prod run deploys the docs site to branch `v-layerresponse-0-9-0` and registers
  `docs:pkg:layerresponse:prod:0.9.0` -> `/Documentations/LayerResponse/prod/0.9.0/`.
  The reports version branch is `v0-9-0` (no package name - the slug already says the repo).
- **KV registers via wrangler-action, not npx (2026-11-28):** the old "Register project" step used
  `npx --yes wrangler@4.20.0` for the KV write. SonarQube `githubactions:S6505` flags npx
  on-demand installs (it failed PR #2's gate on the create-project step), so every KV write is
  now a `wrangler-action` `kv key put` step. The branch registers run even when the build failed
  (status `failed`); the version registers run only on a green Prod run.
- **Environment `reports` must allow UAT + Prod (2026-11-28):** the Cloudflare token is an
  environment secret on `reports`, and the deploy job now runs on Dev, UAT and Prod. The
  environment's deployment branches must include all three, or the UAT/Prod deploys are blocked
  by the environment protection. New repo variable: `CLOUDFLARE_KV_DOCS_ID` (the DOCS KV
  namespace id, for the docs registers).

## 7. Build fix (2026-11-28)

- The moved tests did not build: every test method name has underscores (the house Given_When_Then
  style), and CA1707 forbids underscores, with `TreatWarningsAsErrors` on - 50 errors, and the first
  CI run on PR #1 failed on the Build step for exactly this. Fixed in Essentials with
  `tests/Directory.Build.targets` suppressing CA1707 for test projects only. The same failure exists
  in Libraries V1 (its Dev CI runs were failing on 2026-11-25 for the same reason) - that repo needs
  the same one-file fix, it is not fixed by this PR.

## 9. nuget.org trusted publishing (2026-12-01, from Hassan)

- **No stored nuget.org API key.** Prod publishes via trusted publishing (OIDC): the publish
  job mints a GitHub OIDC token (`permissions: id-token: write`), `NuGet/login` (pinned by
  SHA, v1) exchanges it for a 1-hour API key, and `dotnet nuget push` uses that key. The
  earlier plan (a long-lived `NUGET_ORG_API_KEY` secret) is dropped.
- **The policy lives on nuget.org** (account `ZhEaIsNsAaBn` -> Trusted Publishing): repository
  owner `ZHEAISNSAABN`, repository `ZhEaIsNsAaBn.Essentials`, workflow file `ci.yml`, no
  environment (the publish job uses none). Scope it to the `ZhEaIsNsAaBn.*` packages.
- **Private-repo caveat:** a new policy is only temporarily active for 7 days until the
  first successful publish locks it in (NuGet needs the repo/owner IDs from the token).
  Create (or restart) the policy right before a Prod release, not weeks ahead.
- **GitHub side:** one new repo secret, `NUGET_USER` = the nuget.org profile name
  (`ZhEaIsNsAaBn`, not the email). The publish job now also runs on Prod; the GitHub
  Packages step is gated to Dev/UAT; the nuget.org push keeps no `--skip-duplicate`
  (the Prod version guard already checked the version).
- **Release order for 0.9.0:** merge the trusted-publishing PR -> add `NUGET_USER` ->
  promote Dev -> UAT -> create Prod and promote UAT -> Prod -> create the nuget.org policy ->
  the Prod run packs plain `0.9.0`, pushes to nuget.org, and deploys the v0.9.0
  reports/docs snapshots. The `reports` environment's deployment branches must include
  UAT + Prod before those runs, or their deploys are blocked.

## 10. LayerResponse pre-publish review fixes (2026-12-01, from Hassan)

A full review of `ZhEaIsNsAaBn.LayerResponse` 0.9.0 before its first nuget.org publish (0 BLOCKER,
4 HIGH, 2 MEDIUM, 3 LOW, 3 nitpicks - every finding verified by running the code) was fixed in one
PR, before anything is public, so the breaking changes below are free:

- **`Errors` is read-only and owned by the response.** It was a mutable `List<Error>` shared with
  the caller (`failed.Errors.Clear()` broke the success/failure rule). Now `IReadOnlyList<Error>`,
  copied in the constructor; `Failure` accepts any `IReadOnlyList<Error>`. The implicit conversions
  to and from `List<Error>` are gone (C# forbids conversion operators to or from an interface, and
  keeping the `List` in-operator made `Failure(list)` ambiguous) - propagate with
  `Failure(response)` or `Failure(errors)`.
- **No implicit conversion from a response to its value.** `int total = failedResponse;` silently
  gave `0`. The value is read with `TryGetResult( out var value )` or by deconstruction
  (`var ( ok, value, errors ) = response;`) - no exceptions, and the failure cannot be lost. The
  in-conversions (`return value;`, `return error;`, `return ex;`) stay.
- **`IsFailureOrEmpty` counts only "no value".** It missed empty `HashSet`s, LINQ iterators and
  `""` (only the non-generic `ICollection` was checked) and counted `0`/`false` as empty. Now:
  failure, `null`, an empty string, or an empty collection/sequence. `0` and `false` are real
  answers (Hassan's call, 2026-12-01).
- **`Error` equality is by identity, not by text.** Record equality compared every field
  (`AdditionalData` by reference), so identical errors were unequal and a JSON round-trip broke
  equality. Two errors are now equal when `Code`, `Type` and `Arguments` match; message text,
  severity, localization, exception and additional data do not take part.
- **Real bilingual text in `CommonErrors`.** `NotFound` carried the text `"NotFound"` in both
  languages and the Arabic fallback returned English tagged as Arabic. `NotFound`,
  `OperationHasBeenCanceled` and `Undocumented` (renamed from `UNDOCUMENTED`) now carry real
  Arabic and English sentences, all with `Type` `General`. `CommonErrors.UnknownError` is gone -
  there is one unknown error, `Error.Unknown( exception )`, whose `Type` is now `General` (it was
  the empty string).
- **Nulls fail loudly.** `Failure( (Error)null! )` used to store a null error; lists with null
  entries passed; `ToLayerResponse(null)` and `Failure((LayerResponse)null)` threw
  `NullReferenceException`. All entry points now guard with `ArgumentNullException` /
  `ArgumentException`, and every factory and operator documents its exceptions (`<exception>`).
- **Responses round-trip through JSON.** Deserialization used to throw `NotSupportedException`
  (no constructor STJ could use). Both response types now have a `[JsonConstructor]` that
  re-checks the invariants, so invalid wire data is rejected on read.
- **Severity hardening:** `Severity.Value` is get-only (a `with { Value = "Banana" }` copy used
  to be possible), and the JSON reader matches names case-insensitively (`"high"` -> `High`).

## 11. Second pre-publish review round (2026-12-01, from Hassan)

A review of the S10 fixes themselves (0 BLOCKER, 0 HIGH, 2 MEDIUM, 2 LOW, 2 nitpicks - both MEDIUMs
verified by running the code) found two problems the fixes had introduced, fixed before the Prod
promotion because equality semantics cannot change after 0.9.0:

- **Argument equality survives JSON.** A round-trip turns `Arguments` values into `JsonElement`s, so
  an error with arguments no longer equalled itself (`Equals("Email", JsonElement)` is false) and
  its numbers lost culture formatting in the localizer. Argument values now compare and hash by
  their invariant text form - the text they render as - so `10`, `10L` and `"10"` are the same
  argument; `ErrorLocalizer` unwraps `JsonElement` values before formatting. Pinned by a round-trip
  test with string/int/double/bool arguments and a de-DE formatting test.
- **Serializing a response must not run the empty check.** STJ writes computed getters, so every
  serialized response ran `IsFailureOrEmpty` - enumerating a lazy `Result` (and potentially running
  an `IQueryable`) before the serializer enumerated it again. `IsFailure` and `IsFailureOrEmpty` are
  `[JsonIgnore]`, and `IsFailureOrEmpty` never executes an `IQueryable` (it counts as not empty).
- **The JSON constructors are `protected` again.** Making them public had widened the API
  (`new LayerResponse(true)` as a second way in). `[JsonConstructor]` works on non-public
  constructors on both targets (verified on net8.0 and net10.0), so the factories stay the only
  public way to create a response.
- **A Prod publish needs a human approval.** The publish job split in two: `publish` (Dev/UAT ->
  GitHub Packages, unchanged) and `publish-nuget` (Prod only, `environment: nuget-org`). The
  environment requires Hassan's approval before the job runs, and the nuget.org trusted-publishing
  policy must name the `nuget-org` environment - Hassan's two setup steps before the first Prod
  run: create the environment with himself as required reviewer (the PAT cannot: 403, no
  Administration permission), and add the environment to the policy scope on nuget.org.
- Nitpicks: `EmptyErrors` renamed `_emptyErrors` (the `.editorconfig` private-static rule); the
  CHANGELOG's breaking bullets moved under "Migrating from the earlier private package".

## 12. SlopThreshold tools via pinned pip install (2026-12-03, from Hassan)

The `zh` tooling is no longer vendored in this repo. `tools/` (7 Python files plus
`STYLE_GUIDE.generalized.md`, 159 KB) is deleted; the tools are downloaded instead:
`requirements-tools.txt` pins `slopthreshold==2.2.0.dev27`, `bash scripts/install-tools.sh`
installs that pin into `.venv-tools/`, and every git hook and AI edit hook now calls
`scripts/zh.sh` (repo venv first, then PATH/module fallbacks; exit 127 with an install hint
when the tools are not installed, so a fresh clone without the venv skips local checks
instead of failing - CI still enforces).

Why: GitHub labelled this repo "Python" because Linguist counts bytes - the vendored tools
were 159,207 bytes (67.9%) against 73,527 bytes of C# (31.4%). The copy also needed its own
Sonar exclusion and drifted from SlopThreshold on every tool fix. With the tools gone, the
language label flips back to C# and the `tools/**` Sonar exclusion is removed with them.

What stays in this repo: `zh.json`, the drift allowlist (moved to
`.config/sonar-drift-allowlist.json`), this repo's guide (`docs/STYLE_GUIDE.md`, adoption
line now v2.2), the git hooks in `.githooks/`, the AI edit hooks (`.claude/`, `.codex/`,
`.cursor/`), and the pin itself. The generalized guide is no longer copied here - the
validator reads the copy packaged with the pinned `slopthreshold` release.

Enabling change: SlopThreshold PR #35 (`zh adopt --pip`, the `scripts/zh.sh` wrapper, and
the helper modules bundled into the published package). Pin bumps: edit
`requirements-tools.txt` to the new version, run `bash scripts/install-tools.sh`, run
`scripts/zh.sh check` and `scripts/zh.sh drift`, and move the adoption line in
`docs/STYLE_GUIDE.md` when the guide version changes.

CI was unchanged by this move: the .NET analyzers generated from the guide plus the
SonarQube quality gate remained the enforcement. The `zh` CI gate landed later, in
the pre-publish patch (section 14).

## 13. Pre-publish review round 3 (live trial of the stack-code-review skill, 2026-12-04)

The first live trial of the stack-code-review skill (full edition) reviewed this repo
read-only: 0 BLOCKER, 3 HIGH, 3 MEDIUM, 7 LOW. Fixes land before the 0.9.0 publish
freezes the public API. Decisions taken while fixing:

- **Exception conversion (HIGH 1):** the implicit `Exception` conversion stays (the S3
  `return ex;` idiom), now with `BYPASS ST-ERR-05` in the guide and an
  `OperationCanceledException` guard: cancellation is rethrown via
  `ExceptionDispatchInfo`, so `return ex;` can never swallow it. The non-generic
  `LayerResponse` gains the same conversion for symmetry. The alternative - removing
  the conversion before 0.9.0 - stays open for Hassan to choose in PR review.
- **Message on the wire (Q2):** `Error.Message` stays serialized (developer text, last
  user fallback). The contract is now explicit in the XML docs and guide S4: Message
  must never carry secrets or internal detail; user-facing text is `LocalizedMessage`.
- **Conversion surface (Q3):** the `new`-hidden generic `ToLayerResponse<TResult2>`
  duplicate on `LayerResponse<TResult>` is removed; the base generic serves the same
  calls through the derived name. The non-generic copy stays.
- **Error ownership (MEDIUM 5, LOW 11):** `Arguments`/`AdditionalData` are snapshot
  copies (constructor and `with`), so an error's hash cannot move. Empty/whitespace
  codes are rejected everywhere except `Error.None`'s own JSON shape.
- **CI hardening (HIGH 2-3, LOW 9, 12):** locked restore (`--locked-mode`, build
  `--no-restore`) with the SDK pinned exactly (`global.json` rollForward `disable`):
  the implicit ILLink.Tasks version follows the SDK servicing line, so a floating SDK
  breaks locked restore on every servicing bump (NU1004, hit on this PR's first CI
  runs); SDK bumps are now deliberate (edit global.json + refresh the lock files); gitleaks secret scan and zizmor workflow lint as pinned,
  checksum-verified steps; SBOM (SPDX) generated per run beside the package;
  BuildReports pins carry branch/date comments. Dependency review and CodeQL are
  recorded as OVERRIDEs (private repo, no GHAS) with SonarQube taint as the
  compensating control.
- **Drift (LOW 13):** the editorconfig pack is re-adopted at its current full
  pinning (375 S-rules; this repo previously carried a 40-rule subset, which made
  "missing locally" structural). Drift now blocks on material drift
  (`--fail-on material`); the five intentional deviations (S101/S1135 local pins,
  S104/S134/S138 pack-stricter caps) are allowlisted with reasons. Only
  `.editorconfig` was re-adopted; `Directory.Build.*` stay repo-owned.
- **Tools pin (LOW 8):** `requirements-tools.txt` carries hashes and an evidence
  comment; `install-tools.sh` installs with `--require-hashes`.
- **Trim/AOT (LOW 10):** `IsTrimmable` + `IsAotCompatible` declared on LayerResponse;
  the trim/AOT analyzers guard every build.
- **Scope:** SkillSpector and the review skill do not run in this repo's CI -
  Essentials is a library; the judgment layer lives in the agent on PRs (Hassan,
  2026-12-04).

## 14. Pre-publish patch: metadata, docs, languages, lean CommonErrors (2026-12-09, from Hassan)

PR #22 merged first (F1/Q2 kept as-is: the implicit `Exception` conversion stays with
its cancellation guard, and `Error.Message` stays serialized). The pre-publish patch
then lands before any promotion, while 0.9.0 is still unpublished:

- **NuGet discoverability:** problem-first `Title`/`Description`, expanded
  `PackageTags` (result pattern, error handling, localization, Arabic, trim/AOT),
  `PackageProjectUrl`, package icon and release notes. The package README becomes
  the evaluation page (features, install, service/ASP.NET Core/localization/JSON
  examples, main types, when to use/not, migration, links); the docs site gains
  task guides and an `llms.txt` index; XML docs gain `<example>`/`<remarks>` on the
  main types.
- **`Error.MessageAR` dropped:** constructors, `Deconstruct` and the JSON shape lose
  it before the first publish, when removal is still internal-only. Arabic comes
  from resources through `ErrorLocalizer`, like every other language.
- **Built-in languages:** CommonErrors and `Unknown` texts ship as `.resx`
  resources in English, Arabic, German, Spanish, French and Portuguese, served by
  a built-in lowest-priority source in `ErrorLocalizer` (app sources override).
  Translations are drafts until native review; corrections are welcome.
- **Lean CommonErrors:** five additions - `ValidationFailed`, `Unauthorized`,
  `Forbidden`, `Conflict`, `Unavailable` - for eight codes total, capped until a
  distinct client action proves another. `AlreadyExists`, `Timeout` and
  `RateLimited` stay Tier-2.
- **SlopThreshold in CI:** Essentials CI now runs `zh check --skip metrics,health`
  (tags, chars, ci, drift) on every run, with the hash-pinned tools install.
  metrics/health stay advisory because they depend on network fetches; SkillSpector
  stays out (Essentials is a library, not a skill).
- **SlopThreshold badge adopted:** the reports manifest carries a `slopthreshold`
  badge (brand icon) driven by the CI `zh check` outcome, shown on the reports
  landing and in the README badge row.

## 15. Repo-first documentation URLs (2026-12-10, from Hassan)

Supersedes the flat short-name URL of section 7 (2026-11-28). Documentation URLs
are repo-first: `/Documentations/Essentials/LayerResponse/`, with the repo index
at `/Documentations/Essentials/` listing the repo's packages. Registry keys are
`docs:repo:essentials:pkg:layerresponse:<branch>`; the Worker 301-redirects the
legacy flat `/Documentations/LayerResponse/...` URLs. `PackageProjectUrl`, the
READMEs, `llms.txt`, the DocFX base URL and the branch switcher all use the
repo-first URL. Decided before the first publish so no published nuspec carries
the flat URL.


## 16. Dependabot runs and the zh drift check (2026-12-10)

- GitHub withholds repository secrets from Dependabot-triggered workflows, so `SONAR_TOKEN` is empty on Dependabot PRs and `zh drift` fails with HTTP 401 against the SonarQube quality-profile API. The zh CI step now skips `drift` when `SONAR_TOKEN` is empty and says so in the log; every other check still runs.
- Full gate on Dependabot PRs (drift + SonarQube analysis) needs `SONAR_TOKEN` added as a Dependabot secret (Settings > Secrets and variables > Dependabot). Until then, Dependabot PRs verify build/test/pack and the non-Sonar zh checks; the ruleset's SonarQube check needs the secret (or an admin bypass) to go green.

## 17. APIResponses + ExceptionHandlers (2026-12-10, from Hassan)

`ZhEaIsNsAaBn.AspNetCore.APIResponses` and
`ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` join the bundle at 0.9.0, ported from
Libraries V1 and adapted to Essentials `Error` / `CommonErrors`. Section 2's
"later, as a set" is now done for these two.

- **Scope (Hassan, 2026-12-10):** no FluentValidation for now ("we don't need it
  for now"); no EFCore exception-handler variant until the infrastructure (Data)
  packages are published, then it comes back; old Swagger is dropped - only
  OpenAPI will be supported, and `OpenAPI.Basics` is parked for now ("maybe in
  the future"); `Serilog.BasicLog` (log basics) is parked for now. Section 2's
  "Swagger folded in" for APIResponses is clarified: the V1 Swagger example
  helpers do not move into APIResponses; OpenAPI support, when it comes, is
  `OpenAPI.Basics` on `Microsoft.OpenApi`, not Swashbuckle.
- **Validation:** the V1 `ValidationResponses` types stay out (section 2).
  Validation failures are ordinary errors (code = field name or
  `ValidationFailed`, category `Validation`); `BaseResponse.FromValidation`
  answers 400 with the errors, 200 without. No FluentValidation dependency and
  no validation exception handler in this release; log EventIds 2 (validation)
  and 3 (database) stay reserved for the parked handlers.
- **Status mapping:** `APIResponsesSettings` maps the first real error: app
  `MapCode`, then an `HttpStatusError`'s `Status` argument, then default codes
  (the eight `CommonErrors` codes plus `BadGateway`, `GatewayTimeout` and the
  V1 database codes; `InvalidJson` rides the `Validation` category so a
  category override can move it), then `MapCategory` / default
  categories, then `Fallback` 400. Returned errors and exception handlers share
  the one mapping.
- **Texts:** each package ships its own `.resx` texts in en/ar/de/es/fr/pt
  (APIResponses: `HttpStatusError`; ExceptionHandlers: `InvalidJson`,
  `BadGateway`, `GatewayTimeout`), asked after app sources. Arabic reuses the
  V1 strings and needs Hassan's approval before a Prod promotion, like
  LayerResponse's; de/es/fr/pt are drafts until native review.
- **Multi-package CI:** Pack packs every packable `src/` project; each package
  keeps its own `VersionPrefix` and its own publish-docs job and Pages project
  (`zheaisnsaabn-docs-apiresponses`, `zheaisnsaabn-docs-exceptionhandlers`);
  the reports headline version stays LayerResponse's; the SBOM is one
  `ZhEaIsNsAaBn.Essentials` inventory. The repo guides stay on the
  LayerResponse docs site.
- **Unchanged packages skip publishing** (Hassan, 2026-12-10): build and test
  always cover the whole solution, but publishing follows the diff. The CI
  "Changed packages" step diffs the run against its base (PR base, or the
  previous branch head on a push; a manual run counts everything as changed).
  A package's docs site builds and publishes only when its docs inputs
  changed (its `src/` tree or its DocFX site; the repo guides ride on the
  LayerResponse site), and package pushes (GitHub Packages on Dev/UAT,
  nuget.org on Prod) push only packages whose `src/` tree changed. Shared
  build inputs (`Directory.Build.props`, `Directory.Packages.props`,
  `global.json`, `ci.yml`) count as changing every package; tests-only
  changes move nothing. On Prod a version guard replaces `--skip-duplicate`:
  a changed package whose version already exists on nuget.org fails the
  release loudly (bump its `VersionPrefix`), and the push runs without
  `--skip-duplicate` so a duplicate can never pass silently. An unchanged
  package keeps its published docs snapshot and its last pushed version; a
  manual run is the lever to republish everything.
