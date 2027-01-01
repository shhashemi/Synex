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
