# Tweaks Progress

## T0.1 done: branch, plan, investigation
- T-A: `Views/CurrentSettingsView.xaml` (~L102) `Heading` TextBlock over `GameBanner`.
- T-H: `Themes/GameIcon.cs`, `GameBanner.cs` have no rounding.
- T-D: `data/definitions/{cs2,r6}.json` `displayName` and `launchersToClose[].displayName`.
- T-F: `LaunchersToClose` used in `ApplyFlow.cs`, `BackupLibrary.cs`, `GameDefinitionLoader.cs`;
  detection in `Core/Detection/`. VERIFY R6 process names (only `RainbowSix.exe` listed).
- T-E: `Shared/Updates/UpdateContracts.cs`, `Client/ViewModels/UpdateViewModel.cs`.

## T1.1 done: website cards (T-B, T-C)
Files: `Index.cshtml`, `landing.css`.
VERIFY: `.game--cs2` `--focus-x/-y/-zoom` (3 breakpoints).
VISUAL CHECK: CS2 characters centred, no blank strip; names legible in bottom band;
hover does not shift crop; mobile/tablet/desktop; RTL.

## T1.2 done: website hero (T-G), images pending owner commit
Files: `Index.cshtml`, `_SiteLayout.cshtml` (Head section, OG image), `landing.css`;
deleted `_HeroArt.cshtml`. Variants go in `wwwroot/img/hero/` (ZIP); text-only hero
until then. Banner is whole, above the headline (not under text). Grid/orbs removed.
VERIFY: build/CI not run; 1672px source may look soft on high DPI; banner shows
Valorant and Rust, which are not supported.
VISUAL CHECK: banner whole on mobile/desktop; four logos readable; headline and
buttons visible; no layout jump.

## T2.1 done: English game names (T-D)
Files: `cs2.json`, `r6.json`, new `Shared/GameName.cs` (bidi), `BuiltInDefinitions.cs`
(bundled names win over downloads), 4 view models, `tests/GameNameTests.cs`, ADDING-A-GAME.
Slightly over 8 files; each edit is small. Names already saved by users in profile names stay.
VERIFY: build and tests not run (no .NET here).
VISUAL CHECK (`dotnet run --project src/Synex.Client`): picker, banner title, save
dialog default name, apply target line, profile and backup rows, "close the game" message.

## T2.2 done: name image (T-A), rounded icons (T-H)
Files: new `Themes/GameWordmark.cs`, `GameIcon.cs` (`CornerRadius` clip), `CurrentSettingsView.xaml`,
`Synex.Client.csproj` (links `*-name@2x.png`), `GameIconTests.cs`.
VERIFY: not built. Icons are 64px at most, may be soft on high DPI. R6 icon is a shield on
transparency, so rounding does not show on it.
VISUAL CHECK: both wordmarks on the banner, sharp, right-aligned, shrink in a narrow window;
no text duplicate; CS2 icon corners match frames; Light appearance same.

## T3.1a done: only the game must be closed (T-F)
Split from T3.1 (file cap). Files: `cs2.json`, `r6.json`, `BuiltInDefinitions.cs` (bundled
process list wins over downloads), 2 view models, `PersianLocalizationService.cs`, 2 tests.
Schema field `launchersToClose` kept; it now lists game executables only. Cloud warning stays.
VERIFY: not built; R6 executable names (DX11 one is a guess); Steam/Ubisoft open with cloud
sync on may overwrite applied settings.
VISUAL CHECK: with Steam/Ubisoft Connect open and the game closed, apply and restore work;
with the game running they show the "close the game" message, name listed once.

## T3.1b done: T-F docs and help text
Files: `Index.cshtml`, `Download.cshtml`, `Tutorial.cshtml`, ADDING-A-GAME, TEST-CHECKLIST,
`GameDefinition.cs` comments. README needed no change. Left for T4.1: "game or launcher"
comments in `Synex.Core`.
VISUAL CHECK (`dotnet run --project src/Synex.Server`): home step 3 and FAQ, download and
tutorial pages ask to close only the game.

## T3.2a done: update logic (T-E)
Files: `Core/Updates/{IUpdateClient,ActivityTracker,AutoUpdater}.cs`, `tests/Updates/AutoUpdaterTests.cs`.
Not wired yet: app behaviour unchanged. Apply-on-exit is invoked while exiting.
VERIFY: not built; Velopack 1.2.161 API signatures to confirm in T3.2b.

## T3.2b1 done: Velopack client and busy tracking
Files: new `Services/VelopackUpdateClient.cs`, `ServiceCollectionExtensions.cs`, 3 view models,
`AutoUpdater.cs` (exit installs even if a restart was pending). Update behaviour unchanged yet.
VERIFY: not built, notably `UpdateManager.Channel` in 1.2.161; native folder dialog counts as modal.

Next: **T3.2b2** (startup, timer, exit, minimum version, status UI).
