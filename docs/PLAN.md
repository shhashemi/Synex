# Synex — Step Plan

Format: `ID | goal | needs`

## WORKING RULES (read before every step)

LIMIT DISCIPLINE
- Do exactly ONE step per run, then STOP, even if there is room left. Continue to more steps only if the user explicitly asks (e.g. "continue 3 steps").
- Context diet: read only the current step's line in this file, docs/PROGRESS.md, and the files created by the steps listed in "needs" (prefer models/interfaces; skip tests and unrelated code). Never read the whole repo, never print the file tree repeatedly, avoid web searches unless a fact is truly needed.
- Output diet: never paste code into the chat. Commit it. Keep chat replies short.
- Step size cap: at most ~8 files and ~600 lines of new code. If a step would exceed that, split it into a/b before starting, record the split in this file, and do only part a now.
- Commit as you go in logical groups (use the multi-file push tool when available). Never leave a half-written file committed. If running low on room, finish the current commit cleanly, note in docs/PROGRESS.md what remains, and tell the user to write "ادامه".
- If CI fails, fix it in the same run, at most 2 attempts; then ask the user to paste the error.

REPO AND SAFETY
- Work on branch "dev" and commit steps directly to it. At the end of each phase (A..H) open ONE Pull Request dev -> main with a clear description; the user reviews and merges. At E10 open the PR for everything not yet merged. If the user says "commit to main", do that instead.
- Do not delete or force-overwrite existing files without telling the user. No force-push.
- Never commit secrets (Google client secret, SMTP credentials, JWT keys, update-signing keys, definition-signing private key). Use environment variables or dotnet user-secrets, commit appsettings.example.json, keep .gitignore correct, and document how the user generates keys locally.
- The GitHub tools commit text files only. Binary assets (Persian font, app icon) are added by the user manually: exact paths are in docs/ASSETS.md; the code must work with fallbacks until they exist.
- Verification: if a code-execution sandbox is available, build and run tests before committing. Otherwise review carefully and rely on CI; read CI results through the GitHub tools if possible.
- Fixed layout: src/Synex.Core (pure .NET, no Windows APIs), src/Synex.Shared, src/Synex.Client (WPF, all Windows-specific code), src/Synex.Server, src/Synex.Probe, tests/Synex.Tests, data/definitions, data/catalog, docs.
- Mark every unverified assumption about game files or paths with "VERIFY:" in code and list it in docs/PROGRESS.md.
- docs/PROGRESS.md stays under ~400 words: step-status list, short decisions/assumptions, VERIFY items, and per finished step the list of file paths it created. Update it every step.

LANGUAGE
- Talk to the user in Persian. Code identifiers, comments, commit messages, file names in English. All user-facing UI text in Persian.

EVERY RUN ENDS with a Persian message of at most ~120 words: (1) what was done (+ PR link if a phase closed), (2) how to test (or "CI green"), (3) VERIFY items, (4) next step ID and "برای ادامه بنویسید: ادامه".

## Phase A — Foundation

- `A1` | Repo skeleton on branch dev: solution + empty projects per the fixed layout, .gitignore, .editorconfig, Directory.Build.props, Persian README stub, docs/SPEC.md, docs/PLAN.md, docs/PROGRESS.md, docs/ASSETS.md | `-`
- `A2` | CI workflow (Linux job + windows-latest job), a trivial passing test, confirm build | `A1`

## Phase B — Core engine (pure, tested)

- `B1` | Settings model: entries, documents, categories, stable setting IDs | `A2`
- `B2` | INI parser/writer, round-trip safe, tests | `B1`
- `B3` | Valve KeyValues parser/writer, round-trip safe, tests | `B1`
- `B4` | Game-definition schema + JSON loader + validation + allowed-root path safety check, tests | `B1`
- `B5` | Settings catalog model (Persian label, description, category, machine-specific flag) + classifier for known/unknown entries, tests | `B1,B4`
- `B6` | Selection tree (tri-state, serializable) + diff engine honoring the selection, tests | `B1,B5`
- `B7` | Apply planner: build per-file change plan and merge selected values into documents while preserving everything else, tests | `B2,B3,B6`
- `B8` | Apply executor: abstract file system, timestamped backup, atomic write, verify, restore, tests | `B7`
- `B9` | Profile model + JSON storage format + identifier sanitizer (strip Steam/Ubisoft IDs, paths, names), tests | `B1,B8`

## Phase C — Real games

