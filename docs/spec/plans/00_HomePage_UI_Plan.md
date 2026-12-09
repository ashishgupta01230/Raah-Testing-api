# HomePage — Public Landing — UI Plan

| | |
|---|---|
| **Page** | Public HomePage (pre-login marketing and entry page) with global header and footer |
| **UI reference** | `docs/requirements/RAAH_UI_Plan.md` — promise and tone §1, principles UP-1 to UP-12, design system §3, navigation and gates §4, public legal links §6.1, states and microcopy §7 |
| **Visual reference** | `docs/Design/DESIGN.md` (Civic Transit Flow tokens) and `docs/Design/code.html` (landing page composition, header and footer) |
| **Companions** | `01_M1_Member_Profile_UI_Plan.md` (register/profile), `14_M14_Dashboards_UI_Plan.md` (signed-in Home), `13_M13_Matching_Config_Settings_UI_Plan.md` (public legal endpoints) |
| **Platform** | **Phone first** (design at 360 px), then tablet and desktop (D-20). The page is a public, server-rendered document |
| **Status** | Plan for design review; marketing claims require client and legal sign-off before build |

---

## 1. Scope and goals

The HomePage is the first thing a stranger sees. It must do four things and nothing more:

1. **Say what RAAH is in one promise.** "Find the person before the journey. Decide the journey together." (UI Plan §3.8).
2. **Make the next step obvious.** Create an account, or log in. No dead ends.
3. **Make the product understandable and trustworthy.** What matching does, what a Saathi and a Raahi are, how safety works, what RAAH is *not*.
4. **Give the brand a calm, credible frame.** A persistent header for orientation and a footer for legal, support and navigation.

UI jobs for this page:

- **Promise above the fold** at 360 px and at 1280 px. The promise is text, not an image (UP-1, performance).
- **One primary action per viewport.** `Create your account` is the only filled button in the hero (C-1 rule).
- **Explain before asking.** Matching, roles and safety are explained in plain language before registration (UP-2).
- **Nothing surprising, nothing overclaimed.** No feature, verification level, statistic or testimonial is published unless the functional specification supports it (UP-4, UP-6).
- **Every state is designed.** Guest and signed-in header, menu open, loading, module error, no live data, offline, reduced motion (UP-10).
- **Accessible by default.** Contrast, focus, labels, 44 px targets, keyboard menu, no colour-only meaning (UP-11).
- **Phone first, thumb first.** Single column, short sections, primary CTA reachable without stretching (UP-1).

### 1.1 Non-goals

- No member data, route data, chat content, email or mobile number appears on the public page (UP-4, BR-23.4).
- No live "people online" counters, fake activity, fake testimonials or unverified savings claims.
- No live matchmaking on the HomePage. Matching starts after registration and route activation (M2/M3).
- No payment, booking, seat reservation or fare calculation. RAAH does not process travel payments in Phase 1.
- No Admin Console entry point in the public navigation. Admin logs in through the same login screen and is routed by role (BR-5.11).

---

## 2. Routes, authentication and page map

### 2.1 Recommended route model (see UD-HP-1)

| Visitor | Request to `/` | Result |
|---|---|---|
| Guest | `/` | Render the public HomePage |
| Signed-in member | `/` | Redirect to `/home` (member dashboard, M14) |
| Signed-in Admin | `/` | Redirect to `/admin/dashboard` (M14) |
| Any visitor | `/welcome` | Optional alias of the public HomePage; keep one canonical URL |

This keeps the existing M14 route (`/home`, alias `/`) intact for signed-in users and gives the public page a clean entry. If the team prefers `/` to stay the member dashboard, use `/welcome` as the public page and point marketing links there; the rest of this plan is unchanged.

### 2.2 Entry and exit points

| Element | Destination | Notes |
|---|---|---|
| Header `Log in` | `/login` | SCR-5.3 |
| Header `Create account` | `/register` | SCR-5.1 |
| Hero primary CTA | `/register` | Role is chosen on the register screen, not here (D-18) |
| Hero secondary CTA | `#how-it-works` | In-page anchor, no reload |
| Role cards CTA | `/register?role=saathi` or `?role=raahi` | Pre-selects the role card; the member can change it |
| Corridor cards CTA | `/register` | Never a fake corridor detail page |
| Footer legal links | `/legal/terms`, `/legal/privacy`, `/legal/safety` | Public, no login (BR-22.14) |
| Footer account links | `/login`, `/register` | Same as header |
| Signed-in `Dashboard` | `/home` | Replaces the guest auth actions |

### 2.3 Gates that affect this page

| Gate | Behaviour on the HomePage |
|---|---|
| Legal re-acceptance pending (BR-22.16) | Signed-in users are redirected to `/accept-terms` before reaching the member app. Guests still see the HomePage and its legal links |
| Unverified member (BR-5.1) | Signed-in unverified members entering `/` are redirected to `/verify-email`; the HomePage is not their landing screen |
| Restricted / blocked | Not shown publicly. Signed-in handling stays in the member shell (M14) |
| Session expiry | `Dashboard` sends the member to `/login` with the standard message; the public page itself is unaffected |
| Offline | The static page still renders; external fonts fall back; no false success state |
| Registration closed / invite-only (if ever) | Not in Phase 1. Do not invent a waitlist UI without a spec decision |

---

## 3. Design system reference and reconciliation

The HomePage takes its **visual language** from `docs/Design` (Civic Transit Flow) and its **rules, states, copy and accessibility** from `RAAH_UI_Plan.md`. The two sources currently disagree on colour, typeface and some component radii. Resolve this once, before build (UD-HP-2).

### 3.1 Source of truth

| Area | Authoritative source | Why |
|---|---|---|
| Product rules, gates, privacy, microcopy, states | `RAAH_UI_Plan.md` | It is derived from the functional specification and is legally safer |
| Public-page visual tokens (colour, type, spacing, elevation) | `docs/Design/DESIGN.md` + `code.html` | The client supplied this landing-page design system |
| In-app member/Admin UI tokens | `RAAH_UI_Plan.md` §3.2–§3.5 | Existing module plans already depend on them |
| Claims about features | `RAAH_Functional_Specification.md` | Only shipped behaviour may be promised |

### 3.2 Recommended token set for the HomePage

The design's `#059669` with white text is **3.8:1**, below the 4.5:1 required by UP-11. Use the darker green for text and filled buttons, and keep `#059669` for accents and tints.

