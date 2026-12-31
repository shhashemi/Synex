# Synex — Progress

## Step status

- Done: `A1`–`A2`, `B1`–`B9`, `C1`–`C8` (incl. `C2b`), `D1`–`D4`,
  `E1`–`E10`, `F1`–`F13`, `G1`, `G2a`, `G2b`, `G3`, `G4a`, `G4b`, `G5`, `G6`, `G7`, `H1`–`H5`
- Next: none — plan complete. PR #1 `dev` → `main` updated to be the final
  PR (everything, A–H); awaiting your review/merge.

## Decisions / assumptions

- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Key names: `docs/PROBE-FINDINGS.md`.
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
- F4/F5: uploads must already be sanitized, 256 KB max. Share codes: 6
  digits, 30 days (max 90).
- F6: ECDSA P-256. On your PC: `dotnet run --project src/Synex.Server --
  definitions keygen ../../definitions.private.pem
  ../../definitions.public.pem`, then `definitions sign
  ../../definitions.private.pem ../../data/definitions definitions`; deploy
  that `definitions` folder. Client (G) embeds the public key and must refuse
  older versions. Catalogs are not delivered by the server.
- F7: an expired paid plan counts as Free; the client enforces the account
  limit. Assumed: limits do not apply offline (open product question).
- F8–F10: panel at `/Admin` (email code). Admins: `Admin:Emails`
  (`Admin__Emails__0`) or `User.IsAdmin`. No payment: Pro is granted there.
  Ad days are UTC; ad URLs HTTPS only, no upload.
- F11: public pages `/`, `/Download` (`Site:DownloadUrl`), layout
  `_SiteLayout`, `wwwroot/css/site.css`; web font not added yet.
- F12: `/Privacy`, `/Terms`, `/Tutorial`; footer contact from
  `Site:ContactEmail` (**set before launch**, deletion requests go there).
  No account-deletion endpoint or panel action yet (not in any step).
- F13: `vpk pack` output goes flat into `Updates:Directory` (default
  `updates`), served at `/updates/`; `Updates:MinimumVersion` is returned by
  `/api/updates/version` (H1 enforces it).
- G1: server URL is `SYNEX_SERVER_URL` (HTTPS, or HTTP on localhost),
  else `ServerAddress.Default`. No server-side logout yet.
- G2b: Google needs a "Desktop app" OAuth client: client reads
  `SYNEX_GOOGLE_CLIENT_ID`/`_SECRET` (button hidden if unset), server
  `Google:ClientId` uses the same ID. H2 must inject both into releases.
- G3: the server assigns its own `Guid` id on create, never the local
  `GameProfile.Id` — `SyncLinkStore` keeps the local-id↔remote-id map
  (`sync-links.json`, next to local profiles). Changed = timestamp newer
  than at last sync; both changed → newer `UpdatedAtUtc` wins (ties favor
  remote). A local delete is never undone by re-downloading; a remote
  delete is reported (`RemoteDeleted`), not re-uploaded or deleted locally.
- G4a: `ProfileShareService` cleans a profile (`ProfilePrivacy`) before
  upload and on import; imports get a new local id. Sharing recreates a
  deleted server record. `InvalidRequest` usually means the plan limit.
  The share panel disables the library while a request runs.
- G5: definitions download at startup, apply at the next start; only bundled
  games. **Before release** add `data/keys/definitions.public.pem`
  (`docs/ASSETS.md`); bump `definitionVersion` on every definition change.
- G6: ad slot under the side menu; refresh 30 min, rotate 1 min. Signed-in
  users' plan is checked first. Offline: cached ads up to 7 days, last known
  Pro state kept; offline views are not counted. WebP may not decode (title
  shown).
- G7: account limit is per game, on this PC, only when signed in and online
  (signing out lifts it); a slot unused 30 days is freed. Upgrade button opens
  the website (no payment). Open product questions: these three rules.
- H1: Velopack 1.2.161 (H2 must use the same `vpk` version and pass
  `-p:Version=x.y.z`; entry point is `Client/Program.cs`). Below the minimum
  version every API call is answered locally (426); offline features work.
- H2: `scripts/build-release.ps1`; CI `Release` runs on tag `vX.Y.Z` (or a
  dry run when release tooling changes). Set repo variable `SYNEX_SERVER_URL`,
  secrets `SYNEX_GOOGLE_CLIENT_ID`/`_SECRET`, optional `WINDOWS_CERT_BASE64`/
  `_PASSWORD`. Manual dispatch works once the workflow is on `main`.
- .NET 8 support ended 2026-11: move to .NET 10.
- H3: `docs/UPDATING.fa.md` — rollback has no automatic "go back" in Velopack;
  policy is keep old packages on the server and ship a new fixed version
  instead. Channels: `win` (stable), suggested `beta` for staged rollout.
- H4: Docker Compose (nginx + server + Postgres) or systemd, both behind
  nginx/certbot; see `docs/DEPLOY.md`. Container/systemd UID 10001 owns
  `/var/lib/synex/{definitions,updates}` (same path H2's
  `publish-updates.ps1` uploads to). `deploy/env.example` (not
  `.env.example`: `.gitignore` has `.env.*`).
- H5: `docs/ADDING-A-GAME.md`, `docs/SECURITY-CHECKLIST.md`; README
  polished (features, dev commands, doc links, real status). No code
  changed. Plan (A–H) is now complete; nothing left to implement unless the
  user adds new steps.
