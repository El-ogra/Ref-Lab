# Remaining Clinical Confirmations

**Repository:** github.com/El-ogra/Ref-Lab
**Purpose:** the list of matters that require the laboratory owner or a qualified clinical
confirmation before the corresponding behaviour may be relied on in production.

**Status of every item below: open.** Nothing in this list was guessed, corrected or implemented in
this phase. No item was resolved by an assumption, and no item is listed here because the engineering
could not decide it — each one is listed because **the clinical authority to decide it is not the
engineer's**.

**How to read the counts.** Every figure is measured from the shipped catalogue payload that the
product loads, not from a schema sample and not from an estimate.

---

## C-1 — The haematocrit constant contradicts the rule that uses it

**What the shipped content shows.** The clinical constants table carries two groups. The blood-count
group's **first slot holds the value `0`**. The domain rule catalogue states that the haematocrit
factor is **3.3** and is stored in that slot. One of the two records is wrong.

**Why it is not corrected here.** Changing a clinical constant to make it agree with a rule — in
either direction — would change a clinical derivation on the strength of an assumption. The
haematocrit derivation is implemented and tested against the 3.3 factor, so the factor is in active use
by the code while the stored value says something else. **The haematocrit derivation must not be relied
on until this is settled.**

**What is needed:** confirmation of which record is correct — the 3.3 factor as a laboratory
convention, or the stored constant value — and, if the stored value is the correct one, a decision on
whether the derivation is to be retired.

**What it blocks:** reliance on the haematocrit derivation.

---

## C-2 — The international-sensitivity-index formula, and the difference from INR

**What the shipped content shows.** The prothrombin constant group carries **seven** values; the third
slot holds `1.3300000000000001`, which is the stored form of 1.33 with the rounding error of the
value it was written from. It is carried forward exactly as shipped, byte for byte.

The ISI derivation is implemented in the domain and is tested — but **against an assumed formula**.
The code's own documentation states that the formula was not recoverable from the evidence, and the
behaviour is flagged for confirmation. A derivation that is wrong is a patient-safety issue, which is
why it is on this list even though it is a single formula.

**The distinction that must remain explicit.** Deriving an ISI value from a prothrombin time and
deriving an INR from a prothrombin time are **two different calculations with two different inputs**.
An INR is standardised against the international reference thromboplastin; an ISI is a scale derived
from a laboratory's own control material. **No INR calculation was introduced in this phase, and the
ISI formula was not changed.** The difference is recorded here so that the two are never conflated.

**What is needed:** the exact formula the laboratory uses, or a documented alternative, with its
provenance recorded in the knowledge base.

**What it blocks:** release of the prothrombin derivation.

---

## C-3 — The qualitative outcome vocabulary

**What the shipped content shows.** A qualitative result can never be flagged abnormal, because the
classification policy requires a numeric value and the result value object carries the text as the
source of truth. A positive pregnancy test, a positive TORCH marker, a positive hepatitis marker, a
positive Widal titre, a positive monospot, a positive drugs-of-abuse screen — all of these print an
**empty classification cell** on the report, and are visually indistinguishable from an unremarkable
result.

**What was deliberately not done.** No abnormality classification was invented for *Positive*,
*Negative*, *Reactive*, *Non-reactive*, *Detected* or any other textual outcome, and **no universal
rule was written that treats every positive result as abnormal**. Such a rule is wrong for analytes
where more than one outcome is abnormal, and it is wrong for analytes where an intermediate value
exists between negative and positive.

**What is needed:** for each qualitative analyte in the catalogue — the list of possible outcomes and
which of them are abnormal. The best shape for this is a **configurable outcome catalogue per
analyte**, so that the laboratory defines the outcomes and marks the abnormal ones, rather than the
application hard-coding a convention.

**What it blocks:** the qualitative classification, and the correctness of the printed classification
cell for every text result.

---

## C-4 — The Arabic clinical names

**What the shipped content shows.**

