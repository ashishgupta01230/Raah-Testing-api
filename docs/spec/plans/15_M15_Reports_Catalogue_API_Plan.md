# M15 — Reports Catalogue — API Plan

| | |
|---|---|
| **Module** | M15 — Reports Catalogue (spec `docs/spec/15_M15_Reports_Catalogue.md`, functional specification Section 24) |
| **Document type** | API implementation plan: report definition registry, catalogue, report runner, filters, drill-down, masking, Excel/PDF export, saved filters, column preferences, authorization, validation, sequencing, tests |
| **Build order** | #15 after M1–M14 (the catalogue reads every module) (see `00_Execution_Plan.md`) |
| **Repo conventions** | ASP.NET Core, `ApiControllerBase`, `[AutoRegister(includeInterfaces: true)]`, `IUnitOfWork`/`BinseraDbContext`, EF migrations, global `ResponseFilterAttribute` envelope |
| **Companion** | UI plan: `15_M15_Reports_Catalogue_UI_Plan.md` |
| **Status** | Plan for review — no code written yet |

---

## 1. Scope

M15 is the **Admin-only read-only reports layer** over every module. It owns no business records. It owns:

1. **Reports Home** (`GET /admin/reports`, SCR-24.1) — the 30-report catalogue in seven groups: Members, Routes, Matching & Leads, Connections, Chat/Rating/Notifications, Safety, System & Audit.
2. **Report definitions** (`GET /admin/reports/{reportKey}`) — per-report title, purpose, filters, columns, sorts, sections, defaults and export capability.
3. **Report runner** (`POST /admin/reports/{reportKey}/run`, SCR-24.2) — filters, paging, sorting, summary metrics, drill-downs and rows computed live.
4. **Export** (`POST /admin/reports/{reportKey}/export`) — Excel (`.xlsx`) and PDF, contact columns masked unless Admin confirms "include contact details" (BR-24.3, AC-24.3).
5. **Saved filters** — an Admin can save a filter combination and re-run it (spec §Common Report Behaviour).
6. **Column preferences** — show/hide columns, remembered per Admin per report.
7. **Drill-downs** — every summary figure returns the records behind it (BR-24.4 / AC-24.4).
8. **Safe defaults** — no chat text, read-only, India-time dates, member counted once (BR-24.1, BR-24.2, BR-24.5, BR-24.6).

Out of scope (owned elsewhere):

| Concern | Owner |
|---|---|
| Member identity, verification, lock, login audit | Foundation / M1 / M10 |
| Routes, legs, versions, status changes | M2 / M11 |
| Fuzzy stop-name grouping and matching rules | M3 / M11 |
| Leads, dismissal, ranking | M4 / M11 |
| Connections and request lifecycle | M5 / M11 |
| Chat counts (no content) | M6 |
| Ratings, hidden comments | M7 / M12 |
| Safety reports, sanctions, flagged members, chat access log | M8 / M12 |
| Notifications and email outbox | M9 |
| Configuration, recalculation runs, legal acceptance, cities | M13 |
| Admin dashboard composition | M14 |
| Member's own reports (SCR-17.4) | M8 |

**Hard non-goals:**

- **No report write route.** There is no `POST/PUT/PATCH/DELETE` that edits a report row, a count or a source record (BR-24.1). The only writes in M15 are the Admin's own saved filters and column preferences.
- **No chat content, ever.** No DTO, column, export or drill-down contains message text; RPT-13 returns counts only (BR-24.2, AC-24.2).
- **No member access.** There is no `/me/reports` catalogue; a Member token on `/admin/reports*` returns `403` and the attempt is logged (AC-24.1, BR-24.7).
- **No scheduling or emailing of reports** (out of Phase 1).
- **No stored report results.** A report is computed from current records at request time; no copied report table.
- **No cross-member leakage.** A report never lets one member read another member's data because members have no report access at all (BR-24.7).

---

## 2. Module boundaries

### 2.1 Contracts consumed

M15 reuses each module's existing read queries where they exist (M10/M11/M12/M13 already expose the same records). It adds **thin read projections** only where an owning module has no suitable query. Method placement is open decision UD-API-1.

| Contract | Source | Data used by M15 |
|---|---|---|
| `IMemberReportReader` | Foundation / M1 / M10 | member no., name, role, vehicle, status, verification, registered on, last login, locked; email/mobile (masked columns); counts and distinct-member joins |
| `ILoginAuditReportReader` | Foundation / M10 | login time, device, IP, success/failure, member |
| `IRouteReportReader` | M2 / M11 | route no., member, Start/End city, role/type, status, Going/Return points, days, times, versions, activated on, active-since; supply/demand aggregates |
| `IStopNameGroupingReader` | M3 / M11 | fuzzy stop-name groups, variants, route counts, matched counts, unmatched names (same rule as matching, BR-24.4) |
| `IMatchingReportReader` | M3 / M11 | leads created, Full Route / Useful Segment per leg, average leads per Active route, both-legs leads, Active routes with no leads |
| `ILeadReportReader` | M4 / M11 | lead register, lead status, viewed/dismissed/requested/accepted counts, per-leg match type, last calculated |
| `IConnectionReportReader` | M5 / M11 | connection register, statuses, sent/responded/ended dates, response hours, withdrawal source, acceptance rate |
| `IChatActivityReportReader` | M6 | conversation opened, has-reply, message counts, closed chats — **counts only** |
| `IRatingReportReader` | M7 / M12 | ratings count, average, 1–5 distribution, low-rated members, moderation log |
| `INotificationDeliveryReportReader` | M9 | event type, created, sent, failed, opened (in-app) |
| `ISafetyReportReader` | M8 / M12 | SAF register, age/overdue, reasons, status, action, closed on, action counts, block/restriction register, flagged members, member-to-member block counts |
| `IAuditReportReader` | Foundation | date, user, role, record/entity, action, old value, new value, reason |
| `IChatAccessLogReportReader` | M12 | date, Admin, report no., connection no. (access log written by M12) |
| `IConfigChangeReportReader` | M13 | setting, old value, new value, changed by, date, remark |
| `IRecalculationRunReportReader` | M13 | run date, Admin, leads created/withdrawn, routes processed |
| `ILegalAcceptanceReportReader` | M13 | member, document, version, accepted on; pending current version |
| `ICityReportReader` | M13 | city, state, status, Active routes, members, created on |
| `IAppConfigReader` | Foundation | CFG-15 (report threshold), CFG-32 (overdue days), CFG-5, CFG-19, CFG-28 as needed for defaults/labels |
| `IClock` | Foundation | India-time period boundaries and `generatedAtUtc` |
| `IAuditService` | Foundation | append-only audit for export and contact-detail confirmation; security log for denied access |

### 2.2 Contracts provided by M15

| Contract | Purpose | Consumer |
|---|---|---|
| `IReportCatalogueService` | Returns the grouped catalogue and per-report definition | Admin UI |
| `IReportDefinitionRegistry` | Single source of truth for the 30 reports (code, group, title, filters, columns, sorts, sections, defaults) | Runner, catalogue, export |
| `IReportRunner` | Validates filters and runs one report; shapes rows, metrics, drill-downs and masking | Admin UI |
| `IReportExportService` | Renders one report to Excel or PDF with masking and audit | Admin UI |
| `IReportSavedFilterService` | List/create/update/delete an Admin's saved filter combinations | Admin UI |
| `IReportPreferenceService` | Read/write an Admin's visible columns and page size per report | Admin UI |

### 2.3 Rules

- **Definition-driven, not endpoint-per-report.** One catalogue, one runner, one export endpoint; the 30 reports are definitions backed by group providers. This keeps the common behaviour (filters, paging, export, masking, drill-down) identical across every report.
- **Scoped genericity.** The definition/runner/row shape lives **inside M15 only**. It is not a cross-cutting "global reporting framework" and no other module depends on it (repo rule: no premature global abstractions). It is justified because all 30 reports genuinely share one renderer.
- **Read through contracts, never foreign tables.** M15 does not query another module's EF entities directly. If a module already exposes an Admin list query, M15 reuses it.
- **Live data.** No report row or count is stored. Every request recomputes from current records.
- **Admin gate on every route.** A plain reject uses `StatusCode(403)` (never `Forbid()`).
- **Definition stability.** `ReportKey` codes are public identifiers; renaming a code is a breaking change. Titles/purposes may change without a migration.
- **Masking is structural.** Contact columns are flagged in the definition; the runner replaces values before building the response. Raw email/mobile never leave the server when masking is on.
- **No member id from the caller for data ownership.** M15 is Admin-only and its reports are platform-wide; there is no "my reports" route.

---

## 3. Existing repository conventions to follow