| Role | Token | Hex | Use on the HomePage |
|---|---|---|---|
| Brand / primary action | Green 700 | `#047857` | Filled buttons, links, active nav, verified marks. White text: 5.5:1 |
| Brand accent | Green 600 | `#059669` | Route line, icons, tints. Not for white body text on it |
| Brand tint | Green 50 | `#ECFDF5` | Healthy badges, soft section backgrounds |
| Secondary / attention | Amber 700 | `#B45309` | Raahi accent, examples, "pending" style notes. White text: 5.0:1 |
| Secondary accent | Amber 600 | `#D97706` | Icons and non-text accents only |
| Secondary tint | Amber 50 | `#FFFBEB` | Raahi chip background, notice backgrounds |
| Info / tertiary | Sky 700 | `#0369A1` | Informational badges and links. White text: 5.9:1 |
| Info tint | Sky 50 | `#F0F9FF` | Informational panels |
| Destructive / safety | Red 700 | `#B91C1C` | Error and safety-emphasis text. White text: 6.5:1 |
| Danger tint | Red 50 | `#FEF2F2` | Emergency note background |
| Text primary | Slate 900 | `#0F172A` | Headings and body. On white: 17.9:1 |
| Text secondary | Slate 600 | `#475569` | Supporting copy. On white: 7.6:1 |
| Text tertiary | Slate 500 | `#64748B` | Captions, placeholders. On white: 4.8:1 |
| Control border | Slate 500 | `#64748B` | Inputs and form control edges (3:1 minimum) |
| Decorative border | Slate 300 | `#CBD5E1` | Dividers only, never a control edge |
| Canvas | Slate 50 | `#F8FAFC` | Page background |
| Surface | White | `#FFFFFF` | Cards and panels |
| Secondary well | Slate 100 | `#F1F5F9` | Route timeline track, quiet panels |

**Rules.** Never use Slate 300 or Slate 400 as text. Never carry meaning with colour alone: role chips have an icon and a word, match badges have a word, status notes have an icon. Light mode only in Phase 1 (UD-4).

### 3.3 Typography

| Item | Decision (from `DESIGN.md`) |
|---|---|
| Typeface | **Plus Jakarta Sans**, with system UI fallback. One variable font file if possible, two weights max (400, 600) to meet the performance budget |
| Base | 16 px body, 1.5 line height |
| Scale | Display 36/44 · Heading 1 28/36 (mobile 24/32) · Heading 2 20/28 · Title 18/24 · Body 16/24 · Small 14/20 · Caption 12/16 · Label 11–14 with letter-spacing |
| Weights | Regular 400, Semibold 600, Bold 700 for the hero and section titles |
| Numbers | Tabular figures in counters, match percentages and route times |
| Dates and times | `09-Oct-2026`, `8:05 AM`, India time (TD-17) |
| Text size | 16 px minimum on phone, including inputs, to avoid iOS zoom |

### 3.4 Spacing, shape and elevation

| Item | Decision |
|---|---|
| Spacing | 4 px base: 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 |
| Page margin | Phone 16 px; tablet 32 px; desktop 48 px |
| Content width | Max 1280 px (`max-w-7xl`) with centred gutters |
| Radius | Controls and buttons 8 px; cards 12 px; chips and pills fully rounded; route nodes circular |
| Elevation | Flat cards with a 1 px `#E2E8F0` border; hover raises subtly; the sticky header uses a 1 px border and a soft shadow, not heavy blur |
| Touch targets | 44 × 44 px minimum; primary CTAs 48 px high |
| Grid | Phone 4 columns · tablet 8 · desktop 12, 24 px gutters |

### 3.5 Known conflicts to resolve

| Conflict | UI Plan | Design folder | Recommendation |
|---|---|---|---|
| Primary brand colour | Indigo 600 `#4F46E5` | Green `#059669` / `#006948` | Adopt green for the public HomePage; decide whether the in-app product also moves to green (UD-HP-2). Do not mix green and indigo on the same screen |
| Role colours | Saathi indigo, Raahi teal | Saathi green, Raahi amber | Use green/amber with icons and words on the HomePage; keep in-app role colours only if the client rejects global unification |
| Typeface | Inter | Plus Jakarta Sans | Use Plus Jakarta Sans on the HomePage; decide global adoption (UD-HP-2) |
| Card radius | 12 px | 0.75–1 rem in the prototype | Use 12 px for product cards; 16 px only for large marketing panels if the design team insists |
| Verification language | Email verified, public profile only | "Aadhaar & corporate SSO", "KYC" | **Do not publish Aadhaar, KYC or SSO claims.** The functional spec supports email verification only (see §13) |

---

## 4. Page structure and wireframes

### 4.1 Section order (fixed)

```text
Header
  Hero (promise, CTAs, trust cues, example corridor)
  What RAAH is / is not (comparison)
  How it works (4 steps)
  Saathi or Raahi (two role cards)
  Example corridors
  Safety and privacy (3 pillars)
  Member stories (only with approved, consented quotes)
  Product facts (replaces unverified statistics)
  Final call to action
Footer
```

Rules:

- Order never changes between visits. No randomised sections, no aggressive interstitials.
- Static sections render immediately; only optional live modules (corridors, counters) use a fetch state.
- Every section has one heading and one purpose. No section is a dead end.
- No auto-playing carousel, video, sound or motion.

