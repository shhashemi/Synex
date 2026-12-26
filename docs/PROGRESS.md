# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`
- Next: `D2` (red theme: resource dictionaries, base control styles,
  font loader with fallback)

## Decisions / assumptions

- `Synex.Probe` prints redacted paths and key names, never values.
  `--cs2-path`/`--r6-path` are install folders; `--steam-path` is the main
  Steam folder. It keeps its own registry reader.
- Detection rules/interfaces are in Core; registry, folders and processes in
  Client. Processes are only reported, never closed.
- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names are in `docs/PROBE-FINDINGS.md`. CS2 convar names
  may end in `$N`; `video.cfg` keys contain dots.
- Game definitions cover CS2 slot 0 and R6 `GameSettings.ini`. Sample values
  are invented.
- R6 has no key bindings in `GameSettings.ini`. GPU/CPU and monitor keys are
  machine-specific: flag them in the catalog (done in C7/C8).
- **Must do** in E/F steps: enforce `PrivateSettings` (CS2 player name, R6
  audio devices) on share, import and apply. Declared, not yet enforced.
- D1: manual `ServiceCollection` (no `Microsoft.Extensions.Hosting`), a
  custom file `ILoggerProvider`, and a plain Persian string dictionary
  behind `ILocalizationService` (no .resx), to keep the skeleton light.
  fa-IR culture and RTL are applied app-wide in `App.xaml.cs`/`App.xaml`.

## VERIFY

- R6 setting meanings are inferred from key names, including which
  sensitivity keys are live (`MouseSensitivity` vs `MouseYaw/Pitch...`).
- Which CS2 crosshair keys are live (`cl_crosshairsize`/`thickness` vs
  `cl_crosshair_length`/`thickness`), and which video/R6 quality values are
  hardware-dependent (marked machine-specific by judgement).
- Key names `CTRL`, `ALT`, `TAB`, `SPACE`, `MOUSE2`, `MOUSE5` in CS2 bindings,
  and R6's `DynamicRangeMode`/`StunVFXMode`/`TinnitusSFXMode`/
  `HearingFatigueAid` (not seen in the Probe report; meaning from names).
- Steam/Ubisoft `Launcher\Installs` registry values; `userdata` folders are
  non-zero 32-bit ids, R6 folders are GUIDs; R6 Steam app id 359550.
- Process names `cs2.exe`, `RainbowSix.exe` (may differ per renderer),
  `upc.exe`. Where R6 stores key bindings. Client detection classes have no
  unit tests.
- `Microsoft.Extensions.DependencyInjection`/`Logging` 8.0.0 and
  `CommunityToolkit.Mvvm` 8.2.2 (D1) restore correctly on CI.

## Files created per step

- C1: `src/Synex.Probe/*`, `src/Synex.Core/Detection/SteamLibraries.cs`,
  its test.
- C2: `src/Synex.Core/Detection/DetectionContracts.cs`,
  `DetectionRules.cs`, `src/Synex.Client/Detection/SteamLocator.cs`,
  `AccountDiscovery.cs`, `RunningProcessChecker.cs`, its test.
- C2b: `src/Synex.Client/Detection/GameInstallLocator.cs`.
- C3: `data/definitions/cs2.json`, its test, CS2 samples.
- C4: `data/definitions/r6.json`, its test, R6 `GameSettings.ini` sample.
- C5: `data/catalog/cs2.json` (extended by C6),
  `src/Synex.Core/Settings/Catalog/SettingsCatalogLoader.cs`, its test.
- C7: `data/catalog/r6.json` (C8 appended to it), its test.
- C8: appended audio/quality/accessibility/gamepad entries to
  `data/catalog/r6.json` (device-name AUDIO keys left unclassified on
  purpose); extended `R6CatalogTests.cs`.
- D1: `src/Synex.Client/Localization/ILocalizationService.cs`,
  `PersianLocalizationService.cs`;
  `src/Synex.Client/Services/IUserSettingsStore.cs`,
  `JsonUserSettingsStore.cs`, `FileLoggerProvider.cs`,
  `ServiceCollectionExtensions.cs`; changed `App.xaml(.cs)`,
  `MainWindow.xaml(.cs)`, `Synex.Client.csproj`.
