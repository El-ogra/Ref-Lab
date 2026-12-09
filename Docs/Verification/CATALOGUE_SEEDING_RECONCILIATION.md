# Catalogue Seeding Reconciliation Report

**Repository:** github.com/El-ogra/Ref-Lab
**Content:** the clinical catalogue carried forward from the reference laboratory system, version 1.605.

---

## 1. What the source held, and what was carried forward

| Catalogue | Received | Carried to the seeder | Excluded while extracting | Reason for the exclusion |
|---|---:|---:|---:|---|
| Tests | **609** | **503** | 106 | The row carried no name at all — neither an English name nor an analyte name. They are empty catalogue slots, not tests |
| Reference ranges | **1,152** | **1,152** | 0 | none |
| Clinical sub-groups | 48 | 48 | 0 | none |
| Units of measurement | 70 | 70 | 0 | none |
| Conversion factors | 167 | 167 | 0 | none |
| Abbreviations | 650 | 650 | 0 | none |
| Clinical constants | 2 | 2 | 0 | none |

**The 106 empty catalogue slots are reported here, not by the seeder.** They were set aside when the data
was extracted, before the seeder existed, and the seeder says so from the extraction summary it carries. It
does not claim to have counted them, and it cannot invent them.

---

## 2. The accounting the seeder produces

Five figures per catalogue, so that a laboratory owner can tell the difference between what was loaded,
what was already there, and what was left out:

| Catalogue | Received | Eligible | Seeded | Already present | Rejected |
|---|---:|---:|---:|---:|---:|
| Clinical sub-groups | 48 | 48 | 48 | 0 | 0 |
| Tests | 503 | 503 | 503 | 0 | 0 |
| Reference ranges | 1,152 | 1,147 | 1,147 | 0 | **5** |
| Units | 70 | 70 | 70 | 0 | 0 |
| Conversion factors | 167 | 167 | 167 | 0 | 0 |
| Abbreviations | 650 | 650 | 650 | 0 | 0 |
| Clinical constants | 2 | 2 | 2 | 0 | 0 |

Running it a second time against the same database reports 503 and 1,147 as already present and writes
nothing, so the operation can be repeated after an interruption without duplicating anything.

---

## 3. The five rejected reference ranges

Each names a test that the catalogue does not contain. They are ranges left over from a catalogue entry
that no longer exists, and the seeder reports them by identifier rather than dropping them quietly:

| Range identifier | Reason |
|---:|---|
| 151 | its test code is not in the 503-test catalogue |
| 152 | its test code is not in the 503-test catalogue |
| 153 | its test code is not in the 503-test catalogue |
| 154 | its test code is not in the 503-test catalogue |
| 887 | its test code is not in the 503-test catalogue |

**No clinical value was altered to make them fit.** They are carried into the seeder precisely so that the
seeder can see them and refuse them.

---

## 4. Conflicts

A record whose key already exists in the laboratory database but whose content differs is reported as a
**conflict**. It is neither overwritten nor treated as an ordinary duplicate. The laboratory's own correction
is never replaced by carried content, and the conflict names the catalogue, the key and the difference.

---

## 5. Everything the seeder reports for the laboratory to look at

| Finding | What it means |
|---|---|
| 48 clinical sub-groups carry no Arabic name | The sub-group name appears on the request form, the work sheet and the printed report. These must come from the laboratory's own terminology |
| 6 of 503 tests carry an Arabic name | The rest inherit the English name, which is not an Arabic translation |
| 357 tests carry no explicit English name | Their name is the analyte name, the label the laboratory works with and the key the conversion factors use |
| The CBC constant group slot 1 carries 0, not 3.3 | The clinical rule catalogue in the domain states that the haematocrit factor is 3.3 and stored in that slot. The shipped constant table does not carry it. **The factor must be confirmed before the haematocrit derivation is relied upon** |
| The prothrombin constant group slot 3 carries 1.3300000000000001 | The stored form of 1.33 with the rounding error of the value it was written from. Carried forward exactly as shipped |
| 10 reference ranges carry the condition marker but no condition code | A band without a condition never matches a patient, so these ranges are inert until the laboratory supplies the condition vocabulary |
| **No range carries the sex-and-condition marker** | The sex-and-condition branch of the range selector is **not reachable** with the shipped content |
| 317 reference ranges are expressed in days or months | A patient's age is compared in one unit only, because no conversion rule has been approved, so those ranges cannot be selected for a patient whose age is recorded in years |
| 14 reference ranges carry no age unit | They are treated as years |
| 23 unit names used by the conversion factors have no row in the unit catalogue | The factors are carried as they stand; the missing unit rows are the laboratory's to add |
| 3 reference ranges carry a pregnancy or smoking factor | Carried for fidelity and deliberately not used when a range is selected |

---

## 6. What the seeder does not do

- It does not run when the application starts. Seeding is a gated operation, exactly like applying a
  migration: the owner decides when it runs and reads this report afterwards.
- It does not write to a live or production database. It was exercised only against the throw-away
  in-memory database of the test fixture.
- It does not invent a name, a limit, a factor, a constant or an identifier.
- It does not overwrite what the laboratory already holds.
- A dry run reports everything above and writes nothing.