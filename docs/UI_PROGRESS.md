# Synex — UI redesign progress

## Steps
- [x] U0.1 — audit, branch, design docs
- [x] U0.2 — web tokens and base
- [x] U0.3 — app tokens and icons (phase U closed, PR opened)
- [x] W1 — header, mobile menu, footer, layout utilities
- [x] W2 — hero, background, SVG app illustration
- [x] W3 — features, steps, games, share code, plans, FAQ
- [x] W4 — scroll reveals, stagger, code roll, page transitions
- [x] W5 — download, tutorial, privacy, terms
- [x] W6 — error page, empty-state and form components
- [x] W7 — admin panel
- [x] W8 — compression, cache headers, meta/OG, quality-pass checklist
- [x] P1 — app shell: window layout, RTL sidebar nav, title/status areas
- [x] P2 — control templates: buttons, inputs, toggle, checkbox, combo, scrollbar, tooltip
- [x] P3 — list items, cards, dialog, toast, progress and skeleton styles
- [x] P4 — motion behaviors: page transition, list stagger, press feedback
- [x] P5 — game and account picker
- [x] P6 — current-settings viewer and search
- [x] P7 — profile library and save-profile dialog
- [x] P8 — selective-apply tree and diff preview (done in one run)
- [x] P9 — apply flow, progress, result line, backup/restore screen
- [x] P10 — sign-in, share codes, ad slot, upgrade prompt
- [x] P11 — app settings and first-run card
- [x] P12 — quality pass (phase P closed; checklist below)
- [ ] Z1

## Decisions
- `ui-redesign` branched from `dev` (main was 128 commits behind).
- Dark only; brand red #E0203A kept as red-600.
- Font stays Vazir; "Vazirmatn" is first in the stack if added later.

## Open points
- W3 presents sync and share codes as available (they are implemented); confirm.
- Error pages are wired only for requests accepting HTML; APIs unchanged.
- No real statistics exist, so the only counter is the share-code roll.
- Plan limits are admin-editable, so the page shows no numbers or prices.
- CI runs only for main/dev pushes and PRs: commits on `ui-redesign` are not
  checked until a PR is opened.
- A PR to main will also carry dev's unmerged commits.
- No .NET SDK is available in this run's environment, so W8's server change
  (Program.cs) was reviewed by hand only, not built or tested locally; CI on
  the eventual PR is the first real build/test of it.
- robots.txt/sitemap.xml use `https://synex.app` (the domain already used as
  `Jwt:Issuer` in appsettings.example.json); update both if the real
  production domain differs.
- Cache-Control is based on the `v` query key that `asp-append-version` adds:
  versioned assets (css/js, linked with `asp-append-version="true"`) get a
  1-year immutable cache; everything else served from wwwroot (fonts, icons,
  robots.txt, sitemap.xml) gets 7 days, since those have no cache-busting key.
- P1: the nav list gets its own explicit `Style.NavList`/`Style.NavListItem`
  (local to MainWindow.xaml) instead of changing the implicit, app-wide
  ListBox/ListBoxItem style in Themes/Controls.xaml — the generic list-item
  look is P3's job, so this avoids touching every other list before then.
- P1: the per-item selection indicator animates with a plain `Storyboard`
  (opacity only, 80ms = `Motion.Duration.Instant`) instead of going through
  `IMotionService`/`AnimationHelper` — docs/DESIGN.md allows colour/opacity
  changes of ≤100ms even under reduced motion, so no gating is needed here.
  `UpdateCard`'s drop shadow, which does need gating, reuses the existing
  (already written, previously unused) `AnimationHelper.ApplyCardShadow`.
- P1: nav icons are set via a new `NavigationItem.IconKey` string (e.g.
  "Icon.Games") resolved in XAML by a small new `IconKeyConverter`, rather
  than the view model reaching into WPF resources itself.
- P1: no .NET/WPF runtime here (Linux sandbox) to actually run the app, so
  this was reviewed by hand, incl. how `Grid` columns and `DockPanel.Dock`
  mirror under the app's `FlowDirection="RightToLeft"` — the first real
  visual check will be on Windows (see Open VISUAL CHECK).
- P1: the gap between an icon and its label (and similar small two-part
  rows) is a fixed-width Grid column, not a one-sided Margin — `Grid.Column`
  order is confirmed (by the pre-existing root-Grid comment) to mirror under
  RTL, but it's not clear that Margin's Left/Right do too, and a spacer
  column looks the same either way.
- P2: all in Themes/Controls.xaml; state changes are instant colour/opacity
  swaps. Templates reset the app-wide TextBlock style so button text follows
  the button's foreground. `Style.ToggleSwitch` is defined but not applied yet
  (P11). ComboBox has no editable variant.
- P3: dialog, toast, skeleton and interactive-card styles (new ones in
  Themes/Surfaces.xaml) are not applied to any screen yet; later P steps use
  them. DiffView's busy ProgressBar has a local style without `BasedOn`, so it
  keeps the default Windows template: P9 should switch it over together with a
  gated indeterminate animation (ours is static for now).
