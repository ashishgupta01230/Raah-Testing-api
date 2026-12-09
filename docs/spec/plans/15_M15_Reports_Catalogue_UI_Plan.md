# M15 — Reports Catalogue — UI Plan

| | |
|---|---|
| **Module** | M15 — Reports Catalogue (spec `docs/spec/15_M15_Reports_Catalogue.md`, functional specification Section 24) |
| **UI reference** | `docs/requirements/RAAH_UI_Plan.md` — principles §1, design system §3, navigation §4.2, gates §4.3, module design §6.15 (W-15.1, W-15.2), cross-module patterns §7, delivery §8 |
| **Platform** | **Admin desktop first** (1024 px+), usable down to phone 360 px (D-20); no member-facing screen (Admin only) |
| **Companion** | API plan: `15_M15_Reports_Catalogue_API_Plan.md` |
| **Status** | Plan for design review |

---

## 1. Scope and goals

M15 gives Admin one catalogue of **read-only** reports over the whole platform, with filters, drill-down and safe exports (BR-24.1). It is the last module in the build order and the only screen where Admin sees cross-module figures in tabular form.

Screens:

1. **SCR-24.1 Reports Home** (`/admin/reports`) — a searchable catalogue of the 30 reports in seven groups, each row with code, name, one-line purpose and **Open** (W-15.1).
2. **SCR-24.2 Report View** (`/admin/reports/[reportKey]`) — header actions (saved filters, columns, export, print), report-specific filters, clickable summary figures, a data table (or sections), paging, sorting and drill-down (W-15.2).

UI jobs for this module:

- **Find the right report in seconds.** The catalogue is grouped, searchable by code/title/purpose, and reads like an index, not a dashboard (UP-12).
- **One common report grammar.** Filters on top, optional clickable figures, then the table; the same controls in the same place for all 30 reports (UP-9).
- **Every figure is a door.** Clicking a summary number opens the records behind it; every row opens its source record (BR-24.4, AC-24.4).
- **Safe by default.** Reports are read-only; contact columns are masked; exports with contact details require confirmation and are logged (BR-24.3, AC-24.3).
- **No chat content anywhere.** Chat reports show counts only; there is no message viewer link from a report (BR-24.2, AC-24.2).
- **Admin calm, dense and predictable.** Desktop-first dense tables, keyboard-friendly, filters that can be saved, columns that stay chosen (UP-12, BR-24.1).
- **Every state designed.** Loading, empty, filtered-empty, partial, error, no-access, export-in-progress and row-cap states (UP-10).

Out of scope (linked, owned elsewhere): member detail (M10), route/lead/connection monitors (M11), safety queues and moderation (M12), config/legal/cities (M13), Admin dashboard composition (M14), member's own reports (M8, SCR-17.4). M15 links to these screens for drill-down but does not reimplement their actions or dialogs.

**Out of Phase 1:** report scheduling, emailing, sharing saved filters between Admins, and chat content.

---

## 2. Navigation and routes

### 2.1 Admin navigation

Reports sits at the bottom of the Admin sidebar (UI Plan §4.2):

| Group | Items | Spec |
|---|---|---|
| Dashboard | Admin Dashboard | SCR-23.2 |
| Members | Member list and detail | SCR-19.1–19.4 |
| Routes and matching | Route monitor · Leads · Connections · Matching Health | SCR-20.1–20.5 |
| Safety | Report queue · Restricted and Blocked · Flagged members · Rating moderation | SCR-21.1–21.6 |
| Settings | Configuration · Test Match · Legal Content · Cities · City requests | SCR-22.1–22.6 |
| **Reports** | **Reports catalogue (30 reports)** | **SCR-24.1 / 24.2** |

The top bar keeps global search, the notification bell and the Admin menu.

### 2.2 Routes

| Screen | Route | Spec | Entry points |
|---|---|---|---|
| Reports Home | `/admin/reports` | SCR-24.1 / W-15.1 | Sidebar "Reports"; breadcrumb from a report |
| Report View | `/admin/reports/[reportKey]` | SCR-24.2 / W-15.2 | Catalogue Open; saved deep link; drill-down from M14/owning screens |
| Report View with filters | `/admin/reports/[reportKey]?period=Last7Days&status=Accepted` | SCR-24.2 | Deep links; saved filters; drill-down that stays in M15 |
| Export dialog | modal on Report View | W-15.2 / AC-24.3 | Export button |
| Saved filters dialog | modal/sheet on Report View | spec §Common | Saved filters control |
| Columns dialog | popover/dialog on Report View | spec §Common | Columns button |

**Route rules:**

- `reportKey` is an `RPT-n` code. Unknown keys show the standard not-found state ("This report does not exist.") with a link to the catalogue.
- **No member route.** `/admin/reports*` is hidden from members; a member deep-link shows the generic no-access page with no report names or record hints (AC-24.1, BR-24.7).
- **No edit route.** There is no report edit, row edit, delete or "add number" route.
- **No print API route.** Print is the browser's print dialog over a print stylesheet.

### 2.3 Gates that override M15

