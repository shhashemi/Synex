# Synex — Changes plan

> Branch note (R0.1): the work branch is `changes-v3`, created from `main`.
> An earlier `changes-v2` branch exists and is ignored on the user's request.
> Read every "changes-v2" below as `changes-v3`.
>
> Asset decision (R0.1): the user asked for the dark "Counter Strike" lettering
> in `CS2Text.png` to be white. Recolor only the dark letters; the orange "2"
> stays as supplied. This is the one approved exception to "never alter logos".

# 2. WORKING RULES

LIMIT DISCIPLINE (most important):
- Do exactly ONE step per run, then STOP, even if there is room left. Continue to more steps only if I explicitly say so (e.g. "continue 2 steps").
- Context diet: read only this file's rules and the current step's line, docs/CHANGES_PROGRESS.md, and only the files the step touches. Never read the whole repo or print the file tree repeatedly. Avoid web searches unless a step needs one.
- Output diet: never paste code into the chat; commit it. Keep replies short.
- Step size cap: at most ~8 files and ~600 lines changed. If a step would exceed that, split it into a/b first, record the split in docs/CHANGES_PLAN.md, and do only part a now.
- Commit in logical groups (multi-file push when available). Never commit a half-written file. If you run low on room, finish the current commit cleanly, record what remains in docs/CHANGES_PROGRESS.md, and tell me to write "ادامه".
- If CI fails, fix it in the same run, at most 2 attempts; then ask me to paste the error.
REPO AND SAFETY:
- Work on branch "changes-v2" (create it from main in step R0.1) and commit steps directly to it. At the end of each phase open ONE Pull Request changes-v2 -> main; I review and merge.
- Do not delete or force-overwrite files without telling me. No force-push. Never commit secrets.
- The GitHub tools commit text files only. Binary assets (images, icons) reach the repo like this: you process them (in your sandbox if you have one) and give me a downloadable ZIP whose folder structure matches the repo, and I extract it into the repo root and commit it myself. Code must work with fallbacks until the files exist.
- Change ONLY what the requirements below ask for. Keep all existing tests and CI green; update or add tests for changed logic. Light appearance (lightweight effects) and reduced-motion behavior must keep working everywhere you touch.
- Mark unverified assumptions with "VERIFY:" in code and list them in docs/CHANGES_PROGRESS.md.
VISUAL CHECK: if you cannot render UI, end each UI step with a short "VISUAL CHECK" list (3 to 6 concrete things to look at, plus the exact command) so I can test and send screenshots only when something looks wrong.
docs/CHANGES_PROGRESS.md stays under ~400 words: step status, short decisions, VERIFY and VISUAL CHECK items, files touched per finished step.
EVERY RUN ENDS with a Persian message of at most ~120 words: (1) what was done (+ PR link if a phase closed), (2) how to preview/test (exact command), (3) VERIFY and VISUAL CHECK items, (4) next step ID and "برای ادامه بنویسید: ادامه".

# 3. REQUIREMENTS

ASSETS ZIP. The attached ZIP contains my image files (app/site icon, CS2 and Rainbow Six Siege game icons, banners, and game-name images). I describe where each is used in the file names and/or a note inside the ZIP. Open it (if you cannot, tell me and I will put the files in the repo under assets-src/), inspect every file once, and write a manifest in docs/ASSETS.md mapping each file to its usage. If a file's purpose is unclear, ask me before guessing. Use my official assets as supplied: only resize, convert format, crop transparent/black margins, or overlay a dark scrim; never redraw or alter logos or banners.

