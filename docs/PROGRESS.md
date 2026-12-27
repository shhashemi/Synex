# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`, `E10`, `F1`, `F2`, `F3`
- Next: `F4` (PR #1 `dev` → `main` is open; unmerged, it now picks up F)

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
- F2/F3: email-verify and Google sign-in both return a `SignInResponse` with
  an access + refresh token pair (HS256 JWT, opaque refresh token).
  `Jwt:SigningKey` follows the `Otp:HashKey` pattern: env var in production,
  random per-run key in Development (tokens stop verifying on restart, same
  caveat as OTP codes). Refresh tokens: only a SHA-256 hash is stored, and
  each use revokes the old one and issues a new pair (rotation).
- F3: the client does the interactive Google sign-in itself (G2) and sends
  the resulting ID token to `/api/auth/google`; the server only verifies it
  (`Google:ClientId`, no client secret needed server-side). Unset
  `Google:ClientId` → the endpoint returns 503 instead of crashing.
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
- F3: no `Google:ClientId` obtained yet; `/api/auth/google` untried against
  a real Google ID token. JWT access/refresh flow never run against a live
  client.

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
- F3: `Server/Auth/{TokenService,GoogleAuth}.cs` (TokenService.cs also
  registers JWT auth and maps `/api/auth/refresh` + `/api/auth/me`),
  `Shared/Auth/TokenContracts.cs`,
  `tests/Synex.Tests/Server/TokenServiceTests.cs`. Changed:
  `Shared/Auth/EmailAuthContracts.cs` (`SignInResponse` carries tokens),
  `Server/Auth/EmailAuth.cs` (verify issues tokens), `Server/Program.cs`,
  `Server/Synex.Server.csproj`, `Server/appsettings.example.json`.