### 4.2 Desktop wireframe (guest, 1280 px)

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ [RAAH mark] RAAH [Commute Hub]    Overview  How it works  Roles  Safety        │
│             Jaha Chaah Waha Raah                              Log in  [Create account] │
├──────────────────────────────────────────────────────────────────────────────┤
│  Email-verified peer commuting · Delhi NCR and inter-city                     │
│                                                                              │
│  Find the person before the journey.                     ┌─────────────────┐  │
│  Decide the journey together.                            │ Example corridor│  │
│                                                          │ [Saathi] A. V. ✓│  │
│  RAAH matches daily commuters who travel the same         │ 96% route match │  │
│  multi-stop route at the same time. Meet first in         │ Vinay Nagar     │  │
│  the app; decide the journey together.                    │  ◉ Badarpur     │  │
│                                                          │  ◉ Nehru Place  │  │
│  [ Create your account ]   [ See how it works ]           │ Mon–Fri 8:10 AM │  │
│                                                          │ Example only    │  │
│  ✓ Email-verified members   ✓ No booking commission       └─────────────────┘  │
│  ✓ You decide contact                                                                        │
├──────────────────────────────────────────────────────────────────────────────┤
│  What RAAH is, and what it is not                                             │
│  ┌───────────────────────────────┐  ┌───────────────────────────────────────┐  │
│  │ On-demand taxi apps           │  │ RAAH                                 │  │
│  │ Pay per trip, surge pricing   │  │ No booking commission                 │  │
│  │ Stranger assigned each time   │  │ Same route, same people, by choice    │  │
│  │ Cannot choose a landmark stop │  │ Up to 5 ordered points per leg        │  │
│  └───────────────────────────────┘  └───────────────────────────────────────┘  │
├──────────────────────────────────────────────────────────────────────────────┤
│  How it works                                                                 │
│  01 Create your route  02 See explained matches  03 Connect with consent       │
│  04 Travel together                                                           │
├──────────────────────────────────────────────────────────────────────────────┤
│  Saathi or Raahi?                                                             │
│  ┌───────────────────────────────┐  ┌───────────────────────────────────────┐  │
│  │ [Saathi] Travel this route    │  │ [Raahi] Looking for someone           │  │
│  │ often and can share it        │  │ to travel with                        │  │
│  │ [ Join as Saathi ]            │  │ [ Join as Raahi ]                     │  │
│  └───────────────────────────────┘  └───────────────────────────────────────┘  │
├──────────────────────────────────────────────────────────────────────────────┤
│  Example corridors                                                            │
│  ┌────────────┐ ┌────────────┐ ┌────────────┐ ┌────────────┐                  │
│  │ Vinay Nagar│ │ Rohini     │ │ Dwarka     │ │ Noida      │                  │
│  │ → Badarpur │ │ → CP       │ │ → Cyber    │ │ → Okhla    │                  │
│  │ Example    │ │ Example    │ │ Example    │ │ Example    │                  │
│  └────────────┘ └────────────┘ └────────────┘ └────────────┘                  │
│  Have a different route? Create your account and plot your own stops.        │
├──────────────────────────────────────────────────────────────────────────────┤
│  Safety and privacy                                                           │
│  ✓ Verified email   ✓ Consent before chat   ✓ Block and report any time        │
│  Chat is private between members; Admin may review it only when a report      │
│  is filed. RAAH does not provide emergency services. In danger, call 112.     │
├──────────────────────────────────────────────────────────────────────────────┤
│  Member stories        (only approved, consented quotes; otherwise omit)      │
├──────────────────────────────────────────────────────────────────────────────┤
│  Built for daily commutes                                                     │
│  5 points per leg · Full Route and Useful Segment matching · In-app chat      │
├──────────────────────────────────────────────────────────────────────────────┤
│  Tired of the morning scramble?                                               │
│  [ Create your account ]   [ Log in ]                                         │
├──────────────────────────────────────────────────────────────────────────────┤
│  Footer (see §7)                                                              │
└──────────────────────────────────────────────────────────────────────────────┘
```

### 4.3 Phone wireframe (guest, 360 px)

```text
┌──────────────────────────────────────┐
│ [M] RAAH                 [Log in] [☰]│  sticky, 56 px
├──────────────────────────────────────┤
│ Email-verified peer commuting        │
│                                      │
│ Find the person before               │
│ the journey. Decide the              │
│ journey together.                    │
│                                      │
│ RAAH matches daily commuters who     │
│ travel the same multi-stop route     │
│ at the same time.                    │
│                                      │
│ [     Create your account     ]      │
│ [     See how it works        ]      │
│                                      │
│ ✓ Email-verified members             │
│ ✓ No booking commission              │
│ ✓ You decide contact                 │
│                                      │
│ ┌──────────────────────────────────┐ │
│ │ Example corridor        [Saathi] │ │
│ │ 96% route match                  │ │
│ │ ● Vinay Nagar                    │ │
│ │ ◉ Badarpur Metro                 │ │
│ │ ◉ Nehru Place                    │ │
│ │ Mon–Fri · 8:10 AM                │ │
│ │ Example only                     │ │
│ └──────────────────────────────────┘ │
├──────────────────────────────────────┤
│ What RAAH is, and is not             │
│ ...                                  │
├──────────────────────────────────────┤
│ How it works                         │
│ 01 Create your route                 │
│ 02 See explained matches             │
│ 03 Connect with consent              │
│ 04 Travel together                   │
├──────────────────────────────────────┤
│ Saathi or Raahi?                     │
│ [ Saathi card ]                      │
│ [ Raahi card ]                       │
├──────────────────────────────────────┤
│ Example corridors                    │
│ [ corridor card ]                    │
│ [ corridor card ]                    │
├──────────────────────────────────────┤
│ Safety and privacy                   │
│ ...                                  │
├──────────────────────────────────────┤
│ [     Create your account     ]      │
│ [          Log in             ]      │
├──────────────────────────────────────┤
│ Footer (stacked, see §7)             │
└──────────────────────────────────────┘
```

### 4.4 Mobile menu (header overflow)

```text
┌──────────────────────────────────────┐
│ RAAH                             ✕   │
│                                      │
│ Overview                             │
│ How it works                         │
│ Saathi or Raahi                      │
│ Safety                               │
│                                      │
│ ──────────────────────────────       │
│ [          Log in             ]      │
│ [     Create your account     ]      │
│                                      │
│ Terms · Privacy · Safety             │
│ Jaha Chaah Waha Raah                 │
└──────────────────────────────────────┘
```

The menu is a full-height sheet on phone and a dropdown panel on tablet. It traps focus, closes on Escape or backdrop press, and returns focus to the menu button.

---

## 5. Header specification

The header is the page's orientation device. It has two variants; both share the same height, logo position, container and focus behaviour.

### 5.1 Header variants

| Element | Guest variant | Signed-in variant |
|---|---|---|
| Left | RAAH mark (32 px), wordmark "RAAH", "Commute Hub" pill, tagline "Jaha Chaah Waha Raah" | Same, tagline may be hidden below 1024 px |
| Centre nav | Marketing anchors: Overview, How it works, Roles, Corridors, Safety | Same anchors plus a `Dashboard` link; no Admin Console |
| Role chip | Not shown; a guest has no role | `[Saathi]` or `[Raahi]` pill with icon and word, read-only |
| Notification bell | Hidden | Bell with unread count; accessible name includes the count |
| Right actions | `Log in` text link + `Create account` primary button | Avatar with initials/photo, name, verified tick, `Dashboard` link |
| Mobile | Logo + `Log in` + menu button | Logo + avatar + menu button (bell inside menu if space is tight) |

### 5.2 Header behaviour

| Aspect | Design |
|---|---|
| Position | Sticky at the top. Guest pages use `position: fixed`; reserve the header height on `main` to prevent layout shift |
| Height | 80 px desktop, 64 px tablet, 56 px phone |
| Background | White at 95% opacity with a 1 px bottom border. On scroll, increase the shadow only; do not change height |
| Content width | Max 1280 px, centred, 48 px desktop / 32 px tablet / 16 px phone side padding |
| Active nav | The section currently in view may be marked with a tinted pill and `aria-current="true"`; the default active item is "Overview". No scroll-spy is required in Phase 1 |
| Sticky CTA | `Create account` stays visible at all widths, but not in a second floating bar |
| Overflow | Below 1280 px the centre nav moves into the menu; below 768 px the `Log in` link also moves into the menu, leaving logo + menu + primary CTA |
| Logo | The client logo is pending (UD-1). Until supplied, render the text wordmark "RAAH" with a simple 32 px route-pin mark. The mark must have an accessible name "RAAH home" |
| Skip link | First focusable element: "Skip to main content", visually hidden until focused |
| Scroll lock | When the mobile menu is open, lock body scroll and keep the header visible |
| Signed-in route | Clicking the logo goes to `/home` for signed-in users, `/` for guests |
| Log out | Never in the public header. Log out lives in the Me tab (M1) |

### 5.3 Header states

| State | Design |
|---|---|
| Default | White surface, border, no heavy shadow |
| Scrolled | Same height, slightly stronger shadow; no jump |
| Menu open | Menu button becomes a close button with `aria-expanded="true"`; backdrop dims the page; focus moves into the sheet |
| Signed-in | Role chip + bell + avatar; no `Log in`/`Create account` |
| Loading auth state | Render the guest header until the session resolves; never flash the signed-in header on a public page |
| Offline | Header remains usable; static navigation still works |
| Reduced motion | No slide animation for the menu beyond a short fade; honour `prefers-reduced-motion` |
| 200% zoom | Nav collapses to the menu earlier; no horizontal page scroll; the header may wrap to two lines but must not clip the CTA |

### 5.4 Header rules

- No Admin Console link, no internal admin paths, no member-only links for guests.
- No search field in Phase 1; the public page is small (and the Admin search belongs to the Admin shell).
- No notification bell for guests.
- No "Download app" or app-store badges (not in Phase 1, UD-8).
- The header is one `<header>` landmark; the primary nav is one `<nav aria-label="Primary">`.
- The current page/active section is conveyed by words and a tint, not colour alone.

---

## 6. Section-by-section specification

### 6.1 Hero

| Aspect | Design |
|---|---|
| Eyebrow | "Email-verified peer commuting · Delhi NCR and inter-city" |
| H1 | "Find the person before the journey. Decide the journey together." (exact product promise) |
| Supporting copy | "RAAH matches daily commuters who travel the same multi-stop route at the same time. Meet first in the app; decide the journey together." |
| Primary CTA | `Create your account` → `/register` (48 px, full width on phone) |
| Secondary CTA | `See how it works` → `#how-it-works` (text or outlined) |
| Trust cues | Three short cues with icons: "Email-verified members", "No booking commission", "You decide contact" |
| Visual | One "Example corridor" card, clearly labelled "Example only". It shows a route line, a match badge and an example time. Do not show a real member's name or photo |
| Content rules | No fabricated statistics, ratings, "live now" counts or urgency timers |
| Loading | Text renders immediately. If the example card is fetched, show a skeleton in its reserved box |
| Error | If the optional example card fails, remove the card and keep the hero text and CTAs; never show an error in the hero |
| Accessibility | H1 is the only `<h1>`; CTAs are links; the example card has a descriptive caption; decorative route marks are hidden from screen readers |

