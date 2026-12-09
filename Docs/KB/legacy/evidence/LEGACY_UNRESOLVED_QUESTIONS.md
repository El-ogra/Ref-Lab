# الأسئلة غير المحسومة في النظام المرجعي

## Legacy Unresolved Questions

**المصدر:** أرشيف التحليل المُسلَّم — ملف `unified-unresolved-questions.csv`.
**الإصدار المرجعي:** 1.605.
**الغرض:** سجل صريح بالأسئلة التي لم يحسمها التحليل. **لا يُفترض أن أياً منها قد حُسم في
RefLab**، وأن تسجيلها هنا ليس دعوة لإعادة فتحها — بل تذكير بحدود المعرفة.

| المعرّف | الحالة | السؤال |
|---|---|---|
| UNR-001 | RESOLVED | Which executable copy is authoritative? |
| UNR-015 | NO — ANSWERED | Did the Ghidra headless run produce any usable decompilation? |
| UNR-016 | NO — ANSWERED | Is a 1.2 GB -Xmx sufficient to analyse this binary in this container? |
| UNR-017 | ANSWERED | Why do B1 and B2 have no byte-identical overlap with each other? |
| UNR-008 | PARTIALLY RESOLVED | Which of the 1,370 embedded SELECT statements are executed against which backend? |
| UNR-010 | PARTIALLY RESOLVED | What is the compiled code path of the report renderer? |
| UNR-013 | PARTIALLY RESOLVED | Does the analysis of the 76 MB executable reach its decompiled code? |
| UNR-014 | PARTIALLY RESOLVED | How is the _S template variant selected? |
| UNR-002 | UNRESOLVED | What does each of the 17 grantN columns on the Patients table mean? |
| UNR-003 | UNRESOLVED | What are the seven IDPassword* values and what do they unlock? |
| UNR-004 | UNRESOLVED | What are the two 32-character uppercase literals (9OYOJAUGJ6LHS8NHT5IPI00YHC52WY7DT6HK, 13ADE9E2Z0VXJAJJ1D230PP5TRHZ1IB8ZEXF)? |
| UNR-005 | UNRESOLVED | Is the password stored in accuntpw hashed before it is written? |
| UNR-009 | UNRESOLVED | What are the 25 external components declared in the VB6 header? |
| UNR-006 | NO | Is the B1 target archive available anywhere? |
| UNR-007 | NO | Was B2 independently investigated in this project? |
| UNR-011 | NO | Does Data/REPORT.ini exist anywhere? |
| UNR-012 | NO | What is unrar.dll for? |

## الإجابات

### UNR-001 — RESOLVED

**السؤال:** Which executable copy is authoritative?

**الجواب:** The newly supplied copy. Its SHA-256 c54ce6c8c98a679efc5ab485bc4b313b452026d6a40f9bda36eca7ea18df93c0 is byte-identical to the digest B1 recorded for RL_CD2019Access/System/real lab system.exe, so there is no discrepancy to resolve and exactly one content.

### UNR-015 — NO — ANSWERED

**السؤال:** Did the Ghidra headless run produce any usable decompilation?

**الجواب:** No. The second attempt (corrected GHIDRA_HEADLESS_MAXMEM=1200M) was kernel-OOM-killed with SIGKILL (exit 137) during auto-analysis. The saved Ghidra project is 23 KB of metadata with no committed function data, and the post-script never ran. UNR-008 and UNR-010 therefore remain open.

### UNR-016 — NO — ANSWERED

**السؤال:** Is a 1.2 GB -Xmx sufficient to analyse this binary in this container?

**الجواب:** No. RSS reached 1.54 GB because JVM metaspace, native memory and the Ghidra analysis structures sit outside -Xmx. On 3,072 MiB with no swap the process was killed. A workable run needs swap, a larger memory limit, or a different analyser configuration.

### UNR-017 — ANSWERED

**السؤال:** Why do B1 and B2 have no byte-identical overlap with each other?

**الجواب:** None is expected. B1 is the application portion (the executable, the Access/Jet mirror, the INI templates) and B2 is the platform payload (ActiveX controls, type libraries, runtime DLLs). The one shared file across the whole project is the primary executable, which B1 recorded and this stage re-obtained byte-identically.

