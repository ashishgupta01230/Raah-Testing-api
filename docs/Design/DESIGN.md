---
name: Civic Transit Flow
colors:
  surface: '#faf8ff'
  surface-dim: '#d2d9f4'
  surface-bright: '#faf8ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f2f3ff'
  surface-container: '#eaedff'
  surface-container-high: '#e2e7ff'
  surface-container-highest: '#dae2fd'
  on-surface: '#131b2e'
  on-surface-variant: '#3d4a42'
  inverse-surface: '#283044'
  inverse-on-surface: '#eef0ff'
  outline: '#6d7a72'
  outline-variant: '#bccac0'
  surface-tint: '#006c4a'
  primary: '#006948'
  on-primary: '#ffffff'
  primary-container: '#00855d'
  on-primary-container: '#f5fff7'
  inverse-primary: '#68dba9'
  secondary: '#904d00'
  on-secondary: '#ffffff'
  secondary-container: '#fe932c'
  on-secondary-container: '#663500'
  tertiary: '#006194'
  on-tertiary: '#ffffff'
  tertiary-container: '#007bb9'
  on-tertiary-container: '#fdfcff'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#85f8c4'
  primary-fixed-dim: '#68dba9'
  on-primary-fixed: '#002114'
  on-primary-fixed-variant: '#005137'
  secondary-fixed: '#ffdcc3'
  secondary-fixed-dim: '#ffb77d'
  on-secondary-fixed: '#2f1500'
  on-secondary-fixed-variant: '#6e3900'
  tertiary-fixed: '#cce5ff'
  tertiary-fixed-dim: '#93ccff'
  on-tertiary-fixed: '#001d31'
  on-tertiary-fixed-variant: '#004b73'
  background: '#faf8ff'
  on-background: '#131b2e'
  surface-variant: '#dae2fd'
typography:
  display-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 36px
    fontWeight: '700'
    lineHeight: 44px
    letterSpacing: -0.02em
  headline-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 28px
    fontWeight: '700'
    lineHeight: 36px
    letterSpacing: -0.02em
  headline-lg-mobile:
    fontFamily: Plus Jakarta Sans
    fontSize: 24px
    fontWeight: '700'
    lineHeight: 32px
    letterSpacing: -0.01em
  headline-md:
    fontFamily: Plus Jakarta Sans
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
    letterSpacing: -0.01em
  title-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 18px
    fontWeight: '600'
    lineHeight: 24px
    letterSpacing: 0em
  title-md:
    fontFamily: Plus Jakarta Sans
    fontSize: 16px
    fontWeight: '600'
    lineHeight: 22px
    letterSpacing: 0em
  body-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
    letterSpacing: 0em
  body-md:
    fontFamily: Plus Jakarta Sans
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
    letterSpacing: 0em
  body-sm:
    fontFamily: Plus Jakarta Sans
    fontSize: 12px
    fontWeight: '400'
    lineHeight: 16px
    letterSpacing: 0.01em
  label-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 14px
    fontWeight: '600'
    lineHeight: 20px
    letterSpacing: 0.01em
  label-md:
    fontFamily: Plus Jakarta Sans
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.02em
  label-sm:
    fontFamily: Plus Jakarta Sans
    fontSize: 11px
    fontWeight: '700'
    lineHeight: 14px
    letterSpacing: 0.04em
rounded:
  sm: 0.25rem
  DEFAULT: 0.5rem
  md: 0.75rem
  lg: 1rem
  xl: 1.5rem
  full: 9999px
spacing:
  gutter: 1rem
  gutter-desktop: 1.5rem
  margin: 1rem
  margin-tablet: 2rem
  margin-desktop: 3rem
  space-xs: 0.25rem
  space-sm: 0.5rem
  space-md: 1rem
  space-lg: 1.5rem
  space-xl: 2rem
---

## Brand & Style

