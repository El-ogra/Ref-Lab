# Ref Lab — Supplementary Integration Delivery Report

**Document ID:** `RL-P7-RPT-001`
**Companion manifest:** `Docs/RL-P7-MAN-001-Supplementary-Integration-Delivery-Manifest.md`
**Baseline:** `RefLab_Final_Improved_Project.zip`
**Issued:** 2026-12-09

---

## 1. The supplementary archive, file by file

The supplementary archive carried ten files. Each was compared with the
corresponding implementation of the baseline before anything was integrated.

| File | What it is | Decision |
|---|---|---|
| `ClinicalCatalogueSeed.cs` | The shape of the embedded catalogue: the seed record, the source summary and the row records. | **Integrated in part.** The source summary gained the count of the ranges whose age unit the source never established, and the age unit of a range became nullable. The row records themselves are unchanged, because the baseline already carries them. |
| `ClinicalCatalogueSeeder.cs` | A predecessor of the seeder of the baseline, with a plan/apply split and a nullable age unit. | **Integrated in part, not overwritten.** The baseline seeder is the later and stronger implementation: it reports the rejected records by name, names the fields that differ in a conflict, refuses a key the carried content holds twice and keeps the extraction statistics apart from the counts of the run. The **one idea** of the supplementary file that the baseline did not have was integrated: a range whose age window the source never recorded is carried forward with **no age unit at all**, so that it is inert and says why, instead of being carried with a misleading empty year window. |
| `ClinicalCatalogueSeederTests.cs` | The seeder tests of the earlier effort. | **Integrated in part.** The cases the baseline did not have were taken over: the count of the ranges without an established age unit, the price conflict, and the conversion-factor conflicts. The rest was already covered. |
| `check_dict_parity.py` | A one-off parity check of the two resource dictionaries. | **Integrated and extended.** It became `scripts/check_dict_parity.py`, it now accepts the patient-facing vocabulary of the Arabic dictionary, and it is run by `scripts/kb_check.py` as the check **V14**, so a caption that is missing in one of the two languages fails the validation. |
| `PatientAgeTests.cs` | The tests of a patient age read from the dates of birth. | **Integrated in full.** The `PatientAge` value object it describes was implemented and its tests were taken over verbatim. |
| `ReferenceRangeAmbiguityTests.cs` | The tests of the ambiguity of two equally specific reference ranges. | **Integrated in full**, with one refinement: the ambiguity is raised for two bands that occupy the **same scope** and carry different content, so that the bands of one analyte that merely sit next to one another are not reported as ambiguous. |
| `InternationalNormalisedRatioTests.cs` | The tests of the standard INR equation and of the selection of a coagulation configuration. | **Integrated in full.** The `CoagulationProfile`, the `CoagulationProfileSelector` and the `InternationalNormalisedRatio` rule it describes were implemented and its tests were taken over verbatim. |
| `HaematocritDerivationTests.cs` | The tests of the four ways a laboratory obtains a haematocrit. | **Integrated in full.** The `HaematocritProfile`, the `HaematocritDerivation` and the `HaematocritDerivationPolicy` it describes were implemented and its tests were taken over verbatim. |
| `TestOutcomeTests.cs` | The tests of the outcome vocabulary of a qualitative test. | **Integrated in full.** The `TestOutcome` entity, the outcome classification, the review state, the origin and the qualitative classification rule it describes were implemented and its tests were taken over verbatim. |
| `CatalogueAdministrationTests.cs` | The tests of the administration of the test catalogue and of the reference ranges. | **Integrated in part.** The cases that describe the configuration this delivery added were taken over: the outcome vocabulary, the haematocrit and coagulation configurations and the release of a ratio only from an approved configuration. The cases that describe a catalogue the project does not have — a per-test measurement unit, a result type, an analytical method, a decimal format and a LOINC code — were **not** taken over: they need a schema change and a screen that are outside this delivery, and they are listed as the first item of the remaining work. |

---

## 2. The review of the previous delivery, item by item

### A. The currency of the laboratory

The currency is now a setting of the laboratory and not a constant of the
presentation layer. `LaboratorySettings.DefaultCurrencyCode` holds it, the
laboratory settings screen shows it and changes it, and a new order takes the
currency of the setting. The presentation constant survives only as the
**fallback** for an installation that carries the catalogue of the reference
system without having configured a currency, because the orders it already
holds are in that currency. The migration carries the same currency as the
default for the rows that already exist, so no installation changes its
currency by being upgraded. Five tests cover the different configurations.

### B. The instrument and the reagent

Two configurable entities were added, and they are the foundation the rest of
the commercial requirements rest on:

* `CoagulationProfile` — the instrument, the reagent, the lot, the sensitivity
  index, the mean normal prothrombin time, the measurement method, the document
  the parameters came from, the period they are valid for, and the approval.
* `HaematocritProfile` — the way the laboratory obtains a haematocrit, the
  approved multiplier where the method uses one, the document, the validity
  period and the approval.

No protocol of communication with any device is claimed or implemented, and no
analyzer integration is asserted. The product holds the configuration; it does
not talk to anything.