### 6.2 What RAAH is, and what it is not

| Aspect | Design |
|---|---|
| Heading | "What RAAH is, and what it is not" |
| Layout | Two columns on desktop: "On-demand taxi apps" (muted) vs "RAAH" (brand tint). Stacked cards on phone |
| Rows | 1) Booking model: pay per trip / no booking commission · 2) People: a new stranger each time / members you meet first in the app · 3) Stops: fixed pickup points / up to 5 ordered points per leg · 4) Coordination: app-assigned / you agree time and meeting point in chat |
| Tone | Neutral, no competitor names, no "surge pricing doubles" absolute claims, no unverifiable savings |
| Accessibility | A real two-column comparison table with row headers; on phone each row becomes a labelled pair, not a colour-only table |
| Legal note | Marketing and legal must approve the final wording. Claims must match the spec (see §13) |

### 6.3 How it works (4 steps)

| Step | Copy | Visual |
|---|---|---|
| 01 | **Create your route.** Enter your start and end cities, up to five ordered points per leg, travel days and departure time. Save a draft and come back | Route-point list with numbered pins |
| 02 | **See explained matches.** Every lead says what matched: Full Route or Useful Segment, shared points, common days, both times and the gap | Match badge plus route line |
| 03 | **Connect with consent.** Send a fixed request message. The other member decides. Chat opens only when both sides agree | Two-sided request/accept card |
| 04 | **Travel together.** Decide the meeting point and shared portion in chat. Rate the connection afterwards | Chat bubble and star row |

Rules: no promise of "guaranteed match", "instant match" or "under 2 minutes". The M2 plan says a route takes a few minutes; use "in a few minutes" only if approved. Steps are a numbered list, not a carousel.

### 6.4 Saathi or Raahi

| Card | Copy | CTA |
|---|---|---|
| **Saathi** | "You travel this route often and can share it. Set your route, see who travels your way, and decide who to connect with." Vehicle appears only for a Raahi at registration | `Join as Saathi` → `/register?role=saathi` |
| **Raahi** | "You are looking for someone to travel with. Enter your route and see members who cover it." | `Join as Raahi` → `/register?role=raahi` |

Rules:

- A person chooses a role at registration (D-18) but can change it later (M1 role change); the page may say "You can change your role later" only if the flow is confirmed.
- Do not imply Saathi is a driver-for-hire or that money changes hands. Use "share the journey", "travel together", "coordinate".
- Role colours follow §3.2; each chip has an icon and a word.

### 6.5 Example corridors

| Aspect | Design |
|---|---|
| Heading | "Example corridors" |
| Cards | Four cards, each with start → end, one line of context and an "Example" label. The design's corridor names may be used as illustrative examples, not live data |
| Counts | **No** "34 commuters", "58 matches" or "active now" counts unless a real aggregate endpoint exists and the client approves publishing it (UD-HP-5) |
| CTA | "Have a different route? Create your account and plot your own stops." → `/register` |
| Data source | Static content configuration in Phase 1. A future aggregate endpoint may feed this section, but it must return counts only, never member data |
| States | If the section is not configured, omit it entirely; never render empty cards |

### 6.6 Safety and privacy (3 pillars)

Use only features that exist in the specification.