| Item | Measured |
|---|---:|
| Clinical sub-groups | **48** |
| Sub-groups carrying an Arabic name | **0** |
| Tests carried into the catalogue | 503 |
| Tests carrying an Arabic name | **6** |
| Tests carrying an explicit English name | 146 |
| Tests whose name is the analyte name | 357 |
| Test rows received with no name of any kind | 106 (excluded at extraction) |

The sub-group name appears on the request form, on the work sheet and on the printed report, so a
wrong Arabic name is a clinical error and not a cosmetic one.

**What was deliberately not done.** No Arabic clinical name was generated, machine-translated or
inferred from the English name. The six tests that do carry an Arabic name are carried forward
exactly as the laboratory wrote them; the other 497 are left without one rather than given a wrong
one.

**What is needed:** the Arabic equivalent of each of the 48 sub-group names, in the laboratory's own
wording, and the Arabic names of the tests that lack them. A single sheet can be prepared for the
laboratory to complete.

**What it blocks:** the finished Arabic catalogue, and the Arabic face of the request form, the work
sheet and the report.

---

## C-5 — The age-normalisation rule

**What the shipped content shows.** A patient's age is compared with a range's age window **only when
both are expressed in the same unit**. The catalogue holds **317 ranges expressed in days or months**
(161 in months, 156 in days) against 835 expressed in years. Those 317 — **27.5 per cent of the
catalogue** — cannot be selected for a patient whose age is recorded in years, which includes
paediatric ranges expressed in days or months.

Separately, a patient whose age is **not recorded** used to be treated as 0 years, so an adult of
unknown age could silently receive an infant band. **That defect was repaired in this phase**: the
age is now carried through exactly as recorded, an age-scoped band is not selected for a patient of
unknown age, and the query says so in plain words.

**What was deliberately not done.** No day/month/year conversion rule was introduced. Converting
between those units requires approved clinical boundaries — the age at which a year becomes twelve
months, how months are counted, how a day-counted neonate band maps onto a year — and inventing any
of them would change which range a patient receives.

**What is needed:** the laboratory's conversion rule, with its exact boundaries and rounding
behaviour, documented and approved.

**What it blocks:** the reachability of 317 reference ranges.

---

## C-6 — The physiological-condition vocabulary

**What the shipped content shows.** Ten reference ranges carry the condition marker. **None of the ten
carries a condition code**, and a band that is condition-qualified but names no condition can never
match a patient — so those ten ranges are inert today. Separately, **no range in the shipped
catalogue carries the sex-and-condition marker at all**, so that branch of the range selector is
unreachable with the content the product loads.

**What was deliberately not done.** No physiological-condition code was invented, no code was
attached to any test, and no condition was attached to any range. The catalogue of conditions is
owner-configurable by design; it is the vocabulary that is missing, not the mechanism.

**What is needed:** the laboratory's condition vocabulary — for example the conditions a band may be
qualified by, and the code that identifies each of them — and the assignment of those codes to the
ten affected ranges.

**What it blocks:** the reachability of the ten condition-qualified ranges, and any use of the
condition cascade in range selection.

---

## C-7 — The activation list for the inactive tests

**What the shipped content shows.** The catalogue carries **503 tests, of which 95 are active and 408
are inactive**. The 408 are carried as catalogue content and are simply not offered for ordering.

**What was deliberately not done.** No inactive test was activated. There is no default that is
correct — a test is activated because the laboratory performs it, and only the laboratory knows which
tests those are.

**What is needed:** an explicit, approved activation list naming the tests to activate.

**What it blocks:** nothing today. It is a statement of scope, recorded so that it is a decision
rather than an omission.

---

## C-8 — The twenty-three unit names used by the conversion factors but absent from the unit catalogue

**What the shipped content shows.** The conversion factors reference **167** unit conversions. Their
unit names are free text, and **23 of those names have no row in the unit catalogue** — among them
`g/L`, `IU/L`, `mg/24 h`, `µg/L`, `µmol/L`, `nmol/L (coagulation factor II)`, `x 10³/µL` and
`x 10¹²/L`.