- Post-plan: real app icon and Vazir font (user-supplied) added, replacing
  the D2/`docs/ASSETS.md` placeholders — see "Files created per step"
  below and `docs/ASSETS.md`. Not a `PLAN.md` step; doesn't change step
  status above.

## VERIFY

- Client never run on a real PC: follow `docs/TEST-CHECKLIST.md`.
- Games write UTF-8 without BOM; CS2 `$N` suffixes match across accounts.
- Meanings inferred from key names (some R6 audio/visual keys, CS2 crosshair
  and binds, hardware-dependent video values, R6 key binding storage).
- Registry values, account folder formats, process names (see code).
- Server never used by a real client; SMTP and Google sign-in untried.
- Admin and public pages never opened in a browser.
- G2b: Google flow untried against Google.
- G1: production domain (`ServerAddress.Default` is a placeholder).
- H2: tagged release, signing, delta download and `publish-updates.ps1`
  untried (CI dry run builds; file names match the F13 server allowlist).
- F12: legal texts are a draft; need review by the owner/a lawyer.
- App icon/Vazir font: wired by inspection only (no `dotnet build` available
  in this environment) — confirm the WPF build picks up `synex.ico`/the
  three `.ttf` weights, and that the website renders the Vazir `@font-face`s
  and favicon, on a real build.

## Files created per step

- C1–E10: `Core/{Detection,Profiles,Settings,Diagnostics}`,
  `Client/{Services,ViewModels,Views}`, `docs/TEST-CHECKLIST.md`.
- F1–F3: `Server/{Data,Email,Auth}`, `Shared/Auth`, `appsettings*.json`.
- F4–F5: `Server/Profiles`, `Shared/Profiles`.
- F6: `Server/Definitions`, `Core/GameDefinitions/DefinitionSignature.cs`,
  `Shared/GameDefinitions/DefinitionContracts.cs`.
- F7–F8: `Server/{Plans,Ads}`, `Shared/{Plans,Ads}`.
- F9a: `Server/Admin/AdminAuth.cs`, `Server/Pages/{_ViewImports.cshtml,
  Shared/_AdminLayout.cshtml,Admin/{Login,Index}.cshtml(.cs)}`.
- F9b: `Server/Admin/AdForm.cs`, `Server/Pages/Admin/Ads/*`.
- F10: `Server/Admin/AdminData.cs`, `Server/Pages/Admin/{Users,Plans}.cshtml(.cs)`.
- F11: `Server/Pages/{Index,Download}.cshtml*`,
  `Pages/Shared/_SiteLayout.cshtml`, `wwwroot/css/site.css`.
- F12: `Server/Pages/{Privacy,Terms,Tutorial}.cshtml`.
- F13: `Server/Updates`, `Shared/Updates`.
- G1: `Core/Online`, `Client/Services/DpapiTokenStore.cs`,
  `tests/Synex.Tests/Online`.
- G2a: `Core/Online/SignInInput.cs`, `Client/ViewModels/AccountPageViewModel.cs`,
  `Client/Views/AccountView.xaml(.cs)`.
- G2b: `Core/Online/GoogleSignInFlow.cs`.
- G3: `Core/Profiles/{ProfileSyncService.cs,SyncLinkStore.cs}`.
- G4a: `Core/Profiles/{ProfilePrivacy,ProfileShareService}.cs`,
  `tests/Synex.Tests/Profiles/ProfileShareServiceTests.cs`.
- G4b: `Client/ViewModels/ShareViewModel.cs`,
  `Client/Views/ShareView.xaml(.cs)`.
- G5: `Core/GameDefinitions/DefinitionUpdater.cs`,
  `tests/Synex.Tests/GameDefinitions/DefinitionUpdaterTests.cs`.
- G6: `Core/Online/AdFeed.cs`, `Client/ViewModels/AdSlotViewModel.cs`,
  `tests/Synex.Tests/Online/AdFeedTests.cs`.
- G7: `Core/Online/{PlanService,AccountSlots}.cs`,
  `tests/Synex.Tests/Online/AccountSlotsTests.cs`.
- H1: `Core/Online/MinimumVersionHandler.cs`, `Client/Program.cs`,
  `Client/ViewModels/UpdateViewModel.cs`,
  `tests/Synex.Tests/Online/MinimumVersionHandlerTests.cs`.
- H2: `scripts/{build-release,publish-updates}.ps1`,
  `.github/workflows/release.yml`, `Client/Services/BuildSettings.cs`.
- H3: `docs/UPDATING.fa.md`.
- H4: `deploy/{Dockerfile,docker-compose.yml,nginx.conf,synex-server.service,
  env.example,synex.env.example}`, `docs/DEPLOY.md`.
- H5: `docs/{ADDING-A-GAME.md,SECURITY-CHECKLIST.md}`, `README.md` (edited).
- Post-plan: `Client/Assets/{synex.ico,Fonts/Vazir-*.ttf}`,
  `docs/assets/synex-icon-*.png`, `Server/wwwroot/{favicon.ico,img/*,
  fonts/*,css/site.css}`, `Server/Pages/Shared/_{Site,Admin}Layout.cshtml`,
  `Client/Themes/{FontLoader.cs,Typography.xaml}`, `Client.csproj`
  (edited), `docs/ASSETS.md` (edited).
- Server tests: `tests/Synex.Tests/Server/`.
