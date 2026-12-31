# Synex — Design system

Scope: visual and motion only. Website (Razor) and Windows app (WPF) share
these values.

## Where it lives

- Web: `wwwroot/css/tokens.css` (values), `site.css` (base, layout), per-area
  files (`landing`, `pages`, `components`, `admin`, `motion`) and
  `wwwroot/js/{site,motion}.js`.
- App tokens: `Themes/{Colors,Typography,Layout,Motion,Icons}.xaml`.
- App controls: `Themes/Controls.xaml` (buttons, inputs, toggle, checkbox,
  combo box, scrollbar, tooltip, lists, cards); `Themes/Surfaces.xaml`
  (dialog, toast, progress, skeleton).
- App motion: `Motion/MotionBehaviors.cs` (page transition, list stagger,
  press feedback, busy pulse), gated by `IMotionService` and window state.
  New animations go through it.
- Font: the repo ships **Vazir**; "Vazirmatn" is first in the web stack if
  added later.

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
| #FFF0F0 | #FFDCDD | #FFB8BA | #FF8F94 | #FF555C | #FF0A16 | #E3000F | #C2000D | #9C000A | #6B0A10 | #3D0306 |

Neutrals:

| Token | Hex | Use |
|---|---|---|
| bg | #0B0809 | page / window |
| surface-1 | #120E0F | sidebar, header |
| surface-2 | #191415 | cards, inputs |
| surface-3 | #221B1D | hover, popups |
| border | #302729 | dividers, card edges (decorative) |
| border-strong | #776D70 | input and control edges |
| text-disabled | #776D70 | disabled only |
| text-muted | #A2A2AE | secondary text |
| text | #F4F4F6 | primary text |

Semantic: success #3DDC84, warning #F2B33D, danger #FF7A59, info #5AB4FF.
Danger is orange-red to differ from brand red; always add an icon or text.

Contrast rules:
- White on red-600 is 4.9:1: primary buttons. Hover is red-700 (6.4:1) plus
  glow, pressed is red-800.
- red-600 as text on bg is only 4.1:1. Links and red text use red-300.
- border-strong is at least 3:1 on every surface.

Effects: accent gradient 135deg red-600 → red-800 (white text allowed; no small text
on red-500). Glow `0 0 32px rgba(255,10,22,.35)`. Motif (from the logo): black-to-red glow. Ambient: faint red radial
gradient on bg.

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
- Radius: sm 6, md 10, lg 14, xl 20, pill 999.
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
