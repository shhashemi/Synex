# Changes v2 — progress

Base: `changes-v2` branched from `dev` (repo has no `main`; see note in
docs/CHANGES_PLAN.md). Phase PRs target `dev`.

## Status
- R0.1: done. Branch, plan/progress docs, ZIP inspected, manifest in
  docs/ASSETS.md.
- R1.1: done. `tools/prepare-assets/prepare_assets.py` built and run
  against the real source ZIP; `synex-assets-ready.zip` (39 files,
  repo-relative paths) sent to the user to extract and commit.
- R1.2: done. Icon/token wiring that doesn't depend on the new binaries
  landing first (existing `synex.ico`/`favicon.ico`/`synex-32/192/512.png`
  paths were already correct from before changes-v2, so they're untouched):
  WPF window/taskbar icon (`MainWindow.xaml` `Icon=`, wired as a csproj
  `Resource` so the pack URI resolves), OG/Twitter image pointed at the new
  `img/og-image.png` (404s gracefully until that binary lands), README
  header icon, and a new `--gradient-brand-glow` / `Brush.BrandGlow` token
  pair (black-core/red-edge, matching the logo) added alongside — not
  replacing — the existing flat accent gradient, for R4/R5 to use.
- R1.3: done. Latin "Synex" everywhere users see it: website/admin
  pages and layout titles/meta (`<bdi lang="en">Synex</bdi>` inside
  Persian text), app strings (`Brand.Name` for AppTitle; `Brand.InText`
  = LTR embedding U+202A…U+202C inside Persian sentences, for WPF),
  Google sign-in reply page, sign-in email, Velopack `--packTitle`.
  New `src/Synex.Shared/Brand.cs` and guard test
  `tests/Synex.Tests/BrandNameTests.cs` (fails if the Persian
  transliteration returns in src/scripts/data). Build + tests pass.
  Phase 1 done; PR changes-v2 -> dev still to open. Next: R2.1.
- R2.1: done. Removed the Window-wide RTL setter from App.xaml and
  App.xaml.cs comment; RTL now starts on each window's content root
  (MainWindow Grid, SaveProfileDialog StackPanel). Keeps the native
  title bar LTR (icon + title left, caption buttons right, snap layouts,
  drag/resize/Alt+Space untouched). Tooltips, MessageBoxes (RtlReading)
  and controls keep their own RTL. New test
  tests/Synex.Tests/WindowFlowDirectionTests.cs asserts every window
  has no Window FlowDirection and its content is RightToLeft, and the
  shared Window style has no FlowDirection setter. Build + 319 tests
  pass. Next: R3.1 (R4 server Free/Pro removal).
- R3.1: done. Removed `Server/Plans/Entitlements.cs` (+ `GET /api/entitlements`),
  the `plan` JWT claim, `Admin/Plans` page + nav link, Pro-users stat,
  the per-user plan form in Admin/Users, and `SetUserPlanAsync`/
  `SetPlanLimitsAsync`. Ads are unconditional: `AdsService.ListAsync()`
  no longer takes a user and `GET /api/ads` ignores tokens. Profile cap
  is now fixed `ProfilesService.MaxProfilesPerAccount = 100` (anti-abuse,
  no upgrade prompt). Client `AdFeed` no longer calls entitlements, so
  the client keeps compiling before R3.2. DB `Plans` table and
  `Users.PlanId/PlanExpiresAtUtc` columns are left in place (unused by
  server logic) — see optional cleanup below. Build + 312 tests pass.
  Next: R3.2 (client Free/Pro removal).
- R3.2a: done (not compiled or tested: no NuGet access). Removed plan
  text, upgrade card, account limit and their strings; new
  NoPlanUiTests. Next: R3.2b (split: over ~8 files).
- R3.2b: done (not compiled or tested). Deleted PlanService,
  AccountSlots (+ tests) and PlanContracts. Old `account-slots.json`
  files on users' PCs are left alone. Next: R3.3.
- R3.3: done (not compiled or tested). Removed the website Free/Pro
  section and styles; privacy/terms say ads are shown to everyone;
  SPEC updated; website guard test. Phase 3 done; PR changes-v2 -> dev
  to open. Next: R4.1.

- R4.1: done (not compiled or tested: no dotnet here). Landing copy in
  colloquial Persian (singular "to" voice), game-neutral hero and meta;
  the two games are named only in the supported-games section. Other
  pages keep the old tone. Next: R4.2.
- R4.2: done (not compiled or tested). Supported-games cards (CS2, R6,
  "more soon") with art rendered only if the files exist; tilt and glow.
  The non-affiliation footer was already in the layout. Phase 4 done; PR
  changes-v2 -> dev: #4; CI (Linux + Windows client) passed on it,
  covering the earlier "not compiled" steps R3.2a-R4.2. Next: R5.1.
- R5.1a: done (split from R5.1). `Themes/GameIcon` shows the game icon
  (vector fallback) in the game picker and profile library. Next: R5.1b.
- R5.1b: done. Icons in the current settings, apply and backups views.
  Phase 5 done (same PR #4). Next: R6.1.
- R6.1a: done (split from R6.1). `Core/Accounts/AccountIdentity` + tests;
  used by the game picker. No names yet (R6.2/R6.3). Next: R6.1b.
- R6.1b: done. Apply target and backup rows show the name with a dimmer
  ID under it (ID alone until R6.2/R6.3). Next: R6.2.
- R6.2a: done (split from R6.2). `Core/Accounts/SteamAccountNames` reads
  local persona names; shown in picker, apply target and backups. Next: R6.2b.
- R6.2b: done. `SteamProfileNames` (consent gate, timeout, retry, spacing)
  and `AccountNameCache` (7 days found, 1 day missing) + tests. Not wired
  into the app until R6.4, so nothing is sent yet. Next: R6.3.
- R6.3: studied, not implemented; waiting for the user's decision.
  osint.ly has no captcha, but its documented programmatic access is
  `api.osint.ly` with an API key and paid credits; scripting the free web
  form would bypass that. Options: (A) official API behind a server proxy,
  (B) local nicknames only (R6.4), (C) B plus a button that opens the
  lookup page for the user. Recommended: C.
- R6.3: r6.tracker.network also ruled out: Tracker Network's terms forbid
  scraping and it offers no R6 API. Option C could open its profile page
  (`/r6siege/profile/ubi/<id>/overview`) in the user's browser.
- R6.3: decided (user said continue): no automatic R6 name lookup; a button
  opens the tracker.network page and the user saves a nickname.
- R6.4a: done (split from R6.4). Local nicknames, edited and shown in the
  game picker. Next: R6.4b.
- R6.4b: done. Nicknames also in the apply target and backups. Next: R6.4c.
- R6.4c1: done (split from R6.4c). R6 rows have a button that, after a
  one-time consent, opens the tracker.network profile. Next: R6.4c2.
- R6.4c2: done (not compiled or tested: no dotnet here). Settings page has
  a new "حریم خصوصی" card with a toggle for the R6 lookup consent: turning
  it on sets the same `AccountLookupAllowed` flag the one-time prompt uses
  (so "دیدن نام" won't ask again), turning it off withdraws it (so the next
  click re-asks). No extra confirm on the toggle itself — flipping it is
  the explicit choice. Next: R6.4d.
- R6.4d: done (not compiled or tested). `SteamProfileNames`/`AccountNameCache`
  registered in DI (consent read live via a blocking `LoadAsync()`, always
  off the UI thread — see comment at the registration). `HomePageViewModel`
  fills in CS2 names the local Steam files didn't know, one account at a
  time in the background, only patching a row if the user hasn't switched
  games meanwhile; nickname still wins over it (`AccountNicknames.Identify`
  unchanged). Settings' Privacy card gets a "پاک کردن نام‌های ذخیره‌شده"
  button (`AccountNameCache.Clear()`); moved the page's single status line
  to the bottom of Settings so one `Message` property serves every card
  (was duplicated under the Paths card only). Next: R7.1.
- R7.1: done. `ApplyFlow.RunMany` (separate backup per account, one
  failure does not stop the rest), `TargetNotReady`/`MissingFiles` (files
  are never created), private settings never written, backup folder names
  no longer collide. Core apply tests pass locally (.NET 8); WPF client and
  full suite not built. Next: R7.2.
- R7.2: done (not compiled or tested). Preview screen can tick more
  accounts; confirmation lists names and IDs; per-account results. Restore
  is already per account (one backup each). Next: R8.1.
- R8.1a: done (split from R8.1). Docs updated. The lookup consent prompt,
  toggle and privacy page named only Ubisoft, but the same consent also
  sends Steam IDs; all three now say so. R7 passed CI (Linux + Windows).
  Next: R8.1b.
- R8.1b: done. QA checklist, release notes, version 0.2.0, R4.2 banner
  bug fixed. Final PR is #4. No steps left in the plan.
- R9 (smooth scrolling): ported from changes-v3 (4f94c04, 8514eba) onto dev
  (not compiled or tested). VERIFY: CI; large lists stay smooth with idle CPU
  ~0; touchpad detection on a real touchpad. VISUAL CHECK (`dotnet run
  --project src/Synex.Client`): wheel, PageUp/Down, track click, thumb drag,
  nested list hand-off, Light appearance toggled live.

## Decisions
- PR target is `dev`, not `main` (no `main` branch exists; confirmed).
- ZIP had no notes file; all 7 filenames were unambiguous — nothing to
  ask about. `docs/ASSETS.md` already existed; appended rather than
  overwrote.
- R1.1 uses Python + Pillow (HPND, permissive), not SkiaSharp/
  ImageMagick: no `dotnet` toolchain in this sandbox to build/run a C#
  tool, and the plan says to run and visually verify rather than ship
  something untested. Reasoning is in `tools/prepare-assets/README.md`.
- Icon mask: bounding box found by scanning inward from the 4 edge
  midpoints to the first non-black pixel (not a flood fill, so it can't
  leak through the shape's own near-black interior); corner radius
  measured the same way near a corner. Verified visually at 16px/512px
  on light/dark backgrounds (shown in chat) — clean, no leaking/clipping.
- R6 game icon (non-square shield) is centered on a transparent square
  canvas per size, not stretched.
- Game-name wordmarks: source PNG = sharp `@2x`; `1x` is a half-size
  downscale (no higher-res source exists).
- R3.1 optional DB cleanup (do NOT drop yet; awaiting user decision):
  drop table `Plans`, columns `Users.PlanId` (+ FK) and
  `Users.PlanExpiresAtUtc`. Server code no longer reads them; they stay
  only so existing Postgres/SQLite databases keep working.
- R6 "profile origin": profiles do not store their source account, and they
  can be uploaded and shared, so no account ID is added to them.

## VERIFY
- CS2Banner.png / R6Banner.png are official game key art (Valve/
  Ubisoft), not Synex IP; R3's "not affiliated" footer must ship
  together with the cards that use them (R4.2).
- R1.2: `img/og-image.png` doesn't exist yet (still pending the user's
  `synex-assets-ready.zip` extract/commit) — OG/Twitter preview 404s
  until then; not a code bug.
- R1.3: VERIFY the sign-in email OTP now carries invisible bidi
  embedding characters around "Synex" in subject and body — some mail
  clients show them as a small box; see the subject/body in a real
  mailbox before release. VERIFY Velopack update from an old
  Persian-titled install does not duplicate the Start-menu shortcut.
- R3.1: VERIFY on a real Postgres DB that existing rows still load (model
  keeps `Plan`/`PlanId` mapping) and that `GET /api/ads` returns ads to
  signed-in users; `GET /api/entitlements` should now 404 (old clients
  degrade to "no plan", which R3.2 removes entirely).
- R2.1: VERIFY on a real Windows machine (CI runs on Linux and cannot
  show chrome): caption buttons top-right, title left, content RTL,
  Light appearance, snap layouts on maximize, Alt+Space menu.
- R3.2a: VERIFY build and tests (Windows client included).
- R3.3: VERIFY CI; review the new privacy/terms wording.

- R4.1: VERIFY build/tests; review the hero headline and sub-headline.

- R4.2: VERIFY build; accent colors (CS2 amber, R6 steel blue) were picked
  without the banners; `img/games/*` is not committed yet.
- R5.1a: VERIFY icons are crisp at 125-200% scaling.
- R4.2 BUG (not fixed yet): `Index.cshtml` asks for `*-banner-1600.*`, but
  R6 ships `-1248`, so some screens would get a missing R6 banner.
- R6.2a: VERIFY the `config/loginusers.vdf` layout on a real Steam install.
- R6.2b: VERIFY the `?xml=1` answers against the live site (not fetched
  here) and that Steam terms allow this use.
- R6.4a: VERIFY the extra button in the account row on a real Windows
  machine (click does not break selection).
- R6.4c1: VERIFY the profile address opens the right player on a real
  account, and that R6 folder names are Ubisoft IDs in GUID form (else the
  button stays hidden).
- R6.4c2: VERIFY on a real Windows machine: the toggle's start state
  matches what the one-time prompt saved; turning it off then clicking
  "دیدن نام" asks for consent again instead of opening right away.
- R6.4d: VERIFY on a real Windows machine with the R6.2b `?xml=1` lookup
  against the live site: a CS2 account that never signed in on this PC,
  with consent on, gets its Steam name filled in a moment after the
  picker loads, without freezing the UI; "پاک کردن نام‌های ذخیره‌شده"
  then that same account falls back to the id until the next lookup.
- R7.1: VERIFY CI. Machine-specific settings are left to the user's
  selection (all target accounts are on the same PC).
- R7.2: VERIFY build (Windows client).
- R8.1a: VERIFY the new consent and privacy wording.
- R8.1b: run docs/QA_CHANGES_V2.md before merging and releasing.

## VISUAL CHECK
- R4.2 (`dotnet run --project src/Synex.Server`, open `/`): names readable
  over banners; crop looks right; three cards line up on desktop and stack
  on mobile; hover tilt/glow; no tilt with reduced motion.
- R4.1 (`dotnet run --project src/Synex.Server`, open `/`): headline fits
  on mobile; "Synex" and punctuation order correct; hero names no game;
  games section shows the "more soon" line.
- R3.2a: Account page signed in shows only status and sign-out; any
  number of game accounts can be selected; ads still show.
- R1.1 (already checked, screenshots in chat): masked icon at 16/512px
  on light+dark; OG image; CS2/R6 game icons; an R6 banner+scrim+
  wordmark mock-up (pipeline sanity check only — real card CSS is R4.2).
- When you extract `synex-assets-ready.zip`: open `favicon.ico` and
  `synex.ico` in an icon viewer for all embedded sizes, and glance at
  `img/games/*-banner-960.jpg` for JPG re-encode artifacts.
- R2.1 (run `dotnet run --project src/Synex.Client`): (1) caption
  buttons top-right, app icon + "Synex" title left; (2) sidebar still
  on the right and RTL, main content RTL; (3) drag, double-click
  maximize, resize borders, Alt+Space, Win+arrow all work; (4) snap
  layouts panel on hover over maximize; (5) Light appearance toggles
  and chrome stays unchanged; (6) Save-profile dialog is RTL with LTR
  caption buttons.
- R5.1a (run `dotnet run --project src/Synex.Client`): both games show their
  own icon in the picker; saved profiles show their game icon; icons are not
  mirrored; Light appearance looks fine.
- R5.1b (same command): game icon beside the current settings title and the
  apply target line, and on each backup row; no icon on current settings
  before an account is chosen.
- R6.1a (same command): account rows still show the ID alone with status
  under it; no empty gap between them.
- R6.1b (same command): apply target line and backup rows look as before
  (ID only), with no extra empty line.
- R6.2a (same command): CS2 accounts that signed in on this PC show the Steam
  name over the folder ID; others show the ID alone.
- R6.4a (same command): the nickname button on each account row opens the
  dialog; the name shows over the ID; an empty name removes it; the row stays
  selected; rows fit at the minimum window width.
- R6.4b (same command): after naming an account, the apply target and its
  backups show that name over the ID.
- R6.4c1 (same command; `/privacy` on the server): R6 accounts show the
  button, CS2 accounts do not; "No" opens nothing; "Yes" opens the profile
  and is not asked again.
- R6.4c2 (same command, Settings page): a new "حریم خصوصی" card with one
  toggle; off by default on a fresh profile; turning it on then opening
  "دیدن نام" on an R6 account does not ask again; turning it back off and
  clicking "دیدن نام" asks again.
- R6.4d (same command): with consent on, a CS2 account not signed in
  locally shows its id first, then the Steam name a moment later without
  any freeze; the "پاک کردن نام‌های ذخیره‌شده" button and its confirmation
  message sit under the privacy toggle, and the page's single status line
  (paths saved, cache cleared, etc.) now shows at the bottom of the whole
  page instead of only under the Paths card.
- R7.2 (`dotnet run --project src/Synex.Client`, preview screen): other
  accounts are listed with checkboxes; confirmation shows names and IDs;
  one result and one backup per account.
- R8.1a (app Settings and the "دیدن نام" prompt; `/privacy` on the
  server): longer text wraps and is not cut off.

## Files touched
- R0.1: docs/CHANGES_PLAN.md (new), docs/CHANGES_PROGRESS.md (new),
  docs/ASSETS.md (appended).
- R1.1: tools/prepare-assets/{prepare_assets.py,requirements.txt,
  README.md} (new). No app/website code changed yet (R1.2/R1.3).
- R1.2: src/Synex.Client/MainWindow.xaml, Synex.Client.csproj,
  Themes/Colors.xaml; src/Synex.Server/Pages/Shared/_SiteLayout.cshtml,
  wwwroot/css/tokens.css; README.md.
- R1.3: src/Synex.Shared/Brand.cs (new), tests/Synex.Tests/BrandNameTests.cs
  (new); src/Synex.Server/Pages/{Index,Download,Terms,Tutorial}.cshtml,
  Pages/Shared/{_SiteLayout,_AdminLayout}.cshtml; Synex.Client/Localization/
  PersianLocalizationService.cs; Synex.Core/Online/GoogleSignInFlow.cs;
  Synex.Server/Auth/OtpService.cs; scripts/build-release.ps1.
- R2.1: src/Synex.Client/{App.xaml,App.xaml.cs,MainWindow.xaml},
  Views/SaveProfileDialog.xaml; tests/Synex.Tests/WindowFlowDirectionTests.cs (new).
- R3.1: src/Synex.Server/{Program.cs,Ads/AdsApi.cs,Ads/AdsService.cs,
  Auth/TokenService.cs,Admin/AdminData.cs,Pages/Admin/Index.cshtml(.cs),
  Pages/Admin/Users.cshtml(.cs),Pages/Shared/_AdminLayout.cshtml,
  Profiles/ProfilesApi.cs,Profiles/ProfilesService.cs,
  Profiles/ShareCodeApi.cs,Profiles/ShareCodeService.cs}; removed
  Server/Plans/Entitlements.cs, Pages/Admin/Plans.cshtml(.cs);
  src/Synex.Core/Online/AdFeed.cs; tests/Synex.Tests/Online/AdFeedTests.cs,
  Server/{AdminDataTests,AdsServiceTests,ProfilesServiceTests,
  ShareCodeServiceTests}.cs; removed Server/EntitlementsTests.cs.
- R3.2a: Synex.Client/{ViewModels/{Home,Account}PageViewModel.cs,
  Views/AccountView.xaml, Localization/PersianLocalizationService.cs,
  Services/ServiceCollectionExtensions.cs}; tests/Synex.Tests/NoPlanUiTests.cs.
- R3.2b: removed Core/Online/{PlanService,AccountSlots}.cs,
  Shared/Plans/PlanContracts.cs, tests/.../AccountSlotsTests.cs; comment
  in Core/Profiles/ProfileShareService.cs.
- R3.3: Server/Pages/{Index,Privacy,Terms}.cshtml, wwwroot/css/landing.css,
  docs/SPEC.md, tests/Synex.Tests/NoPlanUiTests.cs.
- R4.1: Server/Pages/Index.cshtml, Pages/Shared/_SiteLayout.cshtml.
- R4.2: Server/Pages/Index.cshtml, wwwroot/css/landing.css, js/motion.js.
- R5.1a: Synex.Client/{Themes/GameIcon.cs (new), Synex.Client.csproj,
  Views/GamePickerView.xaml, Views/ProfileLibraryView.xaml};
  tests/Synex.Tests/GameIconTests.cs (new); docs/CHANGES_PLAN.md.
- R5.1b: Synex.Client/{Views/{Apply,CurrentSettings,Backups}View.xaml,
  ViewModels/{Apply,CurrentSettings}PageViewModel.cs}; GameIconTests.cs.
- R6.1a: Synex.Core/Accounts/AccountIdentity.cs, AccountIdentityTests.cs
  (new); Synex.Client/{ViewModels/HomePageViewModel.cs,Views/GamePickerView.xaml}.
- R6.1b: Synex.Client/{Views/{Apply,Backups}View.xaml,
  ViewModels/{Apply,Backups}PageViewModel.cs}.
- R6.2a: Synex.Core/Accounts/{SteamAccountNames (new),AccountIdentity}.cs;
  Synex.Client/{Services/ServiceCollectionExtensions.cs,ViewModels/{Home,Apply,
  Backups}PageViewModel.cs}; SteamAccountNamesTests.cs (new).
- R6.2b: Synex.Core/Accounts/{AccountNameCache,SteamProfileNames}.cs,
  SteamProfileNamesTests.cs (new).
- R6.4a: Core/Accounts/AccountNicknames.cs, AccountNicknamesTests.cs (new);
  Client/{Services/{ServiceCollectionExtensions,IProfileNameDialog}.cs,
  ViewModels/{HomePage,SaveProfile}ViewModel.cs, Views/GamePickerView.xaml,
  Localization/PersianLocalizationService.cs}.
- R6.4b: Core/Accounts/AccountNicknames.cs, AccountNicknamesTests.cs;
  Client/ViewModels/{Home,Apply,Backups}PageViewModel.cs.
- R6.4c1: Core/Accounts/AccountLookupPage.cs, AccountLookupPageTests.cs
  (new); Client/{Services/IUserSettingsStore.cs,ViewModels/HomePageViewModel.cs,
  Views/GamePickerView.xaml,Localization/PersianLocalizationService.cs};
  Server/Pages/Privacy.cshtml.
- R6.4c2: Client/{ViewModels/SettingsPageViewModel.cs,Views/SettingsView.xaml,
  Localization/PersianLocalizationService.cs}.
- R6.4d: Client/{Services/ServiceCollectionExtensions.cs,
  ViewModels/{HomePage,SettingsPage}ViewModel.cs,Views/SettingsView.xaml,
  Localization/PersianLocalizationService.cs}.
- R7.1: Core/Settings/Apply/{ApplyFlow,ApplyExecutor,InMemoryFileSystem}.cs,
  ApplyFlowTests.cs; Client/{ViewModels/ApplyRunViewModel.cs,
  Localization/PersianLocalizationService.cs}.
- R7.2: Client/{ViewModels/ApplyRunViewModel.cs,Views/DiffView.xaml,
  Localization/PersianLocalizationService.cs}.
- R8.1a: docs/{SPEC,DESIGN,ASSETS,CHANGES_PLAN}.md, Privacy.cshtml,
  PersianLocalizationService.cs.
- R8.1b: docs/{QA_CHANGES_V2,RELEASE_NOTES_0.2.0}.md (new),
  Synex.Client.csproj, Pages/Index.cshtml.
