# Synex — Product Spec

Synex is a public Windows desktop app plus a backend that lets gamers save, view, share, and apply game settings as named "profiles".

- Users: gamers with multiple game accounts, and gamers in gaming cafes (gamenet) who must restore their settings quickly on different PCs.
- First games: Counter-Strike 2 and Rainbow Six Siege. Adding a game later (Dota 2, Rust, maybe Valorant) means adding a "game definition", not rewriting code.
- Branding: name Synex, vivid red on near-black (icon: the supplied Synex mark, see ASSETS.md). Persian UI, right-to-left, bundled open-license Persian font. Dates in the Jalali calendar by default.
- Appearance: polished modern red UI with tasteful animations, plus a "Light appearance" (ظاهر سبک) setting that disables blur, shadows, and animations for weak PCs. Respect the Windows reduced-motion setting.
- Revenue: in-app ads served from my backend, shown to all accounts. There are no Free/Pro plans. Per-seat/per-cafe license is a future extension point (design for it, do not build it).

## Core features

1. Detect game install and settings locations; several accounts per game (Steam userdata folders for CS2; Documents\My Games\Rainbow Six - Siege\<ubisoft-user-id> for R6). User picks the source account to read and the target account to apply to, optionally several targets at once: names and IDs are confirmed, each account gets its own backup and result, private settings never move, and missing files are not created.
1a. Account names: shown over a dimmer ID. A local nickname wins, then local Steam files, then (only with consent) the public Steam profile. Rainbow Six names are not fetched; a button opens the tracker.network profile. Lookups are cached and can be cleared.
2. Current settings view: parse game files into key/value settings grouped into categories (key bindings, video/graphics, audio, mouse, crosshair/gameplay, other). Known settings have a Persian label, description, category, and a "machine-specific" flag (resolution, refresh rate, monitor index, adapter). Unknown keys go to "Other/Advanced". Keep the raw original file contents in the profile so nothing is lost.
3. Save current settings under a user-chosen name.
4. Selective apply: everything with one toggle; whole categories (e.g. only key bindings and graphics); or individual settings inside a category (e.g. only resolution and FPS limit). Tri-state checkbox tree. Preview/diff (current -> new) before applying.
5. Safe apply: require the game and its launcher (Steam / Ubisoft Connect) closed (detect and ask, never silently kill), automatic timestamped backup first, atomic writes, verification, one-click restore. Warn that launcher cloud sync can overwrite changes.
6. Accounts: Google sign-in, or email + one-time code. No passwords.
7. Cloud sync of profiles per account.
8. Sharing via a 6-digit numeric code; another user enters it to import. Rate limiting and lockout against brute force, collision-free generation, optional expiry, owner revocation, stripping of personal identifiers (Steam ID, Ubisoft ID, paths, account names) before upload.
9. Auto-update with delta packages (never re-download the whole app), via Velopack unless you justify better; channels stable/beta; minimum-supported-version check from the server.
10. Ads: a slot inside Synex's own window only (NEVER overlay or inject into games), served by my backend, with impression/click tracking, caching, graceful offline behavior, shown to every user. Profiles per account have a fixed anti-abuse cap (100). Simple admin panel manages ads.
11. Public Persian website: landing, download, privacy policy, terms, short tutorial.
12. Anti-cheat safety: file operations only. No injection, no memory reading, no hooks, no in-game overlay.

## Tech decisions

Deviate only with a short, strong reason.

- Latest LTS .NET.
- WPF + MVVM (CommunityToolkit.Mvvm); custom red theme resource dictionaries and Storyboard animations controlled by the Light-appearance flag.
- ASP.NET Core (Web API + Razor pages for admin and public site) that runs on Linux with no Windows-specific code.
- EF Core with PostgreSQL (SQLite for dev).
- JWT; Google OIDC; email OTP behind `IEmailSender` (SMTP default).
- Game definitions are versioned JSON (storage type file/INI/KeyValues, file locations and account-folder resolution, launcher to close, categories, known-settings metadata); the server delivers them signed (Ed25519 or ECDSA, public key embedded in the client) and the client restricts them to allowed root folders so a tampered definition can never write elsewhere.
- Parsers must be tolerant and round-trip safe (preserve unknown keys, comments, ordering).
- CS2 uses Valve KeyValues-style files (`cs2_user_keys_*.vcfg`, `cs2_user_convars_*.vcfg`, `cs2_machine_convars.vcfg`, `cs2_video.txt`); R6 uses `GameSettings.ini`. File names and paths from memory may be wrong: keep them configurable, use sample files in tests, mark unverified assumptions `VERIFY:`.
- Security: HTTPS only, input validation and size limits, rate limiting on auth and share-code endpoints, no secrets in profiles, minimal personal data.

## Fixed layout

```
src/Synex.Core    (pure .NET, no Windows APIs)
src/Synex.Shared  (DTOs, definition schema)
src/Synex.Client  (WPF, all Windows-specific code)
src/Synex.Server
src/Synex.Probe   (console)
tests/Synex.Tests
data/definitions
data/catalog
docs
```