| Topic | Convention |
|---|---|
| Controller | Inherit `ApiControllerBase`; prefix `admin/reports`; services via primary constructor |
| DI | `[AutoRegister(includeInterfaces: true)]`; interfaces in `Binsera.Core`; no manual `AddScoped` |
| Response | `Ok(payload)` wrapped by `ResponseFilterAttribute` |
| Non-2xx | `BadRequest(new { code, message })`, `NotFound(new { code, message })`, `StatusCode(403)`, `StatusCode(413, ...)`; **never** `Forbid()` / `Challenge()` (swallowed to 200) |
| Persistence | `IUnitOfWork` / `BinseraDbContext`; migrations only for the two preference tables |
| Migrations | `yyyyMMddHHmmss_DescriptiveName`, paired `.cs` + `.Designer.cs`, `long Id` PK, audit columns, `IsDeleted`, per-column indexes |
| Validation | No FluentValidation; validate inside the application service against the report definition; unit-test the rules |
| Audit | Append-only Foundation audit; export and contact confirmation are audited; reads are not business audit events |
| Current user | `UserId`, `UserName`, `RoleId` from `ApiControllerBase`; Admin identity for saved filters/preferences |
| Export | Return a `FileResult`; `ResponseFilterAttribute` leaves file results untouched |
| Admin gate | `RoleId == (int)RoleType.Admin` (and `SubAdmin` only if the Foundation role matrix grants reports — UD-API-20) |
| Dates | Store/return UTC; render DD-MMM-YYYY and 12-hour time in India time (BR-24.6) |

**Route prefix (no `/api`):** `/admin/reports`.

---

## 4. Data model and definitions

### 4.1 No report table (default)

M15 owns no business records. It does **not** copy members, routes, leads, connections, reports, ratings, notifications or audit rows into a reporting table. A copied table would violate "always computed from current records" (BR-24.1).

**Optional read projection (UD-API-2).** Only if a report is measured as too slow at production volume, add a short-lived aggregate projection for that one report, kept fresh within the period granularity and clearly labelled. Do not build it pre-emptively.

### 4.2 M15-owned preference tables

Two small tables persist the Admin's own UI choices. They are not report data.

**`raah_ReportSavedFilter`**

| Column | Type | Notes |
|---|---|---|
| `Id` | bigint identity PK | |
| `AdminMemberId` | bigint | FK → `member_Master.Id`; the Admin who owns the saved filter |
| `ReportKey` | nvarchar(16) | e.g. `RPT-9` |
| `Name` | nvarchar(100) | Admin-supplied name |
| `FilterJson` | nvarchar(max) | Serialized validated `ReportFilterDto` |
| `IsDefault` | bit | Optional default filter for this report/Admin |
| `CreatedDate`, `CreatedBy`, `ModifiedDate`, `ModifiedBy` | audit columns | |
| `IsDeleted` | bit | Soft delete |

Indexes: unique `(AdminMemberId, ReportKey, Name)` filtered on `IsDeleted = 0`; `(AdminMemberId, ReportKey)`.

**`raah_ReportColumnPreference`**

| Column | Type | Notes |
|---|---|---|
| `Id` | bigint identity PK | |
| `AdminMemberId` | bigint | FK → `member_Master.Id` |
| `ReportKey` | nvarchar(16) | |
| `VisibleColumns` | nvarchar(1000) | Comma-separated column keys in display order |
| `PageSize` | int | 10/25/50/100 |
| `CreatedDate`, `CreatedBy`, `ModifiedDate`, `ModifiedBy` | audit columns | |
| `IsDeleted` | bit | |

Index: unique `(AdminMemberId, ReportKey)` filtered on `IsDeleted = 0`.

**Migration:** `yyyyMMddHHmmss_AddReportSavedFiltersAndColumnPreferences`. `Down()` drops both tables. Do not touch `member_Master`.

### 4.3 Enums (new in M15)

```
ReportKey {
  Rpt1 = 1, Rpt2 = 2, Rpt3 = 3, Rpt4 = 4, Rpt5 = 5,
  Rpt6 = 6, Rpt7 = 7, Rpt8 = 8, Rpt9 = 9,
  Rpt10 = 10, Rpt11 = 11, Rpt12 = 12,
  Rpt13 = 13, Rpt14 = 14, Rpt15 = 15, Rpt16 = 16, Rpt23 = 23,
  Rpt17 = 17, Rpt18 = 18, Rpt19 = 19, Rpt20 = 20, Rpt21 = 21, Rpt22 = 22,
  Rpt24 = 24, Rpt25 = 25, Rpt26 = 26, Rpt27 = 27, Rpt28 = 28, Rpt29 = 29, Rpt30 = 30
}

ReportGroup {
  Members = 1, Routes = 2, MatchingAndLeads = 3, Connections = 4,
  ChatRatingNotification = 5, Safety = 6, SystemAndAudit = 7
}

ReportKind { Register = 1, Funnel = 2, Summary = 3, SummaryAndRegister = 4 }

ReportColumnKind {
  Text = 1, Number = 2, Percent = 3, Date = 4, DateTime = 5,
  Duration = 6, Status = 7, Badge = 8, Route = 9, MaskedContact = 10
}

ReportCellTone { Neutral = 0, Success = 1, Warning = 2, Danger = 3, Info = 4 }

ReportExportFormat { Xlsx = 1, Pdf = 2 }

ReportPeriodPreset { Today = 1, Last7Days = 2, Last30Days = 3, ThisMonth = 4, Custom = 5, AllTime = 6 }

ReportFilterKey {
  Period, FromDate, ToDate, Status, JourneyRole, Vehicle, Verification,
  Member, Search, City, Leg, RouteType, MatchType, Reason, RatingBelow,
  MinReporters, OverdueOnly, Outcome, EventType, DocumentType, RecordType,
  Action, SettingKey, Admin, LoginSuccess, HasReturnLeg, MinDays, TimeBand,
  StopName, GroupBy, Bucket, Mode
}

ReportSortDirection { Asc = 1, Desc = 2 }

ReportSectionKey { Primary = 1, ByRole = 2, ByMatchType = 3, ByPeriod = 4,
                   ByCity = 5, ByTimeBand = 6, ByReason = 7, ByEventType = 8,
                   ByDocument = 9, ByDimension = 10 }

// Reuse (never redefine)
MemberStatus, RouteStatus, JourneyRole, VehicleType, LeadStatus,
ConnectionStatus, SafetyReportStatus, MatchType, LegType
```

### 4.4 Period semantics

| Preset | Window (India time, `Asia/Kolkata`) |
|---|---|
| `Today` | Local midnight today → now |
| `Last7Days` | Local midnight 6 days ago → now (7 calendar days) |
| `Last30Days` | Local midnight 29 days ago → now (30 calendar days) |
| `ThisMonth` | Local midnight on the 1st of the current month → now |
| `Custom` | `fromDate` 00:00 → `toDate` 23:59:59.999, inclusive, India time; both required |
| `AllTime` | No lower bound; upper bound = now |

Rules:

- The response carries `period.fromUtc`, `period.toUtc`, `period.timeZone = "Asia/Kolkata"` and `dayCount`.
- **Stock reports** (RPT-5, RPT-14 default, RPT-15, RPT-20, RPT-21, RPT-30) are as-of-now; the period filter may be hidden or used only for optional sub-counts.
- **Period reports** (funnels, registers, logs) apply the window to their natural date (registered on, created on, sent on, occurred on, activated on).
- A count of zero is `0`; `null` means "section not loaded / source failed" and always carries a `dataWarnings[]` entry.

### 4.5 Definitions that reports must share

| Term | Definition |
|---|---|
| Full Route vs Useful Segment | Per-leg match classification as M4 displays it; a lead with a Full Route leg is counted under Full Route (UD-API-14, reuse M14 definition) |
| Acceptance rate | Accepted ÷ (Accepted + Rejected + Expired + Withdrawn) for connections in the period; `null` when denominator is 0 |
| Response time | Hours from request `sent` to first `accepted`/`rejected`; unanswered/expired not included in average/median (UD-API-8) |
| Overdue report | Still Submitted or Under Review after CFG-32 days (default 3) |
| Flagged member | Reported by at least CFG-15 distinct members (default 3) |
| Low-rated member | Average rating below the requested level (default 3.0) with at least one rating |
| Routes without leads | Active routes with zero leads after the minimum active-since window (default 1 day; filterable) |
| Member counted once | Any count of members uses `COUNT(DISTINCT MemberId)` even if the member has several routes/leads/blocks in the period (BR-24.5) |
| Fuzzy stop-name group | The same similarity/grouping rule used by matching (M3) and M11 matching health (BR-24.4) |
| Time band | Morning 05:00–09:59, Midday 10:00–13:59, Evening 14:00–18:59, Night 19:00–04:59 (UD-API-11) |

---

## 5. DTOs (Binsera.Core)

Suggested namespaces: `Binsera.Core.Reports.Models`, `Binsera.Core.Reports.Models.Admin`, `Binsera.Core.Reports.Contracts`, `Binsera.Core.Reports.Enums`.

### 5.1 Shared shapes

```
ReportDrillDownDto                     // shape mirrors M14's DrillDownDto for UI reuse
  uiRoute        string               // e.g. "/admin/connections?status=Accepted"
  apiRoute       string               // e.g. "/admin/connections"
  query          object               // already URL-safe key/values
  label          string               // e.g. "View accepted connections"

ReportDataWarningDto
  section        string               // Primary | ByRole | ByCity | ...
  code           string               // SOURCE_UNAVAILABLE | SOURCE_TIMEOUT | PARTIAL_DATA
  message        string               // UI-safe, no internals
  retryable      bool

ReportPeriodDto
  preset         string               // Today | Last7Days | Last30Days | ThisMonth | Custom | AllTime
  label          string
  fromUtc        DateTime?
  toUtc          DateTime
  timeZone       string               // Asia/Kolkata
  dayCount       int?
```

