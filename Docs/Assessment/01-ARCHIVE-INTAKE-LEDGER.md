> **⚠ PARTLY SUPERSEDED — see revision-01/**
> This ledger stands. The intake record, the hashes, the four knowledge generations, the redaction finding and the non-actions taken are unchanged by the revision.
>
> The unmodified original text of this document follows below.

# 12 — Archive Intake Ledger

**Mission:** RefLab reference-system understanding, knowledge completion and roadmap
**Status:** `[Verified]` — records what was physically received, hashed, extracted and read.
**Prepared:** 2026-12-07

---

## 1. Intake summary

The owner confirmed in writing that the attached set is the complete and final batch. The Stage A intake
lock in the handoff was therefore lifted only after that explicit confirmation, and only then was any
archive content extracted or interpreted.

| # | Received item | Bytes | SHA-256 (full) | Receipt |
|---|---|---:|---|---|
| 1 | AGENT_NEW_PROMPT.md (master mission brief) | 31,137 | 610e932d1f4f713d40deb912c8a7ed7e903698a0924c05524c1bf432f011b431 | Read in full |
| 2 | AGENT_HANDOFF.md (project handoff) | 32,371 | ed6b3e9254dc630af4485c887b903bbd7745ddfb29089ebc208c89341bfb5a45 | Read in full |
| 3 | Batch_1_merged_20261206_021921.zip | 100,675,777 | b6d36e8bc07e5e3af49729b2440765f7839aa340050cfadfa654044095f25f12 | Extracted (excluding the chunked raw-reference cache) and read |
| 4 | RefLab_Reference_System_Documentation.zip | 367,413 | 3a042cd9023baa6181cbc92ee21d5eb263366b4e4e80c50d31c39bc930bd4027 | Extracted in full and read |

No further input was requested from the owner. No repository source file or repository Markdown file was
requested from the owner; all such material was read directly from the GitHub repository.

## 2. Stage A compliance statement

| Requirement | Compliance |
|---|---|
| Inventory without extracting before confirmation | Done — filenames, sizes and hashes recorded first |
| Do not decide the final batch from filenames, timestamps or counts | Done — the owner's explicit confirmation was the trigger |
| Do not extract, inspect, interpret or analyse archive contents under the lock | Done — no extraction occurred before confirmation |
| Record filename, size and receipt status per archive | Done — section 1 |
| Calculate archive SHA-256 | Done — section 1 |
| Do not modify original archives or extracted files | Done — all archives opened read-only; nothing written back |

## 3. Extraction inventory — documentation package (20 files)

Extracted to a working area outside the repository. Every file was read. Hashes are the first 16 hex
characters of the full SHA-256, with the exact byte size.

| File | Bytes | SHA-256 (16) | Content role |
|---|---:|---|---|
| README.md | 3,943 | 7ab93215e3ce996d | Package index, reading order, conventions |
| SYSTEM_OVERVIEW.md | 5,237 | 22ce9a71beba33f5 | Identity, scale, components, five evidence channels |
| SYSTEM_ARCHITECTURE.md | 4,745 | 6666b8a0230c2475 | Component diagram, dependency direction, two data engines |
| SYSTEM_DATA_FLOW.md | 3,883 | 89bac7150335088e | Six end-to-end flows: reception, result entry, reporting, identifier, billing, backup |
| DATABASE_DOCUMENTATION.md | 15,243 | 524984f3aa5a4233 | Five stores, schema coverage, constraints, 104-table catalogue |
| DATA_DICTIONARY.csv | 2,127,132 | 398db4eff74c7e73 | 5,026 rows — one row per column |
| DATABASE_RELATIONSHIPS.csv | 27,365 | 630475c731430128 | 197 rows — indexes, uniqueness, cardinality, constraint-capture status |
| DATA_WRITE_PATH.md | 5,078 | 02b947489fcb266e | What is proven about writes, and where the gap sits |
| FUNCTION_CATALOG.csv | 2,202,399 | 0327a8bf9e0cb4d9 | 8,021 functions with evidence basis, SQL and layout bindings |
| FUNCTION_SQL_TABLE_MAP.csv | 540,053 | a94321a8b7b50452 | 2,199 attributed SQL statements with tables and engine |
| SPECIALIZATION_ENGINES.csv | 358,018 | 51951bd186d0da59 | 943 engine rows over 220 table-set signatures |
| SPECIALIZATION_ENGINES.md | 10,261 | 9271e80a9d3a412e | Engine map with per-claim confidence |
| S_ENGINE_PAIRS.csv | 103,527 | 8c9e34205da3e814 | 36 short-variant twin pairs, 327 same-layout clones |
| S_ENGINE_ANALYSIS.md | 11,328 | 0ce8f5fa29a0f005 | Short-variant pattern, similarity, difference, relationship diagram |
| REPORTS_AND_INI.md | 12,634 | 3437f218bad683bb | 126 report layouts, printing, PDF roots, other configuration |
| UI_AND_COMPONENTS.md | 5,919 | 822a5bbcb0d9b3c8 | Form members, control families, reconstructed result-entry screen |
| DEPENDENCIES_AND_INTEGRATIONS.md | 5,549 | f08d1072b58b88f8 | Runtime surface, engines, child executables, external services |
| EVIDENCE_AND_CONFIDENCE.md | 4,699 | 2383674b4add900e | Confidence scale, cross-validated conclusions, contradictions, limits |
| OPEN_QUESTIONS.md | 6,226 | 76232c28043ba449 | 21 open questions with the exact evidence that would close each |
| diagrams.mmd | 6,435 | af1a5e2ce19e3821 | Editable mermaid source for every diagram |

## 4. Extraction inventory — consolidated analysis archive

1,078 files were extracted. The chunked raw-reference cache (560 MB of chunked binary slices) was excluded
because it carries no textual knowledge. Aggregate hash of the extracted set:
0eb5ccc1454cc15e1ba77d2a125b2a42848dbb8e0599648f5adb07db5dc6e41d.

The archive is not a single product. It contains **four distinct knowledge generations** that must not be
conflated:

| Generation | Location | Nature | Role in this mission |
|---|---|---|---|
| G1 — consolidated binary-analysis exports | symbols.tsv, functions_full.tsv, data_xrefs.tsv, bookmarks.tsv, decompile_index.tsv, externals.tsv, datatypes.tsv, sql/ | Analysis outputs of the legacy executable | Read as evidence, not re-derived. Used to resolve catalogue and report questions |
| G2 — legacy schema and row payloads | reflabv2/mdb/exports/tables/*.json, exports_full/tables/*.json, export_ledger.csv, pseudonym_map.txt | The actual live Access stores, exported row by row | **Primary source of truth for counts.** Used to resolve the 48 / 38 / 96 and 852-vs-1152 conflicts |
| G3 — the earlier assembled functional specification | reflabv2/audit/zipx/00 through 11 | A 12-document specification of the same system with its own provenance markers | Cross-check source. Its own reconciliation section resolves one numeric conflict outright |
| G4 — acquisition tooling and ledgers | the Python helpers, _manifest/, ACQUISITION-LEDGER, MDB_STRUCTURE_REPORT.md | The scripts and ledgers used to produce G1 to G3 | Read for provenance only; **not executed** |

Top-level artefact hashes (first 16 hex): EXPORT_REPORT.md d587347ba0e4733b · program_info.tsv e8c93d0ba6b271ba
· functions_full.tsv 712dff5e1a8c5454 · symbols.tsv 8fa3b0553b117562 · data_xrefs.tsv 4538da3d5ad3d897
· bookmarks.tsv d48a1b134a5cff75 · decompile_index.tsv 00d97e1d0d92bf9c · externals.tsv f3b6e160b9462ee8
· datatypes.tsv ca09af4ae7e60aa9.

## 5. Redaction and confidentiality handling

Every row payload in the G2 exports carries its own redaction_policy field. The observed policy is:

> v3: credentials by column name (redacted); telephones by column name (masked); patient identifiers by
> value shape (exactly 13 digits, any column) (pseudonymised)

This resolves documentation-package open question **Q12** — `[Resolved from Available Materials]`. The
exported row payloads are **genuinely pseudonymised, not raw**. No patient-identifying content was
reproduced in any deliverable, and no patient data was copied into the repository.

## 6. Duplicate and relationship findings within the archives

| Finding | Evidence | Consequence |
|---|---|---|
| Two row-export sets exist for the same stores (exports/ and exports_full/) | File sizes differ for the same table — normalrange 552,036 B versus 574,775 B | The full set carries the larger payloads. Counts in these deliverables were taken from the JSON records_exported field rather than from file size, so the discrepancy affects no count |
| The G3 specification set contains a reconciliation section that explicitly annotates an earlier figure as contradicted by the live store | G3 index, section 8a.2 | Used to settle the normalrange 852-versus-1152 conflict rather than choosing a value by recency |
| The repository itself already carries a legacy-evidence corpus with its own Docs/KB/legacy/ tree | Repository inspection | The legacy knowledge is **already present in the project**. The gap is not that the knowledge is missing — it is that the knowledge is not reconciled with the code and the product constraints |

## 7. Actions deliberately not taken

| Action | Reason |
|---|---|
| Re-running any analysis, decompilation, disassembly or binary inspection | Explicitly outside mission scope |
| Executing any archived script, tool or legacy executable | Explicitly prohibited |
| Re-extracting the database stores from the binary | Prohibited; the exported payloads are sufficient |
| Modifying, moving or deleting any supplied file | File-safety rule |
| Copying supplied material into the repository | Prohibited by the handoff file-safety rule |