### C. The Arabic and the English interface

The two dictionaries now carry the same keys: **276** labels in each, of which
**259** are Arabic and **17** keep their English wording because they are
clinical content (the name of an analyte, the type of a specimen, the unit of a
measurement, the name of a derived quantity). The parity is checked by
`scripts/check_dict_parity.py` and enforced by the knowledge-base check **V14**,
so a missing translation fails the validation instead of falling back silently.
The Arabic wording of every label is recorded in `Docs/ui-labels-verified.md`,
which remains the single authorised source.

### D. The test figures

The figures of this report were measured, not copied. The executed tests are
**902** (400 domain, 335 application, 94 infrastructure, 73 integration), and
the **30** presentation tests are **not executed** and are not counted as
passing. The README, the implementation summary and the delivery manifest carry
the same figures.

### E. The age of a patient and the age unit of a range

A patient age is now either **read from the dates of birth** — calendar-aware,
so that a month is completed when the calendar day of the birth is reached —
or **the age the operator recorded, in the unit it was recorded in**. The two
are never mixed, and a recorded age is never compared with a band of another
unit. A range whose age window the source never established is carried forward
with **no unit at all**: it is inert, it never matches a patient, and the
seeder names it. Ten of the shipped ranges are in that state.

Two bands that apply to the same patient equally, occupy the same scope and
carry different limits are reported as an **ambiguity** and the laboratory
resolves them; the selection no longer picks one of them arbitrarily.

### F. The international normalised ratio

The standard equation is implemented and verified independently:
`INR = (Patient PT / MNPT) ^ ISI`, refused for every value that is not a
positive number. The parameters are **not** parameters of the product: they
belong to a coagulation configuration that the laboratory maintains and
approves, and a ratio is produced only from an approved configuration that
carries both parameters and that applies to the moment of the result and to
the lot that produced it. Two configurations that apply and that disagree are
reported as an ambiguity rather than resolved by the product. **No ratio is
reported from any value the product invented.**

### G. The haematocrit

The way a laboratory obtains a haematocrit is now a configuration with four
kinds. The derivation from the haemoglobin **cannot be created without the
multiplier it was approved with**, and the other three kinds **cannot carry a
multiplier at all**, so no configuration can ever produce a haematocrit from a
factor nobody approved. An unapproved configuration and an expired one produce
no value and the reason why.

The discrepancy of the `CBCCONS` slot is **still unresolved and still reported**:
the shipped table holds `0` where the clinical rule catalogue states `3.3`,
and neither value was chosen. The evidence that would resolve it is stated in
`Docs/CLINICAL-DISCREPANCIES.md`.

### H. The outcome of a qualitative test

Every test can carry its own outcome vocabulary: the wording the laboratory
enters, the interpretation it assigns to it, the review state and the origin of
the row. The interpretation is looked up among the outcomes of **the test that
was asked about**, so the same wording means different things on different
tests. A wording the laboratory never configured is **unclassified** — it is
reported as the value that was entered and nothing more. No universal rule
that a positive result is abnormal exists anywhere in the product.

### I. The catalogue and the seeder

The seeder keeps every guarantee of the previous delivery and adds the price
conflicts: a price the laboratory changed is now reported as a conflict that
names the field, and the laboratory's own price is never overwritten. The
extraction statistics and the counts of the run stay apart.

---

## 3. What was not done, and why

| | |
|---|---|
| **The per-test measurement configuration** | The supplementary work described a test definition that carries its own measurement unit, result type, analytical method, decimal format and LOINC code. That is a schema change and a screen, and it is the first item of the remaining work rather than part of this delivery. |
| **The catalogue administration screen for the new configurations** | The outcome vocabulary, the haematocrit configuration and the coagulation configuration are managed through the application layer and are ready for a screen. The screen itself was not added, because the catalogue administration screen is a large surface that cannot be verified on this agent. |
| **The 30 presentation tests are not executed** | The presentation test project targets the Windows desktop runtime, which the build agent does not have. The tests are compiled and delivered; they run on a Windows workstation. |
| **No SQL Server instance** | The persistence is exercised through SQLite, as the project already does, and the migration is generated against SQL Server. The schema was **not** applied to a SQL Server instance here, and no such claim is made. |

---

## 4. The verification

```
dotnet build RefLab.sln -c Release        # 0 errors, 0 warnings
DOTNET_ROLL_FORWARD=Major dotnet test RefLab.sln -c Release
python scripts/kb_build.py                # exit 0
python scripts/kb_check.py                # SUCCESS, 27 legacy warnings, 0 failures
python scripts/check_dict_parity.py .     # PARITY OK
python tools/verify_manifest.py --root . --manifest Docs/RL-P7-MAN-001-Supplementary-Integration-Delivery-Manifest.md
```

The knowledge-base check reports **27 warnings**, all of them of the kind
`[V2]`, and all of them about the two legacy documents `Docs/KB/legacy/` naming
identifiers of the reference laboratory system that are not identifiers of this
one. They are legacy warnings and not failures: the check exits with SUCCESS
and no check failed.

