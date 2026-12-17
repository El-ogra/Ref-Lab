# RefLab — Phase 5 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 5 — Make the report a customer document.
**Baseline:** the repository commit `a825468d6b0886daff06994674389ef0186f83a0`, on which Phase 4 was built.
**Delivered archive:** `RefLab_v03.zip` (this delivery carries Phases 4, 5 and 6).
**Completion date:** 2026-12-11.
**Migrations applied by the agent:** **none.**

---

## 1. What this phase changed, in one paragraph

Before this phase the laboratory printed documents that carried the identity of the **product**: a fixed English and Arabic name, a fixed tagline and a fixed currency, on A4 paper with a two-centimetre margin whatever the laboratory had configured, with a footer that the document overwrote with a literal, and with a flag that was always a word. There were also two compositions of the same document — one that was thrown away — and a print operation that wrote a file and called it a print. Phase 5 makes the report a customer document: **one** composition path, the paper, the margins, the colours, the header, the footer, the logo, the doctor and the currency all come from the laboratory's own settings, the abnormal flag is rendered in the form the laboratory chose, the report names the referring physician, every document generator writes a print audit row, and the document is sent to the printer the laboratory bound to its role — with the file kept either way.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| **P5-01** | Consolidate the two report compositions into one authority | **Complete** | `QuestPdfReportRenderer` no longer composes a PDF and throws it away: it prepares the data of the document. `QuestPdfExporter` is the single composition path. The exported content is unchanged by this task: the layout the exporter already wrote is the layout it still writes. |
| **P5-02** | Make the laboratory's identity and currency reach the document | **Complete** | `ReportBranding` is a formatter that reads the identity of the laboratory from the document: its name, its strapline, its Arabic name, its contact line and its currency. **No string of the product's own identity remains in the report layer** — the architecture test `The_report_branding_carries_the_identity_of_the_laboratory` asserts it. |
| **P5-03** | Honour the paper size, the margins, the footer and the colours | **Complete** | The paper size (A4 or A5), the four margins, the background colour, the header and footer colours, the secondary header, the logo dimensions and the footer travel on the render request and are applied by the single composition path. The literal no longer overwrites the configured footer: the footer the laboratory configured is printed, and the issue line is only the fallback of an installation that configured none. |
| **P5-04** | Render the abnormal flag in the configured form | **Complete** | The domain rule `ResultFlagRenderer` renders the marker as a letter, as a word or as a symbol, according to the laboratory's setting. The default of an unconfigured installation is today's behaviour — the word. The layout setting is read: the layout of the report carries the laboratory's own layout text. |
| **P5-05** | Print to the printer designated for the document role | **Complete** | The abstraction `IPrintService`, the Windows implementation `WindowsPrintService` and the fallback `FileOnlyPrintService`. The installed printers are read from the print spooler's own registry and offered by the report-setup screen, and the document is sent to the printer of its role through the shell of the workstation. **The file is written first and kept whatever the outcome.** |
| **P5-06** | Complete the print audit and print the referring physician | **Complete** | Every document generator writes a print audit row: the three that already did, plus the invoice, the identity card, the consolidated report, the empty report, the patient report, the history report, the price list and the three work sheets. The audit screen renders the order-test identifier and the kind of the document, so a sequence number can be tied to a visit. The report names the referring physician in the patient band. |

---

## 3. The decisions this phase consumed

| Decision | Subject | Option selected | Rule | Tasks affected | Date |
|---|---|---|---|---|---|
| **DEC-21.4** | The scope of the report template family | **The general layout plus a smaller set of templates** | **AD-2** — the option that introduces no new dependency, that is configurable with a safe default and that the reference supports most directly: the reference's selection mechanism is documented nowhere, so the full family of ten designs would be built against no specification. The product delivers the **mechanism** — the template model, the general layout and two discipline templates — and the laboratory chooses its template per installation. | P6-05 | 2026-12-11 |

---

## 4. The migration set of this phase

| # | File | What its `Up` creates |
|---|---|---|
| 1 | `20261211033810_AddPrintAuditDocumentKind.cs` | `PrintAudits.OrderTestId` becomes nullable, and the new `PrintAudits.DocumentKind` column is created |

The migration is **additive**: it adds a column and relaxes one to be nullable. **It does not drop, rename or rewrite anything, and it was not applied by the agent.**

**Why the audit record needed a column.** The work sheets, the price list, the consolidated report and the empty report belong to no single order, so their audit record cannot carry an order-test identifier. The document kind says what was printed, and the order-test identifier says which visit — where there is one. The roadmap's "no database impact" for P5-06 was expected on the assumption that every document belongs to an order; the deviation is recorded in §6.

---

## 5. The rendering-configuration tests (release gate RG-6)

The instrument is `tests/RefLab.Infrastructure.Tests/Reports/RenderingConfigurationTests.cs`. It produces two documents with the real exporter and reads them back:

| Assertion | Configuration one | Configuration two |
|---|---|---|
| The identity of the laboratory | "Synthetic Laboratory One" | "Synthetic Laboratory Two" |
| The currency | USD | EUR |
| The paper size | A4 (595 × 842 pt) | A5 (420 × 595 pt) |
| The footer | the configured footer | the configured footer |
| The issue line | absent | absent |

The margins are proved by two layouts of the same document differing, and the footer is proved to be the configured one and not the literal that overwrote it.

---

## 6. Deviations from the delivered Phase 1–3 code, and why

| # | Change | Reason |
|---|---|---|
| 1 | The report renderer no longer composes a PDF | P5-01: one composition path. The composed document it threw away is removed. |
| 2 | The product's identity constants were removed from the report layer | P5-02: two laboratories must be able to run the same build. The architecture test that pinned the old constants was rewritten to pin the new rule. |
| 3 | The margins of a fresh installation are two centimetres | The margin was hard-coded at two centimetres in the exporter. Making it the documented default of the settings keeps the document of an unconfigured installation exactly as it was. |
| 4 | The print service lives in the presentation layer, not in the infrastructure layer | The infrastructure project targets the portable `net8.0` framework, and the printing APIs of Windows ship in the Windows Desktop framework. Putting the implementation in the presentation layer is the only way to print **without a new NuGet dependency and without a target-framework change**, both of which the owner has reserved. The abstraction lives in the application layer. |
| 5 | The print audit gained a document kind and a nullable order test | See §4. |
| 6 | The stock take applies its period filter in the process | The comparison of the request date is not translatable by the SQLite harness the suite runs against. The meaning of the filter is unchanged; the four stock-take handlers were changed and nothing else. |

---

## 7. What remains outstanding for the owner

- **The migration is not applied.** The owner applies it in order, after the migrations of Phase 4.
- **The printing itself is proved on the laboratory's own machines.** The build agent has no print spooler: the enumeration of the installed printers and the hand-off to the shell are therefore verified by the code and by the unit tests, and the operator sees the outcome of every print.
- **The report templates are the mechanism, not the family.** The ten designs of the reference are not built; the owner decides whether the family is wanted.