- `C1` | Synex.Probe console tool: scans likely CS2/R6 locations and prints a redacted structure report (file names, sizes, key names only, no personal values), finds the games in all Steam libraries and Ubisoft Connect, with --steam-path/--cs2-path/--r6-path overrides so I can run it and send you the output | `B2,B3`
- `C2` | Windows detection layer: Steam path from registry, multi-library detection (all folders in libraryfolders.vdf; client part is C2b), userdata account discovery, Ubisoft account folders, running-process checks (interfaces in Core, implementations in Client) | `B4`
- `C2b` | Client install-folder detection for CS2/R6: every Steam library (reuse Core `SteamLibraries`) and Ubisoft Connect installs | `C1,C2`
- `C3` | CS2 game definition JSON + sample files + tests (adjust after Probe output if I provide it) | `B4,C1,C2`
- `C4` | R6 game definition JSON + sample files + tests | `B4,C1,C2`
- `C5` | Persian catalog CS2 batch 1 (key bindings, mouse; at most ~40 settings) | `B5,C3`
- `C6` | Persian catalog CS2 batch 2 (video, audio, crosshair, gameplay; at most ~40 settings) | `C5`
- `C7` | Persian catalog R6 batch 1 (at most ~40 settings) | `B5,C4`
- `C8` | Persian catalog R6 batch 2 (at most ~40 settings) | `C7`

## Phase D — Client shell

- `D1` | WPF app setup: DI, logging, user-settings storage, Persian localization resources, RTL flow | `A2`
- `D2` | Red theme: color/typography resource dictionaries, base control styles (buttons, inputs, cards, lists), font loader with fallback | `D1`
- `D3` | Light-appearance mode + motion service (reduced-motion detection) + reusable animation helpers | `D2`
- `D4` | Main window shell + navigation + Jalali date formatting service | `D3`

## Phase E — Offline screens

- `E1` | Game and account picker (view + viewmodel) | `D4,C2`
- `E2` | Current-settings viewer: categories, search | `E1,B5`
- `E3` | Local profile storage service + save-profile dialog | `E2,B9`
- `E4` | Profile library view (list, rename, delete) | `E3`
- `E5` | Selective-apply tri-state tree control + viewmodel | `E4,B6`
- `E6` | Diff preview screen | `E5`
- `E7` | Apply flow: closed-game checks, progress, result, errors | `E6,B8`
- `E8` | Backup/restore screen | `E7`
- `E9` | App settings screen (appearance, paths override, language placeholder) | `D4`
- `E10` | Offline milestone: first-run flow, error handling, logging, manual test checklist in docs; app fully usable without server. Open PR for phases A-E | `E1-E9`

## Phase F — Server

- `F1` | Server skeleton: config, EF Core context, entities (User, Profile, ShareCode, Ad, Plan, ...), migrations setup, health endpoint | `A2`
- `F2` | Email OTP endpoints + IEmailSender + SMTP implementation + rate limiting | `F1`
- `F3` | Google OIDC sign-in + JWT issue/refresh | `F1`
- `F4` | Profiles API (CRUD, size limits, validation, sanitization check) | `F1,F3,B9`
- `F5` | Share-code API (generate, redeem, revoke, expiry, lockout) | `F4`
- `F6` | Game-definition delivery + signing tool + versioning endpoint | `F1,B4`
- `F7` | Plans/entitlements + profile/account limits | `F4`
- `F8` | Ads API (serve, impression/click tracking) | `F1`
- `F9a` | Admin panel A1: admin auth (email code + cookie), layout | `F8`
- `F9b` | Admin panel A2: ads management pages | `F9a`
- `F10` | Admin panel B: plans/users view, basic stats | `F7,F9b`
- `F11` | Public website A: layout (Persian RTL) + landing + download page | `F1`
- `F12` | Public website B: privacy, terms, tutorial pages | `F11`
- `F13` | Update hosting endpoints + minimum-version endpoint | `F1`

## Phase G — Client online

- `G1` | Typed API client, token storage (DPAPI), refresh handling | `E10,F3`
- `G2a` | Login screen: email OTP sign-in and sign-out | `G1,F2`
- `G2b` | Google sign-in flow (loopback + PKCE) on the login screen | `G2a,F3`
- `G3` | Cloud sync service (upload/download, conflict rules) | `G1,F4`
- `G4a` | Share-by-code client service (create, list, revoke, import), privacy cleanup before upload, tests | `G3,F5`
- `G4b` | Share-by-code UI in the profile library (create, copy, revoke, import), DI and Persian strings | `G4a`
- `G5` | Definition download + signature verification + fallback to bundled | `G1,F6`
- `G6` | Ad slot control, tracking, hidden for Pro | `G1,F8`
- `G7` | Plan/limit messages and upgrade prompts in the UI | `G3,F7`

## Phase H — Release

- `H1` | Velopack integration in the client: startup hook, update check UI, minimum-version handling | `G1,F13`
- `H2` | Release scripts (PowerShell) + CI release workflow | `H1`
- `H3` | docs/UPDATING.fa.md: step-by-step PERSIAN guide to build, version, sign (explain code signing and SmartScreen), host, publish, test on a clean VM, roll out via channels, roll back | `H2`
- `H4` | Linux deployment: Dockerfile, compose, reverse proxy with HTTPS, systemd option, docs | `F13`
- `H5` | Docs: how to add a new game definition, final security and QA checklist, README polish. Open the final PR | `H3,H4`
