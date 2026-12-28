# Synex — Binary assets to add manually

The GitHub tools used to build this repo commit text files only. The
binary assets below must be added by the maintainer directly (e.g. via
`git add` locally, or the GitHub web upload UI). Until each file exists,
the code is written to fall back gracefully (missing font → a bundled
system-safe fallback is used; missing icon → the project still builds,
just without a custom icon).

| Asset | Target path | Notes |
|---|---|---|
| Persian font (open license, e.g. Vazirmatn) | `src/Synex.Client/Assets/Fonts/Vazirmatn-Regular.ttf` (and other weights as needed) | Wired up in step D2 (font loader with fallback). Pick an OFL/open-license family so it can ship in the repo. |
| App icon (.ico, red rounded square / white "S" / cloud / sync arrows) | `src/Synex.Client/Assets/synex.ico` | Wired into `Synex.Client.csproj`'s `ApplicationIcon` once present; the csproj currently omits that property so the skeleton builds without it. |
| App icon, PNG variants (for the website / store listing) | `docs/assets/synex-icon-*.png` | Used by the public website (Phase F11) and any store listing later. |

## Definition-signing public key (text, not secret)

Path: `data/keys/definitions.public.pem`. Create the pair once with
`definitions keygen` (see docs/PROGRESS.md, F6), copy only the **public** file
there, commit it and rebuild the client. Never commit the private key. Without
this file the client uses only its bundled definitions.

Nothing else is expected to be binary for the lifetime of this plan —
game definitions, catalogs, and profiles are all JSON/text by design.
