# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`, `E10`, `F1`, `F2`
- Next: `F3` (PR #1 `dev` → `main` is open; unmerged, it now picks up F)

## Decisions / assumptions

- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names: `docs/PROBE-FINDINGS.md` (CS2 `$N` suffixes,
  dotted `video.cfg` keys, no R6 key bindings).
- **Must do** in E/F: enforce `PrivateSettings` (CS2 player name, R6 audio
  devices) on share/import/apply. E3 already strips them on save.
- Views are mapped in `Views/PageTemplates.xaml`. Window subclasses need an explicit `Style`.
  Theme dictionaries using `StaticResource` must merge `Colors.xaml`.
- Log: `%LOCALAPPDATA%\Synex\logs`, redacted, kept 14 days.
- E6: preview shows changed and missing-in-target settings; missing ones
  are never written.
- E7: backups in `%LOCALAPPDATA%\Synex\backups\<gameId>\<utc>\` with
  `manifest.json`. Restore only accepts detected accounts' settings files
  and first saves a `_before_restore` backup. Old backups are never pruned.
- E3: profiles in `%APPDATA%\Synex\profiles\<guid>.json`; private settings
  are removed lines, so apply keeps the target value.
- E1: definitions are embedded; the chosen game/account is in
  `SelectionContext.Current`.

- F1: DB is SQLite in dev (created from the model; delete
  `synex-dev.db` after schema changes), PostgreSQL in production. Before
  deploying: `dotnet tool restore`, then `dotnet ef migrations add Initial
  --project src/Synex.Server -o Data/Migrations`. Behind a proxy (H4) set
  `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Plan limits are placeholders.
- .NET 8 support ended 2026-11: plan a move to .NET 10 (LTS).
- F2: **F3 must issue JWTs from `/api/auth/email/verify`** (now returns the
  user id only). Secrets (`Smtp:Password`, `Otp:HashKey`) via
  `dotnet user-secrets --project src/Synex.Server` or environment
  (`Smtp__Password`). Without `Smtp:Host`, Development logs the code.

## VERIFY

- E9 folder picker and E10 welcome card are untested; run
  `docs/TEST-CHECKLIST.md` on a real PC.
- Games write UTF-8 without BOM (apply drops a BOM; non-UTF-8 files are
  refused). Apply on a real install, including Steam cloud sync.
- CS2 convar `$N` suffixes are the same across accounts (else shown as missing).
- Client tested only against a fake Steam folder on CI.
- F2: SMTP delivery not tried against a real server.
- Screen layout and RTL not yet seen by eye.
- R6/CS2 setting meanings inferred from key names alone (not confirmed in
  the Probe report): R6 sensitivity keys, R6 `DynamicRangeMode`/
  `StunVFXMode`/`TinnitusSFXMode`/`HearingFatigueAid`, CS2 crosshair keys
  (`cl_crosshairsize` vs `cl_crosshair_length` family), which video/quality
  values are hardware-dependent, CS2 bind key names (`CTRL`/`ALT`/`TAB`/
  `SPACE`/`MOUSE2`/`MOUSE5`), where R6 stores key bindings.
- Steam/Ubisoft `Launcher\Installs` registry values; `userdata` folders
  are non-zero 32-bit ids, R6 folders are GUIDs; R6 Steam app id 359550;
  process names `cs2.exe`, `RainbowSix.exe` (may differ per renderer),
  `upc.exe`.
- Client classes and view models have no unit tests.

## Files created per step

- C1–D4: see the fixed folders.
- E1–E4: `GameScanner`, `BuiltInDefinitions`, `SelectionContext`,
  `GamePickerView`, `Core/Settings/Viewing/*`, `CurrentSettings*`,
  `Core/Profiles/Profile{SnapshotBuilder,Repository}`, `SaveProfile*`,
  `ProfileLibrary*`, `IConfirmDialog`.
- E5–E7: `Core/Profiles/{ProfileEntries,PrivateSettingRules,DiffPreview}`,
  `ApplySession`, `SelectionTree*`, `Apply*`, `Diff*`,
  `Core/Settings/Apply/{ApplyFlow,BackupManifestStorage}`.
- E8–E10: `BackupLibrary`, `AppPaths`, `Backups*`, `PathOverrides`,
  `SettingsView`, `PathOverrideRules`, `Core/Diagnostics/LogRedactor`,
  `LogRedactorTests`, `docs/TEST-CHECKLIST.md`.
- F1: `Server/Data/{Entities,SynexDbContext,DatabaseSetup}.cs`,
  `Server/appsettings{,.example}.json`, `.config/dotnet-tools.json`,
  `tests/Synex.Tests/Server/SynexDbContextTests.cs`.
- F2: `Shared/Auth/EmailAuthContracts.cs`, `Server/Email/EmailSenders.cs`,
  `Server/Auth/{OtpService,EmailAuth}.cs`,
  `Server/Properties/launchSettings.json`, `tests/Synex.Tests/Server/OtpServiceTests.cs`.
