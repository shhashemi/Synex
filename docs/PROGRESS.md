# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`, `E10`, `F1`, `F2`, `F3`, `F4`, `F5`, `F6`, `F7`, `F8`, `F9a`
- Next: `F9b` (`F9` was split; see PLAN) (PR #1 `dev` → `main` is open; unmerged, it now picks up F)

## Decisions / assumptions

- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Key names: `docs/PROBE-FINDINGS.md`.
- **Must do** in G4: client applies `PrivateSettingRules` before sharing.
- WPF: views map in `PageTemplates.xaml`; Window subclasses need an explicit
  `Style`; dictionaries using `StaticResource` merge `Colors.xaml`.
- Local data: `%LOCALAPPDATA%\Synex` (logs, backups), `%APPDATA%\Synex`.
- DB: SQLite in dev (delete `synex-dev.db` after schema changes), PostgreSQL
  in production; before deploying: `dotnet tool restore`, `dotnet ef
  migrations add Initial --project src/Synex.Server -o Data/Migrations`.
  Behind a proxy set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.
- Secrets (`Smtp:Password`, `Otp:HashKey`, `Jwt:SigningKey`): user-secrets or
  environment. Development: random keys per run, codes are logged.
- Sign-in: HS256 access token + rotating refresh token. The client does the
  Google flow itself (G2) and posts the ID token; unset `Google:ClientId` → 503.
- F4/F5: uploads must already be sanitized (else 400), 256 KB, plan profile
  limit on create. Share codes: 6 digits, 30 days (max 90), rate limited.
- F6: ECDSA P-256. On your PC: `dotnet run --project src/Synex.Server --
  definitions keygen ../../definitions.private.pem
  ../../definitions.public.pem`, then `definitions sign
  ../../definitions.private.pem ../../data/definitions definitions`; deploy
  that `definitions` folder. Client (G) embeds the public key and must refuse
  older versions. Catalogs are not delivered by the server.
- F7: `/api/entitlements`; an expired paid plan counts as Free. Server
  enforces the profile limit; the client enforces the account limit (G).
  Open product question: do limits apply offline? Assumed no (cloud only).
- F8: `/api/ads` (+ `/{id}/impression|click`), HTTPS URLs only, empty for
  Pro; events carry no user. F9 must validate with `AdsService.IsSafeUrl`.
- F9a: Razor panel at `/Admin`, email-code sign-in, own 1h cookie. Admins:
  `Admin:Emails` (env `Admin__Emails__0`) or `User.IsAdmin`.
- .NET 8 support ended 2026-11: move to .NET 10.

## VERIFY

- Client never run on a real PC: follow `docs/TEST-CHECKLIST.md`.
- Games write UTF-8 without BOM; CS2 `$N` suffixes match across accounts.
- Meanings inferred from key names (some R6 audio/visual keys, CS2 crosshair
  and binds, hardware-dependent video values, R6 key binding storage).
- Registry values, account folder formats, process names (see code).
- Server never used by a real client; SMTP and Google sign-in untried.

## Files created per step

- C1–D4: see the fixed folders.
- E1–E10: `Core/{Detection,Profiles,Settings/Viewing,Diagnostics}`,
  `Core/Settings/Apply/{ApplyFlow,BackupLibrary,BackupManifestStorage}`,
  `Client/{Services,ViewModels,Views}`, `docs/TEST-CHECKLIST.md`.
- F1: `Server/Data/*`, `Server/appsettings*.json`, `.config/dotnet-tools.json`.
- F2: `Server/Email/*`, `Server/Auth/{OtpService,EmailAuth}.cs`,
  `Shared/Auth/EmailAuthContracts.cs`.
- F3: `Server/Auth/{TokenService,GoogleAuth}.cs`, `Shared/Auth/TokenContracts.cs`.
- F4: `Server/Profiles/Profiles{Service,Api}.cs`,
  `Shared/Profiles/ProfileApiContracts.cs`.
- F5: `Server/Profiles/ShareCode{Service,Api}.cs`,
  `Shared/Profiles/ShareCodeContracts.cs`.
- F6: `Server/Definitions/*`, `Core/GameDefinitions/DefinitionSignature.cs`,
  `Shared/GameDefinitions/DefinitionContracts.cs`,
  `tests/Synex.Tests/Server/DefinitionSigningTests.cs`.
- F7: `Server/Plans/Entitlements.cs`, `Shared/Plans/PlanContracts.cs`,
  `tests/Synex.Tests/Server/EntitlementsTests.cs`.
- F8: `Server/Ads/Ads{Service,Api}.cs`, `Shared/Ads/AdContracts.cs`,
  `tests/Synex.Tests/Server/AdsServiceTests.cs`.
- F9a: `Server/Admin/AdminAuth.cs`, `Server/Pages/{_ViewImports.cshtml,
  Shared/_AdminLayout.cshtml,Admin/{Login,Index}.cshtml(.cs)}`,
  `tests/Synex.Tests/Server/AdminAccessTests.cs`.