| Pillar | Copy | Source |
|---|---|---|
| **Verified members** | "Members verify their email before they can use routes and leads. Profiles show only the public view: name, photo, gender, vehicle, verified badge, rating and current route." | BR-5.1, BR-4.9, UI Plan UP-4 |
| **Consent before contact** | "A request is sent with a fixed message. Chat opens only after the other member accepts. Contact details are never shown on the platform." | D-23, BR-14.15, BR-15.1 |
| **Safety tools any time** | "Block and report are always available in a lead, connection or chat. Reports go to a human review queue." | BR-17.1–17.8, M8 |

Safety strip copy:

- "RAAH does not provide emergency services. If you are in danger, call 112."
- "Chat is private between members. Admin may review a chat only when a safety report is filed." (BR-17.5)
- Do **not** claim Aadhaar verification, corporate SSO, KYC, end-to-end encryption, live location sharing, family alerts or SOS integration. These are not in the functional specification.

### 6.7 Member stories

| Aspect | Design |
|---|---|
| Availability | Only with real, approved, consented quotes. Until then, **omit the section** (UD-HP-4) |
| Content | First name and initial, role, city/route context, one short quote. No photos unless consent covers publication |
| Design | Static cards in one row on desktop, stacked on phone. No auto-rotating carousel. If more than three quotes, use a simple "Show more" rather than animation |
| Rating stars | Only if the quote is tied to a real, verifiable rating and the client approves. Otherwise omit stars |
| Placeholder policy | If the client insists on showing the design's sample quotes before real ones exist, label the block "Illustrative examples" and do not use real-looking names or companies. Default recommendation: omit |

### 6.8 Product facts (replaces unverified statistics)

The design's numbers (48,290+ commuters, 31,410 corridors, 0.42 kg CO2, 12,850+ pacts) are illustrative and must not be published as facts. Replace the stats band with product facts that are true on day one:

- "Up to 5 points per leg"
- "Full Route and Useful Segment matching"
- "Every match explains itself"
- "In-app chat after mutual consent"
- "Block and report any time"

If a real aggregate endpoint is built later, a stats band may return. It must be labelled with the period and source, must contain no member-level data, and must be approved by the client (UD-HP-5).

### 6.9 Final call to action

| Aspect | Design |
|---|---|
| Heading | "Tired of the morning scramble?" |
| Subcopy | "Create your account, set up your route in a few minutes, and see who travels your way." |
| Primary | `Create your account` → `/register` |
| Secondary | `Log in` → `/login` |
| Trust line | "Free for personal commuter use · No booking commission · You decide contact" (only claims supported by the product) |
| Background | Brand tint or a calm route-line illustration; no heavy image |
| Rules | One primary button; no urgency copy, no countdown, no "limited seats" |

---

## 7. Footer specification

The footer is the public page's legal and navigational floor. It must be complete without JavaScript.

### 7.1 Footer wireframe (desktop)

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ [RAAH mark] RAAH [Commute Hub]                                               │
│ Jaha Chaah Waha Raah                                                         │
│ Find the person before the journey. Decide the journey together.             │
│                                                                              │
│ Product                 Account                 Legal                         │
│ How it works            Log in                  Terms of Use                  │
│ Saathi or Raahi         Create account          Privacy Policy                │
│ Example corridors                               Safety Guidelines             │
│ Safety and privacy                                                            │
│                                                                              │
│ Support                                                                       │
│ Contact us (support channel pending UD-7)                                     │
│ In an emergency, call 112. RAAH does not provide emergency services.          │
├──────────────────────────────────────────────────────────────────────────────┤
│ RAAH is a pre-journey route-matching community. Not a taxi/ride-hailing       │
│ service. Commuters coordinate directly.                                      │
│ © 2026 RAAH Mobility Network · India · English        Terms · Privacy · Safety│
└──────────────────────────────────────────────────────────────────────────────┘
```

### 7.2 Footer wireframe (phone)

```text
┌──────────────────────────────────────┐
│ RAAH [Commute Hub]                   │
│ Jaha Chaah Waha Raah                 │
│ Find the person before the journey.  │
│ Decide the journey together.         │
│                                      │
│ Product                              │
│ How it works                         │
│ Saathi or Raahi                      │
│ Example corridors                    │
│ Safety and privacy                   │
│                                      │
│ Account                              │
│ Log in                               │
│ Create account                       │
│                                      │
│ Legal                                │
│ Terms of Use                         │
│ Privacy Policy                       │
│ Safety Guidelines                    │
│                                      │
│ Support                              │
│ Contact us                           │
│ In an emergency, call 112.           │
│                                      │
│ ──────────────────────────────       │
│ RAAH is a pre-journey route-matching │
│ community. Not a taxi/ride-hailing   │
│ service.                             │
│ © 2026 RAAH Mobility Network         │
│ India · English                      │
└──────────────────────────────────────┘
```

### 7.3 Footer content rules

| Area | Rule |
|---|---|
| Brand block | Mark, wordmark, tagline and the exact product promise. No oversized logo |
| Product links | Only sections that exist on the page: How it works, Saathi or Raahi, Example corridors, Safety and privacy |
| Account links | Log in, Create account |
| Legal links | Terms of Use, Privacy Policy, Safety Guidelines → `/legal/terms`, `/legal/privacy`, `/legal/safety`. Work without login (BR-22.14) |
| Support | A support email or form is required for gender correction, appeals and account help (UI Plan UD-7). Until the client supplies it, show "Contact us" as plain text or omit the link; do not invent an address |
| Emergency | Plain text: "In an emergency, call 112. RAAH does not provide emergency services." Never style this as a RAAH feature or an in-app button |
| Disclaimer | Keep the design's line: "RAAH is a pre-journey route-matching community. Not a taxi/ride-hailing service. Commuters coordinate directly." |
| Copyright | "© {current year} RAAH Mobility Network". The design's "2025" must be dynamic or updated. Confirm the legal entity name with the client |
| Region/language | "India · English" as plain text in Phase 1; no fake language switcher (UD-9) |
| Social | Do not add social icons until the client supplies real, maintained accounts |
| Newsletter | Not in Phase 1. No email capture without consent, storage and privacy copy |
| App badges | Not in Phase 1 (UD-8) |
| Link count | Keep the footer to four groups; do not create dead "About/Careers/Blog" links |

### 7.4 Footer layout and states

| Aspect | Design |
|---|---|
| Desktop | Four link columns to the right of the brand block, bottom band separated by a 1 px divider |
| Tablet | Two columns next to the brand block; bottom band wraps |
| Phone | One column, 24 px between groups, links 44 px high, legal links always visible without expansion (no accordion requirement) |
| Background | `#F1F5F9` or white with a top border; calm, no dark block unless brand-approved |
| Focus | Visible 2 px focus ring on every link; no focus trap |
| States | Static; no loading or error state. If a legal document is unavailable, the link still opens the page and the page owns the error state |
| Accessibility | One `<footer>` landmark; each group has a visible heading; legal links have discernible names; the emergency note is not colour-only |

