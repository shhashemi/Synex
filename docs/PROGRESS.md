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
- `B9` — done (this commit)
- `C1` — next

## Decisions / assumptions

- `Synex.Core.Profiles`: `GameProfile` (immutable, "with"-style updates
  matching the rest of `Synex.Core.Settings`) + `ProfileDocument` (one
  file's exact original raw text per `DocumentKind` — "nothing is lost"
  per docs/SPEC.md; re-parsing with the right B2/B3 parser, chosen by the
  game definition's declared storage type, recovers everything needed for
  classification/diffing/apply-planning later). `Create` stamps both
  timestamps the same; `Restore` (used when loading from storage) tracks
  them independently; `WithName`/`WithDocuments` return new instances.
  Duplicate `DocumentKind`s and empty `Id`/`GameId`/`Name` are rejected.
- `ProfileSanitizer`: strips personal identifiers from raw text before
  sharing (F5/G4). Recognizes identifier *shapes* on its own — SteamID64
  (`\b7656119\d{10}\b`), GUID (covers Ubisoft account ids), and the
  username segment of a `...\Users\<name>\...` or `/home/<name>/...`
  path — plus any literal string the caller already knows about via
  `knownIdentifiers` (matched longest-first, so a short identifier that's
  a substring of a longer one never leaves a fragment). `Synex.Core` has
  no OS-specific way to know "the current account name" itself — that's
  the client's job (C2) to supply. `SanitizeProfile` applies this to every
  document and returns a new `GameProfile` (original untouched).
- `ProfileStorage`: JSON read/write via a private DTO (`required`
  properties, so `System.Text.Json` throws on a missing field — same
  separation pattern as B4's game-definition DTO vs. loader).
  `Serialize`/`Deserialize` work on plain strings; `SaveToFile`/
  `LoadFromFile` go through the B8 `IFileSystem` abstraction, writing via
  the same temp-file-then-atomic-move pattern as `ApplyExecutor` — this is
  a low-level single-file read/write, not the profile *library* (listing,
  naming convention, overwrite confirmation), which is step E3.
- Local verification: `Synex.Core` (including all of
  `Synex.Core.Profiles`) builds cleanly offline (0 errors/warnings).
  Traced every test by hand against the actual regex/serialization
  behavior (e.g. confirmed `System.Text.Json`'s indented-writer output
  format and exactly which digits a SteamID64/GUID pattern matches)
  rather than assuming it, after the B7 CI lesson about verifying
  mechanics, not just the end assertion — nuget.org is still blocked
  locally for the test project, so CI remains the real verification.
  One weak test (asserting a temp file was cleaned up, by checking a
  hardcoded path that could never have matched the actual randomly-named
  temp file) was caught during review and removed rather than left in as
  a false positive.

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `GameProfileTests`, `ProfileSanitizerTests` (SteamID64, GUID,
  Windows/Unix path username redaction, known-identifier longest-match,
  unchanged-text passthrough, whole-profile sanitize), and
  `ProfileStorageTests` (round trip, format-version marker, malformed/
  missing-field JSON, save/load through `InMemoryFileSystem`, overwrite).
- VERIFY (carried from B9's own scope note): revisit the sanitizer's
  recognized identifier shapes once real CS2/R6 samples are available
  (C1/C3/C4) in case an identifier appears in some other shape.

## Files created by B9

- `src/Synex.Core/Profiles/GameProfile.cs`
- `src/Synex.Core/Profiles/ProfileSanitizer.cs`
- `src/Synex.Core/Profiles/ProfileStorage.cs`
- `tests/Synex.Tests/Profiles/GameProfileTests.cs`
- `tests/Synex.Tests/Profiles/ProfileSanitizerTests.cs`
- `tests/Synex.Tests/Profiles/ProfileStorageTests.cs`
