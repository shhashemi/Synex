# Synex UI redesign — plan

# 2. WORKING RULES

LIMIT DISCIPLINE (most important):
- Do exactly ONE step per run, then STOP, even if there is room left. Continue only if I explicitly say so (e.g. "continue 2 steps").
- Context diet: read only this file's rules and the current step's line, docs/REDESIGN_PROGRESS.md, and only the files the step touches (plus docs/DESIGN.md tokens, docs/REFERENCE.md and docs/UI_INVENTORY.md entries you need). Never read the whole repo or print the file tree repeatedly.
- Output diet: never paste code into the chat; commit it. Keep replies short.
- Step size cap: at most ~8 files and ~600 lines changed, and at most ~3 screens per step. If a step would exceed that, split it into a/b first, record the split in docs/REDESIGN_PLAN.md, and do only part a now.
- Commit in logical groups (multi-file push when available). Never commit a half-written file. If you run low on room, finish the current commit cleanly, record what remains in docs/REDESIGN_PROGRESS.md, and tell me to write "ادامه".
- If CI fails, fix it in the same run, at most 2 attempts; then ask me to paste the error.
REPO AND SAFETY:
- Work on a NEW branch "ui-v3" created from the branch "dev" in step U0.1 (never from main), and commit steps directly to it. Do not commit to dev or main directly. A draft Pull Request ui-v3 -> dev stays open so CI runs on every step (#5); at the end of each phase mark it ready, and I review and merge (open a new draft for the next phase). I will merge dev into main myself later.
- Do not delete or force-overwrite files without telling me. No force-push. Never commit secrets.
- The GitHub tools commit text files only. Binary assets reach the repo as a ZIP you prepare for me to extract and commit. Use existing assets already in the repo (icon, game icons, banners, name images, font) and do not alter official game artwork beyond resizing, format conversion, or a dark scrim. Code must work with fallbacks if an asset is missing.
- Mark unverified assumptions with "VERIFY:" and list them in docs/REDESIGN_PROGRESS.md.
VISUAL CHECK: if you cannot render UI, end each UI step with a short "VISUAL CHECK" list (3 to 6 concrete things to look at, plus the exact command) so I can test and send screenshots only when something looks wrong.
docs/REDESIGN_PROGRESS.md stays under ~400 words: step status, short decisions, VERIFY and VISUAL CHECK items, files touched per finished step.
EVERY RUN ENDS with a Persian message of at most ~120 words: (1) what was done (+ PR link if a phase closed), (2) how to preview/test (exact command), (3) VERIFY and VISUAL CHECK items, (4) next step ID and "برای ادامه بنویسید: ادامه".

# 3. REQUIREMENTS

DIRECTION. Recreate the visual language of the reference image as closely as reasonably possible: Liquid Glass, premium dark UI, futuristic gaming, tactical esports, bento grid, cinematic gaming visuals. It must feel like a premium gaming platform, not a generic SaaS dashboard. Website and app share one visual identity, with layouts suited to each platform. Because later chats may not have the image, in step U0.2 write a detailed textual description of it into docs/REFERENCE.md (layout per screen, colors, glass treatment, iconography, typography, spacing, effects); I will add the image file itself at docs/reference/ui-reference.png.

BRAND AND PALETTE. Keep the Synex brand name and the current logo/icon. Palette: primary background #09090D; secondary background #111116; glass surfaces rgba(30,25,34,0.75); elevated surfaces #1B1A22; primary red #E51D3B; bright red #FF2949; text primary #F5F5F7; text secondary #9997A3; success #36D69A. Red is an accent, not the background of every component. Create atmosphere with subtle red gradients, reflections, ambient lighting, thin borders, and tightly controlled glow. Harmonize with the logo's red.

LIQUID GLASS SYSTEM. Semi-transparent surfaces, controlled blur, subtle inner highlights, thin translucent borders, soft shadows, layered backgrounds, smooth hover transitions, red ambient light around key interactive elements. Avoid excess blur or glow and any unreadable text; readability and usability come first.
- Website: backdrop-filter with @supports fallbacks and a reduced-transparency fallback.
- Windows app (WPF): true per-element backdrop blur is expensive. Emulate glass efficiently: layered translucent gradients, inner-highlight borders, static pre-blurred background art, no per-frame blur, no large BlurEffect/DropShadowEffect areas. Window-level Mica/Acrylic only if robust on Windows 10/11, otherwise skip. In Light appearance (lightweight effects) and reduced motion, glass becomes flat opaque surfaces with no glow and no non-essential animation.

DESKTOP APP. Redesign ALL screens.
- Home dashboard: modern right-to-left sidebar with Synex logo and branding, nav items with modern icons, active indicator with red glow; connected gaming accounts; supported games; account status; installed-configuration status; game artwork; account selection and switching; search and refresh. Bento card layout with elegant spacing and hierarchy.
- Game settings: large game title and artwork, Save profile and Refresh buttons, search bar, modern category filters, settings list for every existing category (key bindings, mouse, audio, video, gameplay, others), each setting in a clean, visually distinct row. Preserve all data bindings, editing and saving behavior.
- Application settings: glass cards keeping ALL functionality (update checking, download and install, appearance/Light appearance, theme, game directory selection, automatic game detection, other preferences).
- Also: profile library, save dialog, selective-apply tree and diff preview, apply flow and results, backups and restore, share-by-code, user account, authentication/login, ad slot, first-run, loading/empty/error states, dialogs, notifications.

WEBSITE. Premium, official-product feel.
- Navigation: Synex branding, Home, Games, Features, Support, About, Download button (Persian labels). Link each item only to existing pages or sections; if "Support" or "About" do not exist as pages, map them to existing in-page sections (such as FAQ) or ask me. No broken navigation.
- Hero: cinematic, large Persian headline, strong hierarchy, gaming artwork, atmospheric red lighting, main download CTA, secondary learn-more CTA, short feature blurbs; it must communicate at once what Synex does (keep the wording colloquial and not limited to two games, as already written).
- Features: bento grid: save settings, restore configurations, sync profiles, manage multiple accounts, transfer configurations between computers, automatic game detection, secure backup management; custom icons, subtle animation, glass cards. Only list capabilities the product really has.
- Supported games: impressive cards using the official assets already supplied in the repo; preserve existing integrations (Counter-Strike 2, Rainbow Six Siege); never invent game support.
- Also redesign: how it works, download section, FAQ, footer, plus every other existing page (privacy, terms, tutorial, error pages, admin panel). Keep existing content and working links.

PERSIAN AND RTL. Persian is primary: full RTL, correct typography, consistent spacing, proper mixed Persian/English handling (Latin brand isolated), correct numerals and formatting, responsive layouts. Use the project's existing font (Vazirmatn) or Dana if needed; keep fallbacks.

MOTION. Polished and intentional: sidebar transitions, card hover, subtle red lighting transitions, button interactions, page transitions, dropdown and modal transitions, loading animations, scroll-based website animations. No unnecessary continuous animations; idle CPU/GPU in the app must stay near zero and animations pause when the window is minimized or inactive; respect reduced motion on both platforms; keep the existing smooth-scroll behavior (stepped in Light appearance).

TECHNICAL (critical). Preserve the technology stack, backend integrations, authentication, APIs and data structures, game detection, configuration reading and writing, account management, cloud sync, backups, update mechanism, routes, and business logic. No mock data replacing real data. Do not remove, hide, disable, or simplify any feature. No unnecessary dependencies. Prefer safe incremental redesign over rewrites. Keep build and deployment processes working. Do NOT regress earlier requirements documented in docs/CHANGES_PLAN.md (if that file is not on dev, read it from main) (R1 to R10: icon and assets, game visuals, Latin brand, no Free/Pro and ads for all, account names over IDs, apply to any account, caption buttons on the right, smooth scrolling, account click opens game settings).

COMPLETE COVERAGE (critical). EVERY existing website route/page/partial and EVERY desktop screen, modal, dialog, panel, dropdown, navigation element, and reusable component must be migrated. First create docs/UI_INVENTORY.md: a checklist with an ID, platform, file paths, and states (empty/loading/error/conditional) for every item, including nested pages, secondary screens, settings subpages, backup workflows, auth screens, error states, and shared components. The task is complete ONLY when every item is checked individually and verified, 100% migrated with functionality intact.

QUALITY. Closely follow the reference; consistent visual language across platforms; excellent readability; no broken navigation, nonfunctional buttons, placeholder content, broken layouts, or overflow; prioritize visual quality, usability, performance, and maintainability equally.

# 4. STEP PLAN (format: ID | goal)

Phase 0 - Discovery and plan
U0.1 | Create branch ui-v3 from dev; commit docs/REDESIGN_PLAN.md and docs/REDESIGN_PROGRESS.md; read-only inventory of ALL website routes/pages/partials and ALL app screens/dialogs/states/components into docs/UI_INVENTORY.md (split into a: website, b: app, if large); note the current tech stack and structure briefly; no UI changes
U0.2 | Reference analysis: write docs/REFERENCE.md (detailed textual description of the reference image), map reference screens to inventory items, flag conflicts between the reference and existing features; remind me to add the image at docs/reference/ui-reference.png
U0.3 | Expand phases 2 and 3 below into concrete steps from the inventory (each at most ~3 screens or ~8 files), write them into docs/REDESIGN_PLAN.md, show me a summary, and WAIT for my OK
Phase 1 - Design system
U1.1 | (W03) Website tokens: CSS variables (exact palette, glass, borders, shadows, radius, spacing, typography, motion), base styles, glass utilities with fallbacks; create or update docs/DESIGN.md
U1.2 | (W03) Website components: buttons, glass/bento cards, inputs, chips/filters, tabs, modals, toasts, nav; custom inline-SVG icon set
U1.3 | (A27, A29) App tokens: WPF resource dictionaries (colors, brushes, efficient glass layers, typography, radii, spacing, motion), vector icon geometries, flat Light-appearance variants
U1.4 | (A28) App control templates 1: buttons, inputs, toggles, checkboxes (tri-state), combo boxes, scrollbars, tooltips
U1.5 | (A28, A30) App control templates 2: cards, list rows, chips/filters, dialogs, toasts, progress, skeleton/empty/error states; motion behaviors gated by Light appearance and reduced motion (keep the smooth-scroll behavior)
Phase 2 - Desktop app screens (ID | goal | inventory | main files, under src/Synex.Client)
U2.1 | Shell: RTL sidebar (logo, icons, active glow), version/update dot, ad slot, page header, update banner, caption buttons stay right | A01-A05 | MainWindow.xaml, Views/PageTemplates.xaml, Themes/Icons.xaml
U2.2a | Home bento: games and accounts cards, installed status, search again, status line, empty states | A06 | Views/GamePickerView.xaml
U2.2b | Home: account rows (name/ID, status, saved mark, lookup, nickname), first-run card; R10 per user decision | A07, A08 | Views/GamePickerView.xaml, ViewModels if needed
U2.3a | Game settings: header with artwork, save/refresh, search, category pills | A09 | Views/CurrentSettingsView.xaml
U2.3b | Game settings: rows, notes, no-account/empty/status/warning/message states | A10 | Views/CurrentSettingsView.xaml
U2.4 | Profile library and save/rename dialog | A11, A23 | Views/ProfileLibraryView.xaml, Views/SaveProfileDialog.xaml
U2.5 | Apply: target account, preview, back; selection tree | A13, A14 | Views/ApplyView.xaml, Views/SelectionTreeView.xaml
U2.6 | Diff preview; apply run, progress, cloud warning, results | A15, A16 | Views/DiffView.xaml
U2.7 | Backups; share by code | A17, A12 | Views/BackupsView.xaml, Views/ShareView.xaml
U2.8 | Account: signed out, Google, waiting, email and code steps, signed in | A18, A19 | Views/AccountView.xaml
U2.9 | Application settings: updates, appearance, language, game paths, privacy | A20-A22 | Views/SettingsView.xaml
U2.10 | Themed confirm dialog replacing MessageBox (same texts, same safe default); crash message and folder picker stay native | A24-A26 | Services/IConfirmDialog.cs, new Views/ConfirmDialog.xaml(.cs)
Close phase 2 with the ui-v3 -> dev PR.

Phase 3 - Website pages (paths under src/Synex.Server)
U3.1 | Layout: header and nav (Home, Features, Games, Support, About, Tutorial, Download), mobile menu, footer, grid | W01 | Pages/Shared/_SiteLayout.cshtml, wwwroot/css/site.css, wwwroot/js/site.js
U3.2 | Hero with existing banners and red light | W02, W05 | Pages/Index.cshtml, Pages/Shared/_HeroArt.cshtml, wwwroot/css/landing.css
U3.3 | Features bento grid, real capabilities only | W06 | Pages/Index.cshtml, wwwroot/css/landing.css
U3.4 | Supported games cards; share-code / sync banner | W08, W09 | Pages/Index.cshtml, wwwroot/css/landing.css
U3.5 | How it works, FAQ, download page | W07, W10, W11 | Pages/Index.cshtml, Pages/Download.cshtml, wwwroot/css/{landing,pages}.css
U3.6 | Privacy, terms, tutorial (text unchanged) | W12-W14 | Pages/{Privacy,Terms,Tutorial}.cshtml, wwwroot/css/pages.css
U3.7 | Error pages; Google sign-in result page | W15, W16 | Pages/Error.cshtml, wwwroot/css/pages.css, src/Synex.Core/Online/GoogleSignInFlow.cs
U3.8 | Admin: layout, login, dashboard | W17-W19 | Pages/Shared/_AdminLayout.cshtml, Pages/Admin/{Login,Index}.cshtml, wwwroot/css/admin.css
U3.9 | Admin: users, ads list, ad form | W20-W22 | Pages/Admin/Users.cshtml, Pages/Admin/Ads/*.cshtml, wwwroot/css/admin.css
U3.10 | Motion layer: scroll animations, page transitions, no-JS and reduced motion | W04 | wwwroot/css/motion.css, wwwroot/js/motion.js
Close phase 3 with the ui-v3 -> dev PR.

Phase 4 - Polish
U4.1 | App motion polish: sidebar, hover, page and modal transitions, within the performance rules
U4.2 | Website quality pass: responsive at 360/768/1280/1920, performance, accessibility, contrast, focus states
U4.3 | App quality pass: idle CPU/GPU, animation pause when inactive, DPI 100/125/150/200%, Light appearance parity, RTL checks
Phase 5 - Verification
U5.1 | Audit the website part of docs/UI_INVENTORY.md item by item (inspect and VISUAL CHECK), mark each item, fix leftovers
U5.2 | Audit the app part the same way, fix leftovers
U5.3 | Run production builds for both (dotnet build/test and publish as the project already does), update docs (DESIGN, QA checklist, release notes), final PR into dev
