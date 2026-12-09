# Ref Lab — The clinical discrepancies that are carried forward unresolved

**Document ID:** `RL-CLIN-001`
**Scope:** the clinical values and definitions that Ref Lab carries forward without
resolving them, the reason each one is unresolved, and the evidence that would
resolve it.

> This document records what is **not** settled. It is deliberately a list of
> open questions, not a list of decisions: a discrepancy that is written down as
> a decision would be a discrepancy that has been decided by somebody who was not
> entitled to decide it.
>
> No value in this document was chosen by the software. Every one of them is
> carried forward as the reference laboratory system carried it, or is left
> refused until the laboratory supplies the missing evidence.

---

## 1. The haematocrit factor of the blood-count constant group

| | |
|---|---|
| **Where** | `CBCCONS`, slot 1 |
| **What the clinical rule catalogue states** | `Hct = Hgb x 3.3` — rule `3.3`, status *implemented* (`RefLab.Domain.ClinicalKnowledge.ClinicalRuleCatalog`) |
| **What the shipped constant table carries** | `0` |
| **Where the shipped table comes from** | `constanttable` of the reference laboratory system, carried forward into `clinical-catalogue.json` |
| **Status** | **Unresolved.** Neither value was changed. |

### 1.1 What the software does with it

* The way the laboratory obtains a haematocrit is a configuration of the
  laboratory, not an assumption of the product. It has four kinds: the
  analyser measures it, the operator measures it, it is derived from the red
  cell count and the mean corpuscular volume, or it is derived from the
  haemoglobin and a multiplier.
* A multiplier belongs to the derivation that uses it alone. A configuration
  that derives the haematocrit from the haemoglobin **cannot be created without
  the multiplier it was approved with**, and a configuration of any other kind
  **cannot carry one at all**. A laboratory therefore cannot end up with a
  configuration that would silently produce a haematocrit from a factor nobody
  approved.
* A configuration that the laboratory has not approved, or whose validity period
  does not cover the moment of the result, produces **no haematocrit and the
  reason why**.
* The derivation that multiplies the haemoglobin reads the multiplier from the
  approved configuration of the laboratory, never from a literal in the code.
  The derivation from the red cells needs both measurements and refuses to
  produce a value without them.
* The catalogue seeder still reports the discrepancy on every run, in the warning
  that names the group, the slot and the value it found.

### 1.2 Why it is not resolved here

`3.3` is stated by the vendor manual and by the clinical rule catalogue, and
`0` is what the shipped constant table actually holds. The shipped table is the
more recent artefact of the two: it is the table the reference laboratory was
running with. One of the two is wrong, and the evidence that would say which one
is not in the corpus that was analysed:

* the page of the vendor manual that states the factor **for the method this
  laboratory actually runs**, and
* the laboratory's own approved factor, signed off by whoever approves the
  reference ranges.

Changing `0` to `3.3` in the catalogue would have made the application agree
with the manual and would have produced a haematocrit on every blood count. It
would also have invented a clinical value for every laboratory that seeds the
catalogue, and a haematocrit factor that is wrong for the method in use is a
wrong number on every blood count report.

### 1.3 What a laboratory has to do

Either seed the constant group with the laboratory's own approved factor — the
seeder refuses to overwrite a value the laboratory already holds, so the
laboratory's value wins and the run reports the difference — or leave the slot
empty, in which case the derivation keeps refusing and no haematocrit is
reported. The second course is the safe one until the factor is confirmed.

---

## 2. The international normalised ratio of the prothrombin time

| | |
|---|---|
| **The standard calculation** | `INR = (Patient PT / MNPT) ^ ISI` |
| **Where it is used in Ref Lab** | Nowhere. Ref Lab computes no INR. |
| **What the reference laboratory system carried** | `PTCONS`, slot 1 `12`, slot 2 `35`, slot 3 `1.3300000000000001` |
| **Status** | **Deliberately not enabled.** |

### 2.1 What the software does with it

* The domain carries the standard equation,
  `INR = (Patient PT / MNPT) ^ ISI`, and it refuses every value that is not a
  positive number.
* The mean normal prothrombin time and the sensitivity index are **not**
  parameters of the product. They are held in a *coagulation configuration* that
  the laboratory maintains: it names the instrument, the reagent, the lot, the
  measurement method, the document the parameters came from, the period they
  are valid for, and the person who approved them.
* A ratio is produced only from a configuration that the laboratory **approved**
  and that carries both parameters, and only from the configuration that
  applies to the moment of the result and to the lot that produced it. Every
  other case produces **no ratio and the reason why**.
* Two approved configurations that both apply and that disagree about the
  parameters are reported as an ambiguity. The laboratory is asked which lot
  produced the result; the product does not choose between two numbers that
  both look right.
* The parameters are never taken from the `PTCONS` constant group of the
  reference catalogue, because the slots of that group were never traced to the
  values they hold. Nothing is hard-coded.

### 2.2 Why the INR is not reported

