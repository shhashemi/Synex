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

## M1 decisions (user)
- `changes-v2`: user said not important, deleted. Backed up first as `backup/20261231-changes-v2` (SHA `466254d`, verified match). **Branch deletion itself was blocked by this session's proxy (both GitHub API DELETE and `git push --delete` returned HTTP 403)** — exact PowerShell commands were given to the user to delete it from their own machine. As of now `changes-v2` still exists on GitHub.
- `diag/d4-window`: CI failing — **still pending explicit user OK to merge**. Not included in M2 backups yet, not merged.

## Backups (M2) — created
| Branch | Backup branch | SHA | Verified match |
|---|---|---|---|
| main | backup/20261231-main | c4386cd9d53ffd8c820a791ec507982b4e60aa58 | yes |
| ui-redesign | backup/20261231-ui-redesign | 935bc5d50760f8700ef6937c1f4b7bee0d945c80 | yes |
| dev | backup/20261231-dev | e83d01dedcf8e86bfc71c1049256d36254163e7c | yes |
| changes-v2 (deleted branch, kept as backup only) | backup/20261231-changes-v2 | 466254db4709f80add0d68f7d5bcdcfeeeb23d5d | yes |

Backup for `diag/d4-window` NOT yet created — waiting on user decision whether to merge it at all.

## M3 — merges

### ui-redesign → main — DONE
- User decision: merge ui-redesign + dev now; skip diag/d4-window for now (option B).
- PR #2 (ui-redesign → main), mergeable_state=clean, CI green.
- Merged via `gh api PUT .../pulls/2/merge` with merge_method=merge (merge commit, no squash/rebase).
- Merge commit: `687b24b758cc4711dcda2d447ca87f7149a8e64b`
- CONTENT CHECK:
  - `git merge-base --is-ancestor origin/ui-redesign origin/main` → YES, fully contained.
  - Files removed vs backup/20261231-main: none.
  - Files added: 343 (all creates — main was an empty-repo-state baseline).
- Result: clean, nothing lost.

### dev → main — DONE
- Fresh backup taken first: `backup/20261231-main-post-ui-redesign` = 687b24b (verified).
- PR #1 (dev → main), mergeable_state=clean, CI green.
- The only commit dev had beyond main was dev's own "Merge branch 'ui-redesign' into dev" — identical tree to main after step 1, so 0 file changes.
- Merged via `gh api PUT .../pulls/1/merge` with merge_method=merge (merge commit).
- Merge commit: `0448aaecb83851b64e1e382a8e1640845e228b69`
- CONTENT CHECK:
  - `git merge-base --is-ancestor origin/dev origin/main` → YES, fully contained.
  - Files removed vs backup/20261231-main-post-ui-redesign: none. Files changed: 0.
- Result: clean, nothing lost.

### changes-v2 — deleted per user request (see M1 decisions), backed up only.
### diag/d4-window — skipped (CI failing), user chose option B. Not merged, not backed up yet.

## Step status
- [x] M0 — inventory complete
- [x] M1 — plan agreed (changes-v2 removed/deleted by user; diag/d4-window skipped per user)
- [x] M2 — backups created for main, ui-redesign, dev (+ changes-v2 kept as backup only)
- [x] M3a — ui-redesign → main merged (687b24b), content check passed
- [x] M3b — dev → main merged (0448aae), content check passed
- [ ] M-last — final verification (covers only ui-redesign + dev, since diag/d4-window and changes-v2 were excluded by user decision)
