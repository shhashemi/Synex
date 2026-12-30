# Synex — final visual checklist

CI builds the app but never runs it: every app item needs a Windows run.

## App: general
- [ ] Starts with no XAML errors; open every page and both dialogs.
- [ ] 100/125/150/200% DPI, and the 860x560 minimum (opens at 1120x680).
- [ ] RTL: sidebar on the right; Latin ids, paths, keys and codes LTR.
- [ ] Keyboard only (focus always visible, Enter/Esc in dialogs) and Narrator.
- [ ] Task Manager: CPU/GPU near zero when idle and minimized.
- [ ] Text stays sharp across monitors (no `app.manifest`, system DPI aware).

## App: motion
- [ ] Page fade/slide, list stagger (once, not on scroll or search), button
  press, pulsing busy bar while applying.
- [ ] "Light appearance" on, or Windows animations off: nothing moves; the
  update banner has no shadow under "Light appearance".

## App: screens
- [ ] Controls: hover, pressed, disabled, tri-state checkbox, scrollbars,
  tooltips, light-appearance switch.
- [ ] Home: welcome card leaves the lists usable; install dot, account
  check/warning icons, empty accounts.
- [ ] Current settings: search placeholder and caret, category pills, long
  values, large files scroll smoothly.
- [ ] Profiles: rows, empty state, disabled actions, share panel fits; save
  and rename dialogs.
- [ ] Apply: tree arrows and counts; preview headers line up; long backup
  path wraps.
- [ ] Backups: rows, empty state, restore messages.
- [ ] Account: email step, code step, Google wait and cancel, plan box and
  upgrade prompt.
- [ ] Sidebar ad slot, red update dot and update banner.

## Website
- [ ] 360/768/1280/1920: mobile menu, motion, FAQ, tutorial steps,
  `/error/404`.
- [ ] Admin: tables as cards on a phone, forms save as before, logout.
- [ ] Canonical and og:/twitter: tags; `cache-control` on css/js,
  `content-encoding` on pages; `/robots.txt`, `/sitemap.xml`.
- [ ] Lighthouse/axe audit (not run yet).

## Confirm before release
- [ ] The landing page presents sync and share codes as available.
- [ ] `https://synex.app` in robots.txt/sitemap.xml is the real domain.
