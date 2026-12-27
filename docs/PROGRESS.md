# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`
- Next: `D4` (main window shell + navigation + Jalali date service)

## Decisions / assumptions

- `Synex.Probe` prints redacted paths and key names, never values.
  Detection rules/interfaces are in Core; registry, folders, processes in
  Client (processes only reported, never closed).
- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names: `docs/PROBE-FINDINGS.md`. CS2 convars may end in
  `$N`; `video.cfg` keys contain dots. R6 has no key bindings in
  `GameSettings.ini`; GPU/CPU/monitor keys flagged machine-specific in the
  catalog (C7/C8).
- **Must do** in E/F: enforce `PrivateSettings` (CS2 player name, R6 audio
  devices) on share/import/apply. Declared, not yet enforced.
- D1: manual `ServiceCollection` (no `Microsoft.Extensions.Hosting`), a
  custom file `ILoggerProvider`, plain Persian dictionary behind
  `ILocalizationService` (no .resx). fa-IR culture + RTL applied app-wide.
- D2: dark surface + red accent (SPEC only said "red theme"). `FontLoader`
  checks for the embedded font resource at runtime, falls back to a
  Windows font until `docs/ASSETS.md`'s font asset is added;
  `AppFontFamily` overridden in `App.xaml.cs`. Control styles use Trigger
  colors only, no Storyboards — animation/drop-shadow are D3's job.
- D3: `MotionService` combines Light appearance (persisted) AND Windows'
  "Show animations" (`SystemParameters.ClientAreaAnimation`) for
  `AnimationsEnabled`; only Light appearance gates `EffectsEnabled`.
  `AnimationHelper.ApplyCardShadow` subscribes to the singleton service's
  `PropertyChanged` and never unsubscribes — fine for long-lived cards,
  revisit with a weak-event pattern before using it on short-lived list
  items in Phase E.

## VERIFY

- R6/CS2 setting meanings inferred from key names alone (not confirmed in
  the Probe report): R6 sensitivity keys, R6 `DynamicRangeMode`/
  `StunVFXMode`/`TinnitusSFXMode`/`HearingFatigueAid`, CS2 crosshair keys
  (`cl_crosshairsize` vs `cl_crosshair_length` family), which video/quality
  values are hardware-dependent, CS2 bind key names (`CTRL`/`ALT`/`TAB`/
  `SPACE`/`MOUSE2`/`MOUSE5`), where R6 stores key bindings.
- Steam/Ubisoft `Launcher\Installs` registry values; `userdata` folders
  are non-zero 32-bit ids, R6 folders are GUIDs; R6 Steam app id 359550;
  process names `cs2.exe`, `RainbowSix.exe` (may differ per renderer),
  `upc.exe`.
- Client detection classes have no unit tests.
- NuGet versions restore on CI: `Microsoft.Extensions.DependencyInjection`/
  `Logging` 8.0.0, `CommunityToolkit.Mvvm` 8.2.2 (D1).

## Files created per step

- C1: `src/Synex.Probe/*`, `Synex.Core/Detection/SteamLibraries.cs` + test.
- C2: `Synex.Core/Detection/DetectionContracts.cs`, `DetectionRules.cs`,
  `Synex.Client/Detection/SteamLocator.cs`, `AccountDiscovery.cs`,
  `RunningProcessChecker.cs` + test.
- C2b: `Synex.Client/Detection/GameInstallLocator.cs`.
- C3: `data/definitions/cs2.json` + test + samples.
- C4: `data/definitions/r6.json` + test + sample.
- C5/C6: `data/catalog/cs2.json`,
  `Synex.Core/Settings/Catalog/SettingsCatalogLoader.cs` + test.
- C7/C8: `data/catalog/r6.json` + test (C8 appended audio/quality/
  accessibility/gamepad entries; device-name AUDIO keys left unclassified
  on purpose).
- D1: `Synex.Client/Localization/ILocalizationService.cs`,
  `PersianLocalizationService.cs`; `Synex.Client/Services/
  IUserSettingsStore.cs`, `JsonUserSettingsStore.cs`,
  `FileLoggerProvider.cs`, `ServiceCollectionExtensions.cs`; changed
  `App.xaml(.cs)`, `MainWindow.xaml(.cs)`, `Synex.Client.csproj`.
- D2: `Synex.Client/Themes/Colors.xaml`, `Typography.xaml`,
  `Controls.xaml`, `Theme.xaml`, `FontLoader.cs`; changed `App.xaml(.cs)`,
  `MainWindow.xaml`, `Synex.Client.csproj`.
- D3: `Synex.Client/Motion/IMotionService.cs`, `MotionService.cs`,
  `AnimationHelper.cs`; changed `App.xaml.cs`,
  `ServiceCollectionExtensions.cs`.