This design system is engineered for civic mobility, daily scheduled micro-transits, and trusted community route-matching. It merges the institutional reliability of metropolitan transit authorities with the lightweight immediacy of modern hyper-local peer networks. 

The aesthetic is functional, crisp, and high-trust, drawing from the clarity of transit maps and the approachable warmth of community carpooling. It balances safety (verified identities, corporate badges, emergency affordances) with morning optimism (smooth transitions, clean routes, intuitive overlap visualizers).

### Core Principles
- **Utilitarian Clarity**: High legibility in harsh outdoor sunlight and high-vibration transit environments.
- **Topological Precision**: Clear route segments, overlapping nodes, and multi-modal transfer cues prioritize spatial readability over decorative flair.
- **Institutional Trust**: Distinct verification indicators, unambiguous status tags, and deliberate contrast build psychological safety for daily shared travel.

## Colors

The palette grounds itself in daily commuter infrastructure: high-visibility greens for progress and verified states, daylight saffron for proactive matching alerts, and deep slate for structured typographic hierarchy.

### Functional Roles
- **Primary (`#059669`)**: Core actions, active route progress, verified driver/rider indicators, positive match score highlights.
- **Secondary (`#D97706`)**: Route pickup points, dawn-hour departure alerts, pending match statuses, attention-worthy coordination banners.
- **Tertiary (`#0284C7`)**: Multi-modal interconnects (Metro lines, feeder bus hubs, shared auto stands).
- **Destructive / Safety Alert (`#E11D48`)**: SOS triggers, route deviations, reporting flags, canceled ride statuses.
- **Surfaces & Canvases**: 
  - Canvas: `#F8FAFC` (Cool slate tint preventing screen glare during morning and evening commutes).
  - Cards & Containers: `#FFFFFF` with structural boundary lines in `#E2E8F0`.
  - Secondary Wells: `#F1F5F9` for timeline backdrops and match segment tracks.

## Typography

The typography leverages **Plus Jakarta Sans** across all breakpoints. Its geometric clarity, wide apertures, and humanist touches deliver high glanceability on moving vehicles and bright screens.

### Usage Hierarchy
- **Station Names & Waypoints**: Set in `title-lg` or `headline-md` at 600 weight to stand out within route diagrams.
- **Commuter Names & Verification Badges**: Rendered in `title-md` paired with `label-sm` badges.
- **Metrics (ETAs, Overlap Percentages, Seat Availability)**: Utilize tabular numerals via OpenType features (`tnum`) in `title-md` or `headline-md` to avoid horizontal layout shifts when tracking updates.
- **Role Tags ('Saathi', 'Raahi')**: Set in `label-sm` with upper/sentence casing and positive letter-spacing (`0.04em`) to ensure instant differentiation at a glance.

## Layout & Spacing

The layout is built around a predictable 4px/8px modular rhythm, supporting rapid visual parsing on mobile screens.

### Grids & Responsive Reflow
- **Mobile (< 768px)**: 4-column fluid layout with `1rem` outer margin and `1rem` gutters. Primary commuter route feeds, live requests, and itinerary details stay single-column and edge-to-edge with inset padding.
- **Tablet (768px – 1024px)**: 8-column layout with `2rem` outer margins. Route match overview split into a 5-column primary list and a 3-column live route map preview.
- **Desktop (> 1024px)**: 12-column layout maxed at 1280px container width. Accommodates multi-commute dashboards, route scheduling, and admin safety logs across standard 4-4-4 or 8-4 column divisions.

### Density & Touch Targets
- All primary interactive waypoints, accept buttons, and chat entry triggers strictly enforce a minimum tap target of `48px × 48px` to guarantee zero-error tapping in active transit.

## Elevation & Depth

To avoid visual fatigue and maintain outdoor readability, the system favors crisp boundaries over excessive blurring or heavy drop shadows. Depth is communicated through structural layering, border boundaries, and ambient daylight diffusion.

