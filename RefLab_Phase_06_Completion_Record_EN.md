# RefLab — Phase 6 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 6 — Complete the clinical knowledge and the patient record.
**Baseline:** the repository commit `a825468d6b0886daff06994674389ef0186f83a0`, on which Phases 4 and 5 were built.
**Delivered archive:** `RefLab_v03.zip` (this delivery carries Phases 4, 5 and 6).
**Completion date:** 2026-12-11.
**Migrations applied by the agent:** **none.**

---

## 1. What this phase changed, in one paragraph

The baseline carried a stronger clinical model than the reference laboratory system: a frozen reference range, an ambiguity guard, a qualitative outcome vocabulary with the owner's own wording, and a clinical catalogue of 503 tests. What it lacked was the patient-side record and the bench surface around it. Phase 6 delivers them: **the reusable comment catalogue** — the comment the laboratory registers once against an analyte and the bench inserts every day — and the **automatic interpretive comment**, built on top of the outcome vocabulary the laboratory already maintains and not as a second mechanism beside it; the **medical background of the patient** — the treatments, the conditions and the imaging of the two days before the sample; **the group ordered in one action** and the removal of a single member of it; the **expected moment of a result**, computed from the turnaround period the catalogue already carries; the **correction factors**, over a closed expression grammar that can never reach outside itself; the **discipline templates**, as an extension of the one template model rather than a second one; and the **antibiotic attribute** the culture report prints, chosen by the laboratory.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| **P6-01** | The reusable per-test comment catalogue and the automatic interpretive comment | **Complete** | The entity `TestComment` gained its amendment; the use cases `ManageTestCommentsCommand`, `DeleteTestCommentCommand` and `GetTestCommentsQuery`; the drop-down on the result screen and the editor in the catalogue administration. The automatic interpretive comment is the domain rule `InterpretiveCommentRule`, which reads the wording of the **outcome the laboratory configured** for that interpretation — it is not a second vocabulary. |
| **P6-02** | The patient's medical background | **Complete** | The entities `PatientTreatment` and `PatientImaging`, the rule `MedicalBackgroundRule` (the imaging of the two days before the sample), the use cases that record and read them, and the panel of the patient-work screen. The condition the patient suffers from was already held on the patient and is reported with the background. |
| **P6-03** | One-action group ordering and member removal | **Complete** | The use case `GetTestGroupQuery` returns the group with its main test; the patient-work screen orders the whole group in one action and records the membership; `RemoveOrderTestCommand` removes the member **with its result and with its print audit**, so that no orphan is left behind. |
| **P6-04** | The expected collection time from the turnaround | **Complete** | The domain rule `TurnaroundRule` derives the expected moment from the request and the turnaround period; the order test carries it, the results grid and the reception screen show it. A test without a turnaround shows no time rather than a wrong one. |
| **P6-05** | The correction factors and the discipline templates | **Complete** | The entity `CorrectionFactor` and the **closed** expression grammar `CorrectionExpression` (numbers, named parameters, the four operators and parentheses — and nothing else). The templates are the model of Phase 5: the general layout and two discipline templates, chosen by the laboratory per installation. |
| **P6-06** | The antibiotic attribute printed on the culture report | **Complete** | The enumeration `AntibioticDisplayMode` and the rule `AntibioticDisplayRule`: the susceptibility, the reference name or the commercial name, with the reference name printed when the catalogue carries no commercial name. |

---

## 3. The decisions this phase consumed

| Decision | Subject | Option selected | Rule | Tasks affected | Date |
|---|---|---|---|---|---|
| **DEC-21.4** | The scope of the report template family | **The general layout plus a smaller set of templates** — the general layout, the haematology template and the biochemistry template | **AD-2** — the option that introduces no new dependency, that is configurable with a safe default and that the reference supports most directly. The reference's selection mechanism is documented nowhere; the ten designs were therefore not built. The mechanism is delivered, and the laboratory chooses its template. | P6-05 | 2026-12-11 |
| **DEC-21.6** | The unit printed when the operator's unit and the catalogue's unit differ | **The catalogue unit governs what is printed; the entered unit is recorded on the result and the divergence is reported** | **AD-2** — the option that loses no data and hides no divergence. The entered unit is already recorded on the result value, so nothing is lost, and the divergence is never silent. | P6-04, P6-06 | 2026-12-11 |

---

## 4. The migration set of this phase

| # | File | What its `Up` creates |
|---|---|---|
| 1 | `20261211041355_AddClinicalKnowledgeAndPatientBackground.cs` | The new table `CorrectionFactors`; the new tables `PatientTreatments` and `PatientImaging`; the two new columns `LaboratorySettings.AntibioticDisplayMode` and `LaboratorySettings.ReportTemplateName` |

The migration is **additive**: it creates three tables and adds two columns. **It was not applied by the agent.**

---

## 5. The clinical content that was deliberately **not** invented

| Item | Why it is absent | What the owner must do |
|---|---|---|
| The wording of the reusable comments | The comment is clinical content the laboratory owns. The register is delivered; the sentences are not. | Register the comments the laboratory uses. |
| The correction factors and their expressions | The factor is the laboratory's own. The mechanism and the closed grammar are delivered; the factors are not. | Register the factors, with the expression each one uses. |
| The wording of the interpretive text | The interpretation is the wording of the outcome the laboratory already configured (decision DEC-21.10 = OPT-B). Nothing is added beside it. | The owner's outcome vocabulary already carries it. |
| The content of the discipline templates | The template of a discipline names the sections it prints; the clinical content of those sections is the result rows the laboratory's own catalogue produces. | Choose the template per installation. |
| The rules of the age normalisation, the international sensitivity index and the haematocrit constant | They are decisions 21.7 and 21.8, which remain open and which this delivery does not consume. | Answer decisions 21.7 and 21.8. |

---

## 6. Deviations from the delivered Phase 1–3 code, and why

| # | Change | Reason |
|---|---|---|
| 1 | The patient id of the medical background is the `PatientId` value object and not a raw `Guid` | The principal key of the patient is the value object, and the foreign key must match it. |
| 2 | The turnarounds and the expected moments are carried on the order-test projection | The presentation layer must not reach into the order rows to compute them; the rule belongs to the domain. |
| 3 | The correction factors and the templates are administered on the clinical-content tab of the catalogue screen, beside the reusable comments | One screen for the clinical content the laboratory maintains for itself, rather than three. |

---

## 7. What remains outstanding for the owner

- **The migration is not applied.** The owner applies it in order, after the migrations of Phases 4 and 5.
- **The clinical content is the laboratory's.** Every catalogue of Phase 6 — the comments, the correction factors, the templates — is a register the product keeps and the laboratory fills.
- **The open decisions 21.3, 21.7, 21.8 and 21.9 remain open.** They do not block this delivery.