- P4: `Motion/MotionBehaviors.cs` gates on IMotionService and on the window
  being active and not minimized; disallowed means jump to the end state.
  Stagger is on by default for every ListBox (first content only, max 8),
  press scale for every Button. Hover stays colour-only (templates).
- P9: the busy bar pulses (opacity) only while visible and the window is
  active. The view models expose results as plain text, so the result line is
  neutral (info icon); success/failure colours would need a logic change.
  This closes the DiffView ProgressBar note from P3.

## Open VISUAL CHECK
- App (U0.3): starts, darker surfaces, darker red button hover.
- Web: mobile menu, motion, FAQ, tutorial steps, /error/404.
- Admin: tables as cards on a phone, forms save as before, logout.
- W8: view-source on any public page — canonical link, og:/twitter: tags, and
  title all point at the right URL/text. `curl -I` a css/js link (should show
  `cache-control: public,max-age=31536000,immutable`) and a page response
  (should show `content-encoding: br` or `gzip` with `Accept-Encoding`).
  `/robots.txt` and `/sitemap.xml` load as plain text/XML, not the 404 page.
- P1 (needs Windows to check): window opens at 1120x680, does not shrink
  below 860x560. Sidebar is on the right (RTL), with the app title on top,
  the nav list with icons in the middle, and version text + the ad slot at
  the bottom. Clicking a nav item moves the small accent bar to the right
  edge of the clicked row and highlights it; keyboard (arrow keys/Tab) does
  the same. A red dot appears next to the version text only when an update
  banner would show. The update banner (when shown) now has a visible drop
  shadow.
- P2 (needs Windows): primary/secondary button hover, pressed, disabled (grey
  text) and keyboard focus ring; text and password fields; checkboxes in the
  selection tree incl. the partial (dash) state; thin scrollbars; tooltips in
  RTL. The toggle switch and ComboBox are not used by any screen yet.
- P3 (needs Windows): list rows on every screen (hover, selected fill with
  accent bar on the right, keyboard focus outline), incl. the horizontal
  category list in current settings.
- P4 (needs Windows): switching pages fades and slides in from the left (end
  side); list rows enter one after another, not again on scroll or search;
  buttons shrink slightly while pressed. With "Light appearance" on, or
  Windows animations off, none of this moves.
- P5 (needs Windows): game rows (icon tile, green/grey install dot), account
  rows (LTR id, check or warning icon), empty accounts placeholder, welcome
  card accent bar, status line beside the refresh button (icon and text white
  on red), layout at the 860x560 minimum.
- P6 (needs Windows): search field (icon on the right, placeholder, caret
  position), category pills (selected red, keyboard outline, wrapping), saved
  and warning lines, value boxes with long values, empty placeholder, scroll
  speed with a large settings file.
- P7 (needs Windows): profile rows, empty placeholder, action bar (delete on
  the left end, disabled states with nothing selected), share panel still fits
  at 860x560; save dialog (height fits, Enter saves, Esc cancels) and rename
  dialog (no empty privacy-note gap).
- P8 (needs Windows): tree (expand button and arrow direction, tri-state
  boxes, count pill, value boxes), diff rows (old vs new value boxes, column
  headers lined up with them), warning line, empty placeholder, long lists
  scroll smoothly and do not replay the stagger.
- P9 (needs Windows): apply screen header and bottom bar; on the preview,
  the apply panel, red pulsing bar while applying (static with Light
  appearance, stops when the window loses focus), result text with a long
  backup path wraps; backups list, empty state, restore button and messages.
- P10 (needs Windows): account page (email step, code step, Google waiting +
  cancel, signed in with plan box and upgrade panel; Enter still sends/
  verifies), share panel (large codes, fits under the library at 860x560),
  import field, ad slot label and frame in the sidebar.
- P11 (needs Windows): settings sections with icon headers (centred, max
  720), light-appearance toggle switch (thumb side in RTL, saves and applies
  at once), folder rows, messages; first run: welcome card height at 860x560
  leaves the game and account lists usable, button closes it for good.
- P12 (needs Windows): see the P12 checklist; new here are the keyboard
  outline on the sidebar items and layout rounding.

## P12 quality-pass checklist
Checked by reading code or static checks:
- [x] Light appearance / Windows animations off: all movement goes through
  `MotionBehaviors` (gated); the only other animation is the nav indicator's
  80ms fade; the card shadow is gated; no blur or glow.
- [x] Idle work: no looping animation except the busy pulse, which runs only
  while visible, active and allowed; only timer is the 1-minute ad rotation.
- [x] Minimized/inactive: new animations are skipped and the pulse stops.
- [x] Resource keys: every Static/DynamicResource in XAML is defined, and
  theme dictionaries resolve their StaticResources in order.