### Layers
- **Level 0 (Base Canvas)**: `#F8FAFC` flat surface.
- **Level 1 (Cards, Station Stops, List Rows)**: `#FFFFFF` with a 1px solid `#E2E8F0` border. Zero shadow in neutral state; transitions to `0 4px 12px -2px rgba(15, 23, 42, 0.06)` on hover or focus.
- **Level 2 (Active Commute Card, Segment Overlap Drawer)**: `#FFFFFF` surface elevated with `0 8px 24px -4px rgba(15, 23, 42, 0.08)` and a prominent top or side border accent indicating match validity.
- **Level 3 (Sticky Route Navigation Bar, Emergency FAB, Bottom Modals)**: Backed with an ultra-light tint of `#FFFFFF/95` and an 8px backdrop blur (`backdrop-filter: blur(8px)`), anchored with `0 12px 32px -4px rgba(15, 23, 42, 0.12)`.

## Shapes

The interface balances friendly community connectivity with municipal efficiency through a calibrated `roundedness: 2` (0.5rem base radius).

### Radius Allocation
- **Standard Controls & Text Fields**: `0.5rem` (`rounded-md`) for predictable form boundaries.
- **Commuter Cards & Timeline Clusters**: `1rem` (`rounded-lg`) to cluster complex multi-segment routes into cohesive, safe blocks.
- **Role Tags, Segment Indicators, & Match Pills**: Fully rounded pill shapes (`9999px`) to visually isolate status indicators from structural cards.
- **Route Stop Waypoints**: Pure circles for origin/destination nodes (e.g., hollow circle for origin, filled concentric disk for destination, directional ticks for pickup points).

## Components

### Buttons
- **Primary CTA ("Connect Route", "Confirm Saathi")**: Solid `#059669` fill, `#FFFFFF` text, `0.5rem` corner radius, `label-lg` typography. Height: `48px`. Focus ring: 3px `#059669/30`.
- **Secondary Action ("View Detour", "Adjust Pickup")**: White background, 1.5px border in `#059669`, `#059669` label.
- **Subtle / Tertiary**: `#F1F5F9` background with `#0F172A` text for auxiliary dismissals or minor route filters.
- **Emergency Button**: High-alert pill button with `#E11D48` background, `#FFFFFF` bold label, and permanent high-contrast icon.

### Route Timeline & Overlap Visualizer
- **Vertical Route Node**: 2px vertical stroke in `#CBD5E1` connecting transit waypoints. Active shared segment changes the stroke to a solid 4px `#059669` line.
- **Pickup Stop Pill**: Compact inline container displaying time (`08:15 AM`) and stop landmark with a mini walking distance indicator (`2 min walk`).
- **Overlap Metric Indicator**: Highlight badge reading `85% Route Match` set with `#059669/10` background and `#059669` bold text.

### Chips & Role Badges
- **Role Indicator ('Saathi' — Vehicle Owner)**: Pill container with `#059669/12` fill, `#047857` text, and a micro steering wheel icon.
- **Role Indicator ('Raahi' — Co-traveler)**: Pill container with `#D97706/12` fill, `#B45309` text, and a commuter avatar icon.
- **Verified Commuter Badge**: Compact checkmark pill with `#0284C7/10` background, `#0369A1` text, displaying organization name (e.g., "Verified Infosys").

### Input Fields
- **Location Selector (Origin / Destination)**: `48px` height, `#FFFFFF` surface with `#E2E8F0` border, `body-md` typography. Prefix contains distinct iconography (Green dot for origin, Amber marker for drop-off). Active focus transitions the border to 2px `#059669` with zero layout jerk.

### Commuter Cards
- Stacked card layout with `1rem` internal padding. Top header shows commuter avatar, verified badge, and match percentage. Body showcases the visual route timeline with walking distance, estimated vehicle departure, and detour time (+/- minutes). Bottom slot reserves space for direct peer confirmation action.