# Synex — Progress

## Step status

- Done: `A1`, `A2`, `B1`–`B9`, `C1`, `C2`, `C2b`, `C3`, `C4`, `C5`,
  `C6`, `C7`, `C8`, `D1`, `D2`, `D3`, `D4`, `E1`, `E2`, `E3`, `E4`, `E5`, `E6`, `E7`, `E8`, `E9`
- Next: `E10` (offline milestone; PR #1 from `dev` is already open)

## Decisions / assumptions

- `GameAccount.AccountId`/`RootPath` are personal data; never upload or log.
- Real-install key names: `docs/PROBE-FINDINGS.md`. CS2 convars may end in
  `$N`; `video.cfg` keys contain dots. R6 has no key bindings in
  `GameSettings.ini`; GPU/CPU/monitor keys flagged machine-specific in the
  catalog (C7/C8).
- **Must do** in E/F: enforce `PrivateSettings` (CS2 player name, R6 audio
  devices) on share/import/apply. E3 already strips them on save.
- Views are mapped in `Views/PageTemplates.xaml`. Window subclasses need an explicit `Style`.
  Theme dictionaries using `StaticResource` must merge `Colors.xaml`.
- Log: `%LOCALAPPDATA%\Synex\logs`.
- E6: preview shows changed and missing-in-target settings; missing ones
  are never written.
- E7: backups in `%LOCALAPPDATA%\Synex\backups\<gameId>\<utc>\` with
  `manifest.json`. Restore only accepts detected accounts' settings files
  and first saves a `_before_restore` backup. Old backups are never pruned.
- E3: profiles in `%APPDATA%\Synex\profiles\<guid>.json`; private and
  redacted settings are removed lines, so apply keeps the target value.
  Files not named after their id are ignored.
- E1: definitions are embedded in the client; the chosen game/account is in
  `SelectionContext.Current` (null if the account has no settings files).

## VERIFY

- E9 folder picker dialog is untested.
- Games write UTF-8 without BOM (apply drops a BOM; non-UTF-8 files are
  refused). Apply on a real install, including Steam cloud sync.
- CS2 convar `$N` suffixes are the same across accounts (else shown as missing).
- Client tested only against a fake Steam folder on CI.
- Screen layout and RTL not yet seen by eye.
- R6/CS2 setting meanings inferred from key names alone (not confirmed in
  the Probe report): R6 sensitivity keys, R6 `DynamicRangeMode`/
  `StunVFXMode`/`TinnitusSFXMode`/`HearingFatigueAid`, CS2 crosshair keys
  (`cl_crosshairsize` vs `cl_crosshair_length` family), which video/quality
  values are hardware-dependent, CS2 bind key names (`CTRL`/`ALT`/`TAB`/
  `SPACE`/`MOUSE2`/`MOUSE5`), where R6 stores key bindings.
- Steam/Ubisoft `Launcher\Installs` registry values; `userdata` folders
  are non-zero 32-bit ids, R6 folders are GUIDs; R6 Steam app id 359550;
  process names `cs2.exe`, `RainbowSix.exe` (may differ per renderer),
  `upc.exe`.
- Client classes and view models have no unit tests.

## Files created per step

- C1–D4: see the fixed folders.
- E1: `Core/Detection/GameScanner.cs`, `Client/Services/BuiltInDefinitions.cs`,
  `SelectionContext.cs`, `Views/GamePickerView.xaml`.
- E2: `Core/Settings/Viewing/*`, `CurrentSettingsPageViewModel.cs`,
  `CurrentSettingsView.xaml`.
- E3: `Core/Profiles/ProfileSnapshotBuilder.cs`, `ProfileRepository.cs`,
  `IProfileNameDialog.cs`, `SaveProfileViewModel.cs`, `SaveProfileDialog.xaml`.
- E4: `ProfileLibraryPageViewModel.cs`, `ProfileLibraryView.xaml`,
  `IConfirmDialog.cs`.
- E5: `Core/Profiles/ProfileEntries.cs`, `PrivateSettingRules.cs`,
  `Client/Services/ApplySession.cs`, `ViewModels/SelectionTreeViewModel.cs`,
  `ApplyPageViewModel.cs`, `Views/SelectionTreeView.xaml`, `ApplyView.xaml`.
- E6: `Core/Profiles/DiffPreview.cs`, `ViewModels/DiffPageViewModel.cs`,
  `Views/DiffView.xaml`.
- E7: `Core/Settings/Apply/ApplyFlow.cs`, `BackupManifestStorage.cs`,
  `ViewModels/ApplyRunViewModel.cs`.
- E8: `Core/Settings/Apply/BackupLibrary.cs`, `Client/Services/AppPaths.cs`,
  `BackupsPageViewModel.cs`, `BackupsView.xaml`.
- E9: `Client/Services/PathOverrides.cs`, `SettingsView.xaml`,
  `Core/Detection/PathOverrideRules.cs`.
