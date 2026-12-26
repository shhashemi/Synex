# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`
- Next: `D1` (WPF app setup, DI, logging, user-settings storage,
  Persian localization, RTL)

## Decisions / assumptions

- `Synex.Probe` prints redacted paths and key names, never values.
  `--cs2-path`/`--r6-path` are install folders; `--steam-path` is the main
  Steam folder. It keeps its own registry reader.
- Detection rules/interfaces are in Core; registry, folders and processes in
  Client. Processes are only reported, never closed. DI wiring is D1.
- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names are in `docs/PROBE-FINDINGS.md`. CS2 convar names
  may end in `$N`; `video.cfg` keys contain dots.
- Game definitions cover CS2 slot 0 and R6 `GameSettings.ini`. Sample values
  are invented.
- R6 has no key bindings in `GameSettings.ini`. GPU/CPU and monitor keys are
  machine-specific: flag them in the catalog (C7/C8).
- **Must do** in E/F steps: enforce `PrivateSettings` (CS2 player name, R6
  audio devices) on share, import and apply. Declared, not yet enforced.

## VERIFY

- R6 setting meanings are inferred from key names, including which
  sensitivity keys are live (`MouseSensitivity` vs `MouseYaw/Pitch...`).
- Which CS2 crosshair keys are live (`cl_crosshairsize`/`thickness` vs
  `cl_crosshair_length`/`thickness`), and which video values are
  hardware-dependent (marked machine-specific by judgement).
- Key names `CTRL`, `ALT`, `TAB`, `SPACE`, `MOUSE2`, `MOUSE5` in CS2 bindings
  (not seen in the Probe report).
- Steam and Ubisoft `Launcher\Installs` registry values.
- `userdata` folders are non-zero 32-bit ids; R6 folders are GUIDs.
- Client detection classes have no unit tests.
- R6 Steam app id 359550; fallback game folder names.
- CS2 slot 0 is active; vcfg/video syntax.
- Process names `cs2.exe`, `RainbowSix.exe` (may differ per renderer),
  `upc.exe`.
- Where R6 stores key bindings.

## Files created by C1

- `src/Synex.Probe/ProbeScanner.cs`
- `src/Synex.Probe/Program.cs`
- `src/Synex.Probe/ProbeOptions.cs`
- `src/Synex.Probe/InstallRegistry.cs`
- `src/Synex.Core/Detection/SteamLibraries.cs`
- `tests/Synex.Tests/Detection/SteamLibrariesTests.cs`

## Files created by C2

- `src/Synex.Core/Detection/DetectionContracts.cs`
- `src/Synex.Core/Detection/DetectionRules.cs`
- `src/Synex.Client/Detection/SteamLocator.cs`
- `src/Synex.Client/Detection/AccountDiscovery.cs`
- `src/Synex.Client/Detection/RunningProcessChecker.cs`
- `tests/Synex.Tests/Detection/DetectionRulesTests.cs`

## Files created by C2b

- `src/Synex.Client/Detection/GameInstallLocator.cs`

## Files created by C3

- `data/definitions/cs2.json`
- `tests/Synex.Tests/GameDefinitions/Cs2DefinitionTests.cs`
- `tests/Synex.Tests/GameDefinitions/Samples/cs2/` (four sample files)

## Files created by C4

- `data/definitions/r6.json`
- `tests/Synex.Tests/GameDefinitions/R6DefinitionTests.cs`
- `tests/Synex.Tests/GameDefinitions/Samples/r6/GameSettings.ini`

## Files created by C5

- `data/catalog/cs2.json` (extended by C6)
- `src/Synex.Core/Settings/Catalog/SettingsCatalogLoader.cs`
- `tests/Synex.Tests/Settings/Catalog/Cs2CatalogTests.cs`

## Files created by C7

- `data/catalog/r6.json` (C8 appends to it)
- `tests/Synex.Tests/Settings/Catalog/R6CatalogTests.cs`

## Files changed by C8

- `data/catalog/r6.json` (appended audio, quality, accessibility,
  gamepad entries; device-name AUDIO keys left unclassified on purpose)
- `tests/Synex.Tests/Settings/Catalog/R6CatalogTests.cs` (added
  assertions)
