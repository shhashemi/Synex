# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done (this commit)
- `B3` — next

## Decisions / assumptions

- `Synex.Core.Settings.Ini`: `IniLine` (abstract) with three kinds —
  `IniRawLine` (blank/comment/section-header/unrecognized, kept verbatim),
  `IniSectionHeaderLine`, `IniEntryLine` (`key=value`, splits on the first
  `=`, keeps the raw key text so re-rendering an unmodified entry is
  byte-identical). `IniDocument` holds the ordered line list plus the
  detected newline style (`\r\n` vs `\n`) and whether the source ended
  with a trailing newline, so `Parse` → `Render` round-trips exactly when
  nothing changed.
- Keys before any `[Section]` header live under the path segment
  `IniDocument.GlobalSection` (`"_global"`).
- `ToSettingsDocument()` tolerates duplicate keys in the same section
  (last occurrence wins) instead of throwing, since malformed real-world
  files are possible and B1's `SettingsDocument.Create` otherwise rejects
  duplicate paths.
- `WithUpdatedValues(idsToNewValues)` replaces only matching entries by
  stable id and silently ignores ids that are not in this document — the
  apply planner (B7) is expected to hand every document the full update
  map and let each one pick out what's its own.
- VERIFY (documented in code, `IniEntryLine`): inline trailing comments
  after a value are **not** split out — the whole remainder of the line
  after `=` is treated as the raw value. Confirmed assumption: real
  `GameSettings.ini`-style files use full-line comments only. Flagged for
  re-check once real R6 samples are available (C1/C4).
- Local verification: `Synex.Core` (now including the INI parser/writer)
  still builds cleanly offline (0 errors/warnings). The new test file
  needs CI (nuget.org blocked locally, same as prior steps) — traced
  every new test case by hand against the parser logic before pushing,
  in addition to that build check.

## VERIFY

- Confirmed: CI run for commit `54ba9bc` is green — both jobs passed,
  including `IniDocumentTests` (run 51308463850). No VERIFY item remains
  for B2 beyond the inline-comment assumption noted above (re-check at
  C1/C4 against real files).

## Files created by B2

- `src/Synex.Core/Settings/Ini/IniLine.cs`
- `src/Synex.Core/Settings/Ini/IniDocument.cs`
- `tests/Synex.Tests/Settings/Ini/IniDocumentTests.cs`
