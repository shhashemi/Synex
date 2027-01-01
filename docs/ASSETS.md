# Synex — Binary assets

Most binary assets now ship in the repo (added directly with `git`, not
through the text-only GitHub tools used for the rest of this project).
Only the signing key below still needs a manual, per-deployment step.

| Asset | Path | Notes |
|---|---|---|
| App icon | `src/Synex.Client/Assets/synex.ico` | Multi-resolution (16–256px), transparent rounded-square corners. Wired into `Synex.Client.csproj`'s `ApplicationIcon`. |
| App icon, PNG variants | `docs/assets/synex-icon-*.png` (16 to 1024px) | For the website, docs and any store listing. |
| Website favicon / PWA icons | `src/Synex.Server/wwwroot/favicon.ico`, `wwwroot/img/synex-{32,192,512}.png`, `wwwroot/img/synex-apple-touch.png` | Referenced from `_SiteLayout.cshtml`/`_AdminLayout.cshtml` `<head>`. |
| Persian font (Vazir, OFL-compatible) | `src/Synex.Client/Assets/Fonts/Vazir-{Regular,Medium,Bold}.ttf` | Loaded by `Themes/FontLoader.cs` (D2); falls back to a Windows font if a build is missing them. License: `src/Synex.Client/Assets/Fonts/LICENSE.txt`. |
| Persian font, web (woff2) | `src/Synex.Server/wwwroot/fonts/Vazir-{Regular,Medium,Bold}.woff2` | `@font-face`'d from `wwwroot/css/site.css` and the admin layout. License: `wwwroot/fonts/LICENSE.txt`. |

The font is "Vazir" by Saber Rastikerdar (public-domain changes over
Bitstream Vera / Apache-2.0 Roboto glyphs) — free to redistribute and
modify as long as the license file travels with it, which both copies
above do. If this font is ever swapped for another family, update the
family name in `FontLoader.cs`, `Typography.xaml`'s comment, `site.css`
and `_AdminLayout.cshtml` together — WPF and the browser both match font
files to a family name, not a file name, so a mismatch silently falls back
to the default font instead of erroring.

## Definition-signing public key (text, not secret)

Path: `data/keys/definitions.public.pem`. Create the pair once with
`definitions keygen` (see docs/PROGRESS.md, F6), copy only the **public** file
there, commit it and rebuild the client. Never commit the private key. Without
this file the client uses only its bundled definitions.

Nothing else is expected to be binary for the lifetime of this plan —
game definitions, catalogs, and profiles are all JSON/text by design.

## Changes v2 — source asset manifest (R0.1)

Source ZIP supplied by the user for the `changes-v2` plan (icon refresh,
R1; game visuals, R3). It had no separate notes file; all seven file
names were unambiguous on their own. Nothing needed to be asked about.
Originals are kept out of the repo under `assets-src/` (not yet
committed; staged for `tools/prepare-assets` in R1.1) and only the
*processed* outputs below will be committed as binaries, the same way as
the existing icon/font assets above.

| Source file | Size / alpha | Usage | Target (processed) |
|---|---|---|---|
| `SynexIcon.png` | 1254×1254, **opaque** (black margin, alpha 255 to the edges) | Synex brand mark — exe/window/taskbar icon, installer icon, favicon, OG image, header logo, admin panel, README | `src/Synex.Client/Assets/synex.ico` (replace), `src/Synex.Server/wwwroot/favicon.ico` + `img/synex-{32,192,512}.png` + apple-touch (replace), `docs/assets/synex-icon-*.png`, new `img/og-image.png` (1200×630) — needs mask-based black-margin removal per R1, not color-key (interior has near-black pixels touching the margin) |
| `CS2Icon.png` | 512×512, **opaque**, own orange/navy background (logo square, not a cutout) | Counter-Strike 2 icon next to the game name in the Windows app (game picker, profile library, apply flow, headers) | `src/Synex.Client/Assets/Games/cs2-icon-{16,24,32,48,64}.png` — straight resize, no masking needed |
| `CS2Banner.png` | 1920×620, opaque key art | CS2 card background on the website's supported-games section | `src/Synex.Server/wwwroot/img/games/cs2-banner-{480,960,1600}.{webp,jpg}` |
| `CS2Text.png` | 2008×468, transparent | "Counter-Strike 2" wordmark overlaid on the CS2 card, over a dark scrim | `src/Synex.Server/wwwroot/img/games/cs2-name.png` (trimmed) + `@2x` |
| `R6Icon.png` | 622×660, transparent | Rainbow Six Siege icon next to the game name in the Windows app | `src/Synex.Client/Assets/Games/r6-icon-{16,24,32,48,64}.png` |
| `R6Banner.png` | 1248×700, opaque key art | R6 card background on the website's supported-games section | `src/Synex.Server/wwwroot/img/games/r6-banner-{480,960,1600}.{webp,jpg}` |
| `R6Text.png` | 2172×540, transparent | "Tom Clancy's Rainbow Six Siege" wordmark overlaid on the R6 card, over a dark scrim | `src/Synex.Server/wwwroot/img/games/r6-name.png` (trimmed) + `@2x` |

Both banners are official game key art (Valve / Ubisoft), not Synex's own
IP — per R1/ASSETS rules they are only resized/format-converted/cropped,
never redrawn, and R3's website footer ("Synex is not affiliated with
Valve or Ubisoft...") must ship in the same step as the cards that use
them. The "more games soon" card has no source image — R3 asks for
*original* abstract vector art, produced directly as SVG/CSS in R4.2, not
from this ZIP.

Processing pipeline (crop/resize/format conversion/favicon+ico packing)
is built in R1.1 (`tools/prepare-assets`); this step only inventories the
inputs and fixes their destinations.

Status (R8.1a): icon, game icon and card images are committed. The R6
banner source is 1248 px wide, so its largest file is `r6-banner-1248.*`,
not `-1600`.
