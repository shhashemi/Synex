# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done (this commit)
- `B2` — next

## Decisions / assumptions

- Settings model lives in `Synex.Core.Settings`: `SettingCategory` (the 6
  display groups from the spec, `Other` doubling as "Other/Advanced"),
  `DocumentKind` (a file's role within a game, e.g. `"cs2.user_keys"`),
  `SettingPath` (ordered segments locating a setting inside a document),
  `SettingId` (stable id = `"{documentKind}::{path}"`, human-readable by
  design), `SettingEntry` (one leaf key/value, raw string value, no type
  coercion), `SettingsDocument` (ordered, deduplicated entries for one
  document kind, with id/path lookup).
- Category is deliberately **not** a field on `SettingEntry`: B1 only
  defines the taxonomy. Attaching a category to a specific entry is the
  classifier's job (step B5), via catalog lookup by `SettingId`, falling
  back to `Other` for unknown keys.
- `RawValue` is always the exact string from the source file — no int/bool
  parsing here, so nothing can be lossy before the catalog (B5) adds
  typed, label led interpretation on top.
- Local verification: installed the .NET 8 SDK in this sandbox and
  confirmed `Synex.Core` and `Synex.Shared` **build cleanly** (0 errors,
  0 warnings) using an offline NuGet config, since `nuget.org` is blocked
  by this session's network policy. The new test project
  (`Synex.Tests/Settings/SettingsModelTests.cs`) needs xunit packages from
  nuget.org and could not be restored/run locally — CI covers that.

## VERIFY

- Confirmed: CI run for commit `65a02fb` is green — both jobs passed,
  including `SettingsModelTests` (run 51307454861). No VERIFY item
  remains for B1.

## Files created by B1

- `src/Synex.Core/Settings/SettingCategory.cs`
- `src/Synex.Core/Settings/DocumentKind.cs`
- `src/Synex.Core/Settings/SettingPath.cs`
- `src/Synex.Core/Settings/SettingId.cs`
- `src/Synex.Core/Settings/SettingEntry.cs`
- `src/Synex.Core/Settings/SettingsDocument.cs`
- `tests/Synex.Tests/Settings/SettingsModelTests.cs`
