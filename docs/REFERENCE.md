# UI reference

Image: `docs/reference/ui-reference.png` (1536x1024). A generated concept, not a
spec: it sets the visual language. Some of its text is garbled, and its sizes
and colours below are estimates by eye. Exact palette: REDESIGN_PLAN.md.

## Layout of the board

Four rounded frames on a near-black backdrop with diagonal red light streaks:
app Home (top left), app Game settings (top right), website hero (bottom left),
website games and sync banner (bottom right).

## Shared visual language

- **Colour:** near-black base with a warm red-plum cast. Red marks the primary
  action, the selected item, headings' small underline or chevron, and light.
  Text is white; secondary text is muted grey; success is green.
- **Glass:** dark translucent panels, 1px light border (brighter at the top
  edge), faint diagonal red reflections behind, soft shadow. Blur is subtle.
- **Glow:** tight red halo on the logo, active nav item, primary buttons and
  the selected game tile. Nowhere else.
- **Radius:** frames about 14, cards 10-12, buttons and rows 8, filters pill.
- **Icons:** thin white outline, round caps; filled for the active nav item and
  for the website's four red feature icons.
- **Type:** Persian geometric sans (Vazir fits). Very heavy large headings,
  medium labels, small grey captions. Latin brand "Synex" in bold.
- **Art:** dark tactical character, red rim light, dark scrim under text.

## App window (both screens)

RTL content, caption buttons top right.

- **Title strip** (left of the sidebar): logo and "Synex" at the far left,
  notification bell on Home.
- **Sidebar** (right, about 120px of 750): large logo over the wordmark,
  divider, then Home, Game settings, Profiles, Backups, Account, App settings.
  Each row is icon (right) and label. Active: red-tinted glass fill, red
  border, glow, and a thin red bar on the outer edge.
- **Sidebar foot:** sun icon with a red switch, divider, version line.

## Screen: Home

- Date with calendar icon at the top of the content.
- Two glass cards side by side: **Games** (right, narrower) and **Accounts**
  (left, wider). Card title has an icon and a short red underline.
- Game tile: square game icon, name, green dot and "installed". Selected tile
  has a red border and glow.
- Account row: person icon (right), name, green "active and connected" line,
  large green check disc (left). Empty area shows a big faded person icon.
- "Search again" outlined red button, bottom left of the Accounts card.
- Hint line with info icon under the cards: pick an account.

## Screen: Game settings

- Header band with character art fading into the background; large title on the
  right; left of it a red "Save profile" and an outlined "Read again".
- Full-width game field with the game icon.
- Pill filters with counts; the selected one is solid red.
- One glass list panel. Each row: setting name on the right, value in a small
  dark LTR chip left of centre, copy icon at the far left, hairline divider.

## Website

Header: logo left, download button, then nav links Home, Features, Games,
Support, About. Active link is white with a short red underline. (The frames
order these differently; follow RTL: brand right, Download left.)

**Hero:** text column on the right: small pill eyebrow, two-line huge headline
with one phrase in red, two lines of lead, red Download (Windows icon) and
outlined "Learn more" (play icon), then four red icons with one-line captions,
and a down-scroll arrow. Left: armed character over a fan of slanted game-art
panels with red light.

**Games:** heading with a red chevron, subtitle, a row of square art cards with
the name beneath, round previous/next arrows at the sides.

**Sync banner:** wide red-bordered glass card: heading, one line, red "Start"
pill with arrow; on the left a glowing cloud with the logo wired to a desktop
and a laptop.

## Screens mapped to the inventory

| Reference | Inventory items |
|---|---|
| App frame and sidebar | A01-A05, A27-A29 |
| Home | A06-A08 |
| Game settings | A09, A10 |
| Website header | W01 |
| Hero | W02, W05 |
| Games row | W08 |
| Sync banner | W09 (share code), W06 sync feature |

All other items have no reference frame; derive them from the shared language.

## Conflicts with the product

Proposed resolution in brackets; none is implemented yet.

1. **Valorant** art appears on the site. It is not supported. [Omit.]
2. Games row shows CS2 twice and carousel arrows. [CS2, R6 and "more soon"
   as a grid, no arrows.]
3. The character renders and hero art are not in the repo. [Use the existing
   CS2 and R6 banners with scrim and red light.]
4. Site nav has Home, Features, Games, Support, About; the site has only
   Tutorial and Download links. [Home `/`, Features and Games as anchors on the
   landing page, Support to FAQ, About to the footer; keep Tutorial.]
5. **Notification bell:** the app has no notifications. [Omit.]
6. **Copy icon** per setting row: the app has no copy action. [Needs a
   decision: add copy-value, or omit.]
7. **Sidebar switch** with a sun: there is no light theme. [Bind it to the
   existing "light appearance" setting, keeping it in Settings too; or omit.]
8. Settings screen shows a game field where the app has text search.
   [Keep search; put the game name and icon in the header.]
9. Filters merge "Mouse and game". The app has Mouse and "Crosshair and
   gameplay" as separate categories. [Keep the app's categories.]
10. Account card implies one account and a status "connected". [Keep real
    multi-account rows and real statuses.]
11. The app title strip repeats the brand beside the sidebar logo. [Brand in
    the sidebar only; keep page title and date.]
12. Hero captions claim speed and security; lead says "professional platform".
    [Keep the existing colloquial copy and true claims only.]
13. Palette in DESIGN.md (bg #0B0B0E, red #E0203A) differs from the plan
    (#09090D, #E51D3B). [Plan wins; apply in U1.1. Button contrast holds:
    white on #E51D3B is 4.6:1.]
