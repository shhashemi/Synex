# Synex — Manual test checklist (offline milestone)

Needs Windows 10/11, the .NET 8 SDK and CS2 and/or R6 Siege that has been
started at least once.

Run: `dotnet run --project src/Synex.Client -c Release`

**Before applying anything**, copy the game's settings folder somewhere safe
(Steam `userdata\<id>\730`, or `Documents\My Games\Rainbow Six - Siege\<id>`).

## First run and shell

- [ ] With no `%APPDATA%\Synex\settings.json`, the welcome card shows on «خانه».
- [ ] «متوجه شدم» hides it, and it stays hidden after a restart.
- [ ] Text is Persian and right-to-left; the header shows today's Jalali date.
- [ ] Every entry of the side list opens its page without an error.

## Detection and viewing

- [ ] Installed games show «نصب شده»; your accounts are listed.
- [ ] «تنظیمات بازی» shows values that match the game; search and category
      chips work.
- [ ] «تنظیمات برنامه»: a wrong folder is rejected; the folder picker fills
      the box; an empty box returns to automatic detection.

## Profiles, apply, backups

- [ ] «ذخیره‌ی پروفایل» adds it to «پروفایل‌ها»; rename and delete work.
- [ ] The profile file in `%APPDATA%\Synex\profiles` has no player name or
      audio device names.
- [ ] Change one setting in the game, close the game (leave Steam / Ubisoft Connect open), then «اعمال…»:
      the preview lists that change and applying reports a backup folder.
- [ ] Start the game again: the old value is back (also with Steam Cloud on).
- [ ] With the game running, apply and restore are refused with a "close the game" message.
- [ ] With only the launcher running (Steam with steamwebhelper, Ubisoft Connect),
      apply and restore work, and the change survives cloud sync on the next game start.
- [ ] «پشتیبان‌ها» → «بازیابی» brings back the state before applying.

## Errors and logs

- [ ] Disconnect the network: everything above still works.
- [ ] Put a text file with a `.json` name in the profiles folder: the app
      still lists the other profiles.
- [ ] Put garbage in `settings.json`: the app starts with defaults.
- [ ] `%LOCALAPPDATA%\Synex\logs` contains no Windows user name or account id.

When something fails, send the newest log file and the step that failed.

## Share codes (needs a running server and sign-in)

- [ ] Signed out: creating or importing shows a sign-in hint.
- [ ] Create a code, copy it, and check it is listed with its expiry.
- [ ] Import it from a second account: a new profile appears, without the player name.
- [ ] Revoke the code: importing it again is refused.