R1 Icon. Use the icon from the ZIP, for both website and Windows app, replacing the current one. The source image has a black margin around the rounded-square icon: remove it (crop to the icon's bounds, and make everything outside the rounded square transparent with smooth antialiased edges). Careful: the icon's own interior has near-black regions that touch the black margin, so do NOT blindly flood-fill or color-key. Detect the bounds (for example from the red edge glow) and apply a rounded-rectangle alpha mask measured from the shape, then check the result visually at large and small sizes on both light and dark backgrounds. If you cannot get a clean result, tell me instead of shipping a bad one. Use it for: exe/window/taskbar icon, Velopack installer/package icon, website favicon (ico, 32px, 180px apple-touch), header logo, Open Graph image (1200x630: icon and "Synex" on a dark background), admin panel, README. Also align the design tokens (website CSS and WPF resources) with the logo: vivid pure red on near-black surfaces, with the black-to-red gradient glow as a recurring motif.

R2 Game visuals.
- Windows app: show each game's icon (from the ZIP) next to the game name everywhere games appear (game picker, profile library, apply flow, headers), at sensible sizes (e.g. 24/32 px), with a generic bundled vector glyph as fallback.
- Website, supported-games section: a card per game (Counter-Strike 2, Rainbow Six Siege), plus a "more games soon" card with original abstract vector art. Each game card: the game's banner as the card background (as a real <img>/<picture>, object-fit cover, responsive srcset, WebP with JPG fallback, explicit width/height, lazy loading), and the game's name image on top with a slightly dark semi-transparent backdrop/gradient scrim so the name is clearly readable (check contrast). Accent colors/hover glow derived from each banner. Hover micro-interactions (subtle tilt/parallax/glow, CSS plus minimal JS), responsive and RTL-correct, prefers-reduced-motion fallbacks, Persian alt texts. Add a footer line stating that Synex is not affiliated with Valve or Ubisoft and that game names and trademarks belong to their owners.

R3 Website home page copy. Rewrite the landing page text. (a) Synex is a settings manager for games in general, NOT just for two games; currently it supports Counter-Strike 2 and Rainbow Six Siege, and more games are coming. Especially at the very top of the home page (hero, headline, sub-headline, buttons, first section) remove any wording that says or implies the product only works for those two games; mention current support in a separate, secondary place. (b) Tone: friendly colloquial spoken Persian (محاوره‌ای): short natural sentences, no stiff bookish or translated-sounding phrasing, informal but never rude, no slang that dates quickly, still clear; keep one consistent voice. (c) Update page title, meta description, and Open Graph text to match. After the copy step, show me the new hero headline and sub-headline in the chat for review.

R4 Remove Free/Pro. Remove the plan concept completely from the product: server plan/entitlement logic and plan-based limits, Pro-related endpoints and admin pages, client Free/Pro UI and upgrade prompts, the website's Free vs Pro section and any pricing text. Ads are shown for ALL accounts (the ad API and client slot no longer depend on a plan). Keep sensible plan-independent anti-abuse limits (upload size, profiles per account at a generous cap) without upgrade prompts. Update privacy policy and terms to say ads are shown to everyone. Update docs/SPEC.md and other docs. Do NOT drop database tables/columns in this work: stop using them, list them in docs/CHANGES_PROGRESS.md as an optional cleanup migration, and I will decide.

R5 Brand name. Write the brand as Latin "Synex" everywhere the user sees it, in both website and app (window title, headers, texts, resources, meta tags, emails, installer/package title, admin panel, README). Replace any Persian transliteration. Handle bidirectional text correctly: inside Persian sentences isolate the Latin brand (HTML <bdi>/lang="en" or dir="ltr" spans; in WPF proper LTR runs/isolation) so punctuation and spacing render correctly. Add a small test or CI check that fails if the Persian transliteration of the brand appears in UI resources/templates.

R6 Account names. In the app, wherever an account is shown (account pickers, apply target selection, profile origin, backups), show the ACCOUNT NAME as the main text, and below it the account ID in a smaller, dimmer style. If the name is unknown, show the ID alone.
- Rainbow Six: each account's settings folder is named with the Ubisoft user ID. Resolve the name using https://osint.ly/tools/ubisoft. First study how that tool works (fetch the page if you can; otherwise ask me to paste the Network request/response from my browser's dev tools). If it needs a captcha, login, API key, or forbids automated access, do NOT bypass anything; tell me and propose alternatives. Choose between client-direct lookups and a server-side caching proxy, justify the choice in one short paragraph (considering blocking, load, and privacy), and implement it.
- Counter-Strike 2: the userdata folder name is the Steam account ID (32-bit). SteamID64 = accountID + 76561197960265728 (use 64-bit arithmetic). Resolve the name in this order: (1) local Steam files first (e.g. config\loginusers.vdf persona name; VERIFY the format), (2) fallback to the public profile page https://steamcommunity.com/profiles/<SteamID64> (parse the persona name using the most robust method, e.g. the ?xml=1 variant or page markup; VERIFY).
- For all online lookups: an opt-in consent prompt in Persian before sending IDs to any third party, a settings toggle, cache with TTL (negative results cached shorter), timeouts, retry with backoff, rate limiting, never block the UI, graceful fallback to the ID, an option to clear the cache, and a user-editable local nickname per account. Update the privacy policy page accordingly.

R7 Apply to any account. When applying a profile, the user can choose ANY detected account of that game as the target (not only the account it came from), optionally several accounts at once. Show a confirmation listing the target accounts with names and IDs, make a separate backup per target, and show per-account results. Handle account-bound values (if any) when moving a profile between accounts, targets whose files do not exist yet (clear message; create only when safe), and machine-specific files. Restore works per account. Add tests for the core logic.

R8 Window caption buttons. In the Persian RTL app the minimize/maximize/close buttons currently appear on the LEFT. They must be on the top-RIGHT like standard Windows, while the app content stays RTL. Keep window chrome LTR (app icon and "Synex" title on the left) and content RTL. Preserve drag, double-click maximize, resize borders, Alt+Space system menu, and keyboard shortcuts; keep Windows 11 snap layouts on the maximize button if feasible; if not, say so. Works in both normal and Light appearance.

