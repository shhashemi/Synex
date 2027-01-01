# Synex — Design system

Scope: visual and motion only. Website (Razor) and Windows app (WPF) share
these values. Visual language: [REFERENCE.md](REFERENCE.md).

## Where it lives

- Web: `wwwroot/css/tokens.css` (values), `site.css` (base, layout), per-area
  files (`landing`, `pages`, `components`, `admin`, `motion`) and
  `wwwroot/js/{site,motion}.js`.
- App tokens: `Themes/{Colors,Typography,Layout,Motion,Icons}.xaml`.
- App controls: `Themes/Controls.xaml` (buttons, inputs, toggle, checkbox,
  combo box, scrollbar, tooltip, lists, cards); `Themes/Surfaces.xaml`
  (dialog, toast, progress, skeleton).
- App motion: `Motion/MotionBehaviors.cs` (page transition, list stagger,
  press feedback, hover lift,
  panel entrance, busy pulse), gated by `IMotionService` and window state.
  New animations go through it.
- Font: the repo ships **Vazir**; "Vazirmatn" is first in the web stack if
  added later.

## Web components

In `components.css` unless noted; used by later page steps.

- Buttons: `.button` (site.css), `--secondary`, `--sm`, disabled state.
- Cards: `.card` (site.css), `.glass`, `.bento` with `__wide/__half/__large`.
- Inputs, `.field`, alerts, empty state.
- `.chip` (`aria-pressed` / `aria-current`), `.tabs` + `.tab` (`aria-selected`).
- `<dialog class="modal">`, `.toast-region` + `.toast` (`--success`, `--error`).
- Icons: `.icon` with the sprite `Pages/Shared/_Icons.cshtml`.
- Nav: glass sticky header with a glowing active underline (site.css).

Tabs, modals and toasts are styles only; add behaviour with the first page
that needs it.

App style keys: `Style.Card`, `Style.CardInteractive`, `Style.ChipList`,
`Style.Dialog`, `Style.Toast*`, `Style.Skeleton`, `Style.EmptyState(.Icon)`,
`Style.Alert*`.

## Principles

1. Dark only. There is no light colour scheme; "ظاهر سبک" means light effects.
2. Red is for action, selection and brand. Large areas stay neutral.
3. Depth comes from surface steps and 1px borders first, shadow and glow second.
4. RTL first: use start/end, never left/right; directional motion and arrows
   mirror. Latin ids, paths and share codes stay LTR.
5. Motion explains a change, then stops. No idle loops in the app; the only
   loop is the busy pulse while work is running.

## Colour

Red (brand is 600):

| 50 | 100 | 200 | 300 | 400 | 500 | 600 | 700 | 800 | 900 | 950 |
|---|---|---|---|---|---|---|---|---|---|---|
| #FFF0F2 | #FFDCE0 | #FFB8C0 | #FF8A98 | #F8586D | #FF2949 | #E51D3B | #C4162F | #9F1128 | #6B1222 | #3D0610 |

Neutrals:

| Token | Hex | Use |
|---|---|---|
| bg | #09090D | page / window |
| surface-1 | #111116 | secondary background: sidebar, header |
| surface-2 | #1B1A22 | elevated: cards, inputs |
| surface-3 | #24222D | hover, popups |
| border | #2E2B37 | dividers, card edges (decorative) |
| border-strong | #6E6E7A | input and control edges |
| text-disabled | #6E6E7A | disabled only |
| text-muted | #9997A3 | secondary text |
| text | #F5F5F7 | primary text |

Semantic: success #36D69A, warning #F2B33D, danger #FF7A59, info #5AB4FF.
Danger is orange-red to differ from brand red; always add an icon or text.

Contrast rules:
- White on red-600 is 4.6:1: primary buttons. Hover is red-700 (6.0:1) plus
  glow, pressed is red-800.
- White on red-500 is 3.7:1: no text on the bright red.
- red-600 as text is only 4.3:1 on bg and less on cards. Links and red text
  use red-300.
- text-muted is at least 5.4:1 and border-strong at least 3:1 on every surface.

Effects: accent gradient 135deg red-500 → red-700 (decorative). Glow
`0 0 24px rgba(229,29,59,.38)`. Ambient: two faint red radial gradients on bg.
Brand glow (black core to red edge, matching the icon):
`--gradient-brand-glow` on the web, `Brush.BrandGlow` in the app.

## Liquid glass

| Part | Value |
|---|---|
| fill | rgba(30,25,34,.75); opaque fallback #1B1A22 |
| edge | 1px white 9%; accent edge red 45% |
| highlight | 1px inner top line, white 8% |
| sheen | white 6% fading out by 40%, from the top |
| shadow | `0 12px 32px rgba(0,0,0,.38)` |
| blur | 16px, web only |

- Web: `.glass`, plus `.glass--accent` for key interactive elements. Opaque
  without `backdrop-filter` and with reduced transparency. Do not nest glass or
  put it on long lists.
- App: no live blur. `Themes/Glass.xaml` (`Brush.Glass.*`, `Brush.Glow.Accent`,
  `Brush.Ambient`), referenced with DynamicResource; `Glass.Flat.xaml` replaces
  them in Light appearance and reduced motion.

## Typography

Family: Vazirmatn, Vazir, "Segoe UI", Tahoma. Weights 400 / 500 / 700.

| Role | Web (fluid, 360→1920) | App (DIP) | Weight |
|---|---|---|---|
| display | clamp(2rem, 1.4rem + 2.8vw, 4rem) | 32 | 700 |
| h1 | clamp(1.65rem, 1.35rem + 1.3vw, 2.6rem) | 28 | 700 |
| h2 | clamp(1.3rem, 1.15rem + .7vw, 1.8rem) | 20 | 700 |
| h3 | 1.15rem | 16 | 500 |
| body | 1rem | 14 | 400 |
| caption | .85rem | 12 | 400 |

Line height: 1.9 body, 1.4 headings. No letter spacing on Persian. UI copy
uses Persian numerals; data values are shown as they arrive.

## Spacing, radius, elevation

- Spacing (px/DIP): 4, 8, 12, 16, 24, 32, 48, 64, 96.
- Radius: sm 6, md 8 (buttons, inputs, rows), lg 12 (cards), xl 16 (frames),
  pill 999.
- Elevation: 0 flat; 1 `0 1px 2px rgba(0,0,0,.4)`; 2 `0 8px 24px
  rgba(0,0,0,.45)`; 3 `0 24px 64px rgba(0,0,0,.55)`.
  App: prefer layered borders; DropShadowEffect only on small popups/dialogs.

## Motion

| Duration | ms | Use |
|---|---|---|
| instant | 80 | press |
| fast | 140 | hover, focus |
| base | 220 | popups, toggles |
| slow | 360 | page and card entrance |
| slower | 600 | hero only |

| Easing | cubic-bezier |
|---|---|
| standard | .2, 0, 0, 1 |
| decelerate (enter) | .05, .7, .1, 1 |
| accelerate (exit) | .3, 0, .8, .15 |
| overshoot (small elements) | .34, 1.4, .64, 1 |

WPF KeySpline cannot exceed 0..1, so overshoot is `BackEase` there.
Stagger 40ms per item, at most 8 items. Travel 8–24px.

Reduced motion / Light appearance: no movement, scale, stagger, blur, glow or
big shadow; only colour and opacity changes of 100ms or less.

## Icons

24×24 grid, 1.75 stroke, round caps. Inline SVG on the web, `Geometry`
resources in the app. No icon fonts, no raster art.
