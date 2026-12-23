# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done
- `B3` — done
- `B4` — done
- `B5` — done (this commit)
- `B6` — next

## Decisions / assumptions

- `Synex.Core.Settings.Catalog`: `CatalogEntry` (stable `SettingId` +
  Persian `Label` + optional Persian `Description` + `SettingCategory` +
  `IsMachineSpecific`), `SettingsCatalog` (immutable lookup by
  `SettingId`, rejects duplicate ids, has a static `Empty`),
  `ClassifiedSettingEntry` (a `SettingEntry` plus its lookup result:
  `IsKnown`, `Category` — falls back to `Other` — `Label`,
  `IsMachineSpecific` — falls back to `false` for unknowns, since there's
  no catalog info to say otherwise), `SettingsClassifier.Classify` (one
  document, or several documents at once, preserving per-document order).
- The catalog itself is game-agnostic here — concrete Persian catalog
  data per game is added in C5–C8. `SettingId` already encodes the
  document kind, so one `SettingsCatalog` can in principle hold entries
  from several games/files without collision.
- Local verification: `Synex.Core` (including the new catalog/classifier)
  builds cleanly offline (0 errors/warnings); hand-traced the new tests
  against the classifier logic, same as prior steps (nuget.org still
  blocked locally for the test project).

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `SettingsClassifierTests` (known entry with full metadata, unknown entry
  falls back to Other, multi-document ordering, duplicate-id rejection,
  empty-label rejection).

## Files created by B5

- `src/Synex.Core/Settings/Catalog/CatalogEntry.cs`
- `src/Synex.Core/Settings/Catalog/ClassifiedSettingEntry.cs`
- `tests/Synex.Tests/Settings/Catalog/SettingsClassifierTests.cs`