**What was deliberately not done.** No unit was renamed, merged, invented or dropped, and no
conversion factor was altered. The factors are carried as they stand.

**What is needed:** the laboratory's decision — whether these 23 names should be added to the unit
catalogue as new units, whether some are the same unit under two spellings, and which spelling is the
laboratory's own.

**What it blocks:** the automatic resolution of a unit that is referenced but not defined.

---

## C-9 — The five reference ranges whose test the catalogue does not contain

**What the shipped content shows.** Five ranges — identifiers **151, 152, 153, 154 and 887** — name a
test code that is absent from the 503-test catalogue. They are left over from a catalogue entry that
no longer exists.

**What was deliberately not done.** **No clinical value was altered to make them fit.** They are
carried into the seeder precisely so that the seeder sees them and refuses them itself, and reports
them by identifier rather than dropping them quietly.

**What is needed:** a decision on what should happen to them — most likely that the corresponding
tests are added to the catalogue, or that the ranges are retired.

**What it blocks:** nothing today; they are reported, not applied.

---

## C-10 — The rule at an age-band boundary

**What the shipped content shows.** The selection rule among overlapping bands is documented and
deterministic in Ref Lab: a band scoped to a single sex beats a band scoped to both, and among
equally specific bands the narrowest age window wins. **The precedence the reference system used was
not established by the evidence**, and the boundary rule itself — what happens to a patient whose age
is exactly the boundary value — was not established either.

**What was deliberately not done.** No boundary was changed and no precedence rule was invented to
match an assumed legacy behaviour. The rule Ref Lab applies is stated in its own documentation, in
the domain model and in the range selector.

**What is needed:** confirmation that the deterministic rule Ref Lab applies is the one the
laboratory wants, and the boundary convention — inclusive at both ends, or one end exclusive.

**What it blocks:** nothing structurally; it is a clinical correctness question about the band a
patient at a boundary age receives.

---

## 11. Matters that are *not* on this list, and why

| Matter | Why it is not a clinical confirmation |
|---|---|
| The 106 test rows received with no name of any kind | They are empty catalogue slots, not clinical content. They were excluded at extraction and reported honestly. There is nothing to confirm — there is nothing there |
| The withdrawn figure of 852 reference ranges | It was a schema-sample count that the analysis itself withdrew. The payload, its own extraction metadata and an independent copy all agree on 1,152. A count that is contradicted by its own source is corrected, not confirmed |
| The value `1.3300000000000001` in the prothrombin constant slot | It is the stored form of 1.33. It was carried forward exactly as shipped, and changing it would alter a clinical value. It is noted under C-2 rather than treated as a separate decision |
| The three ranges carrying the pregnancy/smoking factor | The factor's role was never traced. It is carried for fidelity and is deliberately not used when a range is selected, so it changes no result today |
| The reference-range selection after a patient of unknown age | Repaired in this phase and covered by executed tests. The remaining question is only C-5 |
| Anything about the age band, the sex scope or the condition cascade that Ref Lab resolves deterministically | The rule is documented, deterministic and tested. It is recorded under C-10 for confirmation, not left undefined |

---

## 12. The order in which these can sensibly be taken

1. **C-4** — the Arabic names, because they are the laboratory's own vocabulary and they can be
   collected in one sitting.
2. **C-5** and **C-6** — the age-conversion rule and the condition vocabulary, because they are
   needed before the catalogue is seeded into a live database.
3. **C-3** — the qualitative outcome vocabulary, because it is the largest clinical content item and
   it changes what the printed report shows.
4. **C-1** and **C-2** — the haematocrit constant and the ISI formula, both before release.
5. **C-7**, **C-8**, **C-9** — the activation list, the unit names and the five orphaned ranges, which
   are catalogue housekeeping.
6. **C-10** — the boundary convention, which can be confirmed at any point.