R9 Smooth scrolling in the app. Normal appearance: all scrolling (mouse wheel, precision touchpad, keyboard PageUp/PageDown/arrows, scrollbar track clicks) feels smooth: pixel-based scrolling (keep virtualization, e.g. VirtualizingPanel.ScrollUnit=Pixel), and an eased, interruptible wheel-scroll animation implemented as a reusable attached behavior applied through the shared ScrollViewer/ListBox/ItemsControl styles. Details: precision touchpad input passes through without double-smoothing; scrollbar thumb dragging is direct with no lag; nested scroll areas hand the wheel to the parent at the ends; no timers or per-frame work when idle; stays smooth on large lists (settings viewer, profile library, diff preview). Light appearance (and Windows reduced-motion): NO smoothing: normal stepped, jumpy wheel scrolling with no animation, using the cheapest path. Toggling Light appearance applies immediately without restarting the app.

R10 Account click goes straight to settings. On the app's main screen (game and account picker), clicking an account automatically opens the "تنظیمات بازی" (current game settings) section with that game and account selected. Show a short loading state while settings are read, a clear message if the files are missing or unreadable, keep the back path and sidebar state consistent, avoid double navigation on repeated clicks, and keep it keyboard accessible (Enter on a focused account).

# 4. STEP PLAN (format: ID | goal)

Phase 0 - Setup
R0.1 | Check main is up to date with finished work; create branch changes-v2; commit docs/CHANGES_PLAN.md (sections 2-4) and docs/CHANGES_PROGRESS.md; open the assets ZIP, write the manifest and target paths in docs/ASSETS.md; ask about unclear files; no code changes
Phase 1 - Assets and brand
R1.1 | Asset pipeline: a repeatable preparation tool in tools/prepare-assets (script or small .NET console; permissive licenses only, e.g. SkiaSharp/MIT or ImageMagick with documented install) that produces: icon PNGs (1024/512/256/180/32/16) with the black margin removed, favicon.ico, multi-size app synex.ico, OG image, game icons (16/24/32/48/64), banners (WebP + JPG at ~480/960/1600 px wide, kept small), trimmed game-name images (1x/2x). Run it yourself if you have a sandbox and give me synex-assets-ready.zip with the final repo-relative folder structure; otherwise tell me how to run it. Commit the tool and docs
R1.2a | R1: wire the icon into app (exe/window/taskbar/installer) and website (favicon, header, OG, admin, README) with fallbacks
R1.2b | R1: align design tokens (website CSS, hero art, WPF resources, docs/DESIGN.md) with the logo
R1.3a | R5: Latin "Synex" in website and admin pages, isolated with <bdi>
R1.3b | R5: Latin "Synex" in server emails, sign-in page, app and installer (bidi helper) and the transliteration test
Phase 2 - Window and scrolling
R2.1 | R8: caption buttons on the right with LTR chrome and RTL content
R2.2 | R9: smooth-scroll attached behavior (eased wheel animation, pixel scrolling, touchpad pass-through, nested handling), Light/reduced-motion switch, tests where possible
R2.3 | R9: apply it across all scroll areas through shared styles, verify large-list performance and idle CPU, live toggle of Light appearance
Phase 3 - Remove Free/Pro
R3.1 | R4 server: remove plan/entitlement logic, plan-based limits, Pro endpoints and admin plan pages; ads for all; tests
R3.2 | R4 client: remove Free/Pro UI, upgrade prompts, plan messages; ad slot always shown; tests
R3.3 | R4 website/docs: remove Free vs Pro section and pricing text; update privacy/terms and docs/SPEC.md; list optional DB cleanup
Phase 4 - Website content
R4.1 | R3: landing page copy rewrite (+ meta/OG), show me the hero lines
R4.2 | R2 website: supported-games cards (CS2, R6 with banners and name images, more soon), hover micro-interactions, non-affiliation footer
Phase 5 - App game visuals
R5.1 | R2 app: game icons from the ZIP next to games across the app, with vector fallback
Phase 6 - Accounts
R6.1 | R6: account identity model (ID, display name, secondary ID), SteamID64 conversion, UI showing name over dimmer ID everywhere, tests
R6.2 | R10: clicking an account on the main screen opens "تنظیمات بازی" for that game and account (loading and error states, keyboard)
R6.3 | R6: Steam name resolution (local first, online fallback), cache, tests with sample data
R6.4 | R6: Ubisoft name resolution (study osint.ly, then implement per the rules), cache, tests
R6.5 | R6: consent prompt, settings toggle, clear cache, local nickname editing, privacy policy update
Phase 7 - Apply to any account
R7.1 | R7 core: apply to a chosen target account (multi-target), per-target backup/restore, missing-file and account-bound-value handling, tests
R7.2 | R7 UI: target account picker, confirmation, per-account results, restore per account
Phase 8 - Finish
R8.1 | Docs and QA: update SPEC/DESIGN/ASSETS/privacy docs, a manual QA checklist covering all changes (R1 to R10), release notes, bump the app version for an update release, final PR
