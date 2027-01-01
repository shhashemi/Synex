# Synex — Targeted Tweaks Plan

This file is committed verbatim at step T0.1 from the original request. It holds the
working rules, the requirements (T-A..T-H) and the step plan (T0.1..T4.1). Read this
file's rules plus the current step's line, together with `docs/TWEAKS_PROGRESS.md`,
at the start of every run before doing anything else.

## Working rules

- Do exactly ONE step per run, then STOP, even if there is room left. Continue only if I explicitly say so (e.g. "continue 2 steps").
- Context diet: read only this file's rules and the current step's line, docs/TWEAKS_PROGRESS.md, and only the files the step touches. Never read the whole repo or print the file tree repeatedly.
- Output diet: never paste code into the chat; commit it. Keep replies short.
- Step size cap: at most ~8 files and ~600 lines changed. If a step would exceed that, split it into a/b first, record the split in docs/TWEAKS_PLAN.md, and do only part a now.
- Commit in logical groups (multi-file push when available). Never commit a half-written file. If you run low on room, finish the current commit cleanly, record what remains in docs/TWEAKS_PROGRESS.md, and tell me to write "ادامه".
- If CI fails, fix it in the same run, at most 2 attempts; then ask me to paste the error.
- Do not commit to dev or main directly. At the end (step T4.1) open ONE Pull Request tweaks-games-ui -> dev; I review and merge. No force-push, no deleting files without telling me, never commit secrets.
- The GitHub tools commit text files only. Prefer solutions that reuse binary assets already in the repo. If a new or changed binary file is needed (for example the new banner), process it (in your sandbox if you have one) or extend tools/prepare-assets, and give me a downloadable ZIP with the repo-relative folder structure; I extract and commit it myself. Code must work with fallbacks until the files exist.
- Change ONLY what the requirements ask. Keep all existing tests and CI green; do not regress earlier work (Light appearance, reduced motion, RTL, smooth scrolling, Latin "Synex" brand, account names, apply-to-any-account, redesign). Use official game assets as supplied (only resize, convert, crop, or overlay a scrim).
- You may not be able to see images or UI: end each UI step with a short "VISUAL CHECK" list (3 to 6 concrete things, plus the exact command: website `dotnet run --project src/Synex.Server`, app `dotnet run --project src/Synex.Client`). Mark unverified assumptions with "VERIFY:".
- docs/TWEAKS_PROGRESS.md stays under ~300 words: step status, short decisions, VERIFY/VISUAL CHECK items, files touched per step.
- EVERY RUN ENDS with a Persian message of at most ~100 words: what was done, how to test, VERIFY/VISUAL CHECK items, next step ID and "برای ادامه بنویسید: ادامه".

## Requirements

