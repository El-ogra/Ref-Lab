# Archive Integration Record

**Repository:** github.com/El-ogra/Ref-Lab
**Purpose:** to record what was received in the supplied archives, what was taken from them, what was
rejected, how the reference-range payload was proven, and how the previously reported archive-integrity
discrepancy was resolved.

**Naming rule observed in this document.** The archives are identified by their content SHA-256 and by
the order in which they were supplied. Their file names, the folders they arrived in and the paths
they were read from are deliberately **not** written into the project documentation; the product
documentation describes Ref Lab's own behaviour and carries no external archive name or external
filesystem path.

---

## 1. The two supplied evidence archives

| Archive | SHA-256 | Size | Members |
|---|---|---:|---:|
| First supplied evidence archive | `2755ce41895d34d404b9e154b6e0ff197a5d77daeca045597a08f8b96d52af07` | 59,781,069 B | 46 |
| Second supplied evidence archive | `32851c8c0f744d39d378808eaecfe502d4f0fcb3be5486638bb5cff2946a4e88` | 64,863,849 B | 58 |

Both archives were **opened as archives and read as data**. Neither the reference application nor any
archived analysis tool was executed, and no reverse engineering was repeated: the archives were
treated as a delivered inventory, not as a subject to re-analyse.

---

## 2. What each archive actually carries

| Archive | Character | Principal content |
|---|---|---|
| First | **Analysis registers** | The evidence-discovery register, the extraction log, the complete artefact inventory, the claims register, the conflict and conflict-candidate registers, the coverage matrix, the column-evolution record, the file-disposition list, the export ledger, the Ghidra artefact inventory and classification, and the statement/knowledge-vocabulary registers |
| Second | **Analysis registers + the reference-range payload** | The same family of registers (claims, conflicts, similarity pairs, document cards, evidence index, prior-output ledger, unified unresolved questions) **plus the shipped reference-range table** in JSON, CSV and text form, its column-reference map, its row counts, the patient-store schema and the manifest that fixes every member's digest |

**No executable was taken from either archive.** The archives contain data and analysis artefacts
only. Nothing that could run was carried into the product, which keeps the standing instruction that
the reference application and the archived tools are never executed intact.

---

## 3. What was taken into the product, and what was rejected

| Artefact | Decision | Reason |
|---|---|---|
| The reference-range payload (1,152 rows, 18 columns) | **Accepted** — carried into the clinical catalogue seed | It is the laboratory's own shipped clinical content; it is loaded as data into the existing tables, with no migration and no schema change |
| The test catalogue (609 rows, 38 columns) | **Accepted with a documented exclusion** — 503 rows carried, 106 excluded at extraction | The 106 carry no name of any kind; they are empty catalogue slots, not tests. They are reported in the reconciliation report, and the seeder never claims to have counted them |
| The schema files, the row counts, the claims and conflicts registers | **Accepted as evidence** — used to verify and to record | They are the provenance of the catalogue and the reason several counts are stated as measured rather than assumed |
| The statement, similarity-pair and Ghidra registers | **Accepted as evidence** — read to check claims, not carried into the product | They belong to the analysis of the reference system, not to Ref Lab's behaviour |
| The reference application's own names, paths and identifiers | **Rejected** | Excluded by the documentation rule: the product documentation describes Ref Lab's behaviour and names no external system |
| Any executable content | **Rejected** | Standing instruction; the reference application is never executed |
| The reference-range statistics file carried in the second archive | **Rejected as a count** — see section 4 | It reports a figure the payload itself contradicts |

---

## 4. The reference-range payload, and the figure that disagrees with it

**Provenance.** The second supplied archive carries the reference-range table with its own extraction
metadata:

| Field | Value |
|---|---|
| Table | the reference-range table of the shipped patient store |
| Source store digest | `98D51F5294496E03F352FF329F099572915CCB2E670C1F143D6BA368EEE898A3` |
| Records expected | **1,152** |
| Records exported | **1,152** |
| Records failed | **0** |
| Rows actually present in the payload | **1,152** |
| Payload size | 552,036 B |
| Payload SHA-256 | `3a2f4154d278cf96f448d5f431e0b4e579bb37b22ac1ab3d0d34aa52c727b96b` |

**Independent corroboration.** The same payload — byte for byte, the same SHA-256 and the same
552,036 bytes — is present in the earlier consolidated analysis export set. Two independently
collected copies of the same table agree exactly, which is what makes the row count trustworthy
rather than merely asserted.

**The figure that disagrees.** The second archive also carries a statistics file for the same table.
It reports **852** total ranges. The payload in the same archive, its own extraction metadata and the
independent copy all report **1,152**. The 852 figure is a schema-sample count — a count taken from
the table *definition* rather than from its contents — and it was already withdrawn by the earlier
analysis.

**What was done about it.** The **1,152** figure was used, because it is the one the payload, its
metadata and a second independent copy all agree on. The 852 figure was **not** silently discarded:
it is recorded in the domain model documentation, in the measured-catalogue-facts document and in the
seeding reconciliation report, each of which states that 852 was a schema-sample count that the
analysis itself withdrew. No documentation in the project presents 852 as the number of ranges.

**The distributions that were measured from the payload, not assumed:**

| Measurement | Value |
|---|---:|
| Reference ranges | **1,152** |
| Distinct analytes covered | 319 |
| Rows carrying at least one limit | 943 |
| Distinct (test code, sub-group code, sex) combinations | 622 |
| Rows whose test code is absent from the catalogue | **5** |
| Sex scope | Male 570 · Female 568 · All 10 · empty 4 |
| Age unit | Years 821 · Months 161 · Days 156 · empty 14 |
| Rows carrying the pregnancy/smoking factor | 3 |
| Band-type marker | empty 797 · `0` 345 · `1` 10 · `2` 0 · `3` 0 |

---

## 5. The archive-integrity discrepancy, resolved

**The claim under examination.** The previously delivered archive was reported with SHA-256
`045d8f59fe41bf1c16d3a197abd42e8851768e1808be9f544aad58d2e293ba15`. The archive actually delivered
hashes to
`79f717f643e757896b2eaab7b64e73f6cf2de7c31e5dc1c9d011996cf7ccd354`.

**What the two hashes are.** They are **two different archives**. The first hash was taken from the
**first build** of the archive. That build was then replaced — the knowledge-base indexes had to be
regenerated after the drift guard was repaired, and the archive was rebuilt to carry them. The
rebuilt archive was verified by extraction, by build and by test, and its hash was computed; the
figure quoted in the final report was the earlier one.

**This was a reporting error, not a delivery corruption.** The file that was delivered was intact.
The hash the owner quotes matches the delivered file exactly.

**How the identity was verified.** The delivered archive was extracted and compared file by file
against the working repository: **1,164 files**, with exactly **one** difference — the assessment
folder, which the archive carries and the repository does not. The archive carries **no git history**;
the repository state at the time was branch `main` at commit
`c61ed014ea07bf4394361dd1d0e34f0142aa3a4b`. The absence of the git history in the archive is a
property of the deliverable, not a discrepancy in it.

**The archive that replaced it.** This phase rebuilt the archive from the current tree, which
includes the changes of this phase and the verification documents. Its hash is reported in the
implementation summary and in the final handoff. The two archives are **not** identical, and are not
claimed to be: the second contains the work of this phase.

---

## 6. What this record does not do

- It does not assert that the two supplied archives agree with each other on anything they do not
  both carry.
- It does not claim that the reference application was executed. It was not.
- It does not carry any archive file name, external folder or external filesystem path into the
  product documentation.
- It does not present any count that was not measured from a payload, or measured and then corrected.
