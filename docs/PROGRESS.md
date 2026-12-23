# Synex — Progress

## Step status

- `A1` — done
- `A2` — done
- `B1` — done
- `B2` — done
- `B3` — done
- `B4` — done (this commit)
- `B5` — next

## Decisions / assumptions

- Game-definition schema lives in `Synex.Shared.GameDefinitions` as plain
  DTOs with **no** dependency on `Synex.Core` (deserialized with
  `System.Text.Json`, in-box, no new NuGet packages): `GameDefinition`,
  `LauncherProcess`, `KnownRootKind` (the fixed, hardcoded families of
  account-root folders — `SteamUserData`, `UbisoftR6Documents`),
  `AccountSourceDefinition`, `SettingsStorageType` (`Ini`/`KeyValues`),
  `GameFileDefinition`.
- `Synex.Core` now has a `ProjectReference` to `Synex.Shared` (one-way;
  Shared must never reference Core back) and adds
  `Synex.Core.GameDefinitions.GameDefinitionLoader`: parses JSON, then
  validates (`GameId` format, non-empty `DisplayName`,
  `DefinitionVersion >= 1`, at least one file, each file's `DocumentKind`
  unique and prefixed with `"{GameId}."`), throwing
  `GameDefinitionValidationException` (all errors at once) on failure.
- **Allowed-root path safety check** (the core security property from the
  spec): a definition can only pick a file's root from the hardcoded
  `KnownRootKind` enum — never an arbitrary string — and
  `GameDefinitionLoader.IsSafeRelativePath` rejects a `RelativePath` that
  is empty, uses `\`, is rooted (starts with `/`), contains a drive
  letter, or has any `.`/`..`/empty segment. Implemented with manual
  string checks rather than `System.IO.Path`, since `Path.IsPathRooted`
  behaves differently per OS and this check must hold the same way
  whether it runs on the Linux server or the Windows client.
- Local verification: `Synex.Core` (including the new Shared reference,
  loader and validator) builds cleanly offline (0 errors/warnings); the
  new xunit tests were hand-traced against the loader logic, same as B2/B3
  (nuget.org still blocked locally for the test project).

## VERIFY

- VERIFY: confirm CI is green for this push, in particular
  `GameDefinitionLoaderTests` (valid definition accepted, malformed JSON,
  bad `GameId`s, prefix mismatch, duplicate `DocumentKind`, empty `Files`,
  and the `IsSafeRelativePath` theory covering traversal/absolute/drive-
  letter/backslash/empty-segment cases).

## Files created/changed by B4

- `src/Synex.Shared/GameDefinitions/GameDefinition.cs` (new)
- `src/Synex.Core/GameDefinitions/GameDefinitionValidationException.cs` (new)
- `src/Synex.Core/GameDefinitions/GameDefinitionLoader.cs` (new)
- `src/Synex.Core/Synex.Core.csproj` (added ProjectReference to Synex.Shared)
- `tests/Synex.Tests/GameDefinitions/GameDefinitionLoaderTests.cs` (new)
