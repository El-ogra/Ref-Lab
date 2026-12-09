# 07 — Bilingual and Single-Site Operating Requirements

**These are binding requirements, not suggestions.** They derive from the owner's explicit constraints and
from what the legacy evidence establishes about the domain. This document states what each constraint
*means in practice* and what must therefore be built and tested. The current implementation state of each
requirement is assessed separately in deliverable 04 and mapped to tasks in deliverable 08.

---

## 1. The bilingual requirement in full

The constraint is not "add Arabic labels". It is: **the application must be usable by an Arabic-speaking
laboratory professional as a first-class user, and the two languages must be genuinely equivalent.**

### 1.1 What the legacy evidence shows about Arabic

| Finding | Implication |
|---|---|
| The test catalogue carries a **per-test Arabic name** column, and it is populated — for example the fasting blood glucose test carries the Arabic name "سكر صائم" | Arabic test naming is an established laboratory practice, not an invention. The content exists in the legacy catalogue and can be migrated |
| The clinical sub-group table has an **Arabic name column that is empty for all 48 rows** | Sub-group Arabic naming is a genuine content gap. It must be authored by the laboratory, not generated. **Never fabricate these strings** |
| The legacy report corpus carries an explicit "reference range" heading in 12 different spellings, including a vendor typo ("Nolrmals according to WHO") | Even a simple heading is not reliably localised. Report text needs its own controlled vocabulary, not ad-hoc strings |
| The legacy product shipped with a required font-install step and an activation procedure documented in the setup manual | Arabic rendering and shaping on the target Windows environment is a real deployment concern, not a theoretical one |

### 1.2 The nine surfaces that must be bilingual

| Surface | Requirement | Acceptance condition |
|---|---|---|
| **1. Navigation and menus** | Every menu item, submenu and breadcrumb exists in both languages | A screen-by-screen audit shows no untranslated navigation label |
| **2. Screen titles and headers** | Both languages | Verified by enumerating every view |
| **3. Form fields and labels** | Every input label, unit, placeholder and grid header | Verified by enumerating every view and every data template |
| **4. Validation messages** | Both languages, including domain-rule messages raised from the Domain layer | Every domain exception message has an Arabic rendering, and the error presenter chooses by current culture |
| **5. Notifications and confirmations** | Both languages, including destructive-action confirmations | |
| **6. Reports and printed documents** | Both languages, including patient identifiers, report headings, reference-range headings, comments, and the footer | A printed report in Arabic must be legible and correctly shaped, on A4 and A5 |
| **7. Dates, numbers and text presentation** | Culture-aware formatting everywhere — short and long dates, times, decimal separators, currency | A decimal amount must never render with a comma in an Arabic locale, and a value of 0.5 must not render as "0,5" where that would be read as 5 |
| **8. Layout direction** | Right-to-left for Arabic, left-to-right for English, applied to the whole visual tree — not just text alignment | Mirrored margins and alignment; numeric and code columns remain left-to-right |
| **9. Language switching** | A user-visible switch that takes effect without a restart and is remembered per workstation | Switch language → every visible string, date, number and layout changes; the choice persists across application restarts |

### 1.3 The rules that govern Arabic content

| Rule | Reason |
|---|---|
| Arabic strings come from the verified label register, or are explicitly approved into it. **They are never invented.** | Machine translation of clinical terms is unsafe. A wrong Arabic analyte name is a clinical safety issue, not a cosmetic one |
| Arabic **test names** may be migrated from the legacy catalogue where the row exists | These are owner-authored content already, not generated text |
| Arabic **sub-group names** must be authored by the laboratory | The legacy column is empty for all 48 rows; there is nothing to migrate |
| Every translated clinical term should be reviewed by a qualified laboratory professional before production use | Terminology must match what the laboratory actually calls the analyte on its reports |
| Both languages must be equally complete. A screen that exists in English but not in Arabic is a defect | |

### 1.4 Right-to-left — the part that is usually under-specified

Right-to-left support is a layout concern, not a text concern. The minimum correct set:

| Concern | Requirement |
|---|---|
| Root window flow direction | Set from the active culture, and changed when the language changes — at runtime, without recreating the window |
| Containers | Every layout panel, grid, group box, tab control and scroll viewer must inherit the flow direction |
| Alignment | Left-aligned text becomes right-aligned; **numeric columns, codes and identifiers stay left-to-right or become right-aligned by data type, never mirrored into a wrong reading order** |
| Data grids | Column order does not mirror; the reading direction of the cell content does. Numeric values must remain readable in a grid whose header row is right-aligned |
| Buttons with directional icons | Icons that imply forward/backward must mirror |
| Dates and times | Formatted per culture, including the calendar; no hard-coded "dd/MM/yyyy" |
| Mixed-direction text | A test name that contains Latin text inside an Arabic sentence must render correctly (the bidi algorithm handles this, but the container direction must be right) |
| Print output | Arabic reports must shape and align correctly on paper, and the printed layout must honour the same direction rules |
| Dialogs and tooltips | Must follow the same rules |

### 1.5 The language-switch design requirements

| Requirement | Detail |
|---|---|
| One active culture at a time | Arabic or English; the switch sets it globally |
| No restart | The switch must be applied live |
| Persistence | The preference is stored per workstation and restored at start-up |
| Thread culture | The active culture must flow to every thread that formats values — otherwise background formatting will silently produce the wrong separators |
| A stable key for every string | Each translatable string must have one identity so both languages stay in step; a missing translation must be detectable, not silently blank |
| Testability | The switch must be exercisable in automated tests without a human |

