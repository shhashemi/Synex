# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`
- Next: `E4` (profile library view)

## Decisions / assumptions

- `Synex.Probe` prints redacted paths/key names only. Detection rules in
  Core, registry/process code in Client (processes reported, never closed).
- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names: `docs/PROBE-FINDINGS.md`. CS2 convars may end in
  `$N`; `video.cfg` keys contain dots. R6 has no key bindings in
  `GameSettings.ini`; GPU/CPU/monitor keys flagged machine-specific in the
  catalog (C7/C8).
- **Must do** in E/F: enforce `PrivateSettings` (CS2 player name, R6 audio
  devices) on share/import/apply. E3 already strips them on save.
- D1: manual DI, file logger, Persian string dictionary, RTL app-wide.
- D2/D3: dark + red theme; font falls back until `docs/ASSETS.md` font is
  added. `ApplyCardShadow` never unsubscribes: long-lived cards only.
- D4: view-model-first navigation; views mapped in
  `Views/PageTemplates.xaml`. Window subclasses need an explicit `Style`.
  Theme dictionaries using `StaticResource` must merge `Colors.xaml`.
- Log file: `%LOCALAPPDATA%\Synex\logs\synex-yyyyMMdd.log` (path printed to
  console). Unhandled UI errors show a dialog, then exit.

- E3: profiles in `%APPDATA%\Synex\profiles\<guid>.json`; private and
  redacted settings are removed lines, so apply keeps the target value.
  `ProfileRepository` already has List/Delete for E4.
- E2: the viewer shows all values locally, including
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

- C1–D3: see the fixed folders (Probe, Detection, Catalog, Client).
- D4: view-model-first navigation; views mapped in
  `Views/PageTemplates.xaml`. Window subclasses need an explicit `Style`.
  Theme dictionaries using `StaticResource` must merge `Colors.xaml`.
- Log file: `%LOCALAPPDATA%\Synex\logs\synex-yyyyMMdd.log` (path printed to
  console). Unhandled UI errors show a dialog, then exit.

- E3: profiles in `%APPDATA%\Synex\profiles\<guid>.json`; private and
  redacted settings are removed lines, so apply keeps the target value.
  `ProfileRepository` already has List/Delete for E4.
- E2: the viewer shows all values locally, including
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

- C1–C4: `src/Synex.Probe/*`, `Synex.Core/Detection/*`,
  `Synex.Client/Detection/*`, `data/definitions/*.json`.
- C5–C8: `data/catalog/*.json`, `Core/Settings/Catalog/SettingsCatalogLoader.cs`.
- D1–D3: `Client/Localization/*`, `Services/*`, `Themes/*`, `Motion/*`.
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
- E3: `Synex.Core/Profiles/ProfileSnapshotBuilder.cs`,
  `ProfileRepository.cs` + test, `Client/Services/IProfileNameDialog.cs`,
  `ViewModels/SaveProfileViewModel.cs`, `Views/SaveProfileDialog.xaml(.cs)`;
  added `WithoutEntries` to the INI/KeyValues documents.
