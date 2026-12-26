# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done
- `B3` — done
- `B4` — done
- `B5` — done
- `B6` — done
- `B7` — done
- `B8` — done
- `B9` — done
- `C1` — done
- `C2` — done
- `C2b` — done
- `C3` — done
- `C4` — next

## Decisions / assumptions

- `Synex.Probe` (C1) prints redacted paths and key names, never values.
  `--cs2-path`/`--r6-path` are install folders; `--steam-path` is the main
  Steam folder.
- C2: interfaces and OS-independent rules (`DetectionRules`) are in Core so
  they are testable; registry, folder and process access are in Client.
- C2: `GameAccount.AccountId`/`RootPath` are personal data; never upload or
  log them. Steam persona names are not read yet (E1 may need them).
- C2b: `GameInstallLocator` takes a game id (`cs2`, `r6`). The Probe keeps
  its own registry reader (it cannot reference Client).
- C2: process checks only report; nothing is ever closed. DI wiring is D1.
- Real-install key names are in `docs/PROBE-FINDINGS.md` (read it in C3/C4).
  - CS2: all files are in `<Steam>/userdata/<id>/730/local/cfg`; game found
    in a secondary library. `cs2_user_keys_0_slot1..3` are empty. Some
    convar names end in `$N`; `video.cfg` keys contain dots.
  - C3: `data/definitions/cs2.json` covers slot 0 only. Sample values are
    invented; only key names come from the real install.
- **Must do** in E/F steps: enforce `PrivateSettings` (CS2 player name) on
  share, import and apply. It is declared but nothing enforces it yet.
  - R6: `GameSettings.ini` under Documents; install folder is outside Steam.
    No key bindings in it. GPU/CPU, monitor and audio-device keys are
    machine-specific (C4).

## VERIFY

- VERIFY: Steam registry values (`HKCU\Software\Valve\Steam\SteamPath`,
  32-bit `HKLM\SOFTWARE\Valve\Steam\InstallPath`).
- VERIFY: `userdata` folder names are non-zero 32-bit account ids; R6 folder
  names are GUID-form Ubisoft user ids.
- VERIFY: Client detection classes have no unit tests; CI only compiles them.
- VERIFY: R6 Steam app id 359550; Ubisoft `Launcher\Installs` registry
  layout; fallback game folder names.
- VERIFY: CS2 slot 0 is the active slot; process name `cs2.exe`; exact
  file syntax of the vcfg/video files (the Probe shows key names only).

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