---

## 8. Component inventory

Reuse the UI Plan component library where it fits; build only the homepage-specific pieces.

| ID | Component | Purpose | Reuses | States |
|---|---|---|---|---|
| **HP-1** | Public header shell | Sticky header, logo, nav, auth actions | C-1, C-12, C-13 | Guest, signed-in, scrolled, menu open |
| **HP-2** | Mobile menu sheet | Full-height navigation and auth links | C-24 | Closed, open, closing |
| **HP-3** | Hero | Promise, supporting copy, CTAs, trust cues | C-1, C-12 | Default, reduced motion |
| **HP-4** | Trust cue row | Three short claims with icons | C-12 | Default |
| **HP-5** | Example corridor card | Route line, match badge, example label | C-12, C-15 | Loading, loaded, unavailable (omit) |
| **HP-6** | Comparison block | "What RAAH is / is not" rows | — | Default |
| **HP-7** | Step list | Four numbered steps | — | Default |
| **HP-8** | Role card | Saathi/Raahi explanation and CTA | C-5, C-12 | Default, focus |
| **HP-9** | Corridor card | Example corridor tile | C-1, C-12 | Default |
| **HP-10** | Safety pillar | Icon, title, one paragraph | — | Default |
| **HP-11** | Testimonial card | Approved quote | C-14 optional | Default |
| **HP-12** | Product fact band | Four true product facts | — | Default |
| **HP-13** | Final CTA band | Heading, subcopy, two CTAs | C-1 | Default |
| **HP-14** | Public footer | Brand, link groups, disclaimer, copyright | — | Default |
| **HP-15** | Section wrapper | Consistent container, heading, spacing | — | Default |

Do not build a generic marketing-page framework. Keep homepage components scoped to this page (repo rule: no premature shared abstractions).

---

## 9. States

| State | Required design |
|---|---|
| Guest | Guest header; all CTAs point to register/login; no member-only controls |
| Signed-in | Signed-in header; `Dashboard` link; logo goes to `/home`; no marketing CTA that implies the user is new |
| Auth resolving | Guest header until resolved; no flash of signed-in UI |
| Menu open | Sheet open, body scroll locked, focus trapped, Escape closes, focus returns |
| Scrolled header | Stronger shadow only; no height change, no layout shift |
| Static content | Renders immediately; no skeleton for text |
| Optional module loading | Reserved skeleton for example corridor/stat module; the rest of the page is usable |
| Optional module error | Remove the module and keep its heading out; or show a compact "This section is unavailable." + Try again if the module is essential |
| No live data | Omit the section. Never show `0`, "—" or an empty box on a public page |
| Offline | Page remains readable; fonts fall back; external images show placeholders; no broken layout |
| Image failure | Show the text wordmark or a neutral illustration; never a broken-image icon |
| Reduced motion | No slide, parallax, auto-play or scroll-triggered animation; content is visible without motion |
| 200% zoom | One column; nav in menu; no horizontal page scroll; CTAs remain reachable |
| Session expiry on `Dashboard` | Redirect to `/login` with the standard session message (BR-5.6) |
| Legal gate pending | Signed-in user is redirected to `/accept-terms`; guests are unaffected |
| JavaScript disabled | Header nav, anchors, legal links and CTAs still work; the mobile menu may degrade to a plain links list |

---

## 10. Responsive rules

| Breakpoint | Header | Hero | Sections | Footer |
|---|---|---|---|---|
| Phone 360–479 | 56 px; logo + `Log in` + menu; CTA inside menu and repeated in hero | Single column; H1 24/32; CTAs full width 48 px; example card below text | One column; 16 px margins; 24–32 px section spacing | One column; groups stacked; 44 px links |
| Large phone 480–767 | 64 px; logo + `Log in` + menu | Single column; H1 28/36; CTAs may sit side by side if they fit | One column; wider cards | Two columns if space allows |
| Tablet 768–1023 | 64 px; logo + menu + CTA; nav in menu | Text left, example card right if space allows; otherwise stacked | Two-column comparison and role cards; steps two per row | Two link columns + brand block |
| Desktop 1024–1279 | 80 px; condensed nav; CTA visible | Two columns, 7/5 split; example card right | Two-column blocks; four corridor cards in a row | Four columns + brand block |
| Wide 1280+ | 80 px; full nav; max 1280 px content | Same; no stretched text lines | Same; cap content at 1280 px | Same; cap content at 1280 px |

- The first viewport at 360 px must include the H1, the primary CTA and at least one trust cue.
- No horizontal scrolling at any width or at 200% text zoom.
- Sticky header must not cover anchored section headings; add `scroll-margin-top` equal to the header height.
- The mobile menu is the only overlay on the page.

---

## 11. Accessibility

| Area | Requirement |
|---|---|
| Landmarks | One `<header>`, one `<nav aria-label="Primary">`, one `<main>`, one `<footer>` |
| Skip link | "Skip to main content" is the first focusable element and becomes visible on focus |
| Headings | One `<h1>` (the promise); each section uses `<h2>`; cards use `<h3>` only when they are subsections |
| Links and buttons | Real links for navigation, real buttons for menu/actions; no clickable `<div>`; visible 2 px focus ring with a white gap |
| Menu | `aria-expanded`, `aria-controls`, focus trap, Escape closes, focus returns to the trigger; body scroll locked |
| Contrast | Text 4.5:1, large text and control edges 3:1 using §3.2; do not use `#059669` behind white body text |
| Colour | Role, match and safety information always has a word and an icon; never colour alone |
| Targets | 44 × 44 px minimum; 48 px for primary CTAs; 8 px between adjacent targets |
| Images | Logo has an accessible name; decorative route graphics have `alt=""`; example cards have a visible "Example only" label |
| Keyboard | All nav, menu, anchors, CTAs and legal links reachable in visual order; no keyboard trap outside the modal menu |
| Screen readers | Active nav state conveyed with `aria-current`; bell count is in the accessible name for signed-in users; the example corridor is described as an example |
| Live regions | None required on the public page; if an optional module loads, announce its completion politely at most once |
| Motion | Honour `prefers-reduced-motion`; no auto-rotating content, no parallax, no scroll-jacking |
| Zoom | Works at 200% text without horizontal page scroll |
| Language | `lang="en"`; dates `09-Oct-2026`, times `8:05 AM`; no all-caps sentences |
| Forms | None on the page. Registration and login own their labels, errors and focus behaviour |