- [x] Accessibility: lists have names, keyboard focus is outlined on buttons,
  inputs, rows, chips and nav items, states are not colour only.

Needs a Windows run:
- [ ] Every screen at 100/125/150/200% DPI, and at 860x560.
- [ ] RTL: sidebar right, chevrons, Latin ids/paths/codes left-to-right.
- [ ] Keyboard-only pass and Narrator on each screen.
- [ ] Task Manager: CPU/GPU near zero when idle and when minimized.
- [ ] No `app.manifest` yet, so the app is system-DPI aware: text may blur
  when moved between monitors with different scaling (not changed here,
  since it is app configuration rather than a restyle).

## W8 quality-pass checklist
- [x] Performance: gzip/Brotli response compression (incl. `image/svg+xml`);
  long-lived immutable cache for versioned css/js, short cache for
  unversioned static files (see Decisions).
- [x] SEO/meta/OG: per-page `<title>`/description already existed; added
  canonical link, `og:*` and `twitter:*` tags (reuse the same title/
  description/site image), `robots.txt`, `sitemap.xml` for the public pages.
  Admin and `/error/*` already send `noindex` (W6/W7) and are excluded in
  `robots.txt`.
- [x] Contrast/focus states: re-checked against docs/DESIGN.md's contrast
  rules (red-300 text/links, red-400/red-700 interactive, border-strong
  ≥3:1) and the global `:focus-visible` ring from W1 — still correct;
  nothing in this step touches colour or focus CSS.
- [x] Widths 360/768/1280/1920: no CSS changed in this step, so the renders
  already checked per-step (see Files per step) stand; nothing new to
  re-render.
- [ ] Accessibility/perf audit with real tooling (Lighthouse/axe) — not run:
  no browser-plus-running-server environment available here. Worth a manual
  pass once this is live or run locally.

## Files per step
- U0.1: docs/DESIGN.md, docs/UI_PLAN.md, docs/UI_PROGRESS.md
- U0.2: wwwroot/css/{tokens,site}.css, Pages/Shared/_SiteLayout.cshtml
  (checked with a static render at 360/768/1280/1920, no overflow; admin
  layout untouched until W7).
- U0.3: Client/Themes/{Colors,Layout,Motion,Icons,Theme,Typography,Controls}.xaml
  (XML checked only; WPF not run here).
- W1: Pages/Shared/_SiteLayout.cshtml, wwwroot/css/site.css, wwwroot/js/site.js
- W2: Pages/Index.cshtml, Pages/Shared/{_HeroArt,_SiteLayout}.cshtml,
  wwwroot/css/{landing,site}.css
- W3: Pages/Index.cshtml, wwwroot/css/landing.css
- W4: wwwroot/{css/motion.css,js/motion.js}, Pages/Shared/_SiteLayout.cshtml
- W5: Pages/{Download,Tutorial,Privacy,Terms}.cshtml, wwwroot/css/pages.css,
  wwwroot/js/motion.js (text unchanged)
- W6: Server/{Errors/ErrorPages.cs,Program.cs}, Pages/Error.cshtml(.cs),
  wwwroot/css/components.css, tests/Server/ErrorPagesTests.cs
- W7: Pages/Shared/_AdminLayout.cshtml, Pages/Admin/**.cshtml,
  wwwroot/css/admin.css (field names and handlers unchanged)
- W8: Server/{Program.cs,Infrastructure/StaticAssetCaching.cs},
  Pages/Shared/_SiteLayout.cshtml, wwwroot/{robots.txt,sitemap.xml}
  (no .NET SDK here to build/test; reviewed by hand, see Decisions)
- P1: Client/{MainWindow.xaml(.cs),ViewModels/ShellViewModel.cs,
  Themes/IconKeyConverter.cs} (no .NET/WPF SDK here; reviewed by hand)
- P2: Client/Themes/Controls.xaml (XML checked only; no .NET SDK here)
- P3: Client/Themes/{Controls,Surfaces,Theme}.xaml (no .NET SDK here)
- P4: Client/{Motion/MotionBehaviors.cs,MainWindow.xaml(.cs),
  Themes/Controls.xaml} (no .NET SDK here)
- P5: Client/Views/GamePickerView.xaml (XML checked only; view model unchanged)
- P6: Client/Views/CurrentSettingsView.xaml (view model unchanged)
- P7: Client/Views/{ProfileLibraryView,SaveProfileDialog}.xaml
- P8: Client/Views/{SelectionTreeView,DiffView}.xaml (view models unchanged)
- P9: Client/{Views/{ApplyView,DiffView,BackupsView}.xaml,
  Motion/MotionBehaviors.cs,Themes/Surfaces.xaml}
- P10: Client/{Views/{AccountView,ShareView}.xaml,MainWindow.xaml}
- P11: Client/Views/{SettingsView,GamePickerView}.xaml
- P12: Client/{App.xaml,MainWindow.xaml,Motion/MotionBehaviors.cs,
  Views/*.xaml (accessible names)}
