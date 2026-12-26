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
- `C3` — next

## Decisions / assumptions

- `Synex.Probe` (C1) finds games in all Steam libraries and Ubisoft
  Connect; reports install folder and settings location separately; prints
  redacted paths, sizes and key names, never values.
- Fixed: 32-bit `userdata` account ids were not redacted.
- `--cs2-path`/`--r6-path` are install folders; `--steam-path` is the main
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
  - C3: `config.convars.name` is the player name; never share or apply it.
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