An INR is only as good as the mean normal prothrombin time and the sensitivity
index of the reagent lot that produced the result, and both of them are
reagent-specific: they change with the reagent, with the instrument and with
the control that is in use on the day. The evidence that was analysed does not
establish which values apply to which reagent, and the shipped constant table
does not say what its slots mean. An INR computed from a mean normal
prothrombin time that belongs to a different reagent is a wrong number that
looks exactly like a right one, and it is the number a clinician adjusts a dose
on.

### 2.3 What would have to happen before an INR is reported

* The laboratory has to state, for its own reagent configuration, the mean
  normal prothrombin time and the sensitivity index, and to say which
  instrument and which lot they belong to.
* The parameters have to be stored against that reagent configuration rather
  than against the laboratory as a whole, so that a change of reagent cannot
  silently keep the old factors.
* Only then may the calculation be exposed, and only then may the result be
  reportable.

Until then the capability to configure the parameters is preserved and the
reporting of the result is not offered.

---

## 3. The qualitative results and their interpretation

| | |
|---|---|
| **The rule that is **not** applied** | "Positive is abnormal and negative is normal" |
| **Status** | **Deliberately not applied.** |

### 3.1 What the software does with it

* A result that is not numeric is **not classified**. `ResultClassificationPolicy`
  returns no classification for a qualitative result, and the result sheet shows
  the value the operator entered.
* The result flags of the reference system — `High`, `Low`, `Critical` — are
  produced by comparing a **numeric** result with the limits that were frozen
  onto the order row.
* The vocabulary of a qualitative test is the test's own: it is carried in the
  catalogue and in the laboratory's configuration, not in the code.

### 3.2 Why no universal rule is applied

The interpretation of a qualitative result is a property of the test and of the
laboratory that runs it. In the reference system the same word — positive —
means an abnormal result for one test and an expected one for another. A rule
that read every positive result as abnormal would report a normal result as
abnormal for every test whose positive result is expected, and the laboratory
would have to correct it by hand on every such result.

### 3.3 What a laboratory has to do

A laboratory that wants its qualitative results interpreted configures the
interpretation of each test: the vocabulary of the result and, for each term of
it, whether the term is normal, abnormal or critical for that test. Ref Lab
keeps the configuration points for that; the shipped content defines no
interpretation, because the evidence does not establish one.

---

## 4. The age unit of a patient and of a reference range

| | |
|---|---|
| **The rule that is **not** applied** | An age without a unit is read as years |
| **Status** | **Deliberately not applied.** |

### 4.1 What the software does with it

* An age band of a reference range is expressed in one unit, and it matches a
  patient only when the patient's age is expressed in that same unit. No
  conversion between days, months and years is performed, because none has
  been approved.
* A patient whose age is not recorded receives no age-scoped range.
* An age that is recorded without a unit is refused at registration: the
  validator requires the unit whenever an age is given.
* A catalogue row whose age unit is empty, or is a unit the domain does not
  know, is **refused by the seeder** rather than being carried forward as a
  band in years.
* The patient panel shows the unit that was recorded, and shows none when none
  was recorded.

### 4.2 Why it matters clinically

An infant band applied to an adult is a clinical misclassification, and a band
of months applied to an age in years is the same mistake with a different
number. Reading a missing unit as years is how the mistake happens.

### 4.3 What a laboratory has to do

A laboratory that records ages in days or months keeps its bands in the same
unit and records the unit with every age. No laboratory-specific default is
needed, because the unit is recorded rather than assumed.

---

## 5. How these discrepancies are reported

| Discrepancy | Reported by |
|---|---|
| The haematocrit factor | The catalogue seeder, as a warning that names the group, the slot and the value it found |
| The INR | This document, and the absence of any INR use case |
| The qualitative interpretation | This document, and the absence of any universal interpretation |
| The age unit | The catalogue seeder, which refuses the row and names it, and the registration validator |

Every one of them is a **refusal** somewhere in the system, and a refusal is
visible to the laboratory. None of them is a silent default.

---

## 6. What the configuration foundation of this delivery provides

The delivery added the configurable foundation that these four open questions
need, without answering any of them:

| Question | What the delivery provides | What is still needed |
|---|---|---|
| The haematocrit factor | A *haematocrit configuration* per laboratory: the method, the approved multiplier, the document it came from, the validity period and the approval. The factor is never assumed. | The laboratory's own approved factor, or the page of the vendor manual that states it for its method. |
| The international normalised ratio | A *coagulation configuration* per laboratory: the instrument, the reagent, the lot, the sensitivity index, the mean normal prothrombin time, the validity period and the approval, plus the standard equation. | The laboratory's own parameters for its own reagent lots, and its approval of them. |
| The interpretation of a qualitative result | An *outcome vocabulary* per test: the wording the laboratory enters, the interpretation it assigns to it, the review state and the origin of the row. | The vocabulary and the interpretation of each qualitative test the laboratory runs. |
| The unit of an age | An age band whose unit may be **absent**, and a patient age that is read from the dates of birth or kept in the unit it was recorded in. The two are never mixed. | Nothing: the safe behaviour is in place. |

None of the four is enabled with a value the product invented. Each of them is
refused until the laboratory supplies what is missing, and each refusal names
what is missing.
