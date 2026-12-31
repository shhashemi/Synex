# Merge Log — synex

## Repo facts
- Default branch on GitHub: `dev` (not `main`)
- Merge commits allowed: yes (allow_merge_commit=true). Squash/rebase also allowed but WILL NOT be used.
- Branch protection on `main`: none found (no classic protection, no rulesets)
- delete_branch_on_merge: false

## M0 — Inventory (read-only), as of 2026-12-31

| Branch | Last commit (date) | Last commit msg | main...branch (behind/ahead) | Contains main? | Already merged into main? | Open PR | CI (head) |
|---|---|---|---|---|---|---|---|
| main | 2026-12-25 | Initial empty repository state | — | — | — | — | no checks (0 runs) |
| ui-redesign | 2026-12-31 | Z1: design doc, changelog and final visual checklist | 0 / 154 | yes | no | #2 → main (open) | success (build-windows-client, build-and-test-linux) |
| dev | 2026-12-31 | Merge branch 'ui-redesign' into dev | 0 / 155 | yes | no | #1 → main (open) | success (build-windows-client x2, build-and-test-linux x2) |
| changes-v2 | 2026-12-31 | R1.1: asset preparation pipeline (icon mask-crop, game visuals) | 0 / 157 | yes | no | none | **no CI runs at all (0 check-runs)** |
| diag/d4-window | 2026-12-27 | chore: diagnostic run of app settings | 0 / 97 | yes | no | none | **FAILURE** (check `run`) |

## Ancestry (ToC)
- All four branches share the same fork point with main: commit `c4386cd` (main's head, "Initial empty repository state").
- `ui-redesign` → is an ancestor of → `dev` (dev = ui-redesign + 1 commit, already merged via local merge commit "Merge branch 'ui-redesign' into dev")
- `dev` → is an ancestor of → `changes-v2` (changes-v2 = dev + 2 commits)
- `diag/d4-window` is **NOT** a descendant of dev's current head: it forked from an earlier point in dev's history.
  - dev...diag/d4-window: dev is 81 commits ahead, diag/d4-window has 23 unique commits not in dev.
  - Common ancestor with ui-redesign: `a6d15f5`

So the real dependency chain is:
```
main (c4386cd)
 └─ ui-redesign (PR #2)
     └─ dev (PR #1)  [already contains ui-redesign]
         └─ changes-v2  [already contains dev]
     └─ (earlier point in dev's history)
         └─ diag/d4-window  [23 unique commits, diverged, CI FAILING]
```

## Flags for M1 discussion
- `diag/d4-window` head CI is **failing** → per hard safety rules, must get explicit user OK before merging.
- `changes-v2` has **zero CI runs** (no workflow triggered yet) → ambiguous status, need user guidance before merging.
- Repo's GitHub default branch is `dev`, not `main` — merging everything into `main` per user's request will make `main` diverge from what GitHub shows as default. Flagging only, proceeding as instructed.
- Because `ui-redesign` ⊂ `dev` ⊂ `changes-v2`, merging `changes-v2` into main alone would already bring in ui-redesign's and dev's content. Need to decide: merge each separately in ancestry order (ui-redesign → dev → changes-v2) to preserve individual PR history/commits as 3 merge commits, vs. just merging changes-v2 (which is the plan's job in M1).
- `diag/d4-window` is independent-ish (not a descendant of dev's head) and will likely need conflict resolution against whatever main looks like after dev/changes-v2 land.

## Backups (M2) — not yet created
(pending user OK on M1 plan)

## Step status
- [x] M0 — inventory complete
- [ ] M1 — plan (pending)
- [ ] M2 — backups
- [ ] M3.. — per-branch merges
- [ ] M-last — final verification