| Gate | Effect on M15 |
|---|---|
| **Unverified member** | Members never reach M15; Admin accounts are not subject to member verification gates |
| **Legal re-acceptance pending (Admin)** | The global legal gate replaces every Admin page until accepted (BR-22.16) |
| **Session expiry** | Foundation dialog returns to login; M15 keeps no report data after logout |
| **Offline** | Slim banner; filters may still change but Run/Export disabled with a reason |
| **Inactive/Blocked Admin** | Cannot log in (Foundation) |
| **No access** | Generic no-access page; no existence hint |

---

## 3. Screen inventory and components

| Screen / element | Components used (UI Plan §3.6) |
|---|---|
| Reports catalogue | Search field (C-2), grouped list with report rows, C-1 Open, C-25 empty, C-26 skeleton |
| Report header | Breadcrumb, title + purpose, C-1 actions, overflow `⋯` on phone |
| Filter bar | C-27 filter bar, C-2 search, C-4 selects, date range fields, C-11 segmented control for period, chips for active filters, "Clear all" |
| Summary figures | C-29 stat tile (clickable), C-12 badges where a figure carries a status |
| Data table | C-28 data table: sortable headers, sticky header, column chooser, saved filters, export, paging (C-35), row link |
| Section tabs | C-10/C-11 for breakdown sections (By role / By match type) |
| Saved filters | Menu + dialog (C-23), name field (C-2), list with Apply/Delete |
| Columns | Popover/dialog with C-6 checkboxes and Reset |
| Export | Dialog (C-23) with radio/segmented format, C-6 "Include contact details", warning copy, confirm |
| Print | Browser print stylesheet (no component) |
| Masked cell | Lock icon + `••••` + tooltip/accessible text |
| Notifications | C-22 toast for export started/failed and preference saved |
| Loading | C-26 skeletons for tiles and table rows; button loading on Run/Export |
| Empty / error | C-25 empty; inline error banner + Try again |
| No access | Generic page (shared) |

Feature components to build for M15 only:

- `ReportCatalogueList` — grouped, searchable index of reports.
- `ReportFilterBar` — renders filters from the report definition; chips for active filters; Clear all.
- `ReportMetricTile` — clickable figure with optional definition tooltip and `tone`.
- `ReportDataTable` — column-driven table with sorting, paging, row links, masked-contact cells and a mobile scroll container.
- `ReportSavedFiltersMenu` — list/apply/save/manage saved filters.
- `ReportColumnsDialog` — show/hide columns, reset to default.
- `ReportExportDialog` — format + contact-details confirmation + audit notice.
- `ReportSectionTabs` — primary + breakdown sections.

Reuse: C-28 data table, C-29 stat tile, C-27 filter bar, C-23 dialog, C-22 toast, C-25/C-26, status badges (C-12), route line (C-15) where a report shows a route, and the standard print styles.

---

## 4. Screen designs

### 4.1 Reports Home — `/admin/reports` (W-15.1)

```text
┌────────────┬───────────────────────────────────────────────────────────────┐
│ RAAH Admin │  Reports                                                      │
│ Dashboard  │  Read-only reports across the platform.                        │
│ Members    │  Search reports   [____________________________]              │
│ Routes     │                                                               │
│ Safety     │  MEMBERS                                                      │
│ Settings   │  RPT-1  User & Access Report                                  │
│ Reports ◄  │         Who is on the platform and in what state   [ Open ]   │
│            │  RPT-2  Registration & Verification Funnel                    │
│            │         How registered members become useful       [ Open ]   │
│            │                                                               │
│            │  ROUTES                                                       │
│            │  RPT-3  Route Register            Every route and its state   │
│            │  RPT-4  Route Coverage            Stop names and variants     │
│            │  RPT-5  Supply & Demand           Saathi vs Raahi balance     │
│            │  ...                                                          │
│            │  CHAT, RATING & NOTIFICATIONS                                 │
│            │  RPT-13 Chat Activity Summary     Counts only, no messages    │
│            │  ...                                                          │
└────────────┴───────────────────────────────────────────────────────────────┘
```

