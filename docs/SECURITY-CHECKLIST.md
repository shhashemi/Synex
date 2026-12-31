# Final security and QA checklist

A pre-launch review across the whole project (A–H). Items already covered
by an earlier, more detailed doc are linked rather than repeated. Check
every box before the first real release and before merging the final PR.

## Secrets

- [ ] No secret is committed: `Smtp:Password`, `Otp:HashKey`,
  `Jwt:SigningKey`, `SYNEX_GOOGLE_CLIENT_SECRET`, the definitions private
  signing key, `WINDOWS_CERT_BASE64`/`_PASSWORD`. All come from environment
  variables, `dotnet user-secrets`, CI secrets, or `deploy/env.example` /
  `deploy/synex.env.example` (templates only — real `.env`/`synex.env` are
  gitignored, see `docs/DEPLOY.md`).
- [ ] `appsettings.json` has only the dev SQLite default;
  `appsettings.example.json` has placeholders, not real values.
- [ ] `Jwt:SigningKey` and `Otp:HashKey` are real random values in
  production (32+ chars, `openssl rand -base64 48`), not the dev
  random-per-run fallback.
- [ ] The definitions private key (F6 `definitions keygen`) lives only on
  the machine that signs releases, never on the server or in git.

## Personal data

- [ ] `GameAccount.AccountId`/`RootPath` are never logged or uploaded
  (`docs/PROGRESS.md` decision).
- [ ] Every `privateSettings` entry in each `data/definitions/*.json` is
  still accurate against the real file (re-check after any format change;
  see `docs/ADDING-A-GAME.md`).
- [ ] `ProfilePrivacy`/`ProfileShareService` (G4a) strip those fields
  before upload and on import — covered by
  `tests/Synex.Tests/Profiles/ProfileShareServiceTests.cs`; re-run after
  touching either file.
- [ ] Logs on the client (`%LOCALAPPDATA%\Synex`) are redacted — spot-check
  a real log file for an account ID or path, not just the code path.

## Network and auth

- [ ] Server only reachable over HTTPS in production (`deploy/nginx.conf`,
  `UseHsts`/`UseHttpsRedirection` in `Program.cs`); HTTP is for the ACME
  challenge and the dev/localhost exception only.
- [ ] `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` is set wherever nginx sits
  in front (`docs/DEPLOY.md`), so client IPs/scheme are seen correctly for
  rate limiting and HSTS decisions.
- [ ] PostgreSQL port is not published to the internet (compose/firewall);
  only the app reaches it.
- [ ] Email-OTP and admin-login endpoints are rate-limited
  (`app.UseRateLimiter()`); confirm the limits are still sane, not loosened
  during debugging and left that way.
- [ ] Ad URLs are HTTPS-only, no file upload accepted for ads (F8–F10
  decision) — re-check if the ad form ever gains an upload field.
- [ ] JWT access tokens are short-lived, refresh tokens rotate; no
  server-side logout yet is a known gap (`docs/PROGRESS.md`, G1) — make
  sure that's an accepted risk, not forgotten.

## Definitions and updates integrity

- [ ] A game definition can only point inside its declared
  `KnownRootKind`, never an arbitrary path — this is enforced by
  `GameDefinitionLoader.IsSafeRelativePath` or it doesn't ship
  (`docs/ADDING-A-GAME.md` step 3); confirm this check still runs before
  any definition reaches the client.
- [ ] The client refuses a definition with a bad/missing signature and
  refuses to downgrade `definitionVersion` (G5).
- [ ] `data/keys/definitions.public.pem` is the client's embedded public
  key and matches the server's private key used to sign
  (`docs/PROGRESS.md`/F6) — a mismatch here is a silent "updates never
  apply" bug, not a crash, so verify it explicitly on a real build.
- [ ] Release packages served from `Updates:Directory` match the allowlist
  in `UpdateStore` (file name pattern, feed names) — no arbitrary file can
  be requested (`fileName` is validated, not path-joined blindly).
- [ ] `Updates:MinimumVersion` is set to something real before launch, not
  left at the `0.0.0` placeholder.

## Input validation

- [ ] Profile uploads: size-capped (256 KB, F4) and validated/sanitized
  server-side — never trust that the client already cleaned a profile.
- [ ] Share codes: lockout after repeated bad attempts still active (F5).
- [ ] INI/KeyValues parsers (B2/B3) round-trip untouched values exactly —
  re-run their tests after any parser change; a lossy round-trip is a
  silent data-loss bug for the player's other settings.

## Operational

- [ ] Backups (E8) are made before every apply, and restore is tested at
  least once against a real modified file, not only unit tests.
- [ ] `docs/TEST-CHECKLIST.md` has been run end-to-end on a real Windows
  PC with CS2 and/or R6 actually installed (`docs/PROGRESS.md` VERIFY: the
  client has never been run on a real PC as of this writing).
- [ ] CI (`.github/workflows/release.yml`) is green on `main` after the
  final PR merges, including the Windows job and the release dry run.
- [ ] `docs/UPDATING.fa.md`'s rollback plan (keep old packages, ship a
  fixed version, no automatic downgrade) is understood by whoever will
  operate releases.
- [ ] `F12` legal texts (Privacy/Terms) are a draft — get them reviewed
  before advertising the site publicly (`docs/PROGRESS.md`).
- [ ] `Site:ContactEmail` is set to a real, monitored address before
  launch — it is where deletion requests go (F12).

## Open product questions (carried from `docs/PROGRESS.md`, decide before launch)

- [ ] Whether plan/account limits (F7/G7) should apply offline.
- [ ] G7's three rules (per-game-per-PC limit, 30-day idle slot release,
  no payment flow yet) — confirm these match the intended business rules.