### 5.2 Catalogue and definitions

```
ReportCatalogueDto
  groups         ReportGroupDto[]

ReportGroupDto
  key            string               // Members | Routes | MatchingAndLeads | Connections |
                                      // ChatRatingNotification | Safety | SystemAndAudit
  title          string
  description    string?
  reports        ReportCatalogueItemDto[]

ReportCatalogueItemDto
  key            string               // RPT-1
  reportKey      string               // internal stable key (same value)
  title          string
  purpose        string
  kind           string               // Register | Funnel | Summary | SummaryAndRegister
  defaultPeriod  string
  availableFilters string[]           // filter keys
  exportFormats  string[]             // ["Xlsx","Pdf"]
  supportsContactDetails bool

ReportDefinitionDto
  key            string
  title          string
  purpose        string
  group          string
  kind           string
  defaultPeriod  string
  periods        { key, label }[]
  filters        ReportFilterDescriptorDto[]
  columns        ReportColumnDto[]
  sorts          { key, label, defaultDirection }[]
  sections       { key, title, primary: bool }[]
  exportFormats  string[]
  supportsContactDetails bool
  defaultPageSize int
  maxPageSize    int
  notes          string[]             // definitions such as "counts only, no chat text"

ReportFilterDescriptorDto
  key            string               // Period | Status | City | ...
  label          string
  kind           string               // DateRange | Select | MultiSelect | Member | Text |
                                      // Number | Boolean | Date
  required       bool
  optionsKey     string?              // key into ReportFilterOptionsDto
  defaultValue   object?
  help           string?

ReportColumnDto
  key            string
  label          string
  kind           string               // Text | Number | Percent | Date | DateTime | Duration |
                                      // Status | Badge | Route | MaskedContact
  isContact      bool                 // true only for email/mobile
  defaultVisible bool
  sortable       bool
  align          string               // left | right | center
  widthHint      int?                 // px hint for columns dialog/export
```

### 5.3 Report request

```
ReportFilterDto
  period         string?
  fromDate       DateOnly?            // India date
  toDate         DateOnly?
  status         string?
  journeyRole    string?
  vehicle        string?
  verification   string?
  member         long?                // member id (Admin selected)
  search         string?              // name / member no. / route no. / SAF no.
  city           long?
  leg            string?              // Going | Return | Both
  routeType      string?              // going | return | both (alias for leg where needed)
  matchType      string?              // FullRoute | UsefulSegment
  reason         string?
  ratingBelow    decimal?
  minReporters   int?
  overdueOnly    bool?
  outcome        string?              // connection status
  eventType      string?
  documentType   string?
  recordType     string?              // audit entity
  action         string?              // audit action
  settingKey     string?
  admin          long?                // Admin member id
  loginSuccess   bool?
  hasReturnLeg   bool?
  minDays        int?
  timeBand       string?
  stopName       string?
  groupBy        string?              // City | TimeBand | StartEndStop
  bucket         string?              // Day | Week | Month
  mode           string?              // RPT-4: Groups|Unmatched; RPT-29: Accepted|Pending

ReportSortDto
  key            string
  direction      string               // Asc | Desc

ReportRunRequestDto
  filters        ReportFilterDto
  sort           ReportSortDto?
  page           int                  // 1-based
  pageSize       int                  // 1..100
  visibleColumns string[]?            // optional override; otherwise preferences
  includeContactDetails bool          // default false
  confirmContactDetails bool          // must be true when includeContactDetails is true
  savedFilterId  long?                // echo only

ReportExportRequestDto
  filters        ReportFilterDto
  sort           ReportSortDto?
  format         string               // Xlsx | Pdf
  visibleColumns string[]?
  includeContactDetails bool
  confirmContactDetails bool
```

### 5.4 Report result

```
ReportResultDto
  key            string
  title          string
  group          string
  kind           string
  generatedAtUtc DateTime
  period         ReportPeriodDto?
  filters        ReportFilterDto
  metrics        ReportMetricDto[]
  sections       ReportSectionDto[]
  dataWarnings   ReportDataWarningDto[]

ReportMetricDto
  key            string
  label          string
  value          string               // formatted (India date/12-hour where relevant)
  valueKind      string               // Count | Percent | Duration | Average
  tone           string?              // Neutral | Success | Warning | Danger | Info
  drillDown      ReportDrillDownDto?
  definition     string?              // tooltip: how the figure is computed

ReportSectionDto
  key            string               // Primary | ByRole | ByPeriod | ...
  title          string?
  columns        ReportColumnDto[]      // effective (visible) columns in order
  rows           ReportRowDto[]
  paging         ReportPagingDto?
  sorting        ReportSortDto?
  totalRow       ReportRowDto?          // optional totals row for numeric columns

ReportPagingDto
  page           int
  pageSize       int
  totalCount     int
  totalPages     int

ReportRowDto
  cells          Dictionary<string, ReportCellDto>   // keyed by column key
  recordRef      ReportRecordRefDto?

ReportCellDto
  text           string?               // display value; "••••" for masked contacts
  tone           string?               // Neutral | Success | Warning | Danger | Info

ReportRecordRefDto
  type           string                // Member | Route | Lead | Connection | SafetyReport |
                                       // Rating | NotificationEvent | ConfigSetting |
                                       // LegalDocument | City | AuditRecord
  id             long?
  uiRoute        string?               // e.g. "/admin/members/123"
```

### 5.5 Saved filters and preferences

```
ReportSavedFilterDto
  id             long
  reportKey      string
  name           string
  filters        ReportFilterDto
  isDefault      bool
  createdAtUtc   DateTime

CreateReportSavedFilterRequestDto
  name           string               // 1..100 characters, trimmed
  filters        ReportFilterDto
  isDefault      bool

UpdateReportSavedFilterRequestDto
  name           string?
  filters        ReportFilterDto?
  isDefault      bool?

ReportColumnPreferenceDto
  reportKey      string
  visibleColumns string[]
  pageSize       int

SaveReportColumnPreferenceRequestDto
  visibleColumns string[]
  pageSize       int
```

### 5.6 Filter options

```
ReportFilterOptionsDto
  periods        { key, label }[]
  journeyRoles   { key, label }[]
  memberStatuses { key, label, tone }[]
  routeStatuses  { key, label, tone }[]
  verificationStatuses { key, label }[]
  leadStatuses   { key, label, tone }[]
  connectionStatuses { key, label, tone }[]
  reportStatuses { key, label, tone }[]
  matchTypes     { key, label }[]
  legs           { key, label }[]
  routeTypes     { key, label }[]
  safetyReasons  { key, label }[]
  notificationEventTypes { key, label }[]
  legalDocumentTypes { key, label }[]
  auditActions   { key, label }[]
  auditRecordTypes { key, label }[]
  timeBands      { key, label }[]
  cities         { id, name, state? }[]
  admins         { id, name }[]
  exportFormats  { key, label }[]
  ratingScale    int[]                 // 1..5
```

---

## 6. Endpoint catalogue

| # | Method | Route | Purpose | Success |
|---|---|---|---|---|
| 1 | GET | `/admin/reports` | Reports catalogue grouped by report group | 200 `ReportCatalogueDto` |
| 2 | GET | `/admin/reports/options` | Filter option lists (statuses, cities, reasons, admins, etc.) | 200 `ReportFilterOptionsDto` |
| 3 | GET | `/admin/reports/{reportKey}` | One report definition (filters, columns, sorts, sections, defaults) | 200 `ReportDefinitionDto` |
| 4 | POST | `/admin/reports/{reportKey}/run` | Run a report (read-only POST: complex filters, paging, sorting) | 200 `ReportResultDto` |
| 5 | POST | `/admin/reports/{reportKey}/export` | Export the current report to Excel or PDF (masked by default) | 200 file |
| 6 | GET | `/admin/reports/{reportKey}/saved-filters` | List the caller's saved filters for this report | 200 `ReportSavedFilterDto[]` |
| 7 | POST | `/admin/reports/{reportKey}/saved-filters` | Save the current filter combination | 201 `ReportSavedFilterDto` |
| 8 | PUT | `/admin/reports/saved-filters/{id}` | Rename/update a saved filter (owner only) | 200 `ReportSavedFilterDto` |
| 9 | DELETE | `/admin/reports/saved-filters/{id}` | Delete a saved filter (owner only) | 204 |
| 10 | GET | `/admin/reports/{reportKey}/preferences` | The caller's visible columns and page size | 200 `ReportColumnPreferenceDto` |
| 11 | PUT | `/admin/reports/{reportKey}/preferences` | Save visible columns / page size | 200 `ReportColumnPreferenceDto` |

Notes:

