# Synex — UI redesign plan

Format: ID | goal. Branch: `ui-redesign`. One PR to main at the end of each phase.

## Phase U - Design system
U0.1 | Audit the current website styles and app themes/views (short summary only), create branch, write docs/DESIGN.md (principles, color scale for red + neutrals + semantic colors, typography scale, spacing, radius, elevation, motion tokens: durations and easings), docs/UI_PLAN.md, docs/UI_PROGRESS.md
U0.2 | Website tokens: CSS custom properties file, fluid type, spacing, radius, elevation, motion tokens, dark/neutral surfaces, base reset and utilities
U0.3 | App tokens: WPF resource dictionaries (colors, brushes, typography, spacing, radii, motion durations/easings, vector icon set as Geometry resources)

## Phase W - Website
W1 | Base layout: responsive header/nav (mobile menu), footer, container and grid utilities
W2 | Landing hero: strong headline, animated background (CSS/SVG only), animated product illustration (SVG), CTA buttons with micro-interactions
W3 | Landing sections: features, how it works (steps), supported games, 6-digit share-code showcase, Free vs Pro, FAQ accordion
W4 | Motion layer: scroll reveals, staggered entrances, animated counters, hover/press micro-interactions, page transitions (progressive enhancement), full reduced-motion fallbacks
W5 | Restyle download, privacy, terms, tutorial pages consistently
W6 | Error pages (404/500), empty states, form styling and validation states
W7 | Admin panel restyle: responsive tables, forms, navigation, clear states
W8 | Quality pass: performance, accessibility, SEO/meta/OG, contrast, focus states, widths 360/768/1280/1920, compression and cache headers, checklist in docs

## Phase P - Windows app
P1 | App shell: window layout, RTL sidebar navigation with animated selection indicator, title area, status area, min size
P2 | Control templates 1: buttons, text inputs, toggle switch, checkbox (including tri-state), combo box, scrollbars, tooltips
P3 | Control templates 2: list items, cards, dialogs/modals, toasts, progress bars, skeleton/loading states
P4 | Motion system: attached behaviors for page transitions (RTL-aware), staggered list entrance, hover/press feedback; all gated by Light appearance, reduced motion, and window activation
P5 | Redesign game and account picker
P6 | Redesign current-settings viewer and search
P7 | Redesign profile library and save-profile dialog
P8 | Redesign selective-apply tree and diff preview (split into a/b if needed)
P9 | Redesign apply flow, progress, result states, backup/restore screen
P10 | Redesign login screens, share-by-code UI, ad slot visuals, plan/upgrade prompts
P11 | Redesign app settings and first-run experience
P12 | Quality pass: Light-appearance parity, idle CPU/GPU check, pause animations when minimized/inactive, DPI 100/125/150/200%, RTL checks, accessibility, checklist in docs

## Phase Z - Finish
Z1 | Update DESIGN.md, short changelog, final visual checklist; open the final PR
