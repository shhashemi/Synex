# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done
- `B3` — done
- `B4` — done
- `B5` — done
- `B6` — done (this commit)
- `B7` — next

## Decisions / assumptions

- `Synex.Core.Settings.Selection`: `SettingsSelection` is the single
  source of truth — an immutable set of selected `SettingId`s, with
  `ToIdStrings`/`FromIdStrings` for serializer-agnostic round-tripping
  (plain `IReadOnlyList<string>`, sorted for stable diffs). Whole-category
  and "select everything" toggles are **not** separate state: a caller
  gets the relevant ids from `SettingSelectionTree.IdsInCategory`/`AllIds`
  and calls `WithSelected`/`WithDeselected` in bulk, so there is never a
  conflict between a category checkbox and its individual settings.
- `SettingSelectionTree.Build(classifiedEntries, selection)` groups B5's
  `ClassifiedSettingEntry` list by category (fixed display order:
  KeyBindings, Video, Audio, Mouse, CrosshairGameplay, Other-last;
  categories with no entries are omitted) and computes a `TriState`
  (`None`/`Partial`/`All`) per category and overall. This is a cheap,
  recomputed read model for the UI (E5), not persisted state.
- `SettingsDiffEngine.Diff(current, target, selection)` compares entries
  by id and reports `Unchanged`/`Changed`/`Added`/`Removed` — **only**
  for ids the selection contains; an unselected setting never appears in
  the diff even if current and target disagree, matching "diff engine
  honoring the selection" from the plan.
- Added `SettingId.FromValue(string)` to B1's `SettingId` (previously only
  buildable via `Create(documentKind, path)`) so a persisted selection's
  id strings can be turned back into `SettingId`s; the id stays opaque at
  this layer, no re-parsing/validation against a real document kind.
- Local verification: `Synex.Core` (including the `SettingId` change and
  the new selection/diff model) builds cleanly offline (0
  errors/warnings); hand-traced the new tests against the logic, same as
  prior steps (nuget.org still blocked locally for the test project).

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `SettingsSelectionTests` (select/deselect, bulk ops, id round trip,
  tri-state None/Partial/All, fixed category order) and
  `SettingsDiffEngineTests` (changed/added/removed/unchanged, selection
  filtering).

## Files created/changed by B6

- `src/Synex.Core/Settings/SettingId.cs` (added `FromValue`)
- `src/Synex.Core/Settings/Selection/SettingsSelection.cs` (new)
- `src/Synex.Core/Settings/Selection/SettingSelectionTree.cs` (new)
- `src/Synex.Core/Settings/Selection/SettingsDiffEngine.cs` (new)
- `tests/Synex.Tests/Settings/Selection/SettingsSelectionTests.cs` (new)
- `tests/Synex.Tests/Settings/Selection/SettingsDiffEngineTests.cs` (new)