- **Read-only POST.** `/run` and `/export` use `POST` because filters are heterogeneous and potentially long; they mutate nothing. Existing exports in M10–M13 are also `POST`.
- **No report data writes.** No route accepts a row edit, a count adjustment or a record deletion.
- **No member route.** There is no `/me/reports` catalogue.
- **Route precedence.** Literal segments `options`, `saved-filters` and `preferences` are declared before `{reportKey}`; constrain `{reportKey}` to the `RPT-n` shape (or validate and return `REPORT_NOT_FOUND`) so `/admin/reports/options` is never parsed as a report key.
- **Export is a `FileResult`**, left untouched by `ResponseFilterAttribute`.

---

## 7. Report catalogue definitions

All 30 reports are defined here. **Kind**: Register = rows only; Funnel/Summary = metrics plus rows; SummaryAndRegister = summary metrics plus a full register. "Default period" is the initial filter. Every report is Admin-only, read-only, exportable to Xlsx and PDF, supports the definition-declared filters, and never contains chat text.

### 7.1 Members

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-1** | User & Access Report | Register / Foundation+M1+M10 | AllTime | Period/registered range, status, journey role, vehicle, verification, member, search | Member no., name, role, vehicle, status, verification, registered on, last login, locked flag, **Email**, **Mobile** | Metrics: Total, Active, Unverified, Locked. Drill-down → `/admin/members` with the matching filter. Email/mobile are contact columns (masked). |
| **RPT-2** | Registration & Verification Funnel | Funnel + ByPeriod / Foundation+M1+M2+M4+M5 | Last30Days | Period, journey role, city | Per-bucket rows: Bucket, Registered, Verified, With a route, With a lead, With a request, With a connection | Metrics: each stage and conversion % from Registered and from the previous stage. Cohort = members registered in the period; each member counted once (BR-24.5). Bucket default Day (≤31 days), Week (≤180), Month otherwise. Drill-down → `/admin/members?registeredFrom=&registeredTo=` and M11 lead/connection lists. |

### 7.2 Routes

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-3** | Route Register | Register / M2+M11 | AllTime | Period/activated range, status, journey role, city, leg, hasReturnLeg, member, search | Route no., member, Start City, End City, type, status, Going Start → End, Return Start → End, days, times, versions, activated on | Metrics: Total routes, Active, Under Review, Invalid. Drill-down → `/admin/routes` / `/admin/routes/{id}`. |
| **RPT-4** | Route Coverage | Summary + register / M3+M11 | AllTime (stock) | City, stopName, mode = Groups \| Unmatched, search | City, stop-name group, variants, number of routes, number matched, unmatched flag / unmatched stop name | Metrics: distinct stop groups, matched groups, unmatched names. Uses the **same fuzzy rule as matching** (BR-24.4); reuse M11 `stop-names/most-used` and `stop-names/unmatched`. Drill-down → `/admin/matching-health?stopName=` / route lists. |
| **RPT-5** | Supply & Demand | Summary + register / M11 | AllTime (stock) | City, timeBand, groupBy = City \| TimeBand \| StartEndStop, leg/hasReturnLeg | Dimension label, Active Saathi routes, Active Raahi routes, with Return leg, balance | Metrics: Active Saathi routes, Active Raahi routes, with Return, common Start/End stop count. Each route counted once; a dimension total is not a member count. Drill-down → `/admin/routes?status=Active&journeyRole=&cityId=`. |

### 7.3 Matching & Leads

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-6** | Matching Summary | Summary + ByMatchType / M3+M11 | Last7Days | Period, journey role, city, leg | Match type row: Full Route (Going), Full Route (Return), Useful Segment (Going), Useful Segment (Return), leads | Metrics: Leads created, Full Route vs Useful Segment per leg, average leads per Active route, both-legs leads. Drill-down → `/admin/leads?createdFrom=&createdTo=` and `/admin/matching-health`. |
| **RPT-7** | Routes Without Leads | Register / M11 | AllTime (stock) | minDays (default 1), journey role, city, search | Route no., member, type, active since, days with no leads, Start/End | Metric: count of routes with no leads after `minDays`. Drill-down → `/admin/matching-health/no-lead-routes` and `/admin/routes/{id}`. |
| **RPT-8** | Lead Register | Register / M4+M11 | Last7Days | Period/created range, status, matchType, journey role, leg, member, search | Lead no., for member, matched member, legs matched, match type per leg, status, created, last calculated | Metrics: Total, New, Viewed, Dismissed, Requested. Drill-down → `/admin/leads/{id}`; members → `/admin/members/{id}`. |
| **RPT-9** | Lead Conversion | Funnel + ByRole/ByMatchType / M3+M4+M5+M11 | Last7Days | Period, journey role, matchType, leg | Rows by role and by match type: Leads, Viewed, Dismissed, Requested, Accepted | Metrics: Leads, Viewed, Dismissed, Requested, Accepted and rates. **SC-24.1** (400 leads → 90 requests → 48 accepted) is a plain run of this report. Drill-down → `/admin/leads?createdFrom=&createdTo=` and `/admin/connections?status=&sentFrom=`. |

### 7.4 Connections

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-10** | Connection Register | Register / M5+M11 | Last30Days | Period/sent range, status/outcome, journey role, member, search | Connection no., sender, receiver, sent on, status, responded on, ended on, ended by | Metrics: Total, Pending, Accepted, Rejected, Expired, Disconnected. Drill-down → `/admin/connections` / `/admin/connections/{id}`. |
| **RPT-11** | Connection Funnel | Funnel + ByRole / M5+M11 | Last30Days | Period, journey role, status/outcome | Rows by role/status: Sent, Accepted, Rejected, Expired, Withdrawn by sender, Withdrawn by system, Disconnected, Blocked | Metrics for each outcome and acceptance rate. **AC-24.4**: clicking a figure lists the underlying connections. Drill-down → `/admin/connections?status={status}&sentFrom=&sentTo=`. |
| **RPT-12** | Request Response Time | Summary + register / M5+M11 | Last30Days | Period, journey role, direction (sent/received), status | Connection no., sent, answered, hours to answer | Metrics: average and median hours, overall and by role. Drills to `/admin/connections/{id}`. Unanswered/expired excluded (UD-API-8). |

### 7.5 Chat, Rating & Notification

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-13** | Chat Activity Summary | Summary + ByPeriod / M6 | Last30Days | Period | Bucket rows: Conversations opened, with at least one reply, messages, messages per conversation, closed chats | **Counts only — never message text** (BR-24.2/AC-24.2). Drill-down → `/admin/connections?status=Accepted` (counts only; no chat viewer). |
| **RPT-14** | Rating Summary | Summary + register / M7 | AllTime (stock) | Period (optional), journey role, rating range | Member, ratings count, average, 1★, 2★, 3★, 4★, 5★ | Metrics: total ratings, platform average. Drill-down → `/admin/members/{id}` and `/admin/rating-moderation` if comments are hidden. |
| **RPT-15** | Low-Rated Members | Register / M7+M12 | AllTime (stock) | ratingBelow (default 3.0), min ratings (default 1), journey role | Member, ratings count, average, reports against | Metric: members below the level. Drill-down → `/admin/members?ratingBelow=3.0` and `/admin/flagged`. **SC-24.5**. |
| **RPT-16** | Rating Moderation Log | Register / M7+M12 | Last30Days | Period, reason, member, admin, search | Rating no., date, rater, rated member, reason, Admin | Metric: hidden comments in period. Drill-down → `/admin/rating-moderation`. No comment text (the report is the moderation log, not the comment). |
| **RPT-23** | Notification Delivery Summary | Summary + ByEventType / M9 | Last7Days | Period, eventType | Event type, created, sent, failed, opened (in-app) | Metrics: total created, sent, failed, opened. Drill-down → `/admin/notifications` (M9 monitoring view) with the event filter. Never contains notification body text. |

### 7.6 Safety

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-17** | Safety Report Register | Register / M8+M12 | Last30Days | Period, status, reason, member, search | SAF no., date, reporter, reported member, reason, status, action, closed on | Metrics: Submitted, Under Review, Action Taken, Dismissed, Closed. Drill-down → `/admin/safety/reports/{id}` and the filtered queue. |
| **RPT-18** | Overdue Reports | Register / M12 | AllTime (stock) | reason, status, minDays (default CFG-32) | SAF no., age in days, status, reason | Metric: overdue count; rows highlighted by age. Drill-down → `/admin/safety?overdue=true`. |
| **RPT-19** | Action Summary | Summary + ByPeriod/ByReason / M12 | Last30Days | Period, reason, action type | Rows by period and reason: Warning, Restriction, Temporary Block, Permanent Block, Dismissed | Metrics: each action count; no member names on the summary. Drill-down → `/admin/safety?status=ActionTaken` and `/admin/restricted?type=`. |
| **RPT-20** | Block & Restriction Register | Register / M12 | AllTime (stock) | status/type (Restricted, Temporary Block, Permanent Block), reason, member, admin | Member, status, since, end date, reason, by Admin | Metrics: Restricted, Temporary Blocked, Permanently Blocked. Drill-down → `/admin/restricted?type=`. |
| **RPT-21** | Flagged Members | Register / M12 | AllTime (stock) | minReporters (default CFG-15), status, reason | Member, number of different reporters, reasons, current status | Metric: flagged count. **SC-24.5** cross-check with RPT-15. Drill-down → `/admin/flagged`. |
| **RPT-22** | Member Block Summary | Summary + ByPeriod/ByBlockedMember / M8 | Last30Days | Period, bucket | Blocked-member row: Member, times blocked (count only) | Metrics: total blocks in period. **Counts only**; the blocker is never identified. Drill-down → `/admin/restricted?type=Blocked` (counts only, no blocker identity). |