### UNR-008 — PARTIALLY RESOLVED

**السؤال:** Which of the 1,370 embedded SELECT statements are executed against which backend?

**الجواب:** The statements were extracted and their target tables enumerated (patienttest 138, normalrange 78, patientinfo 65, comments 28, testtable 26, insulin 23, Gehats 22 and so on). Mapping each statement to the object that issues it requires decompilation, which was not completed.

### UNR-010 — PARTIALLY RESOLVED

**السؤال:** What is the compiled code path of the report renderer?

**الجواب:** The static architecture is established: Report* and Result* objects per discipline, the B3 INI layout templates and the B2 MSDBRPTR.DLL engine. The exact call chain was not decompiled.

### UNR-013 — PARTIALLY RESOLVED

**السؤال:** Does the analysis of the 76 MB executable reach its decompiled code?

**الجواب:** The VB6 project structures, the complete object register, the import surface, the resources and the full string corpus were recovered statically without decompilation. Ghidra headless analysis was attempted under a 1.2 GB heap cap; see the coverage report for its outcome.

### UNR-014 — PARTIALLY RESOLVED

**السؤال:** How is the _S template variant selected?

**الجواب:** The manual (B4) states the report-settings changes apply only on the machine where they were made, and the executable carries a 20-method reportsetup object. The selection rule itself was not recovered.

### UNR-002 — UNRESOLVED

**السؤال:** What does each of the 17 grantN columns on the Patients table mean?

**الجواب:** The column names and their Bit/YESNO type are established. Their meaning is not: the strings are pooled by the compiler, so adjacency proves nothing. The association with pricing is suggested by the presence of `discount`, `discount100` and `Discount=` literals in the same binary, but that is an inference, not a determination.

### UNR-003 — UNRESOLVED

**السؤال:** What are the seven IDPassword* values and what do they unlock?

**الجواب:** The identifiers and the "Digits only" prompt are established. The mapping of each identifier to a report section, and whether the check is server-side, were not determined statically.

### UNR-004 — UNRESOLVED

**السؤال:** What are the two 32-character uppercase literals (9OYOJAUGJ6LHS8NHT5IPI00YHC52WY7DT6HK, 13ADE9E2Z0VXJAJJ1D230PP5TRHZ1IB8ZEXF)?

**الجواب:** Not determined. They sit in the VB6 string-literal pool among sputum/TB report text and beside the connection-string fragments, but VB6 pools literals contiguously, so position carries no meaning. They are recorded so a future stage can test the hypothesis that they are obfuscated credentials.

### UNR-005 — UNRESOLVED

**السؤال:** Is the password stored in accuntpw hashed before it is written?

**الجواب:** The column is varchar(50) with no salt/hash column, and the login path SELECTs the row directly. That is consistent with cleartext storage but does not exclude an application-side hash.

### UNR-009 — UNRESOLVED

**السؤال:** What are the 25 external components declared in the VB6 header?

**الجواب:** The header records the count (25) and the table pointer, but the descriptor layout for that table was not established, so the component names were not recovered. The object table (212 entries) was recovered in full.

### UNR-006 — NO

**السؤال:** Is the B1 target archive available anywhere?

**الجواب:** No. The B1 analysis package is present in context/B1, and its file-inventory.csv records the SHA-256 of every file it contained - including the primary executable - but the 28,314,816-byte B1 target archive itself is not in the workspace or the attachment directories. The executable was recovered from the newly supplied copy, and its identity was confirmed against B1's recorded digest.

### UNR-007 — NO

**السؤال:** Was B2 independently investigated in this project?

**الجواب:** No. B2 materials are present in context/B2 as an analysis package supplied through the handover archive, and they were read and used as evidence. B2 was not independently re-investigated, and its findings were not re-derived. Every B2 statement in this package is cited as inherited, never as independently verified.

### UNR-011 — NO

**السؤال:** Does Data/REPORT.ini exist anywhere?

**الجواب:** Absent from B1, B2, B3 and B4. Still open (B3 DEP-B3-U01, B4 DEP-B4-U01).

### UNR-012 — NO

**السؤال:** What is unrar.dll for?

**الجواب:** Still unexplained. B2 recorded it as an orphaned 2003-era third-party library and no later batch has shed light on it.