---

## 12. Performance and technical notes

| Item | Proposal |
|---|---|
| Rendering | Server-rendered or static HTML for every section; the hero and CTAs work without JavaScript |
| LCP | The H1 text is the LCP element, not a hero image. No above-the-fold raster image |
| Fonts | One variable font file or two weights (400, 600), `font-display: swap`, preconnect to the font host, system fallback. Avoid three separate weight files |
| Images | SVG or CSS route illustrations in the hero; below-fold images lazy-loaded with reserved width/height. No image over 30 KB in lists |
| Scripts | Minimal JS for the mobile menu, sticky shadow and optional scroll-spy. No framework required for this page |
| Layout shift | Reserve space for the example card, images and any optional module; fixed header height reserved on `main` |
| Budget | First useful screen under 2.5 s on a mid-range Android phone over 4G (UI Plan §7.7); no blocking third-party scripts |
| Caching | Static assets fingerprinted and cached; HTML cacheable with a short TTL; legal links remain correct after publish |
| Analytics | Only with client approval and a privacy review. No session recording, no advertising pixels, no fingerprinting on a safety-sensitive product |
| SEO | See §14 |
| Internationalisation | English only (UD-9); all strings in one content file so a second language can be added later |

---

## 13. Content, claims and privacy guardrails

This section is mandatory. The Design folder contains claims that the functional specification does not support. Do not publish them.

| Claim seen in the design | Status | What the page may say |
|---|---|---|
| "Aadhaar & KYC verification" | Not in spec | "Email-verified members" and the public profile fields only (BR-5.1, BR-4.9) |
| "Corporate SSO / university portal verification" | Not in spec | Omit, or use "verified members" without naming a method |
| "End-to-end encrypted chat" | Not in spec; Admin may review a reported chat | "Chat is private between members. Admin may review a chat only when a safety report is filed." (BR-17.5) |
| "112 SOS integration / SafeTransit live broadcast / family alerts" | Not in spec | "RAAH does not provide emergency services. If you are in danger, call 112." |
| "Zero commission and no surge pricing" | No payments in Phase 1 | "No booking commission. Members coordinate their own travel and costs." Avoid fare or savings promises |
| "48,290+ verified commuters", "31,410 corridors", "12,850+ pacts", "0.42 kg CO2" | Illustrative only | Omit, or replace with true product facts (§6.8) |
| "100% Aadhaar", "guaranteed alignment", "guaranteed partner", "save 18 mins" | Unverifiable | "Full Route" or "Useful Segment" with the real explanation; no guarantees |
| "Under 2 minutes" / "instant" | Not guaranteed | "Set up your route in a few minutes" only if marketing and product approve |
| Named testimonials with companies | Fictional in the design | Use only real, consented quotes; otherwise omit (UD-HP-4) |
| "Women-only" or gender-safety claims | Not a spec feature | Show the gender filter only where the product provides it; do not imply a women-only service |
| "Live" activity counts | Needs a real aggregate endpoint | Omit in Phase 1; if added later, label the period and source |

Additional rules:

- **No member data on the public page.** No names, photos, routes, ratings, emails, mobiles or chat text from real members. Example data must be visibly labelled "Example".
- **No deceptive urgency.** No countdowns, "3 people viewing", "seats left" or fake scarcity.
- **No unapproved legal text.** The footer links to the current published legal documents. Marketing copy must not restate or contradict them.
- **Accessibility of claims.** A claim rendered as an icon alone is not acceptable; every claim has text.
- **Client sign-off.** Marketing, product and legal approve every claim and every testimonial before launch. Keep the approved copy in one content file with a change log.

---

## 14. SEO and metadata

| Item | Proposal |
|---|---|
| `<title>` | "RAAH — Find the person before the journey" |
| Meta description | "RAAH helps daily commuters find people who travel the same multi-stop route at the same time. Email-verified members. No booking commission." |
| Canonical | One canonical URL for the public page (`/` or `/welcome` per UD-HP-1) |
| Open Graph / Twitter | Title, description, a calm brand image with the promise. No fake user photos |
| Structured data | `Organization` and `WebSite` only. No `AggregateRating` unless a real, approved rating source exists |
| Headings | H1 only once; sections in order; no headings used for styling |
| Links | Descriptive anchor text; no "click here" |
| Indexing | Public page indexable; member app and Admin routes `noindex` |
| Sitemap / robots | Include the public page and legal pages; exclude authenticated routes |
| Language | `lang="en"`; no `hreflang` in Phase 1 |

---

## 15. Data sources, API mapping and dependencies

The HomePage is mostly content. It must not depend on member data.

| UI element | Source | Notes |
|---|---|---|
| Marketing copy | Static content configuration in the frontend repository | One file, reviewed by marketing and legal. No CMS in Phase 1 |
| Example corridor card and corridor cards | Static example content | Labelled "Example only". No member data |
| Product fact band | Static true facts | Derived from the spec, not from live counts |
| Testimonials | Approved content file | Only with consent; otherwise absent |
| Auth state (header variant) | Existing session endpoint (Foundation) | Guest header until resolved; redirect signed-in users per §2 |
| Legal links | `/legal/terms`, `/legal/privacy`, `/legal/safety` | Public, anonymous (M13 API plan, BR-22.14) |
| Support link | Client-supplied support channel (UD-7) | Omit until supplied |
| Optional aggregate stats | New public aggregate endpoint, if approved | Not part of the current API plan. Counts only, no member data, cached |
| Optional live corridors | New public aggregate endpoint, if approved | Not part of the current API plan. Prefer static examples in Phase 1 |

Client rules:

- Never render a real member's public profile on the HomePage as a "featured member" without explicit consent and a spec decision.
- Do not call member, lead, connection or chat APIs from the public page.
- Do not show a count if the API cannot return a real value; omit the module instead.
- On a failed optional fetch, keep the page usable and hide or retry only that module.
- Use the shared content strings file so copy is not scattered through components.

---

## 16. Delivery plan (HomePage UI)