### 7.7 System & Audit

| ID | Report | Kind / source | Default period | Filters | Columns | Metrics and drill-down |
|---|---|---|---|---|---|---|
| **RPT-24** | Audit Trail Report | Register / Foundation audit | Last7Days | Period, admin/user, recordType, action, search | Date, user, role, record, action, old value, new value, reason | Metrics: total changes, distinct users. Drill-down → the affected record through `recordRef`; no report row editing. |
| **RPT-25** | Login Audit | Register / Foundation+M10 | Last7Days | Period, member, loginSuccess, search | Member, login time, device, IP, success/failure | Metrics: successes, failures, distinct members. Drill-down → `/admin/members/{id}` (Account tab). IP is shown to Admin only; email/mobile are not part of this report. |
| **RPT-26** | Configuration Change Report | Register / M13 | Last30Days | Period, settingKey, admin, search | Setting, old value, new value, changed by, date, remark | Metric: changes in period. Drill-down → `/admin/config?setting=`. |
| **RPT-27** | Chat Access Log | Register / M12 | Last30Days | Period, admin, report no., connection no., search | Date, Admin, report no., connection no. | Metric: accesses in period. **SC-24.4**. Drill-down → `/admin/safety/reports/{reportNo}` and `/admin/connections/{connectionNo}`. No chat content. |
| **RPT-28** | Recalculation Log | Register / M13 | Last30Days | Period, admin | Date, Admin, leads created, withdrawn, routes processed | Metrics: runs, leads created, leads withdrawn, routes processed. Drill-down → `/admin/matching/runs/{runId}`. |
| **RPT-29** | Legal Acceptance Report | Summary + register / M13 | AllTime/current | Period (accepted on), documentType, mode = Accepted \| Pending, member, search | Member, document, version, accepted on | Metrics: accepted and pending for the current version (BR-22.16). Drill-down → `/admin/legal/{documentType}/acceptance` and `/admin/members/{id}`. |
| **RPT-30** | City Register | Register / M13 | AllTime (stock) | status, search | City, state, status, Active routes, members, created on | Metrics: cities, active cities, cities with routes. Members counted once per city (BR-24.5). Drill-down → `/admin/cities/{id}` and `/admin/routes?cityId=`. |

### 7.8 Report keys and section keys

- A report's `ReportKey` code (for example `RPT-9`) is its stable external key.
- Multi-section reports expose the primary table plus breakdown sections:

| Report | Primary section | Extra sections |
|---|---|---|
| RPT-2 | ByPeriod | — |
| RPT-5 | ByDimension | — (dimension chosen by `groupBy`) |
| RPT-6 | ByMatchType | — |
| RPT-9 | ByRole | ByMatchType |
| RPT-11 | ByRole | — |
| RPT-13 | ByPeriod | — |
| RPT-19 | ByPeriod | ByReason |
| RPT-22 | ByPeriod | ByBlockedMember |
| RPT-23 | ByEventType | — |
| All others | Primary | — |

Sections are returned in definition order. Paging/sorting apply to `Primary` only; breakdown sections are small and unpaged (capped at 100 rows, UD-API-16). Export writes one sheet per section (Xlsx) or sequential headed tables (PDF).

---

## 8. Drill-down mapping