| Aspect | Design |
|---|---|
| Grouping | Seven groups in fixed order: **Members · Routes · Matching & Leads · Connections · Chat, Rating & Notifications · Safety · System & Audit** (see UD-UI-1; the UI reference's "six groups" shorthand treats chat/rating/notification as a sub-group) |
| Row content | Report code (monospace, tabular), title (semibold), one-line purpose, `Open` button on the right. No counts, no data previews — the catalogue never runs a report |
| Order inside a group | Numeric by report code (RPT-1, RPT-2, …). Never alphabetical, so the catalogue matches the spec |
| Search | Filters the list live by code, title and purpose; match terms are highlighted; groups with no match disappear; a "No reports match" empty state with Clear search |
| Description | Short, plain purpose text from the API definition; not marketing copy |
| Open | Navigates to `/admin/reports/[reportKey]` with the report's default filters |
| Chat note | RPT-13 row carries a small note "Counts only — no chat content" so the safety rule is visible before opening (BR-24.2) |
| Keyboard | Tab moves through the search and Open buttons; Enter on a row's Open opens it; the list is a set of links, not a fake table |
| Loading | Six slim group skeletons with row placeholders; search stays usable |
| Error | Inline page message "The report catalogue could not be loaded." + Try again |
| Empty | Only possible with search: "No reports match your search." + Clear search |
| Access | Admin only; a member sees the generic no-access page |
| Phone | Groups stack; each report row becomes a two-line card: code + title, purpose, full-width Open |

**Behaviour:** the catalogue is intentionally static (definitions are metadata). It never shows a live count or runs a query, so opening it is instant and never exposes member data.

### 4.2 Report View — `/admin/reports/[reportKey]` (W-15.2)

```text
┌────────────┬──────────────────────────────────────────────────────────────────────┐
│ RAAH Admin │  Reports / RPT-9 Lead Conversion                                     │
│ Dashboard  │  Leads, viewed, dismissed, requested, accepted.      [Saved ▼]       │
│ Members    │                                    [Columns ▼] [Export ▼] [Print]  │
│ Routes     │  Period [Last 7 days ▼]  Role [All ▼]  Match type [All ▼]          │
│ Safety     │  Found 1,204 records · Filters applied: Last 7 days · Role: All     │
│ Settings   │  ┌────────┐┌────────┐┌────────┐┌────────┐┌────────┐                 │
│ Reports    │  │Leads   ││Viewed  ││Requested││Accepted││Accept. │ (i)            │
│            │  │ 400    ││ 310    ││ 90     ││ 48     ││ 12%    │                 │
│            │  └────────┘└────────┘└────────┘└────────┘└────────┘                 │
│            │  [ By role ] [ By match type ]                                      │
│            │  ┌ table ───────────────────────────────────────────────────────┐   │
│            │  │ Role   Leads  Viewed  Dismissed  Requested  Accepted  Rate   │   │
│            │  │ Saathi 250    190     20         60         30        12%   │   │
│            │  │ Raahi  150    120     15         30         18        12%   │   │
│            │  └──────────────────────────────────────────────────────────────┘   │
│            │  Showing 1–25 of 1,204        ‹ 1 2 3 … 49 ›     Rows [25 ▼]         │
└────────────┴──────────────────────────────────────────────────────────────────────┘
```

| Aspect | Design |
|---|---|
| Header | Breadcrumb `Reports / RPT-n Title`, title, one-line purpose, generated/updated time. Actions right-aligned on desktop, in `⋯` on phone |
| Actions | **Saved filters**, **Columns**, **Export**, **Print**. Export and Print are disabled with a reason when no data or offline |
| Filter bar | Built from the report definition; only that report's filters appear. Common: period/date range, status, journey role, member, city, leg, match type, reason. Every control has a visible label |
| Active filters | Chips below the bar, each removable, plus **Clear all**. The result line echoes the filters ("Last 7 days · Role: Saathi · City: Delhi") |
| Result count | "Found {n} records" from `paging.totalCount`; for multi-section reports, count belongs to the active section |
| Summary figures | Optional tiles from `metrics`; clickable when the API returned a `drillDown`. Definition tooltip `(i)` explains the formula and live threshold (for example acceptance rate, overdue days) |
| Sections | When the report has more than one section, tabs appear (`Primary`, `By role`, `By match type`, `By period`). The primary is the default. Export/Print include all sections |
| Table | Column-driven; sticky header; sortable columns show direction; numeric columns right-aligned and tabular; status badges use the shared words and colours (UI Plan §3.7); links/row refs open the source record |
| Paging | Numbered pager + page size (10/25/50/100), "Showing a–b of n"; keyset not required for Admin tables (C-35) |
| Rows | A row's record reference navigates to the owning Admin screen (`/admin/members/{id}`, `/admin/routes/{id}`, `/admin/safety/reports/{id}`, …). Ctrl/Cmd/middle-click opens a new tab |
| Masked contacts | Email/mobile render as `••••` with a lock icon and accessible text "Contact details are hidden in reports"; a tooltip explains export-only reveal and links to the member record |
| Refresh | A refresh control reruns the current filters; the page keeps its scroll and filter state |
| No chat content | RPT-13 shows counts only and offers no message preview or chat viewer. RPT-27 shows access metadata only |
| Loading | Keep header, actions and filter bar stable; skeleton tiles and 8–10 skeleton rows; filter controls remain usable |
| Empty (no data at all) | "No records for this report yet." + relevant next step (for example "Open the route monitor" only where a definition recommends it) |
| Empty (filters) | "No records match these filters." + **Clear filters** |
| Error (report) | Inline banner "This report could not be loaded." + **Try again**; other actions stay visible but disabled where they need data |
| Partial data | Amber inline warning listing unavailable sections; loaded sections still render; never a fake zero |
| Offline | Slim banner; Run/Refresh/Export disabled with "No connection." |
| No access | Generic no-access page; no report title or record hint |
| Unknown report | "This report does not exist." + **Back to reports** |

**Default state on open:** load the report with its definition defaults. If the Admin has a default saved filter for that report, apply it and show a "Default filter" chip (UD-UI-5).

### 4.3 Filter bar and saved filters

```text
Period [Last 7 days ▼]   Role [All ▼]   Match type [All ▼]   City [All ▼]
[Last 7 days ×] [Role: Saathi ×]                                   Clear all
```

| Aspect | Design |
|---|---|
| Control choice | Selects (`C-4`) for short lists; a searchable select for cities/members; segmented control for period on desktop; native select/date picker on phone |
| Period | Presets `Today · Last 7 days · Last 30 days · This month · All time` + **Custom**. Custom reveals From/To date fields; both required |
| Dates | Display `DD-MMM-YYYY`; India time; From ≤ To validated inline |
| Apply model | Selects and preset changes apply immediately; free-text search applies on Enter/blur; a custom date range applies via **Apply**. A subtle loading state on the table while running (UD-UI-2) |
| Member filter | Search by member number or name; the result is a single selected member chip (not a raw id) |
| Chips | One per active filter; `×` removes and reruns; **Clear all** resets to report defaults |
| Saved filters | A menu lists the Admin's saved filters for this report; selecting one applies it and shows its name as a chip. Actions: **Save current filters**, **Manage** (rename/delete) |
| Save dialog | Name field (1–100 chars), optional "Make default for this report", Save/Cancel. Duplicate names show an inline error |
| Scope | Saved filters are private to the signed-in Admin (UD-UI-6) |
| Empty saved list | "No saved filters yet. Set your filters, then save them here." |
| Persistence | Column choices and page size are remembered; filter values are remembered only through saved filters, not silently |

### 4.4 Columns dialog

```text
┌ Columns ───────────────────────────┐
│ [x] Member no.      [x] Status     │
│ [x] Name            [x] Verification│
│ [x] Role            [ ] Email  (lock)│
│ [x] Vehicle         [ ] Mobile (lock)│
│ [x] Registered on   [x] Last login  │
│ [x] Locked flag                      │
│                                     │
│ Email and mobile are masked in      │
│ reports. Open the member to see     │
│ them, or export with confirmation.  │
│ [ Reset to default ]     [ Done ]   │
└─────────────────────────────────────┘
```

| Aspect | Design |
|---|---|
| Behaviour | Checkbox list of the report's columns; at least one column must stay selected; changes apply on **Done** and persist per Admin per report (UD-UI-7) |
| Contact columns | Shown with a lock icon and an inline note; selecting them still renders `••••` in Phase 1 |
| Order | Definition order in Phase 1; no drag-reorder (UD-UI-7) |
| Reset | Restores the definition's default-visible columns and the default page size |
| Keyboard | Checkboxes are native, labelled and in a dialog with focus trap; Done returns focus to the Columns button |
| Error | "Choose at least one column." if all are cleared |

### 4.5 Export dialog (BR-24.3, AC-24.3)

```text
┌ Export report ─────────────────────────────────────┐
│ Format    (•) Excel (.xlsx)   ( ) PDF              │
│                                                    │
│ [ ] Include contact details                        │
│     Email and mobile are masked by default.        │
│     Including them is recorded in the audit trail.  │
│                                                    │
│ Filters: Last 7 days · Role: Saathi                 │
│ Rows: 1,204 · Columns: 9                            │
│                                                    │
│                          [ Cancel ]  [ Export ]     │
└────────────────────────────────────────────────────┘
```

| Aspect | Design |
|---|---|
| Format | Excel and PDF only (spec). Excel is the default (UD-UI-3) |
| Contact details | Only shown for reports that support contact columns (RPT-1). Ticking it shows an amber/red inline warning and, on **Export**, a confirm step: "Contact details will be included. This export is recorded in the audit trail." with Cancel / **Export with details** (UD-UI-4) |
| Masking | If unticked, the exported email/mobile columns contain `••••` and the file carries a masking note. The UI never claims real values were exported |
| Row cap | If the API returns `EXPORT_ROW_LIMIT_EXCEEDED`, the dialog stays open with "This export has too many rows. Narrow the filters or shorten the period." and an action to close and edit filters |
| In progress | The Export button shows a loading state; the dialog stays open until the download starts; a failure keeps the dialog open with a Try again message |
| Audit notice | Always states that exports are read-only and, when details are included, that it is recorded (BR-24.3) |
| No scheduling | There is no "email me" or schedule option (out of Phase 1) |
| File name | Server-provided safe name (`RPT-1_20261113_0910.xlsx`); the UI does not construct it |
| Accessibility | Radio group labelled, warning announced when it appears, confirm dialog traps focus |

### 4.6 Drill-down behaviour

| Interaction | Behaviour |
|---|---|
| Summary figure click | Use the metric's `drillDown`. If `apiRoute`/`uiRoute` is this same report, apply its filter, rerun and keep the Admin on the page; otherwise navigate to the owning Admin list or record |
| Table row record link | Navigate to `recordRef.uiRoute` (member, route, lead, connection, safety report, run, city). No report modal |
| No drill-down | A figure without a `drillDown` is plain text, never a fake link |
| Preserve context | When drilling within M15, keep the current period and report; when leaving M15, the owning screen receives the query from the API |
| Back | Browser Back returns to the report with its filters preserved in the URL |
| Chat reports | RPT-13 drill-down opens a **connection list**, never a chat; no message text is reachable from M15 (BR-24.2) |

### 4.7 Print layout

- **Print** opens the browser print dialog; no server call.
- The print stylesheet hides the Admin shell, filter controls, action buttons, pagination controls and toasts.
- The printed page shows: report code and title, purpose, generated time, a one-line summary of applied filters, the summary figures, the primary table and any breakdown sections, and the row count.
- Header row repeats on every page; page numbers and "RAAH Reports" sit in the footer.
- When contacts are masked, the page carries "Contact details are masked in this report."
- Chat reports print counts only.
- The layout is black-and-white safe: status text remains, no colour-only meaning (UP-9).
- Users can print to PDF from the browser; this is distinct from the server-side **Export → PDF**.

### 4.8 Scenario checks

| Scenario | What the screen must show |
|---|---|
| **SC-24.1** Weekly health check | Open RPT-9, choose Last 7 days: Leads 400, Viewed 310, Requested 90, Accepted 48; figures include rates and drill-downs |
| **SC-24.2** Spelling problems | Open RPT-4: "Kalkaji" group with variants "Kalka Ji" and "kalkajee"; "Sai Mandir Gate" appears in the Unmatched mode with four routes |
| **SC-24.3** Export with contact details | Open RPT-1, Export → untick include: email/mobile are `••••` in the file. Re-export with include + confirmation: real values; toast "Export recorded in the audit trail." |
| **SC-24.4** Which chats Admin opened | Open RPT-27: date, Admin, report no., connection no.; no chat text anywhere |
| **SC-24.5** Members needing attention | Open RPT-15 with average below 3.0; then open RPT-21 to cross-check flagged members; both link to member records |
| **AC-24.4** Drill-down | Click Accepted in RPT-11 → the underlying connections list opens with the same period and status |
| **AC-24.1** Member tries a report | Member sees the generic no-access page; the attempt is logged; no report title leaks |

---

## 5. State matrix (all screens)

| State | Required design |
|---|---|
| Loading (catalogue) | Group/row skeletons; search remains usable |
| Loading (report) | Header and filters stable; metric and row skeletons; no layout jump |
| Empty (no data) | C-25 with one sentence and one next step; never an error style |
| Empty (filters) | "No records match these filters." + Clear filters |
| Error (catalogue) | Inline banner + Try again |
| Error (report) | Inline banner + Try again; actions that need data disabled |
| Error (export) | Dialog stays open with a clear message; no silent failure |
| Partial data | Warning banner names unavailable sections; loaded sections render |
| Success (save filter) | Toast "Filter saved."; menu updates |
| Success (export) | File download starts; toast "Export recorded in the audit trail." when details were included |
| Disabled | Export/Print disabled with a visible reason when there is no data or offline |
| No access | Generic no-access page; no record existence hint |
| Unknown report | "This report does not exist." + Back to reports |
| Offline | Slim banner; Run/Refresh/Export disabled with a reason |
| Session expired | Foundation dialog; return to login; clear report data from the screen |
| Legal gate pending | Global legal gate replaces the page until accepted (BR-22.16) |
| Masked contacts | `••••` + lock + accessible text; never a raw value |
| Row cap | Inline export message with guidance; filters remain editable |
| 200% zoom | Admin table scrolls inside its container; page itself does not scroll horizontally |
| Slow network | Skeletons and a stable filter bar; filters do not reset while data loads |

---

## 6. Responsive rules

| Breakpoint | Catalogue | Report View |
|---|---|---|
| Phone 360–479 | Grouped cards; code + title + purpose; full-width Open; search sticky at top | Header actions collapse to `⋯`; filters open in a bottom sheet with Apply/Clear; summary tiles two per row; table scrolls horizontally inside its card with a sticky first column; pager simplified to Prev/Next + page count; saved filters/columns/export available from the overflow menu |
| Large phone 480–767 | Same as phone with wider cards | Tiles three per row where they fit; filter chips wrap; table still scrolls inside the card |
| Tablet 768–1023 | Two-column group list where helpful | Sidebar becomes a rail; filters stay above the table; tiles up to five per row; table shows more columns |
| Desktop 1024–1279 | Full sidebar; full catalogue list; search in the content header | Full action bar; five metric tiles in one row; sticky table header; numbered pager; dialogs centred |
| Wide 1280+ | Content capped at 1440 px for readability | Same; table uses available width; no stretched empty columns |

Additional rules:

- The Admin area is desktop-first but no screen requires horizontal **page** scroll; only the table scrolls inside its own container (UI Plan §3.9).
- The filter bar on phone is a single **Filters** button with an active-count badge, opening a sheet; the sheet has Apply and Clear all.
- On phone, the report title truncates to two lines; the purpose is collapsible.
- Table row height stays at least 44 px for touch; row links have a clear tap target.
- At 200% text zoom, filters wrap and tiles reflow; labels never truncate to an unreadable length.

---

## 7. Accessibility

| Area | Requirement |
|---|---|
| Contrast | Text ≥ 4.5:1, control edges ≥ 3:1 from UI Plan §3.2; status tones are always paired with text |
| Focus | Visible 2 px Indigo focus ring on every control, row link, metric tile and dialog element |
| Labels | Every filter has a visible label; placeholders never replace labels; date fields name From/To |
| Table semantics | Real `<table>` with caption, `<th scope="col">`, `aria-sort` on sortable headers, row headers where a row has a name; sortable headers are buttons with accessible names |
| Masked cells | Accessible text "Email hidden" / "Mobile hidden" plus a tooltip; the bullet characters are not the only cue |
| Metric tiles | Accessible name includes the figure and the target, e.g. "Accepted: 48. View the 48 accepted connections" |
| Keyboard | Search, filters, Apply/Clear, tabs, table sorting, row links, pager, saved filters, columns, export dialog and print work in visual order; dialogs trap focus and restore it |
| Screen readers | Result count and section changes announced politely; export warning announced when it appears; toast announced |
| Colour | Statuses and match types use the shared words; red/green never the only signal |
| Targets | ≥ 44 × 44 px, 8 px apart on phone; table row links have padded targets |
| Motion | Honour "reduce motion"; no animated counters; table updates do not scroll the page |
| Zoom | Works at 200% text without page-level horizontal scroll (Admin table scrolls inside its container) |
| Language | `lang="en"`; dates `09-Oct-2026`, times `8:05 AM`, India time |

---

## 8. Microcopy (M15)

| Situation | Copy |
|---|---|
| Catalogue title | "Reports" |
| Catalogue subtitle | "Read-only reports across the platform." |
| Catalogue search | "Search reports" · no match: "No reports match your search." · "Clear search" |
| Catalogue Open | "Open" |
| Chat report note | "Counts only — no chat content" |
| Report header | "Reports / {RPT-n} {Title}" |
| Actions | "Saved filters" · "Columns" · "Export" · "Print" · "Refresh" |
| Filters | "Filters" · "Apply" · "Clear all" · "Period" · "From" · "To" · "Status" · "Role" · "City" · "Match type" · "Reason" |
| Period options | "Today" · "Last 7 days" · "Last 30 days" · "This month" · "All time" · "Custom" |
| Result line | "Found {n} records" · "Found 1 record" |
| Applied filters | "Filters applied: {summary}" |
| Paging | "Showing {a}–{b} of {n}" · "Rows per page" |
| Table | "Sort by {column}" · sorted: "{column}, ascending/descending" |
| Masked contact | "Contact details are hidden in reports. Open the member record to see them, or include them in an export with confirmation." |
| Columns | "Columns" · "Show or hide columns for this report." · "Reset to default" · "Done" · "Choose at least one column." · "Email and mobile are masked in reports." |
| Saved filters | "Saved filters" · "Save current filters" · "Manage" · "Filter name" · "Make default for this report" · "Save" · "Cancel" · "No saved filters yet. Set your filters, then save them here." · "A saved filter with this name already exists." |
| Saved filter success | "Filter saved." · "Default filter updated." |
| Export | "Export report" · "Format" · "Excel (.xlsx)" · "PDF" · "Include contact details" · "Email and mobile are masked by default. Including them is recorded in the audit trail." · "Cancel" · "Export" |
| Export confirm | "Contact details will be included. This export is recorded in the audit trail." · "Export with details" |
| Export success | "Export recorded in the audit trail." |
| Export failure | "The file could not be created. Try again." |
| Export too large | "This export has too many rows. Narrow the filters or shorten the period." |
| Loading | "Loading report…" (visually a skeleton) |
| Empty | "No records for this report yet." · "No records match these filters." · "Clear filters" |
| Error | "This report could not be loaded." · "Try again" · "The report catalogue could not be loaded." |
| Partial | "Some sections could not be loaded. Try again." |
| No access | "You do not have access to this record." |
| Unknown report | "This report does not exist." · "Back to reports" |
| Offline | "No connection. Changes will not be saved." |
| Definition tooltip | "Overdue: still open after {CFG-32} days." · "Acceptance rate: accepted ÷ (accepted + rejected + expired + withdrawn)." · "Flagged: reported by {CFG-15} different members." |
| Print note | "Contact details are masked in this report." |

Style: sentence case, active voice, one idea per sentence, numbers as digits, no exclamation marks, never blame (UI Plan §3.8).

---

## 9. API mapping

| UI action | API call (API plan) |
|---|---|
| Load the catalogue | `GET /admin/reports` |
| Load filter option lists (cached for the session) | `GET /admin/reports/options` |
| Load a report definition on open | `GET /admin/reports/{reportKey}` |
| Run / refresh a report with filters, sort, page | `POST /admin/reports/{reportKey}/run` |
| Change a filter or sort | Rerun with the same `POST /admin/reports/{reportKey}/run` |
| Change page or page size | Rerun with updated paging |
| Export Excel/PDF | `POST /admin/reports/{reportKey}/export` (file response) |
| List saved filters | `GET /admin/reports/{reportKey}/saved-filters` |
| Save current filters | `POST /admin/reports/{reportKey}/saved-filters` |
| Rename/update/delete a saved filter | `PUT/DELETE /admin/reports/saved-filters/{id}` |
| Load column preferences | `GET /admin/reports/{reportKey}/preferences` |
| Save columns / page size | `PUT /admin/reports/{reportKey}/preferences` |
| Open a drill-down within M15 | Apply the returned `drillDown` filter and rerun |
| Open an owning record/list | Navigate to `drillDown.uiRoute` / `recordRef.uiRoute` (M10–M13) |
| Print | No API; browser print of the current view |

Client rules:

- Always send the Admin token; never build a report filter into a hard-coded URL when the API returned a `drillDown`.
- Run a report only through the definition's declared filters and sorts; do not invent controls.
- Render only the columns returned in the active section; masked contact cells never receive a raw value.
- On `dataWarnings[]`, show the section warning and keep loaded sections.
- On `403` → generic no-access; on `404 REPORT_NOT_FOUND` → unknown report; on `413` → export-size message; on `503` → retry message. Never guess.
- Dates use `DD-MMM-YYYY`, times `8:05 AM`, India time.
- Do not auto-email, schedule or share reports.

---

## 10. Dependencies and placeholders

| Dependency | Until it exists, the UI does |
|---|---|
| M1/M10 member data | RPT-1/2 rows show an inline "Member data is not available yet." warning; other reports still work |
| M11 route/lead/connection/matching queries | The affected report shows a section warning and no fake zero |
| M3 fuzzy grouping | RPT-4 shows "Route coverage is not available yet." rather than reimplementing similarity |
| M6 chat counts | RPT-13 shows a section warning; no message UI exists at all |
| M7/M12 rating and moderation | RPT-14/15/16 show a section warning |
| M8/M12 safety | RPT-17–22 show a section warning |
| M9 notifications | RPT-23 shows a section warning |
| M13 config/legal/cities/recalc | RPT-26/28/29/30 show a section warning |
| Foundation audit + login history | RPT-24/25 show a section warning |
| ClosedXML / QuestPDF packages | Excel/PDF buttons show "Export is not available yet." with Export disabled; no fake download |
| Saved-filter/preference tables | Saved filters and Columns menus are hidden until the endpoints exist; defaults are used |
| Shared C-27/C-28/C-29/C-23 | Reuse from earlier Admin screens; build only the M15-specific components |

The catalogue is never blocked by a missing module: an unavailable report is visibly unavailable, not zero and not a broken page.

---

## 11. Delivery plan (M15 UI)

| Step | Work | Depends on |
|---|---|---|
| 1 | Admin shell Reports entry and `/admin/reports` route | API 1 |
| 2 | Reports catalogue: groups, search, rows, empty/error/loading, phone cards | API 1 |
| 3 | Report View skeleton: header, breadcrumb, actions, unknown-report state | API 3 |
| 4 | Definition-driven filter bar, chips, Clear all, period/custom date | API 3/4 |
| 5 | Summary metric tiles with definition tooltips and drill-down | API 4, 5 |
| 6 | Report data table: columns, sort, paging, status badges, row links | API 4 |
| 7 | Multi-section tabs (RPT-9, RPT-11, RPT-19, RPT-22, RPT-23) | API 4 |
| 8 | Masked contact cells and accessible tooltip | API 4 |
| 9 | Saved filters menu, save dialog, manage, default | API 6–9 |
| 10 | Columns dialog and persistence | API 10–11 |
| 11 | Export dialog, contact-details confirm, download, error/row-cap states | API 5 |
| 12 | Print stylesheet and print verification | Report page working |
| 13 | Drill-down: same-report filters and owning-screen navigation | API 4 |
| 14 | Partial, empty, error, offline and no-access states | API running |
| 15 | Responsive pass: phone filter sheet, table scroll, overflow actions | — |
| 16 | Accessibility pass: table semantics, filters, dialogs, live regions, 200% zoom | — |
| 17 | QA: all 30 reports open, masking, export, saved filters, drill-downs, performance, slow network | API running |

Suggested route files (framework-agnostic naming): `admin/reports/index` (catalogue), `admin/reports/[reportKey]` (view), plus components `ReportCatalogueList`, `ReportFilterBar`, `ReportMetricTile`, `ReportDataTable`, `ReportSavedFiltersMenu`, `ReportColumnsDialog`, `ReportExportDialog`, `ReportSectionTabs`.

---

## 12. Acceptance checklist (UI)

| ID | Check |
|---|---|
| AC-24.1 | A Member opening `/admin/reports` or a report sees the generic no-access page; no report title or data leaks; the attempt is logged |
| AC-24.2 | RPT-13 and every chat-related view show counts only; no message text, preview or chat link exists anywhere in M15 |
| AC-24.3 | Exporting RPT-1 without "Include contact details" produces masked email/mobile columns; exporting with it requires confirmation and shows the audit notice |
| AC-24.4 | Clicking a figure in RPT-11 opens the underlying connections with the same period/status |
| BR-24.1 | No report row, count or source record can be edited from M15; no edit control exists |
| BR-24.2 | Chat reports show counts only; print and export follow the same rule |
| BR-24.3 | Contact masking is visible on screen and in exports; reveal is confirmed and logged |
| BR-24.4 | RPT-4 groups stop names the same way matching does (spot-check known variants) |
| BR-24.5 | Member counts show each member once (RPT-2, RPT-15, RPT-21, RPT-30 spot-check) |
| BR-24.6 | All dates render `DD-MMM-YYYY` and times `8:05 AM` in India time |
| BR-24.7 | Members have no reports navigation and no accessible report route |
| SC-24.1 | RPT-9 Last 7 days shows the example funnel figures with drill-downs |
| SC-24.2 | RPT-4 shows "Kalkaji" variants and unmatched "Sai Mandir Gate" |
| SC-24.3 | RPT-1 masked export, then confirmed contact export and audit notice |
| SC-24.4 | RPT-27 lists Admin chat accesses with no chat text |
| SC-24.5 | RPT-15 with average below 3.0 and RPT-21 cross-check |
| UP-1 | On phone, the primary action (Open / Export) is reachable one-handed; filters in a sheet |
| UP-4 | Only Admin sees member records; reports never expose contact details to members (no member route) |
| UP-9 | Same status words/colours as the rest of the product (UI Plan §3.7) |
| UP-10 | Loading, empty, filtered-empty, partial, error, no-access, offline, exporting and row-cap states are designed |
| UP-11 | Contrast, focus, labels, targets, keyboard, screen-reader names and 200% zoom pass |
| UP-12 | Catalogue is calm and index-like; report view is dense with predictable controls |
| — | Catalogue never runs a report or shows a live count |
| — | Export/Print include all sections; the screen shows the active section |
| — | Saved filters are private to the Admin and survive a new session |
| — | Column choices are remembered per Admin per report |
| — | No scheduling/emailing control exists |

---

## 13. Open UI decisions

| # | Question | Proposed default |
|---|---|---|
| UD-UI-1 | Catalogue group count: the UI reference says "six groups" while the spec lists seven | Seven groups; "Connections" and "Chat, Rating & Notifications" stay separate, because the spec's catalogue and report IDs are grouped that way |
| UD-UI-2 | Filter apply model | Selects/presets apply immediately; custom date range applies via **Apply**; free-text on Enter/blur; debounce 300 ms |
| UD-UI-3 | Default export format | Excel (`.xlsx`) |
| UD-UI-4 | Contact-details confirmation | Inline warning on tick + a second confirm step on Export; audit notice in both |
| UD-UI-5 | Default saved filter on open | Apply it and show a "Default filter" chip; the Admin can Clear all |
| UD-UI-6 | Saved filter scope | Private per Admin in Phase 1; no sharing/team filters |
| UD-UI-7 | Column reorder | Show/hide only, definition order preserved in Phase 1 |
| UD-UI-8 | Row click vs record link | The record reference is the link; clicking elsewhere selects the row without navigating, so text can be selected |
| UD-UI-9 | Mobile table | Horizontal scroll inside the table card with a sticky first column; no card-per-row conversion for registers |
| UD-UI-10 | Print target | Current filtered view, all sections, page numbers, mask note; browser print only |
| UD-UI-11 | Multi-section layout | Tabs for breakdown sections; primary first; Export/Print include all |
| UD-UI-12 | Metric tiles: always shown? | Only when the definition returns metrics; register-only reports go straight from filters to the table |
| UD-UI-13 | Definition help | An `(i)` on derived figures and config-driven labels; copy comes from the API definition |
| UD-UI-14 | Search scope | Catalogue search covers code, title and purpose only; no data search from the catalogue |
| UD-UI-15 | Report View page size | Default from preferences, otherwise 25; options 10/25/50/100 |
| UD-UI-16 | Unknown report handling | Standard "This report does not exist." page with Back to reports; no redirect |
| UD-UI-17 | Chat access from RPT-13 | None; drill-down goes to the accepted-connections list only |
| UD-UI-18 | Confirmation language for export | "Contact details will be included. This export is recorded in the audit trail." (matches BR-24.3) |
| UD-UI-19 | Print vs Export PDF | Two explicit actions; Print uses the browser and includes the current screen; Export → PDF is server-rendered |
| UD-UI-20 | Stale data after logout | Clear all report data; never show the previous Admin's rows |
| UD-UI-21 | Member's own reports (SCR-17.4) | Not linked from M15; members use M8's My Reports screen |
| UD-UI-22 | Row-cap message location | Inside the Export dialog with guidance to narrow filters; the table keeps the full paged result |
| UD-UI-23 | Definition-driven control rendering | The UI renders only filters declared for the report; a missing option list disables that filter with a reason, never a blank select |
| UD-UI-24 | Empty-state actions | No automatic navigation suggestions except Clear filters; the catalogue is the next step |

---

## 14. Traceability

| Spec item | Where in this plan |
|---|---|
| Purpose / Admin-only catalogue | §1, §2.2, §3 |
| Dependencies M1–M14 | §10 |
| SCR-24.1 Reports Home | §4.1 |
| SCR-24.2 Report View | §4.2–§4.7 |
| Common report behaviour | §4.2–§4.5 |
| Filters | §4.3 |
| Export Excel/PDF | §4.5, §9 |
| Print | §4.7 |
| Drill-down | §4.6 |
| Saved filters | §4.3 |
| Columns remembered | §4.4 |
| Contact masking / include confirmation | §4.5, §8 |
| No chat content | §1, §4.2, §4.6, §8 |
| No scheduling/emailing | §1, §4.5 |
| Report group access by role | §2.2, §2.3, §12 |
| BR-24.1 read-only | §1, §2.2, §12 |
| BR-24.2 no chat text | §1, §4.2, §4.6, §12 |
| BR-24.3 masked export | §4.5, §12 |
| BR-24.4 fuzzy grouping | §4.8, §12 |
| BR-24.5 member counted once | §12 |
| BR-24.6 dates/India time | §4.3, §8, §12 |
| BR-24.7 no member access | §2.2, §12 |
| SC-24.1…SC-24.5 | §4.8 |
| AC-24.1…AC-24.4 | §4.8, §12 |
| W-15.1 Catalogue | §4.1 |
| W-15.2 Report page | §4.2 |
| UI Plan §1 principles | §1, §4, §7 |
| UI Plan §3 design system | §3, §4, §7, §8 |
| UI Plan §4.2 Admin navigation | §2.1 |
| UI Plan §7 cross-module states | §5 |
| UI Plan §8 delivery | §11 |