| Step | Work | Depends on |
|---|---|---|
| 1 | Claims workshop: approve every sentence, statistic, testimonial and disclaimer; remove unsupported claims | Client, marketing, legal |
| 2 | Resolve UD-HP-1 (route) and UD-HP-2 (palette/type); publish the homepage token set | Design review |
| 3 | Build HP-14 public header (guest/signed-in) and HP-15 footer; wire legal and auth links | Auth session + M13 legal links |
| 4 | Build HP-2 mobile menu with focus management and scroll lock | Step 3 |
| 5 | Build the hero, trust cues and example corridor card | Approved copy |
| 6 | Build the comparison block and the four-step section | Approved copy |
| 7 | Build the role cards and pre-select role on registration | M1 register |
| 8 | Build the corridor cards (static examples) | Approved examples |
| 9 | Build the safety pillars and the emergency disclaimer | M8 copy |
| 10 | Add testimonials only if approved and consented; otherwise leave the section out | Client sign-off |
| 11 | Add the product-fact band; do not add unverified stats | Spec |
| 12 | Build the final CTA band | Step 2 |
| 13 | Auth-aware redirects: `/` guest, `/home` member, `/admin/dashboard` Admin; legal gate check | Foundation + M14 |
| 14 | Responsive pass at 360, 768, 1280; fixed header offset and anchor scroll margin | Step 3–12 |
| 15 | Accessibility pass: skip link, landmarks, headings, menu focus, contrast, targets, 200% zoom | Step 3–14 |
| 16 | Performance and SEO pass: fonts, images, LCP, metadata, structured data | Step 3–14 |
| 17 | QA: guest/signed-in, offline, reduced motion, JS disabled, optional module failure, no fake data | All |

Suggested files (framework-agnostic naming): `pages/index` (or `pages/welcome`), `components/home/PublicHeader`, `PublicFooter`, `MobileMenu`, `Hero`, `TrustCues`, `ExampleCorridorCard`, `ComparisonBlock`, `StepsSection`, `RoleCards`, `CorridorCards`, `SafetyPillars`, `Testimonials`, `ProductFacts`, `FinalCta`.

---

## 17. Acceptance checklist (UI)

| ID | Check |
|---|---|
| AC-HP-1 | At 360 px and 1280 px, the H1 promise and the primary `Create your account` CTA are visible in the first viewport |
| AC-HP-2 | A guest sees the guest header; a signed-in member sees the signed-in header with role, bell and Dashboard; no mixed state flashes |
| AC-HP-3 | `/` sends guests to the HomePage, members to `/home`, Admins to `/admin/dashboard` (or the chosen UD-HP-1 model) |
| AC-HP-4 | Every header and footer link resolves to a real page or an existing section; no dead links, no `#` placeholders |
| AC-HP-5 | The mobile menu opens, traps focus, closes on Escape/backdrop, returns focus, and works by keyboard |
| AC-HP-6 | Legal links open Terms, Privacy and Safety without login |
| AC-HP-7 | No real member name, photo, route, email, mobile or chat text appears on the page |
| AC-HP-8 | Example cards and corridor examples are visibly labelled "Example only" |
| AC-HP-9 | No Aadhaar, KYC, SSO, end-to-end encryption, SOS, family-alert, guaranteed-match or unverified savings claim is published |
| AC-HP-10 | No fabricated statistics or testimonials are published; the page uses true product facts instead |
| AC-HP-11 | The emergency note says RAAH does not provide emergency services and gives 112 |
| AC-HP-12 | Contrast is at least 4.5:1 for text and 3:1 for controls; white text is not placed on `#059669` |
| AC-HP-13 | All targets are at least 44 × 44 px; primary CTAs are 48 px |
| AC-HP-14 | One `<h1>`, one main landmark, one primary nav, one footer; the skip link works |
| AC-HP-15 | The page works at 200% zoom with no horizontal scroll; the header collapses to the menu |
| AC-HP-16 | The page is readable with JavaScript disabled; only the menu enhancement is lost |
| AC-HP-17 | Reduced-motion preference removes non-essential animation; no auto-rotating content |
| AC-HP-18 | The sticky header does not cover section headings when an anchor is followed |
| AC-HP-19 | The optional example/stat module failure does not break the page; the static content remains |
| AC-HP-20 | Offline, the page still renders with fallback fonts and no false success state |
| AC-HP-21 | LCP is the hero text; there is no above-the-fold raster image and no layout shift from the header or cards |
| AC-HP-22 | The footer disclaimer, copyright year and legal entity are correct and approved |
| AC-HP-23 | All copy is sentence case, direct, non-blaming, with no exclamation marks in safety or error text |
| AC-HP-24 | The support link is present only when the client supplies a real channel (UD-7) |

---

## 18. Open UI decisions

| # | Question | Proposed default |
|---|---|---|
| **UD-HP-1** | Public homepage route and auth redirect | `/` renders the HomePage for guests; signed-in members go to `/home`, Admins to `/admin/dashboard`. Keep `/welcome` as an alias if needed. Update the M14 alias note if `/` becomes the public page |
| **UD-HP-2** | Palette and typeface: adopt Design green/amber + Plus Jakarta Sans globally, or on the public page only? | Adopt the Design tokens globally if the client approves; otherwise use them on the HomePage only. Never mix indigo and green on one screen |
| **UD-HP-3** | Public navigation items | Marketing anchors (Overview, How it works, Roles, Corridors, Safety) + Log in/Create account. Remove Route Builder, Route Matches, Mutual Planning and Admin Console from the public nav |
| **UD-HP-4** | Testimonials | Omit until real, consented quotes exist. If the client insists, label the design samples "Illustrative examples" and use no real-looking identities |
| **UD-HP-5** | Statistics | Omit live/fake counts in Phase 1; show true product facts. Add an aggregate band only after a public aggregate endpoint and client approval |
| **UD-HP-6** | Corridor examples | Static examples labelled "Example only". No "active matches" counts until a real aggregate feed exists |
| **UD-HP-7** | Support channel | Client supplies a support email or form (UI Plan UD-7); until then, omit the footer support link |
| **UD-HP-8** | Hero CTA wording | `Create your account` (primary) and `See how it works` (secondary). Use "Plan your commute route" only after login, where the route form lives |
| **UD-HP-9** | Role chip for guests | Hide the role chip for guests; show it only in the signed-in header. Role choice happens at registration |
| **UD-HP-10** | Footer newsletter | No newsletter in Phase 1 |
| **UD-HP-11** | Copyright and legal entity | Dynamic year; confirm the exact legal entity name with the client |
| **UD-HP-12** | Signed-in users on the public page | Redirect to the member app. If a signed-in user must see the HomePage, show the signed-in header with `Dashboard` and no `Create account` |
| **UD-HP-13** | Logo asset | Use the text wordmark until the client supplies the logo (UI Plan UD-1); keep a 32 px mark slot |
| **UD-HP-14** | Cookie/analytics banner | No non-essential analytics in Phase 1; if added later, it must be consent-based and must not block the page |

---

*End of HomePage UI Plan. Before build, confirm the claims with marketing and legal and resolve UD-HP-1 and UD-HP-2; the layout itself can start immediately with the token set in §3.*
