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

## Changes plan — source asset manifest (R0.1)

User-supplied ZIP (folder `Synex/`, no notes file). Sources are processed by
`tools/prepare-assets` (R1.1); only processed outputs are committed. Target
paths are planned and may gain sizes in R1.1.

| Source | Size / alpha | Usage | Target |
|---|---|---|---|
| `SynexIcon.png` | 1254×1254, opaque, black margin | App/site icon, installer, favicon, header, OG image, admin, README (R1) | `src/Synex.Client/Assets/synex.ico`, `src/Synex.Server/wwwroot/favicon.ico`, `wwwroot/img/synex-{32,192,512}.png`, `wwwroot/img/synex-apple-touch.png`, `wwwroot/img/og-image.png`, `docs/assets/synex-icon-*.png` |
| `CS2Icon.png` | 512×512, opaque | CS2 icon next to the game name in the app | `src/Synex.Client/Assets/Games/cs2-icon-{16,24,32,48,64}.png` |
| `R6Icon.png` | 622×660, transparent | R6 icon next to the game name in the app | `src/Synex.Client/Assets/Games/r6-icon-{16,24,32,48,64}.png` |
| `CS2Banner.png` | 1920×620, opaque | CS2 website card background | `src/Synex.Server/wwwroot/img/games/cs2-banner-{480,960,1600}.{webp,jpg}` |
| `R6Banner.png` | 1248×700, opaque | R6 website card background (no upscaling past 1248) | `src/Synex.Server/wwwroot/img/games/r6-banner-{480,960,1248}.{webp,jpg}` |
| `CS2Text.png` | 2008×468, transparent | CS2 name on the card; **dark letters recolored white** (user request), orange "2" kept | `src/Synex.Server/wwwroot/img/games/cs2-name.png`, `cs2-name@2x.png` |
| `R6Text.png` | 2172×540, transparent | R6 name on the card | `src/Synex.Server/wwwroot/img/games/r6-name.png`, `r6-name@2x.png` |

The "more games soon" card uses original vector art (no source file).
