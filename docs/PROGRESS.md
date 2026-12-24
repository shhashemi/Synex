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
- `B7` — done (this commit)
- `B8` — next

## Decisions / assumptions

- `Synex.Core.Settings.Apply`: `EditableSettingsDocument` wraps a B2
  `IniDocument` or B3 `KeyValuesDocument` behind one format-neutral shape
  (`Kind`, `Snapshot` = `ToSettingsDocument()`, `OriginalText`,
  `RenderWithUpdates(updates)` closing over the concrete document's own
  `WithUpdatedValues(...).Render()`), via `FromIni`/`FromKeyValues`
  factories — so `ApplyPlanner` never needs to know which format a file
  is. `ApplyPlan`/`FileChangePlan` hold, per file: original text, new
  text, an `Unchanged`/`Modified` status (by string comparison after
  rendering), and the `ChangedSettingIds` that actually differ (for the
  diff-preview screen, E6).
- `ApplyPlanner.Plan(documents, targetValuesById, selection)`: for each
  document, walks its *current* entries, keeps only the ones that are
  both selected (B6) and present in the target map, builds one update
  dictionary per file, and renders once. Unselected or not-in-target
  entries are left exactly as-is — the file's own `WithUpdatedValues`
  already guarantees comments/formatting/unrelated entries survive; the
  planner's job is choosing *which* updates to hand it.
- **Documented scope limit**: the planner only updates an *existing*
  line's value; it never fabricates a brand-new line for a setting that
  is selected and has a target value but is absent from the current file
  (B2/B3's `WithUpdatedValues` silently skips ids they can't find, so this
  is a deliberate pass-through, not an oversight). Flagged as VERIFY in
  code: revisit once real CS2/R6 samples are available (C1/C3/C4) whether
  every known setting always has a baseline entry in a freshly installed
  game, or whether B8/a later step needs an "append new entry" path.
- A file with zero relevant updates is still included in the plan, marked
  `Unchanged`, with `NewText == OriginalText` — callers see the full set
  of files considered, not just the ones that changed.
- Local verification: `Synex.Core` (including the new `Apply` namespace)
  builds cleanly offline (0 errors/warnings); hand-traced the new tests
  against the planner logic the same way as prior steps (nuget.org still
  blocked locally for the test project).

## VERIFY

- First CI run for B7 (commit `ab10828`) failed: one assertion in
  `ApplyPlannerTests` (`Plan_Updates_Only_Selected_Values_Across_Multiple_File_Formats`)
  compared `FileChangePlan.ChangedSettingIds` (an `ImmutableArray<SettingId>`)
  directly against a collection-expression literal. That made the
  compiler unify both sides to `ImmutableArray<SettingId>`, and
  `ImmutableArray<T>.Equals` is reference-based (compares the underlying
  array instance), not structural — so xunit reported "Collections
  differ" even though both printed identically. Fixed by comparing
  `.ToArray()` (plain `SettingId[]`) on both sides instead, which xunit
  compares element-by-element. No production code changed; verified the
  rest of the suite has no other direct `ImmutableArray<T>` vs. literal
  comparisons (grepped for `Assert.Equal([`).
- Confirmed: CI run for commit `7dc700b` is green — both jobs passed,
  including the fixed `ApplyPlannerTests` (run 51559816505).
- VERIFY (unrelated, see above): whether the planner ever needs to append
  a brand-new entry rather than only updating existing ones — revisit at
  C1/C3/C4 with real game files.

## Files created by B7

- `src/Synex.Core/Settings/Apply/EditableSettingsDocument.cs`
- `src/Synex.Core/Settings/Apply/ApplyPlan.cs`
- `src/Synex.Core/Settings/Apply/ApplyPlanner.cs`
- `tests/Synex.Tests/Settings/Apply/ApplyPlannerTests.cs`
