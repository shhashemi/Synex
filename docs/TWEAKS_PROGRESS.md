# Tweaks Progress

## T0.1 — done
Branch `tweaks-games-ui` created from `dev`. Plan committed as `docs/TWEAKS_PLAN.md`.
Read-only investigation below; no code changed.

**Website cards / hero** — `src/Synex.Server/Pages/Index.cshtml` (`#games` section,
~line 136) renders the CS2/R6/soon cards; name images already exist at
`wwwroot/img/games/{cs2,r6}-name.png` (+`@2x`) and are shown under the banner in
`.game__caption`, not yet at the bottom over the art (T-C). Banners:
`{cs2,r6}-banner-{480,960,1248|1600}.{jpg,webp}`. CSS in `wwwroot/css/landing.css`:
`.game__banner` (~L329) has `.game--cs2 .game__banner { object-position: 75% 50%; }`
(~L330) — this is the off-center CS2 crop (T-B); no `--focus-x/--focus-y` vars yet.
Hero decorative art is `Pages/Shared/_HeroArt.cshtml` + `.art`/`.art__panel` in
landing.css (reuses the same game banners) — to be removed/replaced for T-G.

**App game-settings banner (T-A)** — `Views/CurrentSettingsView.xaml` line ~102-106:
a `TextBlock` bound to `Heading` sits over `themes:GameBanner`. Needs the name-image
with text fallback. `GameIcon.cs`/`GameBanner.cs` in `Themes/` have no rounding (T-H).

**Persian names (T-D)** — `data/definitions/cs2.json` / `r6.json`:
`displayName` ("کانتر استرایک ۲" / "رینبو سیکس سیج") and `launchersToClose[].displayName`
carry transliterations. `GameDefinition.cs` defines `DisplayName` + `LaunchersToClose`.

**Apply flow / launchers (T-F)** — `LaunchersToClose` consumed in
`Synex.Core/Settings/Apply/ApplyFlow.cs`, `BackupLibrary.cs`,
`GameDefinitionLoader.cs`. r6.json only lists `RainbowSix.exe` — VERIFY full R6
process list (`RainbowSix_BE.exe`, `RainbowSix_Vulkan.exe`) against game defs before T3.1.

**Updates (T-E)** — `Synex.Shared/Updates/UpdateContracts.cs`,
`Synex.Client/ViewModels/UpdateViewModel.cs` — not yet opened in detail; to inspect at T3.2.

**Process detection** — `Synex.Core/Detection/{DetectionRules,GameScanner,SteamLibraries}.cs`.

Next: **T1.1** (website cards: T-B + T-C).

## T1.1 — done
Files: `Pages/Index.cshtml`, `wwwroot/css/landing.css`.
Added `.game__frame` wrapper (position:relative) around each card's art; name
(image or text fallback) moved into `.game__nameband`, an absolute bottom
band with dark gradient + `backdrop-filter: blur`, `@supports` solid
fallback, and a `prefers-reduced-transparency` override. Applied to CS2, R6
and the "soon" card. "Via" caption stays below, in normal flow.
CS2 framing (T-B): `.game__banner` now uses `--focus-x/--focus-y/--focus-zoom`
(object-position + transform/transform-origin); `.game--cs2` sets
`--focus-x: 88%` (90% tablet, 86% desktop) to pan toward the characters on
the right, with a ~1.1-1.15x zoom so no blank edge appears. Hover zoom
(`scale(calc(var(--focus-zoom,1) * 1.05))`) shares the same origin, so it no
longer re-centers the crop.

VERIFY: `--focus-x/--focus-y/--focus-zoom` values for `.game--cs2` (3
breakpoints, landing.css ~L286/293/363) are best-guess and must be checked
against the real rendered banner; nudge if the two characters are still
off-centre or clipped.
VISUAL CHECK (`dotnet run --project src/Synex.Server`, open `/`, scroll to
"بازی‌های پشتیبانی‌شده"): 1) CS2 card shows both characters roughly centred,
no blank strip on either side. 2) All three cards show their name
(image/text) in a dark blurred band at the card's bottom, legible over the
art. 3) Hovering a card still tilts/zooms smoothly, CS2's crop doesn't jump.
4) Resize to mobile/tablet/desktop widths — band and framing hold up. 5) RTL
layout unaffected elsewhere on the page.

Next: **T1.2** (website hero: T-G — need the banner image).