## 2. The single-site requirement in full

The constraint is: **one physical laboratory location, several computers on one local area network, one
central and consistent operational data environment, no branch concept anywhere.**

### 2.1 What "single site" removes

| Legacy branch apparatus | Disposition |
|---|---|
| The branch configuration store and its system copy (two of the five stores) | **Excluded.** No branch configuration store in RefLab |
| The branch column on the operator table | **Excluded.** Already removed by owner decision in the previous project phase |
| The branch digit at position 9 of the 13-character order identifier | **Excluded.** Position 9 now belongs to the middle segment of the identifier; the 13-character layout itself is preserved |
| The branch-switching workflow | **Excluded** |
| Branch-scoped reporting and branch-level administration | **Excluded** |
| The multi-branch stock-take | **Excluded.** Already removed |

**[Verified]** The legacy deployment was genuinely multi-branch, so this is a real reduction in complexity
rather than a theoretical one. The legacy stores DB2 and DB4 hold branch configuration and account for
98 of the 104 tables in the captured schema.

### 2.2 What "single site" requires instead

This is the part that must be **built**, because the legacy product had no equivalent. The legacy system
was a **single-workstation desktop application with a local Access file**. RefLab must operate as a
**multi-workstation client-server system on one LAN**. That is a substantial operational change, and it is
the reason a deployment and operations plan is a first-class deliverable.

| Requirement | Detail |
|---|---|
| **Central database server** | One SQL Server instance holding the single operational data environment. All workstations connect to it |
| **All workstations share the same data** | No local database file, no local cache that can diverge, no per-workstation copy of the catalogue or the patient data |
| **Concurrent access** | Multiple operators work simultaneously. The application must not lock a patient record for the duration of a result entry session in a way that blocks another workstation |
| **Optimistic concurrency** | Two operators must never silently overwrite each other's work on the same result row. A version or row-version token with a clear conflict message is required |
| **Identity and session** | One operator signs in; their permissions apply on every workstation; their activity is attributed centrally |
| **Consistent reference data** | The test catalogue, sub-groups, reference ranges and settings are edited **once**, centrally, and take effect for all workstations |
| **Print and device assignment** | Printers are laboratory resources, not workstation resources. The legacy six-printer-role model maps directly onto a central printer-role configuration |
| **Numbering** | The order identifier sequence must be allocated **centrally** and must not collide across workstations |
| **LAN-only operation** | The system operates on the laboratory's local network. No cloud sharing, no internet dependency, no multi-site replication — none of these may be introduced without explicit authorisation |
| **Backups are central** | One backup point for the single database, not per workstation |
| **Offline behaviour** | Must be decided explicitly. If a workstation loses the LAN it must fail loudly and safely rather than queue writes locally and create divergent data |

### 2.3 The explicit non-goals

No multi-branch architecture · no branch management · no branch-level reporting or configuration · no
cloud hosting or cloud sharing · no multi-site replication · no internet-facing deployment · no external
result delivery to patients (no SMS, no e-mail, no sharing portal).

## 3. The interaction between the two constraints

The two constraints are not independent, and their interaction is where most of the real work lies.

| Interaction | Consequence |
|---|---|
| Arabic + printed reports | Arabic reports are the **primary** deliverable of a laboratory. Report generation must be culture-aware at the point of rendering, not merely at the point of entry |
| Arabic + the order identifier | The identifier is a 13-character numeric layout. It must **not** be localised, reordered or rendered with locale digits that the laboratory cannot read aloud. The identifier format is a laboratory operational protocol, not a display concern |
| Arabic + dates in reference ranges | Reference ranges are banded by age with units of Days, Months and Years, and by sex. The **age band** is clinical content and must be stored in a culture-neutral form; only its *rendering* is localised |
| Arabic + validation messages on results | A result that fails a range check must produce an Arabic message a technologist can act on, and the critical/abnormal classification must not depend on language |
| Single site + Arabic | If the laboratory later serves more than one site, the identifier and the data model would have to change. The single-site decision must be documented as a deliberate, revisitable boundary — not an accident |
| Single site + numbering | Central sequence allocation means the identifier's operator/date/sequence encoding must be defined explicitly for the modern system rather than inherited implicitly |

## 4. Verification obligations

These constraints are only satisfied when they are tested. The roadmap therefore carries automated
verification for each of the following, and the release gate requires them to pass:

1. Every translatable string has a non-empty value in both languages — enforced by an automated sweep of the
   resource store, failing the build when a key is missing in either language.
2. A language-switch integration test asserts that the active culture changes the visible strings, the date
   format, the number format and the root flow direction, without a restart, and that the choice survives a
   restart.
3. A direction test asserts that the root flow direction flips with the culture and that numeric grids remain
   readable in both.
4. A printed-report test asserts that an Arabic report renders with correct shaping, correct alignment and a
   correct reference-range heading — in both directions and on both paper sizes.
5. A single-site test asserts that **no** branch concept exists: no branch column, no branch table, no
   branch-switching command, no branch filter, and no branch field on any report.
6. A concurrency test asserts that two operators editing the same result cannot silently lose an edit.