T-A (app: game name image on the banner). In the app's "تنظیمات بازی" (current game settings) screen, the game banner shows the game's name as text on top of it. Replace that text with the game-name typography image (the Steam/Ubisoft-style wordmark) that the website already uses on the supported-games cards. Reuse the SAME files from the repo (for example link them from the website's static files into the client project with csproj Include/Link as Resource, so nothing is duplicated); if that is impractical, extend tools/prepare-assets to output them into the client's assets and give me the ZIP. Use the best variant for high DPI, keep the aspect ratio, size it sensibly at all window sizes, keep it legible over the banner (a subtle scrim or shadow only if needed, skipped in Light appearance if costly), and fall back to the plain English game name as text if the image is missing. Both games.

T-B (website: Counter-Strike 2 card framing). In the supported-games section, the CS2 banner has its two characters on the RIGHT side of the image, so they are cropped or off-center in the card. Reposition the image so both characters appear horizontally centered in the card: pan the image toward the left inside the card using a per-card focal point (CSS custom property, e.g. --focus-x/--focus-y) and, if needed, a slight zoom with transform-origin at the characters so no empty or blank area ever appears. Set sensible values per breakpoint (mobile, tablet, desktop), keep hover/parallax effects working without re-shifting the framing, and state in the summary which values to tweak if the framing is slightly off.

T-C (website: game name at the bottom with a black blur). On the supported-games cards (CS2, Rainbow Six Siege, and for consistency the "more games soon" card), place the game-name typography image at the BOTTOM of each card over the banner, on a black blurred backdrop (a full-width bottom band: dark gradient plus backdrop-filter blur, with a solid darker gradient fallback via @supports and for reduced transparency) so the name is clearly legible and visually separated from the artwork, without covering the characters. Responsive, RTL-safe, centered, good contrast, proper alt text.

T-D (app: English game names everywhere). In the Windows app use the English game names (Counter-Strike 2, Rainbow Six Siege) in ALL places instead of Persian names or transliterations: game picker, dashboard, profile library, save dialog, apply flow and results, backups, account screens, settings, notifications, error messages, tooltips, window titles, resources, game definition display names. Keep the rest of the UI Persian. Isolate the Latin names in Persian sentences (LTR runs/bidi isolation) so punctuation renders correctly. Add a small test or CI check that fails if Persian transliterations of the game names appear in client UI resources.

T-E (app: automatic updates without user choice). Updates must install automatically: remove every update prompt or choice (no "update available", install now/later, or restart dialogs). Behavior: (1) at startup, check with a short timeout; if an update exists and nothing is in progress, download it (small non-blocking status), apply it and restart automatically; (2) while running, check periodically (for example every few hours) and download silently in the background, applying on exit so the next launch uses the new version (Velopack wait-exit-then-apply style); (3) never interrupt an apply/restore/backup operation or an open dialog, and never restart the app in the middle of one; (4) the existing minimum-supported-version rule from the server still forces an immediate update with a clear Persian message; (5) failures (offline, server error, bad signature) are silent, logged, retried with backoff, never block startup for more than a few seconds, and fall back to the current version; (6) no admin rights needed; installs via Velopack only (non-installed dev builds do nothing); (7) keep the application settings update section as status only: current version, channel, last check time, state (up to date / downloading / will apply on next launch) and a "check now" button that asks nothing. Abstract the update manager behind an interface and test the scheduling/state logic. Update docs/UPDATING.fa.md accordingly.

T-F (app: apply only needs the game closed). When applying a profile (and when restoring a backup), require ONLY the game itself to be closed. Remove the requirement that Steam, steamwebhelper, Ubisoft Connect, or other launchers be closed: no blocking, no prompts, no UI text, no checks. Make the game-process detection accurate and complete for each game (for example cs2.exe for CS2 and all Rainbow Six Siege executables such as RainbowSix.exe, RainbowSix_BE.exe, RainbowSix_Vulkan.exe; VERIFY names against the game definitions) and keep the existing clear Persian message asking the user to close the game. If the definitions have a "launcher to close" field, stop enforcing it (keep or remove it consistently with the schema loader and tests). Update tests, docs/ADDING-A-GAME.md, docs/TEST-CHECKLIST.md, README, and any Persian help text.

T-G (website: new homepage banner). I will send one new banner image. The first page (home) of the website must show ONLY this banner as its hero artwork: remove the current hero artwork/decorative images and any other banners in the hero area. The game cards in the supported-games section keep their own banners. Process the image into optimized responsive variants (WebP plus JPG fallback, several widths, explicit width/height, preload for the LCP image, proper object-position/focal point per breakpoint), keep headline and CTA legible over it with a subtle scrim, no layout shift, Light/reduced-motion friendly (no heavy continuous animation), and update Open Graph/meta if relevant. If the image is not attached when you reach this step, ask me for it. If "only this banner" could mean something else than the hero area, state your interpretation in the summary and ask before removing anything else.

T-H (app: rounded game icons). In the app, game icons shown inside bordered frames/cards must have rounded corners matching the frame: concentric radius (frame corner radius minus border thickness and padding). Implement one reusable control/style (for example a GameIcon with a rounded-rectangle Clip, cheap and not OpacityMask with VisualBrush) and use it everywhere game icons appear (game picker, dashboard, profile library, apply flow, headers, backups). Crisp at high DPI and identical in Light appearance.

## Step plan

T0.1 | Create branch tweaks-games-ui from dev; commit docs/TWEAKS_PLAN.md (sections 2-4) and docs/TWEAKS_PROGRESS.md; read-only investigation noting in the progress file (short): where the website cards and hero banners/name images live, the app's game-settings banner, game icon frames, all places with Persian game names, the update code and settings screen, and the apply-flow process checks; no code changes
T1.1 | Website cards: T-B and T-C
T1.2 | Website hero: T-G (ask for the banner if missing; give me the ZIP of processed images)
T2.1 | App: T-D English game names everywhere plus the transliteration check
T2.2 | App: T-A name image on the game-settings banner, and T-H rounded game icons
T3.1a | App: T-F only the game must be closed (definitions, client, tests)
T3.1b | T-F docs (ADDING-A-GAME, TEST-CHECKLIST), code comments, website help text (Index, Download, Tutorial)
T3.2a | App: T-E logic in Synex.Core (IUpdateClient, ActivityTracker, AutoUpdater) with tests
T3.2b1 | T-E Velopack client, DI, busy tracking
T3.2b2 | T-E startup/timer/exit, minimum version, status section
T3.2c | T-E status-only settings section, remove banner/prompts, docs/UPDATING.fa.md
T4.1 | Final QA: manual checklist for all items in docs/TEST-CHECKLIST.md, update README/docs as needed, open the PR tweaks-games-ui -> dev
