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
- `B8` — done (this commit)
- `B9` — next

## Decisions / assumptions

- `Synex.Core.Settings.Apply` gains: `IFileSystem` (the minimal surface
  the executor needs: exists/read/write/move/delete/createDirectory/
  combinePath), `PhysicalFileSystem` (real `System.IO` implementation —
  pure .NET, cross-platform, so it is fine to live in Core even though in
  practice only the Windows client will use it for real paths),
  `InMemoryFileSystem` (dictionary-backed test double with hooks —
  `FailMoveToDestination`, `TamperAfterMove` — to simulate a failed write
  or a corrupted verify without touching a real disk; also usable later
  for a dry-run/preview apply with no disk writes), `IClock`/`SystemClock`/
  `FixedClock` (so backup folder timestamps are deterministic in tests),
  `BackupManifest`/`BackupManifestEntry` (per-file backup record: original
  path + backup path, or no backup path if the file did not exist before
  apply), and `ApplyExecutor`.
- `ApplyExecutor.Execute(plan, filePaths, backupRootDirectory)`: for every
  **modified** file in a B7 `ApplyPlan` (unchanged files are skipped
  entirely, untouched) — back up the current content if the file exists
  (timestamped folder named `yyyyMMdd_HHmmss_fff`), write the new text to
  a unique temp path in the same "directory" and atomically `Move` it
  over the original (same-volume rename is the property that makes this
  effectively atomic), then read the result back and compare to what was
  meant to be written. On a mismatch, it **auto-restores that one file**
  from its backup (or deletes it, if it had no backup because it did not
  exist before) and reports that file as `Failed` with why. One file
  failing does not stop the others — files are independent, and the
  executor does not decide whether it was safe to run at all (that is the
  apply flow's job, step E7).
- `ApplyExecutor.Restore(manifest)` is the one-click restore (step E8):
  same atomic-write approach in reverse for every entry in a
  `BackupManifest`. VERIFY (flagged in code): restoring an entry that had
  no backup means **deleting** the file apply created — the E8 UI should
  warn before doing that, since the user may have edited it by hand since.
- Local verification: `Synex.Core` (including the new `IFileSystem`/
  `ApplyExecutor` code) builds cleanly offline (0 errors/warnings); hand-
  traced every new test, including the trickier "verification fails, then
  auto-restore succeeds" scenario (the test's tamper hook corrupts the
  file only on its *first* `Move` call so the restore's own `Move` isn't
  re-corrupted) — a lesson carried over from the B7 CI failure, where a
  test's intent didn't match xunit's actual comparison semantics; this
  time traced the *scenario's* mechanics step by step instead of just the
  assertion. nuget.org is still blocked locally for the test project, so
  CI remains the real verification.

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `ApplyExecutorTests` (backup+write+verify success, no-backup-for-new-
  file, only-modified-files-touched, missing-path throws, move failure
  keeps original, verify-failure auto-restore, explicit Restore for both
  the backed-up and the no-backup/delete case).
- VERIFY (carried, see above): the restore-deletes-file-with-no-backup
  behavior should get a confirmation prompt in the E8 UI.

## Files created by B8

- `src/Synex.Core/Settings/Apply/IFileSystem.cs`
- `src/Synex.Core/Settings/Apply/InMemoryFileSystem.cs`
- `src/Synex.Core/Settings/Apply/IClock.cs`
- `src/Synex.Core/Settings/Apply/BackupManifest.cs`
- `src/Synex.Core/Settings/Apply/ApplyExecutor.cs`
- `tests/Synex.Tests/Settings/Apply/ApplyExecutorTests.cs`
