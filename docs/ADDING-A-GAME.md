# Adding a new game

Synex supports a game by adding data, not by changing code: a game
definition JSON (`data/definitions/<id>.json`) plus a Persian catalog JSON
(`data/catalog/<id>.json`). This is the checklist CS2 and R6 (C3–C8)
followed; use it the same way for a third game.

## 1. Gather facts with Synex.Probe (C1)

Run the probe tool on a PC that actually has the game installed:

```
dotnet run --project src/Synex.Probe -- --steam-path "C:\Program Files (x86)\Steam"
```

(`--cs2-path`/`--r6-path` override a specific game's folder if auto-detection
misses it.) It scans the likely Steam/Ubisoft locations and prints a
redacted structure report: file names, sizes and key names only, never
personal values. Save the output into `docs/PROBE-FINDINGS.md` (that is
where the existing key names for CS2/R6 are recorded) so later steps don't
need the game reinstalled to know what a key is called.

## 2. Pick a game ID and a known root

- `gameId`: lowercase letters/digits/underscores, starting with a letter
  (enforced by `GameDefinitionLoader.IsValidGameId`) — e.g. `"cs2"`, a new
  one might be `"valorant"`.
- `AccountSource.Kind`: one of `KnownRootKind`
  (`src/Synex.Shared/GameDefinitions/GameDefinition.cs`) — currently
  `SteamUserData` or `UbisoftR6Documents`. **A definition can only select
  one of these fixed, hardcoded root families, never an arbitrary path.**
  If the new game's account folder isn't either of those (e.g. a different
  launcher), a `KnownRootKind` value and its client-side resolver must be
  added first — that is the one case where a new game needs a code change,
  and it belongs in `Synex.Core`/`Synex.Client` (detection layer, C2),
  reviewed for the same path-safety guarantee as the existing two.

## 3. Write `data/definitions/<id>.json`

`launchersToClose` lists only the game's own executables (every variant, e.g.
anti-cheat or graphics API builds). Never list Steam, Ubisoft Connect or another
launcher: applying and restoring require only the game to be closed.

Shape (see `data/definitions/cs2.json` for a full example):

```json
{
  "definitionVersion": 1,
  "gameId": "valorant",
  "displayName": "<English game name>",
  "launchersToClose": [
    { "processName": "game.exe", "displayName": "<English game name>" }
  ],
  "accountSource": { "kind": "SteamUserData" },
  "files": [
    {
      "documentKind": "valorant.settings",
      "storageType": "Ini",
      "allowedRoot": "SteamUserData",
      "relativePath": "1234/local/settings.ini",
      "privateSettings": ["section.accountName"]
    }
  ]
}
```

Rules `GameDefinitionLoader.Validate`/`IsSafeRelativePath` will enforce (so
check these before committing, not after CI fails):

- Every `files[].documentKind` must start with `"<gameId>."` and be unique.
- `storageType` is `"Ini"` or `"KeyValues"` — whichever B2/B3 parser matches
  the real file format from step 1.
- `relativePath` is relative, forward-slash only, no drive letter, no `.`
  or `..` segment — this is the allowed-root safety check from
  `docs/SPEC.md`: a tampered definition can never make the client write
  outside the resolved account folder.
- `privateSettings` lists the full dotted path of every value that is
  personal data (account name, numeric IDs, free-text) — those are never
  shared, imported or applied to another account (`ProfilePrivacy`, G4a).

Add a couple of **sample files** under `data/definitions/` or
`tests/Synex.Tests` fixtures (redacted, matching what Probe found) and a
`GameDefinitionLoaderTests`/parser round-trip test, mirroring C3/C4.

## 4. Write `data/catalog/<id>.json`

One entry per setting worth labeling in Persian (see
`SettingsCatalogLoader`/`data/catalog/cs2.json`):

```json
{
  "gameId": "valorant",
  "entries": [
    {
      "documentKind": "valorant.settings",
      "path": ["section", "sensitivity"],
      "category": "Mouse",
      "label": "حساسیت موس",
      "description": "میزان حساسیت حرکت موس در بازی.",
      "machineSpecific": false
    }
  ]
}
```

- `documentKind` must match a `files[].documentKind` from step 3 (same
  `"<gameId>."` prefix check applies).
- `path` is the list of key segments (not a dotted string — key names can
  contain `.`).
- `category`: one of `SettingCategory` (`src/Synex.Core/Settings/...`) —
  check the enum for the current list before adding a new one.
- `machineSpecific: true` for anything tied to this PC (resolution,
  refresh rate, monitor index, GPU adapter) — the selective-apply UI (B6)
  and apply planner (B7) warn before carrying such a value to a different
  PC. Leave it `false` (or omit) for player preferences.
- Settings not in the catalog still work (the classifier shows them as
  "unknown", B5) — the catalog only adds Persian labels, it is not an
  allowlist. Split a large catalog across two batches (~40 settings each,
  like C5/C6) if it would exceed the step size cap.

## 5. Wire it up and sign it

- Nothing in client/server code needs to change to pick up a new game — both
  load `data/definitions/*.json` and `data/catalog/*.json` by folder
  (loaders above). Add the game's icon/logo asset per `docs/ASSETS.md` if
  the UI expects one.
- Before a real release: bump `definitionVersion` and re-run the F6 signing
  tool (`dotnet run --project src/Synex.Server -- definitions sign ...`,
  see `docs/PROGRESS.md`) so clients accept the new/changed definition.
- Add the game to `docs/TEST-CHECKLIST.md` and run it once on a PC that has
  the game installed before trusting it in production.
