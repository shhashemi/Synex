# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`, `E10`, `F1`, `F2`
- Next: `F3` (PR #1 `dev` → `main` is open; unmerged, it now picks up F)

## Decisions / assumptions

- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Key names: `docs/PROBE-FINDINGS.md`.
- **Must do** in F/G: enforce `PrivateSettings` on share/import (save and
  apply already do).
- WPF: views map in `PageTemplates.xaml`; Window subclasses need an explicit
  `Style`; dictionaries using `StaticResource` merge `Colors.xaml`.
- Local data: logs, backups in `%LOCALAPPDATA%\Synex`; profiles in
  `%APPDATA%\Synex\profiles`.
- F1: SQLite in dev (delete `synex-dev.db` after schema changes), PostgreSQL
  in production. Before deploying: `dotnet tool restore`, `dotnet ef
  migrations add Initial --project src/Synex.Server -o Data/Migrations`.
  Behind a proxy set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Plan limits
  are placeholders.
- F2: **F3 must issue JWTs from `/api/auth/email/verify`** (returns only the
  user id now). Set `Smtp:Password`, `Otp:HashKey` by user-secrets or
  environment. Without `Smtp:Host`, Development logs the code.
- .NET 8 support ended 2026-11: move to .NET 10.

## VERIFY

- Client never run on a real PC: follow `docs/TEST-CHECKLIST.md` (layout,
  RTL, folder picker, welcome card, apply with Steam cloud sync).
- Games write UTF-8 without BOM.
- CS2 convar `$N` suffixes are the same across accounts.
- Meanings inferred from key names: R6 sensitivity, `DynamicRangeMode`,
  `StunVFXMode`, `TinnitusSFXMode`, `HearingFatigueAid`; CS2 crosshair and
  bind key names; hardware-dependent video values; R6 key binding storage.
- Registry values, account folder formats, process names (see code).
- F2: SMTP delivery untried against a real server.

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
