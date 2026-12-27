# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`
- Next: `E3` (profile storage service + save-profile dialog)

## Decisions / assumptions

- `Synex.Probe` prints redacted paths/key names only. Detection rules in
  Core, registry/process code in Client (processes reported, never closed).
- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names: `docs/PROBE-FINDINGS.md`. CS2 convars may end in
  `$N`; `video.cfg` keys contain dots. R6 has no key bindings in
  `GameSettings.ini`; GPU/CPU/monitor keys flagged machine-specific in the
  catalog (C7/C8).
- **Must do** in E/F: enforce `PrivateSettings` (CS2 player name, R6 audio
  devices) on share/import/apply. Declared, not yet enforced.
- D1: manual DI, file logger, Persian string dictionary, RTL app-wide.
- D2/D3: dark + red theme; font falls back until `docs/ASSETS.md` font is
  added. `ApplyCardShadow` never unsubscribes: long-lived cards only.
- D4: view-model-first navigation; views mapped in
  `Views/PageTemplates.xaml`. Window subclasses need an explicit `Style`.
  Theme dictionaries using `StaticResource` must merge `Colors.xaml`.
- Log file: `%LOCALAPPDATA%\Synex\logs\synex-yyyyMMdd.log` (path printed to
  console). Unhandled UI errors show a dialog, then exit.

- E2: the viewer is read-only and shows all values locally, including
  private ones. Catalogs are embedded too.
- E1: definitions are embedded in the client; the chosen game/account is in
  `SelectionContext.Current` (null if the account has no settings files).

## VERIFY

- E1 picker tested only with a fake Steam folder on CI.
- D4/E2 layout and RTL not yet seen by eye.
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
- Client detection classes and view models have no unit tests.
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
- D4: `Synex.Core/Formatting/JalaliDateService.cs` + test,
  `Synex.Client/Navigation/*`, `ViewModels/*`, `Views/PageTemplates.xaml`;
  `Services/CrashReporter.cs`, `WindowPlacement.cs`; changed
  `MainWindow.xaml(.cs)`, `App.xaml(.cs)`, localization, DI, themes.
- E1: `Synex.Core/Detection/GameScanner.cs` + test,
  `Synex.Client/Services/BuiltInDefinitions.cs`, `SelectionContext.cs`,
  `Views/GamePickerView.xaml(.cs)`; changed `HomePageViewModel.cs`, DI,
  templates, localization, csproj.
- E2: `Synex.Core/Settings/Viewing/*` + test,
  `ViewModels/CurrentSettingsPageViewModel.cs`,
  `Views/CurrentSettingsView.xaml(.cs)`; changed `BuiltInDefinitions.cs`,
  shell, DI, templates, localization, csproj.
