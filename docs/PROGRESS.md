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
- `C3` — next

## Decisions / assumptions

- `Synex.Probe` (C1) checks only default install folders and prints
  redacted paths, sizes and setting key names, never values.
- C2: interfaces and OS-independent rules (`DetectionRules`) are in Core so
  they are testable; registry, folder and process access are in Client.
- C2: `GameAccount.AccountId`/`RootPath` are personal data; never upload or
  log them. Steam persona names are not read yet (E1 may need them).
- C2: process checks only report; nothing is ever closed. DI wiring is D1.
- **Action needed from you**: run `Synex.Probe` on your Windows machine and
  paste the report here; C3/C4 are checked against it.

## VERIFY

- VERIFY: compare the Probe report with the file names/locations assumed in
  docs/SPEC.md (e.g. `cs2_video.txt`, `cs2_machine_convars.vcfg`).
- VERIFY: Steam registry values (`HKCU\Software\Valve\Steam\SteamPath`,
  32-bit `HKLM\SOFTWARE\Valve\Steam\InstallPath`).
- VERIFY: `userdata` folder names are non-zero 32-bit account ids; R6 folder
  names are GUID-form Ubisoft user ids.
- VERIFY: Client detection classes have no unit tests; CI only compiles them.

## Files created by C1

- `src/Synex.Probe/ProbeScanner.cs`
- `src/Synex.Probe/Program.cs`

## Files created by C2

- `src/Synex.Core/Detection/DetectionContracts.cs`
- `src/Synex.Core/Detection/DetectionRules.cs`
- `src/Synex.Client/Detection/SteamLocator.cs`
- `src/Synex.Client/Detection/AccountDiscovery.cs`
- `src/Synex.Client/Detection/RunningProcessChecker.cs`
- `tests/Synex.Tests/Detection/DetectionRulesTests.cs`