Every metric (and every row where useful) returns a `ReportDrillDownDto`. The server owns the target; the UI never guesses (mirrors M14's rule).

| Report | Figure | Target UI / API |
|---|---|---|
| RPT-1 | Total / Active / Unverified / Locked | `/admin/members` with `status` / `verification` / `locked` |
| RPT-2 | Registered / Verified / With route / With lead / With request / With connection | `/admin/members?registeredFrom=&registeredTo=`; M11 lead/connection lists |
| RPT-3 | Route status totals, by city | `/admin/routes?status=&cityId=` |
| RPT-4 | Stop group, unmatched name | `/admin/matching-health?stopName=` / `/admin/routes?cityId=` |
| RPT-5 | Saathi / Raahi / with Return | `/admin/routes?status=Active&journeyRole=&hasReturn=` |
| RPT-6 | Leads, Full Route, Useful Segment, no-lead routes | `/admin/leads?...`; `/admin/matching-health/no-lead-routes` |
| RPT-7 | Route row | `/admin/routes/{id}`; `/admin/matching-health/no-lead-routes` |
| RPT-8 | Lead row | `/admin/leads/{id}` |
| RPT-9 | Viewed / Dismissed / Requested / Accepted | `/admin/leads?createdFrom=&createdTo=`; `/admin/connections?status=&sentFrom=&sentTo=` |
| RPT-10 | Connection row, status totals | `/admin/connections/{id}`; `/admin/connections?status=` |
| RPT-11 | Each funnel figure | `/admin/connections?status=&sentFrom=&sentTo=` (AC-24.4) |
| RPT-12 | Connection row | `/admin/connections/{id}` |
| RPT-13 | Counts | `/admin/connections?status=Accepted` (counts only; never opens chat) |
| RPT-14 | Member row | `/admin/members/{id}`; `/admin/rating-moderation` |
| RPT-15 | Member row | `/admin/members/{id}`; `/admin/flagged` |
| RPT-16 | Rating row | `/admin/rating-moderation` |
| RPT-17 | SAF row, status totals | `/admin/safety/reports/{id}`; `/admin/safety?status=` |
| RPT-18 | SAF row | `/admin/safety?overdue=true` |
| RPT-19 | Action totals | `/admin/safety?status=ActionTaken&action=`; `/admin/restricted?type=` |
| RPT-20 | Member row | `/admin/restricted?type=&memberId=` |
| RPT-21 | Member row | `/admin/flagged` |
| RPT-22 | Blocked member row | `/admin/restricted?type=Blocked` (counts only) |
| RPT-23 | Event row | `/admin/notifications?eventType=` |
| RPT-24 | Audit row | recordRef (Member/Route/Lead/Connection/Report/Config/City) |
| RPT-25 | Member row | `/admin/members/{id}` (Account tab) |
| RPT-26 | Setting row | `/admin/config?setting=` |
| RPT-27 | Access row | `/admin/safety/reports/{reportNo}`; `/admin/connections/{connectionNo}` |
| RPT-28 | Run row | `/admin/matching/runs/{runId}` |
| RPT-29 | Accepted / Pending | `/admin/legal/{documentType}/acceptance`; `/admin/members?legalPending=true` |
| RPT-30 | City row | `/admin/cities/{id}`; `/admin/routes?cityId=` |

**Contract note.** If an owning Admin list does not yet support a query parameter above, M15 still returns the target and the owning plan should add the filter. M15 must not duplicate the owning list endpoint.

---

## 9. Run and export flows

### 9.1 `POST /admin/reports/{reportKey}/run`

1. **Admin gate.** A Member/anonymous token → `403`/`401`; log the denial (AC-24.1).
2. Resolve the report definition from `IReportDefinitionRegistry`. Unknown key → `REPORT_NOT_FOUND` (404).
3. Validate the request against the definition:
   - only supported filter keys are accepted;
   - `period` is valid and `Custom` has both dates; `fromDate ≤ toDate`;
   - sort key is allowed; `direction` valid;
   - `page ≥ 1`; `pageSize` 1..`maxPageSize` (100);
   - `visibleColumns` is a subset of the definition's columns;
   - `includeContactDetails = true` requires `confirmContactDetails = true`.
4. Resolve the India-time period window from `IClock` (§4.4).
5. Resolve visible columns: request override → saved preference → definition defaults.
6. Dispatch to the group provider (§10). The provider calls module read contracts only.
7. Shape rows: for each row build `cells` keyed by every **visible** column, apply status tones and India date formatting. Build `recordRef`.
8. Apply contact masking (§11.3).
9. Compute metrics and their `drillDown` objects.
10. Return `ReportResultDto` with `generatedAtUtc`, `period`, echoed `filters`, `dataWarnings[]`.

Rules:

- No transaction and no writes.
- A report computes live in the same request.
- Cap screen paging at 100 rows; breakdown sections cap at 100 rows.
- A source failure yields a `dataWarnings[]` entry and a null/omitted section, never a fake zero. If **every** section fails, return `503 REPORT_UNAVAILABLE`; otherwise `200` with partial data.
- Chat-activity reports return counts only; the DTO has no message field (AC-24.2).
- **`includeContactDetails` on `/run`** is supported but the M15 UI keeps on-screen rows masked in Phase 1; the parameter exists for a future reveal and is audited when used (UD-API-6).

### 9.2 `POST /admin/reports/{reportKey}/export`

1. Admin gate and definition/validation as §9.1.
2. Resolve `format` (`Xlsx` | `Pdf`) → `EXPORT_FORMAT_INVALID` otherwise.
3. Run the report **without paging** for the primary and all sections; enforce the export row cap (§9.4).
4. Mask contact columns unless `includeContactDetails = true` and `confirmContactDetails = true` (BR-24.3, AC-24.3).
5. Write **one audit row** before returning the file:
   - event `ReportExported` (new `AuditEventType` value, append-only numbering);
   - description: report code/title, format, row counts;
   - metadata JSON: `reportKey`, `format`, effective filter keys/values (never contact values or row data), `includeContactDetails`, `rowCount`, `sections`.
   - When contact details are included, the same audit row carries `contactDetailsIncluded = true`; optionally a second event `ReportContactDetailsIncluded` (UD-API-7).
6. Render the file and return a `FileResult` with a safe filename: `{reportCode}_{yyyyMMdd_HHmm}.xlsx|pdf`.
7. On render failure, log and return `503 EXPORT_FAILED`; the audit row is written only when the file was produced.

**Export library decision (UD-API-3).** The repo currently has no Excel/PDF package. Recommended: `ClosedXML` (MIT) for `.xlsx` and `QuestPDF` (community licence) for `.pdf`; add them to `Binsera.Application` behind `IReportExporter` implementations (`XlsxReportExporter`, `PdfReportExporter`). Do not add CSV to the UI; the spec requires Excel and PDF. Confirm licences with the client before adding packages.

### 9.3 Export content rules

- **Xlsx:** one worksheet per section (safe, short sheet names + report code), frozen header row, autofilter, tabular numeric formats, dates as text in `DD-MMM-YYYY` (or real dates with a display format), a "Report info" sheet with title, generated at, filters applied, mask note, row counts.
- **PDF:** print-friendly portrait (landscape when a section has many columns, UD-API-18), report title, generated at, filter summary, repeating header row, page numbers, masking note when contacts are masked. Never include filter UI controls.
- **Masking note:** when masked, the file states "Contact details are masked. Exports with contact details are recorded in the audit trail."
- **Formula/HTML injection guard:** prefix any text cell beginning with `=`, `+`, `-`, `@` with an apostrophe in Xlsx; escape HTML entities in PDF. Never trust member-supplied names.
- **No chat text** in either format.
- **No emailing/scheduling** of exports (out of Phase 1).

### 9.4 Export row cap

- Per-section cap: **20,000 rows** (UD-API-5). When exceeded, return `413 EXPORT_ROW_LIMIT_EXCEEDED` with a UI-safe message asking the Admin to narrow the filters or shorten the period.
- Screen paging is unaffected.
- Asynchronous export (202 + download token) is out of Phase 1; note it as a future option if volumes grow.

### 9.5 Saved filters

- `GET /admin/reports/{reportKey}/saved-filters` returns only the caller's rows.
- `POST` validates that the filter keys are supported by that report and the values are valid; `FilterJson` stores the normalized `ReportFilterDto`.
- `PUT`/`DELETE` verify `AdminMemberId = current user`; otherwise `404 SAVED_FILTER_NOT_FOUND` (do not reveal another Admin's filters — `403` would confirm existence; UD-API-9).
- `IsDefault`: at most one default per `(Admin, ReportKey)`; setting a new default clears the previous row (single transaction).
- Names are trimmed, 1–100 characters, unique per Admin per report (case-insensitive); duplicates return `409 SAVED_FILTER_NAME_EXISTS`.
- No report data is stored in a saved filter.

### 9.6 Column preferences

- `GET` returns defaults from the definition when no row exists.
- `PUT` validates `visibleColumns` are known keys for that report, non-empty, no duplicates; keeps definition order for display unless the UI sends an explicit order (UD-API-10).
- `pageSize` must be one of 10/25/50/100.
- Upsert one row per `(Admin, ReportKey)`; `ModifiedDate`/`ModifiedBy` updated.
- Preferences never change the data a report can access; they only hide columns.

---

## 10. Group providers (implementation shape)

One provider per catalogue group keeps each query scoped and avoids a 30-branch god-service. A provider is still M15-internal.

| Provider | Reports | Main contracts |
|---|---|---|
| `MemberReportsProvider` | RPT-1, RPT-2 | `IMemberReportReader`, `ILoginAuditReportReader`, M2/M4/M5 readers for funnel joins |
| `RouteReportsProvider` | RPT-3, RPT-4, RPT-5 | `IRouteReportReader`, `IStopNameGroupingReader`, `IMatchingReportReader` |
| `MatchingLeadReportsProvider` | RPT-6, RPT-7, RPT-8, RPT-9 | `IMatchingReportReader`, `ILeadReportReader`, `IConnectionReportReader` |
| `ConnectionReportsProvider` | RPT-10, RPT-11, RPT-12 | `IConnectionReportReader` |
| `EngagementReportsProvider` | RPT-13, RPT-14, RPT-15, RPT-16, RPT-23 | `IChatActivityReportReader`, `IRatingReportReader`, `INotificationDeliveryReportReader` |
| `SafetyReportsProvider` | RPT-17 … RPT-22 | `ISafetyReportReader` |
| `SystemReportsProvider` | RPT-24 … RPT-30 | `IAuditReportReader`, `ILoginAuditReportReader`, `IConfigChangeReportReader`, `IChatAccessLogReportReader`, `IRecalculationRunReportReader`, `ILegalAcceptanceReportReader`, `ICityReportReader` |

Interfaces:

```
IReportRunner
  Task<ReportResultDto> RunAsync(ReportKey key, ReportRunRequestDto request, ReportActor actor, CancellationToken ct);

IReportDataProvider
  bool Supports(ReportKey key);
  Task<ReportProviderResult> RunAsync(ReportQueryContext context, CancellationToken ct);
```

`ReportQueryContext` carries the definition, normalized filters, resolved period, sort, paging, visible columns, `IClock` time zone and the Admin actor. Providers return rows + metrics + warnings; the runner applies masking and shapes the final DTO. Providers never format contact values.

Rules:

- A provider queries only through the contracts in §2.1.
- Cross-report derived figures (funnels, averages, rates) are computed inside the provider from the same live reader data; no report reads another report's output.
- RPT-4 must call the M3/M11 grouping reader, not reimplement similarity, so Admin sees what the engine sees (BR-24.4).
- RPT-13 uses count methods; the chat contract exposes no message-content method to M15.

---

## 11. Authorization and privacy

### 11.1 Access

| Caller | Allowed |
|---|---|
| Anonymous | Nothing; 401 |
| Member | Nothing under `/admin/reports*`; 403 and a logged denial (AC-24.1, BR-24.7) |
| Admin | All `/admin/reports*` routes |
| SubAdmin | Only if the Foundation role matrix grants reports (UD-API-20; default **no**) |
| Inactive/Blocked Admin | Rejected by Foundation session/status validation |
| Member's own reports | SCR-17.4 (M8), **not** M15 |

### 11.2 Data exposure

- Reports are platform-wide and Admin-only; there is no per-member report access.
- Rows show member **names** (Admin may see them) but contact columns are masked by default (§11.3).
- **No chat content** in any response, export, drill-down or audit metadata (BR-24.2).
- Report descriptions and Admin identities are not exposed to members because members have no route.
- IP addresses appear only in RPT-25 (spec key column); they are not treated as contact columns.
- Report reads are not business audit events; export and contact-detail confirmation are. Denied access is logged as a security event.

### 11.3 Contact masking (BR-24.3 / BR-19.12)

- Definition columns tagged `isContact = true` are **email** and **mobile** (currently RPT-1).
- Default (`includeContactDetails = false`): the runner writes exactly `••••` into the cell (and the export), adds a column/cell hint that it is masked, and **does not include the raw value anywhere in the response or file**.
- Reveal requires `includeContactDetails = true` **and** `confirmContactDetails = true`; the confirmation is written to the audit trail with the report code, filters summary and row count (never the contact values).
- On-screen Phase 1 keeps contact columns masked; contact reveal is export-only in the UI (UD-API-6). An Admin who needs contact on screen opens the member record, where BR-19.12 already permits it.
- Masking is applied after the provider returns and before DTO shaping so a provider cannot accidentally leak a contact value.

### 11.4 Read-only guarantee

- No report route mutates a member, route, lead, connection, chat, rating, notification, safety report, config, city or audit row.
- The only tables M15 writes are `raah_ReportSavedFilter` and `raah_ReportColumnPreference`, both owned by the calling Admin.

---

## 12. Validation matrix

| Rule | Where | Error |
|---|---|---|
| Report key exists and is one of the 30 codes | All `{reportKey}` routes | `REPORT_NOT_FOUND` (404) |
| Caller is Admin (or permitted SubAdmin) | All routes | `FORBIDDEN` (403) + denial log |
| Only filters declared by the report are accepted | Run/Export/Saved filter | `REPORT_FILTER_INVALID` (400) |
| `period` value valid; `Custom` requires both dates | Run/Export | `PERIOD_INVALID` (400) |
| `fromDate ≤ toDate`; dates valid India dates | Run/Export | `DATE_RANGE_INVALID` (400) |
| Sort key is allowed and direction valid | Run/Export | `SORT_INVALID` (400) |
| `page ≥ 1`, `pageSize` 1..100 | Run | `PAGING_INVALID` (400) |
| `visibleColumns` known, non-empty, unique | Run/Export/PUT preferences | `COLUMN_INVALID` (400) |
| Contact reveal requires confirmation | Run/Export | `CONTACT_DETAILS_NOT_CONFIRMED` (400) |
| Export format is Xlsx or Pdf | Export | `EXPORT_FORMAT_INVALID` (400) |
| Export rows ≤ 20,000 per section | Export | `EXPORT_ROW_LIMIT_EXCEEDED` (413) |
| Saved filter name 1..100, unique per Admin/report | Saved filters | `SAVED_FILTER_NAME_REQUIRED`, `SAVED_FILTER_NAME_EXISTS` (409) |
| Saved filter belongs to caller | Update/Delete | `SAVED_FILTER_NOT_FOUND` (404) |
| Page size is 10/25/50/100 | Preferences | `PAGE_SIZE_INVALID` (400) |
| No chat text in any output | Whole module | structural (no such field/method) |
| Each member counted once | Member/funnel/block reports | query rule, unit-tested |
| Dates follow DD-MMM-YYYY / India time | All outputs | formatting rule, unit-tested |

No validation framework exists in the repo; implement these in the application services and unit-test them.

---

## 13. Error responses

Use `BadRequest(new { code, message })`, `NotFound(new { code, message })`, `StatusCode(403)`, `StatusCode(413, ...)` or `StatusCode(503, ...)`. Never `Forbid()`/`Challenge()`.

| Code | HTTP | Message (UI-safe) |
|---|---|---|
| `REPORT_NOT_FOUND` | 404 | "This report does not exist." |
| `FORBIDDEN` | 403 | "You do not have access to this action." |
| `REPORT_UNAVAILABLE` | 503 | "This report is not available right now." |
| `REPORT_FILTER_INVALID` | 400 | "One of the filters is not valid for this report." |
| `PERIOD_INVALID` | 400 | "Choose a valid period. Custom needs a start and end date." |
| `DATE_RANGE_INVALID` | 400 | "The start date must be before the end date." |
| `SORT_INVALID` | 400 | "This column cannot be sorted." |
| `PAGING_INVALID` | 400 | "Choose a valid page and page size." |
| `COLUMN_INVALID` | 400 | "One of the columns is not available in this report." |
| `CONTACT_DETAILS_NOT_CONFIRMED` | 400 | "Confirm that contact details will be included and recorded in the audit trail." |
| `EXPORT_FORMAT_INVALID` | 400 | "Choose Excel or PDF." |
| `EXPORT_ROW_LIMIT_EXCEEDED` | 413 | "This export has too many rows. Narrow the filters or shorten the period." |
| `EXPORT_FAILED` | 503 | "The file could not be created. Try again." |
| `SAVED_FILTER_NAME_REQUIRED` | 400 | "Enter a name for the saved filter." |
| `SAVED_FILTER_NAME_EXISTS` | 409 | "A saved filter with this name already exists." |
| `SAVED_FILTER_NOT_FOUND` | 404 | "This saved filter does not exist." |
| `PAGE_SIZE_INVALID` | 400 | "Choose 10, 25, 50 or 100 rows per page." |

Keep wording aligned with the UI plan's microcopy.

---

## 14. Build sequence (M15)

| Step | Work | Output |
|---|---|---|
| 1 | Enums, `ReportKey`, `ReportGroup`, `ReportKind`, `ReportColumnKind` | Compiles |
| 2 | `ReportDefinitionRegistry` with all 30 definitions (title, purpose, group, filters, columns, sorts, sections, defaults) | Catalogue source of truth |
| 3 | Catalogue and definition DTOs + `GET /admin/reports`, `GET /admin/reports/{reportKey}`, options endpoint | SCR-24.1 data |
| 4 | Runner skeleton: validation, period resolver, paging/sorting, row/cell shaping, `recordRef`, masking | Runnable shell |
| 5 | Thin read contracts/adapters for the owner modules (§2.1) | Sources readable |
| 6 | `MemberReportsProvider` (RPT-1, RPT-2) | Member reports |
| 7 | `RouteReportsProvider` (RPT-3, RPT-4, RPT-5) reusing M11/M3 | Route reports |
| 8 | `MatchingLeadReportsProvider` (RPT-6…RPT-9) | Matching reports |
| 9 | `ConnectionReportsProvider` (RPT-10…RPT-12) | Connection reports |
| 10 | `EngagementReportsProvider` (RPT-13…RPT-16, RPT-23) — counts only | Chat/rating/notification reports |
| 11 | `SafetyReportsProvider` (RPT-17…RPT-22) | Safety reports |
| 12 | `SystemReportsProvider` (RPT-24…RPT-30) | System/audit reports |
| 13 | Saved-filter and preference tables + migration + services + routes | Persisted choices |
| 14 | `IReportExportService` + `XlsxReportExporter` + `PdfReportExporter` + audit | Excel/PDF |
| 15 | Controllers: Admin gate, route constraints, error codes | Postman-ready |
| 16 | Drill-down builder for every metric/row | BR-24.4 / AC-24.4 |
| 17 | Partial-failure, timeout, all-fail handling | Resilience |
| 18 | Tests, privacy checks, performance, acceptance mapping | §15 |

Suggested folders:

```
Binsera.Core/Reports/Enums/ReportKey.cs, ReportGroup.cs, ReportKind.cs,
                          ReportColumnKind.cs, ReportCellTone.cs,
                          ReportExportFormat.cs, ReportPeriodPreset.cs,
                          ReportFilterKey.cs, ReportSortDirection.cs,
                          ReportSectionKey.cs
Binsera.Core/Reports/Models/ReportCatalogueDto.cs, ReportGroupDto.cs,
                            ReportCatalogueItemDto.cs, ReportDefinitionDto.cs,
                            ReportFilterDescriptorDto.cs, ReportColumnDto.cs,
                            ReportFilterDto.cs, ReportSortDto.cs,
                            ReportRunRequestDto.cs, ReportExportRequestDto.cs,
                            ReportResultDto.cs, ReportMetricDto.cs,
                            ReportSectionDto.cs, ReportRowDto.cs,
                            ReportCellDto.cs, ReportRecordRefDto.cs,
                            ReportPagingDto.cs, ReportPeriodDto.cs,
                            ReportDrillDownDto.cs, ReportDataWarningDto.cs,
                            ReportSavedFilterDto.cs, ReportColumnPreferenceDto.cs,
                            ReportFilterOptionsDto.cs
Binsera.Core/Reports/Contracts/IReportCatalogueService.cs,
                               IReportDefinitionRegistry.cs,
                               IReportRunner.cs,
                               IReportDataProvider.cs,
                               IReportExportService.cs,
                               IReportSavedFilterService.cs,
                               IReportPreferenceService.cs
Binsera.Core/Reports/Definitions/*ReportDefinitions.cs      // 30 definitions, grouped
Binsera.Core/Reports/Providers/*ReportProvider.cs          // 7 group providers

Binsera.Application/Reports/Services/ReportCatalogueService.cs,
                                      ReportDefinitionRegistry.cs,
                                      ReportRunner.cs,
                                      ReportExportService.cs,
                                      ReportSavedFilterService.cs,
                                      ReportPreferenceService.cs,
                                      ReportPeriodResolver.cs,
                                      ReportDrillDownBuilder.cs,
                                      ReportRowShaper.cs,
                                      ReportMaskingService.cs
Binsera.Application/Reports/Providers/MemberReportsProvider.cs,
                                      RouteReportsProvider.cs,
                                      MatchingLeadReportsProvider.cs,
                                      ConnectionReportsProvider.cs,
                                      EngagementReportsProvider.cs,
                                      SafetyReportsProvider.cs,
                                      SystemReportsProvider.cs
Binsera.Application/Reports/Export/XlsxReportExporter.cs,
                                  PdfReportExporter.cs,
                                  IReportExporter.cs

Binsera.Persistence/Configurations/Reports/ReportSavedFilterConfiguration.cs,
                                             ReportColumnPreferenceConfiguration.cs

Binsera.API/Controllers/Reports/AdminReportsController.cs
```

Migration: `yyyyMMddHHmmss_AddReportSavedFiltersAndColumnPreferences`. Do not touch `member_Master`.

---

## 15. Test plan

### 15.1 Unit

- **Definition registry completeness:** exactly 30 unique report codes, all seven groups, every report has a title, purpose, at least one column, a default period, declared filters and an export capability; no duplicate column keys; every filter key is declared in `ReportFilterKey`; every sort key belongs to a column.
- **Filter validation:** unknown/unsupported filter rejected; `Custom` period without dates rejected; `from > to` rejected; valid filters pass; each report accepts only its own filter set.
- **Period resolver:** Today/7/30/ThisMonth/Custom/AllTime boundaries in India time; midnight and month-end; UTC conversion; `dayCount`.
- **Paging/sorting:** caps at 100; total pages; allowed sort only; stable tie-break (default sort then id).
- **Row shaping:** cells only for visible columns; India date formatting; status tones; recordRef present where the definition declares it.
- **Masking:** with contact details off, RPT-1 email/mobile cells are `••••` and the raw value is absent from the serialized DTO; export masking identical; with reveal + confirmation the value appears and an audit row is produced; reveal without confirmation rejected.
- **No chat text:** RPT-13 result and export have no message field; provider contract exposes counts only.
- **Counted once:** RPT-2, RPT-15, RPT-21, RPT-30 counts use distinct members; a member with two routes in the period counts once.
- **RPT-2 cohort:** registered in period, stage counts monotonic vs the cohort; percentages null when the base is 0; bucket selection by range.
- **RPT-4 parity:** the coverage grouping calls the M3/M11 grouping reader; a pair of known variants groups the same way as matching (BR-24.4).
- **RPT-5 grouping:** groupBy City/TimeBand/StartEndStop; each route counted once; balance; known time-band boundaries.
- **RPT-9 / RPT-11 funnels:** counts and rates; denominator zero → null; SC-24.1 example; withdrawal-by-sender vs by-system split.
- **RPT-12:** average/median with an even and odd count; unanswered/expired excluded.
- **RPT-18:** CFG-32 = 3 → a 4-day undecided report is overdue; a closed report is not.
- **RPT-21:** CFG-15 = 3 distinct reporters; 2 reporters is not flagged.
- **RPT-29:** current-version accepted/pending split; a member who accepted an older version is pending.
- **Saved filters:** create/list/update/delete; ownership isolation; duplicate-name conflict; default uniqueness; invalid filters rejected; normalized JSON round-trips.
- **Preferences:** defaults when absent; valid subset; unknown column rejected; page-size whitelist; upsert.
- **Drill-down builder:** every metric has a target; no empty `uiRoute`/`apiRoute`; AC-24.4 target lists connections.
- **Partial failure:** failed section → warning + no fake zero; other sections returned.
- **Export formatting:** xlsx sheet per section, header/summary sheet, masking note; pdf page breaks and repeated header; formula-injection guard.

### 15.2 Integration / API

- Missing token → 401; Member token on every `/admin/reports*` route → 403 and a denial log (AC-24.1); Admin → 200.
- Catalogue returns 30 reports in seven groups; placeholder/disabled state when a source module is unavailable (not a crash).
- Every report runs with its default filters and returns a non-empty schema (columns, sections) even when there are no rows.
- Every metric's drill-down is a real route; clicking RPT-11's Accepted opens the filtered connections (AC-24.4).
- RPT-13 response and export contain no message text (AC-24.2).
- RPT-1 export without details → email/mobile `••••`; with confirmation → real values and an audit row (AC-24.3).
- Export to Xlsx and PDF opens correctly; filenames are safe; row cap returns 413.
- A new route/lead/connection/report appears in the relevant report on the next run (live data).
- CFG-15 and CFG-32 changes alter flagged/overdue classifications without a deploy.
- Saved filters are private per Admin: Admin B cannot see, edit or delete Admin A's saved filter.
- Column preferences persist across sessions and are applied to the next run; reset-to-default works.
- RPT-4 variants match the M11/M3 grouping output.
- RBAC: SubAdmin denied unless explicitly enabled; member's own `/reports` (SCR-17.4) is not served by M15.
- All sources failing for a multi-section report → 503; one failing → 200 + warning.
- No report endpoint writes business data (mutation test against source tables).

### 15.3 Performance

- Catalogue < 100 ms (no data queries).
- Definition/options < 100 ms.
- Register reports with 25-row pages at expected data volume (e.g. 100k leads, 50k connections) within an agreed p95 (target < 2 s locally; record the number).
- Export of the 20,000-row cap completes within the request timeout or is rejected with `EXPORT_ROW_LIMIT_EXCEEDED`; memory stays bounded (stream rows where possible).
- No N+1 reads: each report uses set-based reader methods, not per-row calls.

### 15.4 Acceptance mapping

| AC | Covered by |
|---|---|
| AC-24.1 Admin only, denied and logged | §11.1, §12, §15.2 |
| AC-24.2 No chat content | §1, §7.5, §11.2, §15.1, §15.2 |
| AC-24.3 Masked export + optional confirmed reveal | §9.2, §11.3, §15.1, §15.2 |
| AC-24.4 Drill-down | §8, §9.1, §15.1, §15.2 |

Scenarios:

| Scenario | Coverage |
|---|---|
| SC-24.1 Weekly health check | RPT-9 metrics (400 leads / 90 requests / 48 accepted) |
| SC-24.2 Spelling problems | RPT-4 groups "Kalkaji" variants and unmatched "Sai Mandir Gate" |
| SC-24.3 Export with contact details | RPT-1 masking + confirmation + audit |
| SC-24.4 Which chats Admin opened | RPT-27 access log rows |
| SC-24.5 Members needing attention | RPT-15 `ratingBelow=3.0` + RPT-21 cross-check |

---

## 16. Open decisions

| # | Question | Default in this plan |
|---|---|---|
| UD-API-1 | Where do the thin report read methods live? | Add read methods to the owning module query contracts; M15 adapters if a module prefers no interface change |
| UD-API-2 | Caching / projections for reports | None; live reads. Add a measured projection only if a report is proven slow |
| UD-API-3 | Excel/PDF libraries | ClosedXML + QuestPDF behind `IReportExporter`; confirm licences before adding |
| UD-API-4 | GET or POST for running/exporting | POST for both (heterogeneous filters, file response); read-only |
| UD-API-5 | Export row cap | 20,000 rows per section; 413 with guidance above that |
| UD-API-6 | Contact reveal on screen | Export-only in Phase 1; `/run` supports the flag for future use and audits it |
| UD-API-7 | One audit event or two for contact exports | One `ReportExported` row with `contactDetailsIncluded`; second event optional |
| UD-API-8 | Response-time inclusion | Only answered requests; unanswered/expired excluded |
| UD-API-9 | Hidden saved filter vs another Admin's | Return 404 (do not confirm existence) |
| UD-API-10 | Column order customization | Visible columns only, definition order preserved in Phase 1 |
| UD-API-11 | Time bands | Morning 05:00–09:59, Midday 10:00–13:59, Evening 14:00–18:59, Night 19:00–04:59 |
| UD-API-12 | RPT-2 funnel cohort | Members registered in the period; stage attributes as-of-now; member counted once |
| UD-API-13 | RPT-2 bucket granularity | Day ≤31 days, Week ≤180, Month beyond; overridable by `bucket` |
| UD-API-14 | Full Route vs Useful Segment | Lead-level classification as M4/M14 display it |
| UD-API-15 | RPT-5 "common Start/End stop" key | Exact normalized Start+End city/stop pair, grouped with the matching rule's normalization |
| UD-API-16 | Breakdown section cap | 100 rows, unpaged; primary is paged |
| UD-API-17 | RPT-1 contact columns | Email and mobile included as masked columns; other reports carry no contact columns unless specified |
| UD-API-18 | PDF orientation | Landscape when a section has more than 8 columns, portrait otherwise |
| UD-API-19 | Audit read model fields | Foundation audit must expose role and old/new values to RPT-24; if not, extend the read contract |
| UD-API-20 | SubAdmin access | Denied by default; enable per the Foundation role matrix if the client requires |
| UD-API-21 | Report key format | `RPT-n` strings externally, `ReportKey` enum internally |
| UD-API-22 | Saved filter sharing | Private to the Admin in Phase 1; no shared/team filters |
| UD-API-23 | Report reads in audit | No business audit for reads; exports and contact confirmations only; denials logged as security events |

---

## 17. Traceability

| Spec item | Where in this plan |
|---|---|
| Purpose / read-only catalogue | §1, §2.3, §11.4 |
| Who uses it — Admin only | §1, §11.1 |
| Dependencies M1–M14 | §2.1 |
| SCR-24.1 Reports Home | §5.2, §6, §7, §15.2 |
| SCR-24.2 Report View | §5.3–§5.4, §6, §9 |
| Common report behaviour | §1, §5, §6, §9, §11 |
| Filters | §4.4, §5.3, §7 |
| Export Excel/PDF | §9.2–§9.4 |
| Print | UI plan §4.7 (browser print; no API) |
| Drill-down | §8 |
| Saved filters | §4.2, §9.5 |
| Columns remembered | §4.2, §9.6 |
| Contact masking | §9.2, §11.3 |
| No chat content | §1, §7.5, §10, §11.2 |
| No scheduling/emailing | §1, §9.3 |
| RPT-1…RPT-30 | §7 |
| Report access by role | §11.1 |
| BR-24.1 read-only | §1, §2.3, §11.4 |
| BR-24.2 no chat text | §1, §7.5, §10 |
| BR-24.3 masked export | §9.2, §11.3 |
| BR-24.4 fuzzy grouping same as matching | §7.2, §10 |
| BR-24.5 member counted once | §4.5, §7, §15.1 |
| BR-24.6 dates/India time | §3, §4.4, §15.1 |
| BR-24.7 no member access | §1, §11.1 |
| Status lifecycle | §4.3 (reused enums), §7 |
| SC-24.1…SC-24.5 | §7, §15.4 |
| AC-24.1…AC-24.4 | §15.4 |
| Data impact — audit row on confirmed export | §9.2, §11.3 |
| CFG-15, CFG-32 | §2.1, §4.5, §7.6 |
| V-48, V-49 | §1 (no editing/deletion), §11.4 |
| A-21, D-22 | §4.5, §7.2, §10 |
