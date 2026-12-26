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
- `C1` — done (this commit)
- `C2` — next

## Decisions / assumptions

- `Synex.Probe` is now a real diagnostic tool (`ProbeScanner.cs` +
  `Program.cs`): it checks a handful of **conventional default** install
  folders — not the Windows registry (that discovery is step C2's job) —
  for CS2's Steam `userdata` folder and R6's
  `Documents/My Games/Rainbow Six - Siege` folder, recursively finds files
  matching the filenames named in docs/SPEC.md
  (`cs2_user_keys_*.vcfg`, `cs2_user_convars_*.vcfg`,
  `cs2_machine_convars.vcfg`, `cs2_video.txt`, `GameSettings.ini`), and
  for each one prints: its path with account ids/usernames redacted (via
  **B9's `ProfileSanitizer`**, reused as-is — it already recognizes
  SteamID64/GUID/Users-path shapes, which is exactly what a file path
  under `userdata/<id>/` or a Windows `Users\<name>\` segment looks like),
  its size in bytes, and the setting **key names only** (via B2/B3's
  parsers → `ToSettingsDocument()` → `entry.Path`) — never a raw value.
  A read/parse failure is reported as a short generic reason, deliberately
  not the raw exception message (which can itself embed the unredacted
  path), so the report stays safe to paste back into this chat.
- CS2's candidate root is specifically the Steam **`userdata`** folder,
  not the whole Steam install — `steamapps/common` holds the actual
  multi-gigabyte game installs and there is no reason to walk it for this
  scan. R6's candidate root is `Documents/My Games/Rainbow Six - Siege`
  directly. Recursion is capped at depth 12 and silently skips
  inaccessible subfolders rather than aborting the whole scan.
- No "tests" were listed for this step in docs/PLAN.md (unlike most other
  steps) — makes sense, since this tool's real purpose only shows up
  against a real install. Verified it anyway in this sandbox: it runs
  cleanly with no games present (prints "no candidate install folder
  found" for both, no crash — confirmed above by actually running the
  built binary), and separately, against a synthetic fake install created
  under a scratch `$HOME` (fake SteamID64 `userdata` folder with a sample
  `.vcfg`, fake Ubisoft-GUID R6 folder with a sample `GameSettings.ini`):
  confirmed both account-id segments were redacted to `[REDACTED]` in the
  printed paths, sizes were correct, and exactly the expected nested key
  names came out (`RootKey.weapon_bindings.primary_attack`,
  `Audio.MasterVolume`) with no values anywhere in the output.
- **Action needed from you**: please build and run `Synex.Probe` on your
  real Windows machine (where CS2 and/or R6 are actually installed) and
  paste the report back here. It is safe to share — no personal values,
  only redacted paths, sizes, and key names. This is what C3/C4 (the real
  CS2/R6 game definitions) will be checked against.

## VERIFY

- Confirmed: CI run for commit `de14cb5` is green — both jobs passed
  (run 51923515422, probe builds on both Linux and Windows).
- VERIFY: run `Synex.Probe` against a real CS2/R6 install and compare its
  output to the file-name/location assumptions in docs/SPEC.md — several
  of those are explicitly marked unverified there (e.g. the exact
  `cs2_video.txt`/`cs2_machine_convars.vcfg` location).
- VERIFY (carried): if a game is installed somewhere non-default (a
  different drive, a custom Steam library path), this tool currently
  finds nothing for it — real discovery via the Windows registry is step
  C2.

## Files created by C1

- `src/Synex.Probe/ProbeScanner.cs`
- `src/Synex.Probe/Program.cs` (replaced placeholder)
