# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`, `E10`, `F1`, `F2`, `F3`, `F4`, `F5`
- Next: `F6` (PR #1 `dev` → `main` is open; unmerged, it now picks up F)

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
- F4: `/api/profiles` stores the client's already-sanitized B9
  `ProfileStorage` JSON blob as `Profile.Content` as-is (re-parsed only to
  validate); it does not re-derive `Profile.GameId`/`Name` from inside it.
  The server re-checks sanitization (B9 `ProfileSanitizer`) and refuses an
  unredacted upload (400) rather than silently cleaning it — a client bug
  must not look like a successful sanitized save. Per-plan `MaxProfiles` is
  enforced on create only; content is capped at 256 KB, well under the
  1 MB whole-request limit from F1.
- F5: a share code is 6 digits, unique only among not-yet-revoked codes
  (`SynexDbContext`'s partial index); `ShareCodeService.GenerateAsync`
  retries on a collision. Default lifetime 30 days, caller can ask for up
  to 90 (`MaxLifetimeDays`); an expired or revoked code reads the same as
  unknown to `redeem`. Redeem imports a copy through `ProfilesService`, so
  F4's size/validation/plan-limit checks run again on the copy; it does not
  re-run B9 sanitization (the source profile's content was already
  validated when it was saved). `/api/share/redeem` has its own per-user
  rate limit (the "lockout" PLAN.md calls for) on top of F4/F2's existing
  limiters, since a 6-digit code is brute-forceable. `RedeemCount` only
  counts successful redemptions, not failed attempts.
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
- F4: `/api/profiles` never called by a real client; update does not yet
  check `MaxProfiles` differently from create (not needed — it can't add a
  row), but share/import size limits (F5) still need their own check.
- F5: `/api/share` never called by a real client. The client-side "enforce
  `PrivateSettings` on share/import" item above is still open — F5 is only
  the server's code plumbing; a future client step (`G4`) must call
  `PrivateSettingRules` before building the content it shares, the same
  way save/apply already do.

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
- F4: `Server/Profiles/{ProfilesService,ProfilesApi}.cs`,
  `Shared/Profiles/ProfileApiContracts.cs`,
  `tests/Synex.Tests/Server/ProfilesServiceTests.cs`. Changed:
  `Server/Program.cs`.
- F5: `Server/Profiles/{ShareCodeService,ShareCodeApi}.cs`,
  `Shared/Profiles/ShareCodeContracts.cs`,
  `tests/Synex.Tests/Server/ShareCodeServiceTests.cs`. Changed:
  `Server/Program.cs`. (`ShareCode` entity/`DbSet`/index already existed
  from F1's `Entities.cs`/`SynexDbContext.cs`.)
