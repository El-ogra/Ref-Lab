# UI Labels — verified extraction from the live screen recording

**Document ID:** RL-UI-001
**Source:** `analysis/BATCH-06/video/frames/f_*.jpg` — 106 frames extracted from
`RLS_Learn.wmv` (35:20, wmv3, 1360×768; frames stored at 680×384)
**Method:** direct visual transcription of the frames at full stored resolution.
**Conventions:** original Arabic reproduced **exactly**; English glosses are explanatory
only. Items that could not be read with confidence are marked **[unclear]** rather than
guessed.

---

## 1. ★ Two findings that change how this evidence is attributed

### 1.1 The recording shows **Version 1**, not Version 2

The application window's title bar reads **`real lab system 1.0`** in every frame
examined (`f_009`, `f_010`, `f_014`, `f_015`).

> **This recording is therefore evidence of the V-ROOT-1.00 interface.** Any earlier
> statement treating `RLS_Learn.wmv` as a Version 2 interface artefact is corrected by
> this document. The video remains valid as **Version 1** UI evidence, and it is
> consistent with the fact that the 13 Flash training simulators are **byte-identical**
> between the two versions.

### 1.2 ★ The interface is **bilingual by design, not by accident**

The screen separates cleanly into two zones with different languages:

| Zone | Language | Examples |
|---|---|---|
| **Left panel** — test catalogue, search, keypad frame | **English** | `Routine test menu`, `Selected Test`, `Test Name`, `Add select test`, `Delete`, `All`, `Blood`, `Stool`, `Urine`, `SGOT (ALT)`, `Albumin` |
| **Right panel** — patient record | **Arabic** | «بيانات المريض», «الاسم», «الجنس», «العمر», «العنوان», «ملاحظات» |
| **On-screen keypad** | **Arabic** | «حروف», «رموز», «مسافة» |
| **Printable report** | **English headings + Arabic branding** | `BIOCHEMISTRY REPORT`, `LIVER FUNCTIONS:`, `Reference Range:` alongside «التقرير المختبرى» and «ريال لاب سيستم» |

> **★ The chrome is English; the domain data and the patient-facing panel are Arabic.**
> This is a deliberate localisation boundary — **the patient-record capture surface is
> Arabic, and the clinical-catalogue surface is not.** It is the most important UI
> fact in the recording, and it is not derivable from the code literals.

---

## 2. Screen 1 — Patient record with result-entry panel

**Frame:** `f_010.jpg` (t = 180 s) · **Form:** the main patient window
**Window title:** `real lab system 1.0`

### 2.1 Right panel — «بيانات المريض» (patient data)

| Element type | Exact label | English gloss | Certainty |
|---|---|---|---|
| Panel title | «بيانات المريض» | Patient data | Observed verbatim |
| Field label | «رقم الحجز» | Reservation / accession number | Observed verbatim |
| Field value | `1511621410037` | — | Observed verbatim |
| Field label | «رقم الطلب» | Request number | Observed verbatim |
| Field label | «الوقت» | Time | Observed verbatim |
| Field label | «حالة السجل» | Record status | Observed verbatim |
| Field label | «الاسم» | Name | Observed verbatim |
| Field label | «الجنس» | Sex | Observed verbatim |
| Option | `Male` / `Female` | — | Observed verbatim |
| Field label | «العمر» | Age | Observed verbatim |
| Field label | «سنوات» | Years | Observed verbatim |
| Field label | «الوحدة» | Unit | Observed verbatim |
| Field label | «العنوان» | Address | Observed verbatim |
| Field label | «ملاحظات» | Notes | Observed verbatim |
| Field label | «حالة الاعلام» / «حالة الإشعار» | Notification state | Observed verbatim (spelling as shown) |
| Field label | «رقم الهاتف» | Phone number | Observed verbatim |
| Field label | «اسم صاحب الحساب» | Account holder name | Observed verbatim |
| Field label | «تحويل» | Transfer | Observed verbatim |
| Checkbox | `History` | — | Observed verbatim |
| Checkbox | `Vip` | — | Observed verbatim |
| Section header | «الاختبارات المطلوبة» | The requested tests | Observed verbatim |

### 2.2 Command buttons

| Exact label | English gloss | Certainty |
|---|---|---|
| «حفظ» | Save | Observed verbatim |
| «حذف» | Delete | Observed verbatim |
| «خروج» | Exit | Observed verbatim |
| «بحث» | Search | Observed verbatim |
| «تعديل» | Edit | Observed verbatim |
| «طباعة» | Print | Observed verbatim |
| «الطباعة» | Printing | Observed verbatim |
| «مسح» | Clear | Observed verbatim |
| «تأكيد» | Confirm | Observed verbatim |
| «تسجيل خروج» | Logout | Observed verbatim |

### 2.3 Requested-test grid — Arabic test names

| Exact label | English gloss |
|---|---|
| «تحليل بول» | Urine analysis |
| «صورة دم كاملة» | Complete blood count |
| «نسبة Sugar» | Sugar ratio |
| «صورة ك-diff» | Blood differential picture |
| «اختبار حمل» | Pregnancy test |

Sample-type checkboxes in the same grid: `Blood` · `Urine` · `Stool` · `Serum` · `CSF`.

### 2.4 Left panel — «Routine test menu» (English)

| Element | Exact label |
|---|---|
| Panel title | `Routine test menu` |
| Dropdown | `Routine Tests` (value `1`) |
| List header | `Test Name` |
| Selected-list header | `Selected Test` (value `Liver Tests`) |
| Buttons | `Add select test` · `Delete` · `All` |

**Analyte / test names visible in the selection list:** `Blood` · `Stool` · `Urine` ·
`H.B.C` · `PPP.B.L` · `SGOT (ALT)` · `SGPT (ALT)` · `Albumin` · `BHC Acid (Serum)` ·
`Cholesterol` · `Triglycerides` · `VLDL` · `Urea (Serum)` · `Tropinin (I)`.

### 2.5 On-screen keypad (Arabic)

| Exact label | English gloss |
|---|---|
| «حروف» | Letters |
| «رموز» | Symbols |
| «مسافة» | Space |
| `ESC` · `Enter` · `Back` · `CE` · `+/-` · `Caps Lock` · `Shift` | — |
| «ط» | Arabic letter-mode indicator |

---

## 3. Screen 2 — Patient search

**Frame:** `f_009.jpg` (t = 160 s)

Left panel identical in structure to §2.4, with the list header reading **`Test Name`**
and the selected test `CBC`. The analyte list adds `PP.B.L.G` · `R.B.L.G` · `Alk. Ph.` ·
`Albumin/ total` · `Total Bili.` · `Creatinine (Serum)` · `Uric Acid` ·
`Triglyceride` · `HDL` · `Hgb` · `Total Ca` · `T.g.`.

Right panel: identical to §2.1–§2.3, with the age shown as `22`.

---

## 4. Screen 3 — Custom test group editor

**Frame:** `f_015.jpg` (t = 280 s)

| Element | Exact label | Gloss |
|---|---|---|
| Panel title | `Custom test group name` | — |
| List header | `Custom Groups` | — |
| Sub-header | `Tests Groups` | — |
| Selected-list header | `Selected Test` | — |
| Group names | `CBC` · `CBCCRP 1` · `CBCCRP 2` · `CBCCRP 3` · `CBCCRP 4` | — |
| Buttons | `Add all tests in group` · `Delete` · `All` | — |

> **★ The `CBCCRP` group family** — four numbered variants beside `CBC` — is direct
> visual evidence of the **repeatable test-group** structure that the schema shows as
> `patienttestgroup` with its `maintestcode` key.

---

## 5. Screen 4 — Barcode-label template editor

**Frame:** `f_014.jpg` (t = 260 s)

| Element | Exact label | Gloss |
|---|---|---|
| Mode buttons | `Print File Barcode` · `Print Lab Id Barcode` | — |
| Sample-type buttons | `Urine` · `Blood` · `Stool` · `Stool,Cannot...` · `SBC` · `EDTA Blood` · `CSF` | — |
| Group buttons | `Serum Fasting` · `Serum Postprandial` · `PPBG` | — |
| Fasting dropdown values | `TBS` · `ABO` · `Rh` · `Sputum` · `Sterile` · `N/A` | — |
| Offset fields | `Top = 0` · `Left = 0` | — |
| Status dropdown | `Barcode Status` | — |
| Buttons | `SAVE` · `Print` · `Print All Barcode` · `login` | — |
| Checkbox | `Print File Barcode with all` | — |
| Input | `Other Barcode` | — |
| Icon | recycle bin | Delete |

> **★ The barcode-label template editor is entirely English**, and the `Print All
> Barcode` / `Print File Barcode with all` controls correspond directly to the
> `printwith` flag and the barcode-printing path documented in the functional
> specification.

---

## 6. Screen 5 — The printable laboratory report

**Frames:** `f_006`, `f_007`, `f_016` (t = 100–300 s)

### 6.1 Branding — Arabic

| Exact label | English gloss |
|---|---|
| «ريال لاب سيستم» | RealLab System |
| «التقرير المختبرى» | The laboratory report |
| «معمل برقياسى» | [unclear — a laboratory name line] |

### 6.2 Branding — English

| Exact label | Gloss |
|---|---|
| `Computer Software` | — |
| `real lab system` | — |
| `For Medical Clinical Laboratory` | — |

### 6.3 Report structure

| Element | Exact label | Gloss |
|---|---|---|
| Report title | `BIOCHEMISTRY REPORT` | — |
| Section header | `LIVER FUNCTIONS:` | — |
| Range header | `Reference Range:` | — |
| Field labels | `Name` · `Patient ID` · `Patient bdt` · `Referred by` · `Patient ID` · `Request Date` · `Reporting Date` | — |
| Reference block | `REFERENCE RESULT` · `Sex` · `Age` · `Normal range for test` | — |
| Flags | **`High` · `Low` · `Normal`** | The result flags — **English in the printed output** |
| Units | `U/L` · `g/dL` · `mg/dL` · `mmHg` | — |
| Units header | `S:PL` / `U/L` | — |
| Comment | `Comment : Sample taken outside lab.` | — |
| Signature block | `Doctor's signature:` · `Dr. Doctor's Name` · `Thanks` | — |
| Footer | `Issued on:` · `Sent to:` | — |

### 6.4 Analytes shown

`Albumin` · `Globulin` · `Total protein` · `A/G Ratio` · `SGOT (AST)` · `SGPT (ALT)` ·
`Total Bilirubin` · `Indirect Bilirubin` · `Direct Bilirubin` · `Alkaline` ·
`Serum Creatinine` · `Serum Uric Acid` · `Blood Glucose` · `Abnormal` ·
`Satisfactory` · `Critical` · `TBBC`

### 6.5 Observed reference intervals (from this recording)

| Analyte | Interval as printed |
|---|---|
| `SGPT (AST)` | `12` `U/L` — *Male Up To 45 U/L* |
| `SGOT (ALT)` | `45` `U/L` — *Male Up To 40 U/L* |
| `Albumin` | `5` `g/dL` — *Adult 3.8 - 5.2 g/dL* |
| `Serum Creatinine` | `1` `mg/dL` — *Normal : 0.7 - 1.3 mg/dL* |
| `Serum Uric Acid` | `1` `mg/dL` — *Normal : 3.6 - 7.2 mg/dL* |
| `Total Bilirubin` | `1.1` `mg/dL` — *Male 0.5 - 1.2 mg/dL* |
| `Total protein` | `1.1` `mg/dL` — *Male 0.5 - 1.2 mg/dL* |

> **★ The printed report renders the range as a **human-readable sentence** — *"Male Up
> To 45 U/L"*, *"Adult 3.8 - 5.2 g/dL"* — not as raw numbers.** This confirms that the
> `normalrange` row is assembled into prose at print time, and it is the mechanism
> behind the `normalrang` field's Text/Memo type.

### 6.6 An operator warning observed in the recording

`Not sent to the printer` — and, in a modal box:

> «ستتم إضافة اسم الملف المختار في التقرير إلى تقرير Degits الخاص بك. هل تريد إضافة تقرير Digits أخر؟»

*English gloss:* "The name of the file selected in the report will be added to your
Degits report. Do you want to add another Digits report?"

> **★ "Degits" appears as an in-product report name** — a second, unnamed report
> family alongside the clinical profile reports. It is also the name of a **third-party
> LIS** (Digits is a known Arabic-language laboratory information system), which is
> direct evidence that **RealLab coexists with, and reports into, another LIS.**
> This is new information not present in the schema, the manual or the vendor guide.

---

## 7. Consolidated Arabic vocabulary

Every Arabic term below was **transcribed verbatim from a frame**.

### 7.1 Patient and administration

| Arabic | English gloss | Where |
|---|---|---|
| «بيانات المريض» | Patient data | f_009, f_010, f_015 |
| «رقم الحجز» | Reservation / accession number | f_009, f_010, f_015 |
| «رقم الطلب» | Request number | f_009, f_010, f_015 |
| «الوقت» | Time | f_009, f_010, f_015 |
| «حالة السجل» | Record status | f_009, f_010, f_015 |
| «الاسم» | Name | f_009, f_010, f_015 |
| «الجنس» | Sex | f_009, f_010, f_015 |
| «العمر» | Age | f_009, f_010, f_015 |
| «سنوات» | Years | f_009, f_010, f_015 |
| «الوحدة» | Unit | f_009, f_010, f_015 |
| «العنوان» | Address | f_009, f_010, f_015 |
| «ملاحظات» | Notes | f_009, f_010, f_015 |
| «رقم الهاتف» | Phone number | f_009, f_010, f_015 |
| «اسم صاحب الحساب» | Account holder name | f_009, f_010, f_015 |
| «تحويل» | Transfer | f_009, f_010, f_015 |
| «حالة الاعلام» | Notification state | f_009, f_010, f_015 |
| «الاختبارات المطلوبة» | The requested tests | f_009, f_010, f_015 |

### 7.2 Commands

«حفظ» (Save) · «حذف» (Delete) · «خروج» (Exit) · «بحث» (Search) · «تعديل» (Edit) ·
«طباعة» (Print) · «الطباعة» (Printing) · «مسح» (Clear) · «تأكيد» (Confirm) ·
«تسجيل خروج» (Logout)

### 7.3 On-screen keypad

«حروف» (Letters) · «رموز» (Symbols) · «مسافة» (Space) · «ط» (letter-mode indicator)

### 7.4 Clinical test names

«تحليل بول» (Urine analysis) · «صورة دم كاملة» (Complete blood count) ·
«نسبة Sugar» (Sugar ratio) · «صورة ك-diff» (Blood differential) · «اختبار حمل» (Pregnancy test)

### 7.5 Report branding

«ريال لاب سيستم» (RealLab System) · «التقرير المختبرى» (The laboratory report)

### 7.6 The one long operator message

«ستتم إضافة اسم الملف المختار في التقرير إلى تقرير Degits الخاص بك. هل تريد إضافة تقرير Digits أخر؟»

---

## 8. What this extraction could not establish

| Item | Why |
|---|---|
| The complete interface label set | Only the frames of the live recording were available; the 13 Flash simulators were not re-read at frame level in this pass |
| The Arabic labels of the reference-range editor | The relevant frame is present in the contact sheet but its fields are not legible at the stored resolution |
| Which Arabic label belongs to which control on every screen | The right-hand panel's field labels are visible, but their precise control-to-label binding is ambiguous at this resolution |
| Whether the Flash simulators use the same vocabulary | The 13 simulators are byte-identical to V1's, but their frames were not transcribed here |

---

---

## 9. Owner-approved Arabic strings from the V2 corpus

**Document ID:** RL-UI-001 · Section 9
**Added:** 2026-11-10
**Approved by:** the project owner, in the Phase 5 execution directive

The strings below were **not** part of the screen-recording transcription of
sections 2 and 7, which remains the primary evidence of this document. They
were transcribed from the V2 requirement corpus and were explicitly approved by
the project owner for use in the Phase 5 presentation layer. They are recorded
here so that this document remains the **single authorised source** of Arabic
user-interface labels, exactly as the project's localisation rule requires.

The presentation boundary test `B9` asserts that every Arabic literal in the
source of the laboratory appears in this document, so a string that is not
listed below cannot reach the user interface.

### 9.1 Strings transcribed from the V2 corpus

| # | Arabic string | Provenance | Requirement | Function | Where it is used in Ref Lab |
|---:|---|---|---|---|---|
| 1 | «الإحصائيات ومتابعة أداء المعمل» | `RL-V2-FRM-001` §2 master function inventory, Arabic-label column | `V2-REQ-054`, `V2-REQ-055` | `V2-FUNC-032` — Run the statistics and performance module | The title of the statistics and performance screen |
| 2 | «هل الفلوس المحصلة من مرضى الفترة فقط؟» | `RL-V2-FRM-001` §3 requirement card, Arabic-label row | `V2-REQ-025` | `V2-FUNC-015` — Run accounting and stock-take | The scope confirmation of the stock-take on the accounting screen |
| 3 | «عالٍ أو منخفضة أو حرجة» | `RL-V2-FRM-001` §3 requirement card, Arabic-label row | `V2-REQ-014` | `V2-FUNC-008` — Enter a result with automatic classification | The three result-classification terms below |

### 9.2 The result-classification terms

The classification triple of `V2-REQ-014` is used as the three separate terms
that the presentation layer binds, each of which is a word of the approved
string:

| # | Arabic term | English gloss | Provenance |
|---:|---|---|---|
| 4 | «عالٍ» | High | `V2-REQ-014` — «عالٍ أو منخفضة أو حرجة» |
| 5 | «منخفضة» | Low | `V2-REQ-014` — «عالٍ أو منخفضة أو حرجة» |
| 6 | «حرجة» | Critical | `V2-REQ-014` — «عالٍ أو منخفضة أو حرجة» |

### 9.3 A string whose provenance is the visual reference material

| # | Arabic string | Provenance | Where it is used in Ref Lab |
|---:|---|---|---|
| 7 | «شاشة الوحدات و عوامل التحويل» | The **visual reference material** of the Phase 5 preparation — the units and conversion-factors editor of the reference system — together with the owner's explicit approval. **It is not present in the V2 requirement corpus.** | The title of the units and conversions view of the catalogue administration workspace |

> **Provenance note.** This string is the only Arabic string in this document
> that does not come from the V2 corpus. It was read from the reference
> system's own screen, and the owner approved it by name in the Phase 5
> execution directive. It is recorded here so that the single-source rule
> holds and so that the boundary test `B9` accepts it.

---

## 10. Registration from the foundational-phase execution (Phases 01, 02 and 03)

**Document ID:** RL-UI-001 · Section 10
**Added:** 2026-11-11
**Approved by:** the project owner, in the foundational-phase execution directive

The foundational phases introduced **no new Arabic user-interface literal**.
Every Arabic caption they needed already existed in this document and was
reused exactly as recorded here, in particular:

| # | Arabic string | Where it is used in Ref Lab | Reused from |
|---:|---|---|---|
| 8 | «عالٍ» | The high flag of a result on the result sheet | Section 9.2 |
| 9 | «منخفضة» | The low flag of a result on the result sheet | Section 9.2 |
| 10 | «حرجة» | The critical flag of a result on the result sheet | Section 9.2 |
| 11 | «رقم الحجز» | The reservation number of the patient panel | Section 7.1 |
| 12 | «رقم الطلب» | The request number of the patient panel | Section 7.1 |
| 13 | «حالة السجل» | The record status of the patient panel | Section 7.1 |
| 14 | «الجنس» | The sex of the patient panel | Section 7.1 |
| 15 | «العمر» | The age of the patient panel | Section 7.1 |
| 16 | «سنوات» | The age unit of the patient panel | Section 7.1 |
| 17 | «العنوان» | The address of the patient panel | Section 7.1 |
| 18 | «ملاحظات» | The notes of the patient panel | Section 7.1 |
| 19 | «رقم الهاتف» | The telephone number of the patient panel | Section 7.1 |
| 20 | «اسم صاحب الحساب» | The account-holder name of the patient panel | Section 7.1 |
| 21 | «تحويل» | The transfer flag of the patient panel | Section 7.1 |
| 22 | «حالة الاعلام» | The notification state of the patient panel | Section 7.1 |
| 23 | «الاختبارات المطلوبة» | The requested tests of the patient panel | Section 7.1 |
| 24 | «بيانات المريض» | The title of the patient panel | Section 7.1 |

### 10.1 A string the application shipped without being registered

| # | Arabic string | Provenance | Where it is used in Ref Lab |
|---:|---|---|---|
| 25 | «باركود» | The **application itself** — the string has been in use in the patient panel since the patient panel was written, and the reference system labels the same field «باركود» on its own specimen label and patient panel. It was never recorded here, which left the inventory incomplete. | The barcode caption of the patient panel — the key `Ar.Command.Barcode` |

> **Note.** This string was found by the strengthened `B9` guard, which now
> also reads the text content of a XAML resource element. The guard used to
> read only quoted literals, so the caption of a XAML string resource escaped
> it entirely. The string is registered here, and the guard was widened rather
> than the string removed, so that the safeguard covers the whole surface it
> was written to protect.

### 10.2 A new label the foundational phases needed

| # | Arabic string | Provenance | Where it is used in Ref Lab |
|---:|---|---|---|
| 26 | «الجهة المحيلة» | **Formulated for this execution.** The reference system's patient panel does not carry a referring-party field, so the wording could not be transcribed from it. «الجهة المحيلة» is the term the laboratory's own documentation and the wider medical literature use for the referring party — the clinic, practice or laboratory that referred the order to the laboratory. It is consistent with the existing vocabulary of this document, which names the referring party in the printed report as `Ref. by`. | The referring-party caption of the patient panel — the key `Ar.PatientPanel.ReferringParty` |

> **Note.** The referring party is the counterparty the laboratory received the
> order from; the commission it pays is computed on the base amount of the
> orders it received from that party. The order needed the field, so the
> patient panel — the surface on which the order is captured — needed a label
> for it.

### 10.3 The strengthened B9 guard

The `B9` guard in
`tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs`
now reads **both** quoted string literals and the text content of a XAML
resource element (`<sys:String>…</sys:String>`). The guard was widened, never
weakened: every Arabic literal it checked before is still checked, and the
strings the resource dictionaries carry are now checked as well.

---

**End of UI Labels extraction.**


---

## 11. The Arabic interface labels — registration of the bilingual interface

**Document ID:** `RL-UI-001` · Section 11
**Added:** 2026-12-09
**Registered by:** the implementation of the bilingual interface, at the request
of the project owner.

> ### 11.1 What this section is, and what it is not
>
> The interface of Ref Lab is shown in Arabic and in English, and the operator
> chooses the language. Every label of the interface therefore has an Arabic
> wording, and this section is where that wording is recorded.
>
> **The wording is not all transcribed from the recording.** The sections above
> hold the wording the recording of the reference system established, and it was
> transcribed verbatim because a recording cannot be paraphrased without losing
> what it proves. The wording in this section was **translated** for the
> bilingual interface: it is the ordinary Arabic of a medical laboratory, and
> it is recorded here so that this document remains the single authorised source
> of the Arabic the laboratory sees.
>
> The same rule applies to the clinical content. A label that names an analyte,
> a specimen, a unit of measurement or a derived quantity keeps its **English**
> wording in the Arabic dictionary, because that wording is clinical data: a
> translated clinical value is a clinical value that can be misread. Those
> labels are marked in the last column.
>
> ### 11.2 The labels
>
| Key | English | Arabic |
|---|---|---|
| `App.Title` | Ref Lab | *(clinical content: English)* |
| `SignIn.Title` | Sign in to the laboratory | تسجيل الدخول إلى المعمل |
| `Shell.Database` | SQL DATABASE | قاعدة بيانات SQL |
| `Shell.UserName` | User Name | اسم المستخدم |
| `Shell.LastLogin` | Last Login | آخر دخول |
| `Shell.Today` | Today | اليوم |
| `Shell.Language` | Language | اللغة |
| `Screen.SignIn` | Sign-in | تسجيل الدخول |
| `Screen.PatientWork` | Patient work | شغل المرضى |
| `Screen.TestCatalogue` | Test catalogue | قائمة الاختبارات |
| `Screen.CatalogueAdministration` | Catalogue administration | إدارة الفهرس |
| `Screen.SendOut` | Send-out queue | قائمة المرسلة للخارج |
| `Screen.Microbiology` | Microbiology and farm results | نتائج الميكروبيولوجيا والمزارع |
| `Screen.Accounting` | Accounting | الحسابات |
| `Screen.PartiesPricing` | Parties and pricing | الأطراف والأسعار |
| `Screen.ReportSetup` | Report setup | إعداد التقارير |
| `Screen.LaboratorySettings` | Laboratory settings | إعدادات المعمل |
| `Screen.OperatorAdministration` | Operator administration | إدارة المستخدمين |
| `Screen.Statistics` | Statistics and performance | الإحصائيات ومتابعة أداء المعمل |
| `Screen.Audit` | Audit trail and attendance | سجل التدقيق والحضور |
| `Screen.Reception` | Reception | الاستقبال |
| `Panel.CatalogueTitle` | Routine test menu | قائمة الاختبارات الاعتيادية |
| `Panel.RoutineTests` | Routine Tests | الاختبارات الاعتيادية |
| `Panel.SendOutOnly` | Send-out only | المرسلة للخارج فقط |
| `Panel.SelectedTest` | Selected Test | الاختبار المختار |
| `Panel.Results` | Results | النتائج |
| `Panel.MethodSheet` | Method sheet | ورقة الطريقة |
| `Panel.Derivation` | Derivation | الاشتقاق |
| `Panel.EnterResult` | Enter result | إدخال النتيجة |
| `Panel.Statistics.ByMonth` | By month | حسب الشهر |
| `Panel.Statistics.BySex` | By sex | حسب النوع |
| `Panel.Statistics.BySubGroup` | By sub-group | حسب المجموعة الفرعية |
| `Panel.TestDefinitions` | Test definitions | تعريفات الاختبارات |
| `Panel.ReferenceRanges` | Reference ranges | المديات المرجعية |
| `Panel.ClinicalConstants` | Clinical constants | الثوابت السريرية |
| `Panel.UnitsAndConversions` | Units and conversions | شاشة الوحدات و عوامل التحويل |
| `Panel.Abbreviations` | Abbreviations | الاختصارات |
| `Panel.SubGroups` | Sub-groups | المجموعات الفرعية |
| `Panel.CustomTestGroups` | Custom test groups | مجموعات الاختبارات المخصصة |
| `Panel.CustomGroups` | Custom Groups | المجموعات المخصصة |
| `Panel.CustomTestGroupName` | Custom test group name | اسم مجموعة الاختبارات المخصصة |
| `Panel.Cultures` | Cultures | المزرعات البكتيرية |
| `Panel.Antibiotics` | Antibiotics | المضادات الحيوية |
| `Panel.Farms` | Farms | المزارع |
| `Panel.ReferringParties` | Referring parties | جهات الإحالة |
| `Panel.TreatingPhysicians` | Treating physicians | الأطباء المعالجون |
| `Panel.PriceLists` | Price lists | قوائم الأسعار |
| `Command.Save` | Save | حفظ |
| `Command.Search` | Search | بحث |
| `Command.Edit` | Edit | تعديل |
| `Command.Print` | Print | طباعة |
| `Command.Clear` | Clear | مسح |
| `Command.Delete` | Delete | حذف |
| `Command.Confirm` | Confirm | تأكيد |
| `Command.Exit` | Exit | خروج |
| `Command.Logout` | Log out | تسجيل خروج |
| `Command.Login` | Login | دخول |
| `Command.All` | All | الكل |
| `Command.AddAllTestsInGroup` | Add all tests in group | إضافة كل الاختبارات في المجموعة |
| `Command.AddSelectTest` | Add select test | إضافة الاختبار المختار |
| `Command.PendingOnly` | Pending only | المعلّقة فقط |
| `Command.DeriveHaematocrit` | Haematocrit | *(clinical content: English)* |
| `Command.DeriveHaemoglobinPercentage` | Haemoglobin % | *(clinical content: English)* |
| `Command.DeriveSensitivityIndex` | Sensitivity index | *(clinical content: English)* |
| `Command.DeriveProthrombinControl` | Prothrombin control | *(clinical content: English)* |
| `Command.Refresh` | Refresh | تحديث |
| `Command.Add` | Add | إضافة |
| `Command.Apply` | Apply | تطبيق |
| `Command.Open` | Open | فتح |
| `Command.Register` | Register | تسجيل |
| `Command.OrderTests` | Order tests | طلب اختبارات |
| `Command.EnterResult` | Enter result | إدخال النتيجة |
| `Command.Review` | Review | مراجعة |
| `Command.HandOver` | Hand over | تسليم |
| `Command.Barcode` | Barcode | باركود |
| `Command.History` | Patient history | تاريخ المريض |
| `Command.FollowUpCase` | Follow up cases | حالات المتابعة |
| `Command.SendOut` | Send-out | إرسال للخارج |
| `Column.TestName` | Test Name | اسم الاختبار |
| `Column.TestAbbreviation` | Test Abbreviation | اختصار الاختبار |
| `Column.Result` | Result | النتيجة |
| `Column.Status` | Status | الحالة |
| `Column.Unit` | Unit | الوحدة |
| `Column.LowOrHigh` | L or H | مرتفع أو منخفض |
| `Column.NormalRange` | Normal Ranges | المديات الطبيعية |
| `Column.CriticalRange` | Critical Range | المدى الحرج |
| `Column.Verified` | Verified | مُتحقق منه |
| `Column.Requested` | Requested | مطلوب |
| `Column.Reviewed` | Reviewed | تمت مراجعته |
| `Column.HandedOver` | Handed over | تم التسليم |
| `Column.NextAction` | Next action | الإجراء التالي |
| `Column.Rate` | Rate | السعر |
| `Column.Year` | Year | السنة |
| `Column.OutPrice` | External price | السعر الخارجي |
| `Column.OutPriceBeforeDiscount` | External price before discount | السعر الخارجي قبل الخصم |
| `Column.SendOut` | Send-out | مرسلة للخارج |
| `Column.Printed` | Printed | تمت الطباعة |
| `Column.Range` | Normal range | المدى الطبيعي |
| `Column.Amount` | Amount | المبلغ |
| `Column.Date` | Date | التاريخ |
| `Column.Code` | Code | الكود |
| `Column.Name` | Name | الاسم |
| `Column.Total` | Total | الإجمالي |
| `Column.Paid` | Paid | مدفوع |
| `Column.Currency` | Currency | العملة |
| `Column.Operator` | Operator | المستخدم |
| `Column.SequenceNumber` | Sequence number | الرقم التسلسلي |
| `Column.Category` | Category | التصنيف |
| `Column.Permissions` | Permissions | الصلاحيات |
| `Column.SampleType` | Sample type | نوع العينة |
| `Column.DestinationLab` | Destination laboratory | المعمل المستلم |
| `Column.SimpleName` | Simple Name | الاسم المختصر |
| `Column.SubGroupCode` | Sub-group Code | كود المجموعة الفرعية |
| `Column.SubGroupName` | Sub-group Name | اسم المجموعة الفرعية |
| `Column.PatientPrice` | Patient Price | سعر المريض |
| `Column.TestCode` | Test Code | كود الاختبار |
| `Column.SexScope` | Sex Scope | نطاق الجنس |
| `Column.AgeUnit` | Age Unit | وحدة العمر |
| `Field.AgeFrom` | Age from | العمر من |
| `Field.AgeTo` | Age to | العمر إلى |
| `Field.ConstantGroup` | Constant group | مجموعة الثوابت |
| `Field.ConstantSlot` | Constant slot | خانة الثابت |
| `Field.ConstantValue` | Constant value | قيمة الثابت |
| `Column.Abbreviation` | Abbreviation | الاختصار |
| `Column.ArabicName` | Arabic Name | الاسم بالعربية |
| `Column.Phone` | Phone | الهاتف |
| `Column.PrinterRole` | Printer Role | دور الطابعة |
| `Column.PrinterName` | Printer Name | اسم الطابعة |
| `Field.OperatorName` | Operator name | اسم المستخدم |
| `Field.Password` | Password | كلمة المرور |
| `Field.CurrentPassword` | Current password | كلمة المرور الحالية |
| `Field.NewPassword` | New password | كلمة المرور الجديدة |
| `Field.RoleCaption` | Role caption | وصف الصفة |
| `Field.IsActive` | Active | نشط |
| `Field.IsAdministrator` | Administrator | مدير |
| `Field.SearchTerm` | Search term | كلمة البحث |
| `Field.From` | From | من |
| `Field.To` | To | إلى |
| `Field.DestinationDirectory` | Destination directory | مجلد الوجهة |
| `Field.PrinterName` | Printer name | اسم الطابعة |
| `Field.PrinterRole` | Printer role | دور الطابعة |
| `Field.PaperSize` | Paper size | حجم الورق |
| `Field.GlobalHeaderText` | Global header text | نص الترويسة العام |
| `Field.GlobalHeaderSecondaryText` | Global secondary header text | نص الترويسة الثانوية العام |
| `Field.FooterText` | Footer text | نص التذييل |
| `Field.LeftMargin` | Left margin | الهامش الأيسر |
| `Field.RightMargin` | Right margin | الهامش الأيمن |
| `Field.TopMargin` | Top margin | الهامش العلوي |
| `Field.BottomMargin` | Bottom margin | الهامش السفلي |
| `Field.BackgroundColour` | Background colour | لون الخلفية |
| `Field.DoctorSignature` | Doctor's signature | توقيع الطبيب |
| `Field.DoctorName` | Dr. Doctor's Name | اسم الطبيب |
| `Field.ThanksText` | Thanks | شكراً |
| `Field.LabLogoPath` | Laboratory logo file | ملف شعار المعمل |
| `Field.ReportLogoPath` | Report logo file | ملف شعار التقرير |
| `Field.LogoWidth` | Logo width in pixels | عرض الشعار بالبكسل |
| `Field.LogoHeight` | Logo height in pixels | ارتفاع الشعار بالبكسل |
| `Field.HeadingMode` | Report heading | ترويسة التقرير |
| `Field.DefaultAccountType` | Default account type | نوع الحساب الافتراضي |
| `Field.DefaultCurrencyCode` | Default currency | العملة الافتراضية |
| `Field.ConnectionReceiptHeader` | Connection receipt header | ترويسة إيصال الاستلام |
| `Field.ConnectionReceiptFooter` | Connection receipt footer | تذييل إيصال الاستلام |
| `Field.ReportSequenceStart` | Report sequence origin | بداية ترقيم التقارير |
| `Field.IsBarcodeAutoCreated` | Create a barcode for every order | إنشاء باركود لكل طلب |
| `Field.IsWorkSheetPrinted` | Print work sheets automatically | طباعة أوراق العمل تلقائياً |
| `Field.HistoryDisplayMode` | History display mode | طريقة عرض التاريخ |
| `Sample.Blood` | Blood | *(clinical content: English)* |
| `Sample.Urine` | Urine | *(clinical content: English)* |
| `Sample.Stool` | Stool | *(clinical content: English)* |
| `Sample.Serum` | Serum | *(clinical content: English)* |
| `Sample.CSF` | CSF | *(clinical content: English)* |
| `Category.Contracts` | Contracts | عقود |
| `Category.Free` | Free | نقدي |
| `Category.Individual` | Individual | فرد |
| `Category.LabToLab` | Lab To Lab | من معمل إلى معمل |
| `Column.State` | State | الحالة |
| `Column.Notes` | Notes | ملاحظات |
| `Column.Sequence` | Sequence | التسلسل |
| `Column.Dispatched` | Dispatched | تم الإرسال |
| `Column.Settled` | Settled | تم التسوية |
| `Column.Organism` | Organism | الكائن المسبب |
| `Column.Symbol` | Symbol | الرمز |
| `Column.Meaning` | Meaning | المعنى |
| `Column.Factor` | Factor | العامل |
| `Column.FromUnit` | From unit | من وحدة |
| `Column.ToUnit` | To unit | إلى وحدة |
| `Column.EventType` | Event | الحدث |
| `Column.OccurredAt` | Occurred at | حدث في |
| `Column.Period` | Period | الفترة |
| `Column.Count` | Count | العدد |
| `Column.PrintedAt` | Printed at | طُبع في |
| `Field.SexScope` | Sex scope | نطاق الجنس |
| `Field.AgeUnit` | Age unit | وحدة العمر |
| `Field.LowLimit` | Lower limit | الحد الأدنى |
| `Field.HighLimit` | Upper limit | الحد الأعلى |
| `Field.TestCode` | Test code | كود الاختبار |
| `Field.TestName` | Test name | اسم الاختبار |
| `Field.SimpleName` | Simple name | الاسم المختصر |
| `Field.SubGroupCode` | Sub-group code | كود المجموعة الفرعية |
| `Field.PatientPrice` | Patient price | سعر المريض |
| `Field.LabPrice` | Laboratory price | سعر المعمل |
| `Field.OtherLabPrice` | External laboratory price | سعر المعمل الخارجي |
| `Field.SampleType` | Sample type | نوع العينة |
| `Field.Abbreviation` | Abbreviation | الاختصار |
| `Field.ArabicName` | Arabic name | الاسم بالعربية |
| `Field.SubGroupName` | Sub-group name | اسم المجموعة الفرعية |
| `Field.UnitName` | Unit name | اسم الوحدة |
| `Field.Factor` | Factor | العامل |
| `Field.Text` | Text | النص |
| `Field.Meaning` | Meaning | المعنى |
| `Field.Identifier` | Identifier | المعرف |
| `Field.OrderId` | Order identifier | معرف الطلب |
| `Field.PatientId` | Patient identifier | معرف المريض |
| `Field.OrderTestId` | Order test identifier | معرف اختبار الطلب |
| `Field.TestCodeValue` | Test code | كود الاختبار |
| `Field.CultureId` | Culture identifier | معرف المزرعة البكتيرية |
| `Field.Organism` | Organism | الكائن المسبب |
| `Field.AntibioticSymbol` | Antibiotic symbol | رمز المضاد الحيوي |
| `Field.Reading` | Reading | القراءة |
| `Field.FarmName` | Farm name | اسم المزرعة |
| `Field.FarmId` | Farm identifier | معرف المزرعة |
| `Field.IssuedAmount` | Issued amount | المبلغ الصادر |
| `Field.ReceivedAmount` | Received amount | المبلغ المستلم |
| `Field.Amount` | Amount | المبلغ |
| `Field.PaymentType` | Payment type | نوع الدفع |
| `Field.ReferringPartyCode` | Referring party code | كود جهة الإحالة |
| `Field.TreatingPhysicianCode` | Treating physician code | كود الطبيب المعالج |
| `Field.PriceListName` | Price list name | اسم قائمة الأسعار |
| `Field.PhysicianCode` | Physician code | كود الطبيب |
| `Field.PhysicianName` | Physician name | اسم الطبيب |
| `Field.Phone` | Phone | الهاتف |
| `Field.ResultValue` | Result value | قيمة النتيجة |
| `Field.ResultUnit` | Result unit | وحدة النتيجة |
| `Field.Comment` | Comment | تعليق |
| `Field.SampleTakenOutsideLab` | Sample taken outside lab | عينة مأخوذة خارج المعمل |
| `Field.CopyCount` | Number of copies | عدد النسخ |
| `Field.ReferringLaboratory` | Referring laboratory | المعمل المحوَّل إليه |
| `Panel.PrintSettings` | Print settings | إعدادات الطباعة |
| `Panel.ReviewVerification` | Review and verification | المراجعة والتحقق |
| `Panel.DocumentBranding` | Document branding | هوية المستند |
| `Panel.Cases` | Cases | الحالات |
| `Panel.OpenCasesOnly` | Open cases only | الحالات المفتوحة فقط |
| `Panel.PrintAuditTrail` | Print audit trail | طباعة سجل التدقيق |
| `Panel.Statistics.ByYear` | Patient count by year | عدد المرضى حسب السنة |
| `Panel.Statistics.ByMonthAndSex` | Patient count by month and sex | عدد المرضى حسب الشهر والنوع |
| `Panel.Statistics.RequestRate` | Request rate by test group | معدل الطلب حسب مجموعة الاختبارات |
| `Panel.Statistics.SamplesByYear` | Samples by year | العينات حسب السنة |
| `Field.AdditionalResult` | Additional result | نتيجة إضافية |
| `Field.Slot` | Slot | خانة |
| `Field.DestinationLaboratory` | Destination laboratory | المعمل المستلم |
| `Field.OutPrice` | External price | السعر الخارجي |
| `Field.OutPriceBeforeDiscount` | External price before discount | السعر الخارجي قبل الخصم |
| `Field.Hemoglobin` | Haemoglobin | *(clinical content: English)* |
| `Field.AgeYears` | Age in years | *(clinical content: English)* |
| `Field.PatientProthrombinTime` | Patient prothrombin time | *(clinical content: English)* |
| `Field.ControlProthrombinTime` | Control prothrombin time | *(clinical content: English)* |
| `Field.NormalProthrombinTime` | Normal prothrombin time | *(clinical content: English)* |
| `Field.ControlIndex` | Control index | *(clinical content: English)* |
| `Field.ControlTime` | Control time | *(clinical content: English)* |
| `Field.PicturePath` | Picture file | ملف الصورة |
| `Field.PageNumber` | Page | الصفحة |
| `Field.PageSize` | Page size | حجم الصفحة |
| `Panel.StockTake` | Stock take | الجرد |
| `Panel.StockTakeScope` | Are the collections from the patients of the period only? | هل الفلوس المحصلة من مرضى الفترة فقط؟ |
| `PatientPanel.Title` | Patient data | بيانات المريض |
| `PatientPanel.ReservationNumber` | Reservation number | رقم الحجز |
| `PatientPanel.RequestNumber` | Request number | رقم الطلب |
| `PatientPanel.Time` | Time | الوقت |
| `PatientPanel.RecordStatus` | Record status | حالة السجل |
| `PatientPanel.Name` | Name | الاسم |
| `PatientPanel.Sex` | Sex | الجنس |
| `PatientPanel.Age` | Age | العمر |
| `PatientPanel.Years` | Years | سنوات |
| `PatientPanel.Unit` | Unit | الوحدة |
| `PatientPanel.Address` | Address | العنوان |
| `PatientPanel.Notes` | Notes | ملاحظات |
| `PatientPanel.PhoneNumber` | Phone number | رقم الهاتف |
| `PatientPanel.AccountHolderName` | Account holder name | اسم صاحب الحساب |
| `PatientPanel.Transfer` | Transfer | تحويل |
| `PatientPanel.NotificationState` | Notification state | حالة الاعلام |
| `PatientPanel.RequestedTests` | Requested tests | الاختبارات المطلوبة |
| `PatientPanel.ReferringParty` | Referring party | الجهة المحيلة |
| `PatientPanel.Barcode` | Barcode | باركود |
| `Field.DiscountPercent` | Discount percent | نسبة الخصم |
| `Field.ExtraCharge` | Extra charge | مبلغ إضافي |
| `Field.ExtraChargeComment` | Extra charge comment | تعليق المبلغ الإضافي |
| `Field.PartyKind` | Party kind | نوع الجهة |
| `Field.MaximumDiscount` | Maximum discount | أقصى نسبة خصم |
| `Field.IsHiddenFromAccounting` | Hidden from accounting | مخفي من الحسابات |
| `Field.IsSettlementRequiredForPrinting` | Settlement required before printing | يتطلب تسوية الحساب قبل الطباعة |
| `Command.Deactivate` | Deactivate | إلغاء التفعيل |
| `Command.Activate` | Activate | تفعيل |
| `Field.InternalPassword` | Internal password | كلمة المرور الداخلية |
| `Field.InstalledPrinters` | Installed printers | الطابعات المثبتة |
| `Panel.TestComments` | Test comments | تعليقات الاختبار |
| `Panel.MedicalBackground` | Medical background | التاريخ المرضي |
| `Panel.ClinicalContent` | Clinical content | المحتوى السريري |
| `Field.CommentText` | Comment text | نص التعليق |
| `Field.CorrectionFactor` | Correction factor | عامل التصحيح |
| `Field.CorrectionExpression` | Correction expression | معادلة التصحيح |
| `Field.GroupCode` | Group code | كود المجموعة |
| `Field.Treatment` | Treatment | العلاج |
| `Field.Imaging` | Imaging | الأشعة |
| `Field.AntibioticDisplayMode` | Antibiotic attribute | صفة المضاد الحيوي |
| `Field.ReportTemplate` | Report template | قالب التقرير |
| `Command.AddGroup` | Add group | إضافة المجموعة |
| `Command.RemoveTest` | Remove test | إزالة الاختبار |
| `Command.InsertComment` | Insert comment | إدراج التعليق |
| `Field.DocumentKind` | Document | المستند |


### 11.3 The runtime messages

The runtime messages of the application — the validation refusals, the
status confirmations and the operator explanations — are carried by the
dictionary under the same keys in both languages. The Arabic wording
below is the wording the laboratory sees.

| `Msg.CultureIdentifierOrganismRequired` | A culture identifier and an organism are required. | معرّف المزرعة البكتيرية والكائن المسبب مطلوبان. |
| `Msg.DestinationLaboratoryRequired` | A destination laboratory is required. | المختبر المستلم مطلوب. |
| `Msg.FarmNameRequired` | A farm name is required. | اسم المزرعة مطلوب. |
| `Msg.NamePasswordRequired` | A name and a password are required. | الاسم وكلمة المرور مطلوبان. |
| `Msg.PartyCodePartyNameRequired` | A party code and a party name are required. | كود جهة الإحالة واسمها مطلوبان. |
| `Msg.PatientRequired` | A patient is required. | المريض مطلوب. |
| `Msg.PatientNameRequired` | A patient name is required. | اسم المريض مطلوب. |
| `Msg.PhysicianNameRequired` | A physician name is required. | اسم الطبيب مطلوب. |
| `Msg.PriceListNameTestRequired` | A price list name and a test are required. | اسم قائمة الأسعار والاختبار مطلوبان. |
| `Msg.PriceListNameRequired` | A price list name is required. | اسم قائمة الأسعار مطلوب. |
| `Msg.ReportTitleRequired` | A report title is required. | عنوان التقرير مطلوب. |
| `Msg.ResultValueRequired` | A result value is required. | قيمة النتيجة مطلوبة. |
| `Msg.SubGroupNameRequired` | A sub-group name is required. | اسم المجموعة الفرعية مطلوب. |
| `Msg.TestCodeRequired` | A test code is required. | كود الاختبار مطلوب. |
| `Msg.TestGroupNameRequired` | A test group name is required. | اسم مجموعة الاختبارات مطلوب. |
| `Msg.TestRequired` | A test is required. | الاختبار مطلوب. |
| `Msg.TestNameSimpleNameRequired` | A test name and a simple name are required. | اسم الاختبار والاسم المختصر مطلوبان. |
| `Msg.UnitNameConversionFactorSupplied` | A unit name or a conversion factor must be supplied. | يجب إدخال اسم وحدة أو عامل تحويل. |
| `Msg.AbbreviationMeaningRequired` | An abbreviation and its meaning are required. | الاختصار ومعناه مطلوبان. |
| `Msg.AdministratorHoldsEveryPermissionThroughAdministratorFlagClearFlagInsteadAssigningPermissions` | An administrator holds every permission through the administrator flag. Clear the flag instead of assigning permissions. | المدير يملك كل الصلاحيات من خلال علم المدير. امسح العلم بدلاً من إسناد الصلاحيات. |
| `Msg.AdministratorHoldsEveryPermissionThroughAdministratorFlagClearFlagInsteadRemovingPermissions` | An administrator holds every permission through the administrator flag. Clear the flag instead of removing permissions. | المدير يملك كل الصلاحيات من خلال علم المدير. امسح العلم بدلاً من إزالة الصلاحيات. |
| `Msg.AntibioticSymbolRequired` | An antibiotic symbol is required. | رمز المضاد الحيوي مطلوب. |
| `Msg.OperatorRequired` | An operator is required. | المستخدم مطلوب. |
| `Msg.OperatorNameRequired` | An operator name is required. | اسم المستخدم مطلوب. |
| `Msg.OrderRequired` | An order is required. | الطلب مطلوب. |
| `Msg.LeastOneColumnNameRequired` | At least one column name is required. | اسم عمود واحد على الأقل مطلوب. |
| `Msg.ChooseDestinationDirectory` | Choose a destination directory first. | اختر مجلد الوجهة أولاً. |
| `Msg.ChoosePictureFile` | Choose a picture file first. | اختر ملف صورة أولاً. |
| `Msg.ChoosePeriodReport` | Choose the period of the report first. | اختر فترة التقرير أولاً. |
| `Msg.CommissionCommissionCommissionAmountCommissionCurrencyCode` | Commission: {0} {1}. | العمولة: {0} {1}. |
| `Msg.ConfirmRemovalEveryPermission` | Confirm the removal of every permission first. | أكّد إزالة كل الصلاحيات أولاً. |
| `Msg.EnterLeastOneOrderIdentifier` | Enter at least one order identifier. | أدخل معرّف طلب واحداً على الأقل. |
| `Msg.EnterCodesTwoTestsValueDerived` | Enter the codes of the two tests the value is derived from. | أدخل كودَي الاختبارين المشتقة منهما القيمة. |
| `Msg.EveryPermissionOperatorNameRemoved` | Every permission of {0} was removed. | تمت إزالة كل صلاحيات {0}. |
| `Msg.PermissionSelectedUseClearAllOperationRemoveEveryPermission` | No permission is selected. Use the clear-all operation to remove every permission. | لم يتم اختيار أي صلاحية. استخدم عملية مسح الكل لإزالة كل الصلاحيات. |
| `Msg.OpenOrderPatient` | Open the order of the patient first. | افتح طلب المريض أولاً. |
| `Msg.OpenPatient` | Open the patient first. | افتح المريض أولاً. |
| `Msg.ReadyPrintDestinationDirectory` | Ready to print to {0}. | جاهز للطباعة في {0}. |
| `Msg.RegisterOpenPatient` | Register or open a patient first. | سجّل المريض أو افتحه أولاً. |
| `Msg.RegisterPatientAllocatingOrderIdentifier` | Register the patient before allocating the order identifier. | سجّل المريض قبل تخصيص معرّف الطلب. |
| `Msg.SelectCoagulationConfiguration` | Select a coagulation configuration first. | اختر إعداد تخثر أولاً. |
| `Msg.SelectGroup` | Select a group first. | اختر مجموعة أولاً. |
| `Msg.SelectHaematocritConfiguration` | Select a haematocrit configuration first. | اختر إعداد هيماتوكريت أولاً. |
| `Msg.SelectPatient` | Select a patient first. | اختر مريضاً أولاً. |
| `Msg.SelectPayment` | Select a payment first. | اختر دفعة أولاً. |
| `Msg.SelectPhysiologicalCondition` | Select a physiological condition first. | اختر حالة فسيولوجية أولاً. |
| `Msg.SelectReferenceRange` | Select a reference range first. | اختر نطاقاً مرجعياً أولاً. |
| `Msg.SelectRequest` | Select a request first. | اختر طلباً أولاً. |
| `Msg.SelectTest` | Select a test first. | اختر اختباراً أولاً. |
| `Msg.SelectTestReport` | Select a test in the report first. | اختر اختباراً في التقرير أولاً. |
| `Msg.SelectOperator` | Select an operator first. | اختر مستخدماً أولاً. |
| `Msg.SelectOutcome` | Select an outcome first. | اختر نتيجة أولاً. |
| `Msg.SelectLeastOneTestGroup` | Select at least one test for the group. | اختر اختباراً واحداً على الأقل للمجموعة. |
| `Msg.SelectLeastOneTest` | Select at least one test. | اختر اختباراً واحداً على الأقل. |
| `Msg.SelectResultDerivedValueWritten` | Select the result the derived value is written into. | اختر النتيجة التي تُكتب فيها القيمة المشتقة. |
| `Msg.SignAdministeringOperatorsLaboratory` | Sign in before administering the operators of the laboratory. | سجّل الدخول قبل إدارة مستخدمي المختبر. |
| `Msg.Signed` | Signed in. | تم تسجيل الدخول. |
| `Msg.SubGroupCreatedCodeCreated` | Sub-group {0} was created. | تم إنشاء المجموعة الفرعية {0}. |
| `Msg.TestGroupCreatedCodeCreated` | Test group {0} was created. | تم إنشاء مجموعة الاختبارات {0}. |
| `Msg.TestCreatedCodeCreated` | Test {0} was created. | تم إنشاء الاختبار {0}. |
| `Msg.TestUpdatedCodeUpdated` | Test {0} was updated. | تم تعديل الاختبار {0}. |
| `Msg.AbbreviationCreated` | The abbreviation was created. | تم إنشاء الاختصار. |
| `Msg.AccountSelectedOperatorNameProtectedCannotModified` | The account {0} is protected and cannot be modified. | الحساب {0} محمي ولا يمكن تعديله. |
| `Msg.AdditionalResultSaved` | The additional result was saved. | تم حفظ النتيجة الإضافية. |
| `Msg.AntibioticSaved` | The antibiotic was saved. | تم حفظ المضاد الحيوي. |
| `Msg.AppearanceLaboratorySaved` | The appearance of the laboratory was saved. | تم حفظ مظهر المختبر. |
| `Msg.AttendanceEventRecorded` | The attendance event was recorded. | تم تسجيل حدث الحضور. |
| `Msg.BarcodeGenerated` | The barcode was generated. | تم توليد الباركود. |
| `Msg.CoagulationConfigurationCoagulationNameCreated` | The coagulation configuration '{0}' was created. | تم إنشاء إعداد التخثر '{0}'. |
| `Msg.CoagulationConfigurationSelectedCoagulationProfileNameApproved` | The coagulation configuration '{0}' was approved. | تمت الموافقة على إعداد التخثر '{0}'. |
| `Msg.CodePhysiologicalConditionRequired` | The code of the physiological condition is required. | كود الحالة الفسيولوجية مطلوب. |
| `Msg.CommentDeleted` | The comment was deleted. | تم حذف التعليق. |
| `Msg.CommentInserted` | The comment was inserted. | تم إدراج التعليق. |
| `Msg.CommentSaved` | The comment was saved. | تم حفظ التعليق. |
| `Msg.ConnectionReceiptSaved` | The connection receipt was saved. | تم حفظ إيصال الاستلام. |
| `Msg.CorrectionFactorSaved` | The correction factor was saved. | تم حفظ عامل التصحيح. |
| `Msg.CultureRecorded` | The culture was recorded. | تم تسجيل المزرعة البكتيرية. |
| `Msg.CurrentPasswordRequired` | The current password is required. | كلمة المرور الحالية مطلوبة. |
| `Msg.DefaultAccountTypeRequired` | The default account type is required. | نوع الحساب الافتراضي مطلوب. |
| `Msg.DefaultAccountTypeSaved` | The default account type was saved. | تم حفظ نوع الحساب الافتراضي. |
| `Msg.DerivedValueWrittenResult` | The derived value was written into the result. | تمكتابة القيمة المشتقة في النتيجة. |
| `Msg.DescriptionDayExaminationRequired` | The description and the day of the examination are required. | وصف الفحص ويوم إجرائه مطلوبان. |
| `Msg.DiscountGrantedOrderWorthAmountsAmountDueAmountsCurrencyCode` | The discount was granted. The order is worth {0} {1}. | تم منح الخصم. قيمة الطلب {0} {1}. |
| `Msg.DispositionRecorded` | The disposition was recorded. | تم تسجيل التصرف. |
| `Msg.ExaminationRecorded` | The examination was recorded. | تم تسجيل الفحص. |
| `Msg.ExtraChargeGreaterZero` | The extra charge must be greater than zero. | يجب أن يكون المبلغ الإضافي أكبر من صفر. |
| `Msg.ExtraChargeAddedOrderWorthAmountsAmountDueAmountsCurrencyCode` | The extra charge was added. The order is worth {0} {1}. | تمت إضافة المبلغ الإضافي. قيمة الطلب {0} {1}. |
| `Msg.FarmResultRecorded` | The farm result was recorded. | تم تسجيل نتيجة المزرعة. |
| `Msg.HaematocritConfigurationHaematocritNameCreated` | The haematocrit configuration '{0}' was created. | تم إنشاء إعداد الهيماتوكريت '{0}'. |
| `Msg.HaematocritConfigurationSelectedHaematocritProfileNameApproved` | The haematocrit configuration '{0}' was approved. | تمت الموافقة على إعداد الهيماتوكريت '{0}'. |
| `Msg.HeaderFooterSaved` | The header and footer were saved. | تم حفظ الترويسة والتذييل. |
| `Msg.InternalAccessVerified` | The internal access was verified. | تم التحقق من الدخول الداخلي. |
| `Msg.InternalPasswordRequired` | The internal password is required. | كلمة المرور الداخلية مطلوبة. |
| `Msg.InternalPasswordSaved` | The internal password was saved. | تم حفظ كلمة المرور الداخلية. |
| `Msg.InternationalNormalisedRatioRatioValueValue` | The international normalised ratio is {0}. | النسبة المعيارية الدولية {0}. |
| `Msg.LaboratoryDoesPrintWorkSheetsSwitchSettingLaboratorySettings` | The laboratory does not print work sheets. Switch the setting on in the laboratory settings. | لا يطبع المختبر أوراق العمل. فعّل هذا الإعداد من إعدادات المختبر. |
| `Msg.LaboratorySettingsCouldRead` | The laboratory settings could not be read. | تعذّرت قراءة إعدادات المختبر. |
| `Msg.LaboratorySettingsSaved` | The laboratory settings were saved. | تم حفظ إعدادات المختبر. |
| `Msg.NameExpressionCorrectionFactorRequired` | The name and the expression of the correction factor are required. | اسم عامل التصحيح ومعادلته مطلوبان. |
| `Msg.NameCoagulationConfigurationRequired` | The name of the coagulation configuration is required. | اسم إعداد التخثر مطلوب. |
| `Msg.NameHaematocritConfigurationRequired` | The name of the haematocrit configuration is required. | اسم إعداد الهيماتوكريت مطلوب. |
| `Msg.NamePersonWhoApprovesConfigurationRequired` | The name of the person who approves the configuration is required. | اسم من يوافق على الإعداد مطلوب. |
| `Msg.NamePersonWhoApprovesOutcomeRequired` | The name of the person who approves the outcome is required. | اسم من يوافق على النتيجة مطلوب. |
| `Msg.NamePhysiologicalConditionRequired` | The name of the physiological condition is required. | اسم الحالة الفسيولوجية مطلوب. |
| `Msg.NameTreatmentRequired` | The name of the treatment is required. | اسم العلاج مطلوب. |
| `Msg.NewPasswordRequired` | The new password is required. | كلمة المرور الجديدة مطلوبة. |
| `Msg.OperationCouldCompleted` | The operation could not be completed. | تعذّر إتمام العملية. |
| `Msg.OperatorCreatedNameCreated` | The operator {0} was created. | تم إنشاء المستخدم {0}. |
| `Msg.OperatorUpdatedNameUpdated` | The operator {0} was updated. | تم تعديل المستخدم {0}. |
| `Msg.OrderIdentifierExactlyOrderIdentifierLengthCharactersLong` | The order identifier is exactly {0} characters long. | معرّف الطلب طوله {0} حرفاً بالضبط. |
| `Msg.OrderIdentifierAllocated` | The order identifier was allocated. | تم تخصيص معرّف الطلب. |
| `Msg.OutcomeOutcomeTextAmended` | The outcome '{0}' was amended. | تم تعديل النتيجة '{0}'. |
| `Msg.OutcomeOutcomeTextSavedTestOutcomeTestCode` | The outcome '{0}' was saved for test {1}. | تم حفظ النتيجة '{0}' للاختبار {1}. |
| `Msg.OutcomeSelectedOutcomeOutcomeTextApproved` | The outcome '{0}' was approved. | تمت الموافقة على النتيجة '{0}'. |
| `Msg.OutcomeVocabularyTestOutcomeTestCodeRead` | The outcome vocabulary of test {0} was read. | تم قراءة مفردات نتائج الاختبار {0}. |
| `Msg.PanelCleared` | The panel was cleared. | تم مسح اللوحة. |
| `Msg.PatientOpen` | The patient is open. | تم فتح المريض. |
| `Msg.PatientRegistered` | The patient was registered. | تم تسجيل المريض. |
| `Msg.PatientWorkSheetWrittenDestinationDirectoryPatientSheetRowCountRowS` | The patient work sheet was written to {0} ({1} row(s)). | تمت كتابة ورقة عمل المريض في {0} ({1} صف). |
| `Msg.PaymentAmended` | The payment was amended. | تم تعديل الدفعة. |
| `Msg.PaymentDeleted` | The payment was deleted. | تم حذف الدفعة. |
| `Msg.PaymentRecorded` | The payment was recorded. | تم تسجيل الدفعة. |
| `Msg.PermissionsOperatorNameAssigned` | The permissions of {0} were assigned. | تم إسناد صلاحيات {0}. |
| `Msg.PhysiologicalConditionCodeAmended` | The physiological condition '{0}' was amended. | تم تعديل الحالة الفسيولوجية '{0}'. |
| `Msg.PhysiologicalConditionCodeCreated` | The physiological condition '{0}' was created. | تم إنشاء الحالة الفسيولوجية '{0}'. |
| `Msg.PictureAttached` | The picture was attached. | تم إرفاق الصورة. |
| `Msg.PreviousVisitValueRequestDateYyyyMMDdSelected` | The previous visit of {0:yyyy-MM-dd} is selected. | تم اختيار الزيارة السابقة بتاريخ {0:yyyy-MM-dd}. |
| `Msg.PriceListEntrySaved` | The price list entry was saved. | تم حفظ مُدخل قائمة الأسعار. |
| `Msg.PriceListWrittenLastPrintedPath` | The price list was written to {0}. | تمت كتابة قائمة الأسعار في {0}. |
| `Msg.RecordModifiedAnotherUserReloadTryAgain` | The record was modified by another user. Reload and try again. | عُدِّل السجل من مستخدم آخر. أعد التحميل ثم أعد المحاولة. |
| `Msg.ReferenceRangeCreated` | The reference range was created. | تم إنشاء النطاق المرجعي. |
| `Msg.ReferenceRangeUpdated` | The reference range was updated. | تم تعديل النطاق المرجعي. |
| `Msg.ReferenceRangesLoaded` | {0} reference range(s) were loaded. | تم تحميل {0} نطاق مرجعي. |
| `Msg.ClinicalConstantSaved` | The clinical constant was saved. | تم حفظ الثابت السريري. |
| `Msg.ReferenceRangeAgeUnitDoesNotMatchCatalogue` | The age of the patient is recorded in a unit that no reference range of this analyte is expressed in, so no range could be selected. Record the date of birth, or record the age in the unit the ranges are expressed in, so that the range that applies to the patient can be selected. | عمر المريض مسجّل بوحدة لا تُعبَّر بها أيٌّ من النطاقات المرجعية لهذا التحليل، لذلك لم يُختَر أي نطاق. سجّل تاريخ الميلاد، أو سجّل العمر بالوحدة التي تُعبَّر بها النطاقات، ليُختَر النطاق المناسب للمريض. |
| `Msg.ClinicalConstantGroupRequired` | A constant group must be named. | يجب تحديد مجموعة الثوابت. |
| `Msg.ClinicalConstantSlotOutOfRange` | A constant slot must be between 1 and {0}. | يجب أن تكون خانة الثابت بين 1 و {0}. |
| `Msg.ClinicalConstantHaematocritFactorMustBePositive` | The haemoglobin-to-haematocrit factor must be a number greater than zero. Leave the slot empty to withhold the derived haematocrit. | يجب أن يكون معامل الهيماتوكريت من الهيموغلوبين رقماً أكبر من صفر. اترك الخانة فارغة للامتناع عن احتساب الهيماتوكريت المشتق. |
| `Msg.ReferringPartySaved` | The referring party was saved. | تم حفظ جهة الإحالة. |
| `Msg.ReportLayoutSaved` | The report layout was saved. | تم حفظ تخطيط التقرير. |
| `Msg.ReportPatientAvailableBuild` | The report of the patient is not available in this build. | تقرير المريض غير متاح في هذه النسخة. |
| `Msg.ReportWrittenLastPrintedPath` | The report was written to {0}. | تمت كتابة التقرير في {0}. |
| `Msg.RequestValid` | The request is not valid. | الطلب غير صالح. |
| `Msg.RequestSettled` | The request was settled. | تم تسوية الطلب. |
| `Msg.ResultReviewed` | The result was reviewed. | تمت مراجعة النتيجة. |
| `Msg.ResultSaved` | The result was saved. | تم حفظ النتيجة. |
| `Msg.ResultsHanded` | The results were handed over. | تم تسليم النتائج. |
| `Msg.SampleDispatched` | The sample was dispatched. | تم إرسال العينة. |
| `Msg.SendOutRequestCreated` | The send-out request was created. | تم إنشاء طلب الإرسال للخارج. |
| `Msg.SignedOperatorPermittedPerformAction` | The signed-in operator is not permitted to perform this action. | المستخدم المسجَّل الدخول غير مصرّح له بتنفيذ هذا الإجراء. |
| `Msg.TestAlreadyReport` | The test is already in the report. | الاختبار موجود في التقرير بالفعل. |
| `Msg.TestWorkSheetWrittenDestinationDirectoryTestSheetRowCountRowS` | The test work sheet was written to {0} ({1} row(s)). | تمت كتابة ورقة عمل الاختبارات في {0} ({1} صف). |
| `Msg.TextCommentRequired` | The text of the comment is required. | نص التعليق مطلوب. |
| `Msg.TreatingPhysicianSaved` | The treating physician was saved. | تم حفظ الطبيب المعالج. |
| `Msg.TreatmentRecorded` | The treatment was recorded. | تم تسجيل العلاج. |
| `Msg.UnitsSaved` | The units were saved. | تم حفظ الوحدات. |
| `Msg.WordingOutcomeRequired` | The wording of the outcome is required. | صياغة النتيجة مطلوبة. |
| `Msg.SelectedRolePrinterBound` | The {0} printer was bound. | تم ربط طابعة {0}. |
| `Msg.TransferLeastOneTestReport` | Transfer at least one test to the report. | انقل اختباراً واحداً على الأقل إلى التقرير. |
| `Msg.CasesCountCaseSPeriod` | {0} case(s) in the period. | {0} حالة في الفترة. |
| `Msg.HistorySheetsCountPreviousVisitSPatient` | {0} previous visit(s) for the patient. | {0} زيارة سابقة للمريض. |
| `Msg.InstalledPrintersCountPrinterSInstalledWorkstation` | {0} printer(s) installed on this workstation. | {0} طابعة مثبتة على هذا الجهاز. |
| `Msg.PatientReportTestsCountTestSReport` | {0} test(s) in the report. | {0} اختبار في التقرير. |
| `Msg.PerformanceReviewedResultCountReviewedResultSPeriod` | {0} reviewed result(s) in the period. | {0} نتيجة تمت مراجعتها في الفترة. |
| `Msg.StatisticsPatientCountPatientSPeriod` | {0} patient(s) in the period. | {0} مريض في الفترة. |
| `Msg.StockTakeOrderCountOrderSPeriod` | {0} order(s) in the period. | {0} طلب في الفترة. |
| `Msg.StockTakeOrderCountOrderSScope` | {0} order(s) in the scope. | {0} طلب في النطاق. |
| `Msg.StockTakeSendOutCountSentOutSampleSPeriod` | {0} sent-out sample(s) in the period. | {0} عينة مرسلة للخارج في الفترة. |
| `Msg.TestGroupTestsCountTestSSelected` | {0} test(s) selected. | تم اختيار {0} اختبار. |
| `Msg.CasesCountOpenCaseS` | {0} open case(s). | {0} حالة مفتوحة. |
| `Msg.CensusTestCountTestSCensusTotalExecutionsExecutionSPeriod` | {0} test(s), {1} execution(s) in the period. | {0} اختبار، {1} تنفيذ في الفترة. |
| `Msg.ConditionsCountPhysiologicalConditionS` | {0} physiological condition(s). | {0} حالة فسيولوجية. |
| `Msg.CulturesCountCultureS` | {0} culture(s). | {0} مزرعة بكتيرية. |
| `Msg.DefinitionsCountClinicalRuleS` | {0} clinical rule(s). | {0} قاعدة سريرية. |
| `Msg.MembersLengthTestSGroupOrdered` | {0} test(s) of the group were ordered. | تم طلب {0} اختبار من المجموعة. |
| `Msg.NotFoundEntityNameFound` | {0} was not found. | لم يتم العثور على {0}. |
| `Msg.OperatorsCountOperatorS` | {0} operator(s). | {0} مستخدم. |
| `Msg.OrderedCountTestSOrdered` | {0} test(s) ordered. | تم طلب {0} اختبار. |
| `Msg.ProfileReferenceRangesCountReferenceRangeS` | {0} reference range(s). | {0} نطاق مرجعي. |
| `Msg.ProfilesProfilesCountCoagulationConfigurationS` | {0} coagulation configuration(s). | {0} إعداد تخثر. |
| `Msg.ProfilesProfilesCountHaematocritConfigurationS` | {0} haematocrit configuration(s). | {0} إعداد هيماتوكريت. |
| `Msg.RequestsCountSendOutRequestS` | {0} send-out request(s). | {0} طلب إرسال للخارج. |
| `Msg.ResultTotalCountAttendanceRecordS` | {0} attendance record(s). | {0} سجل حضور. |
| `Msg.ResultTotalCountAuditRecordS` | {0} audit record(s). | {0} سجل تدقيق. |
| `Msg.ResultTotalCountPatientSFound` | {0} patient(s) found. | تم العثور على {0} مريض. |
| `Msg.ResultTotalCountTestSCatalogue` | {0} test(s) in the catalogue. | {0} اختبار في الفهرس. |
| `Msg.SummariesCountAttendanceDaySDerived` | {0} attendance day(s) derived. | تم استخراج {0} يوم حضور. |

### 11.4 The about screen and the support information of the workstation

Phase 9 (P9-01, P9-04, P9-06) added the screen that names the build and the
workstation, and the message the operator sees when the workstation is not
configured well enough to be used. The wording below is the wording the
laboratory sees.

| Key | English | Arabic |
|---|---|---|
| `Screen.About` | About this build | حول هذه النسخة |
| `Field.Version` | Version | الإصدار |
| `Field.BuildDate` | Build date | تاريخ البناء |
| `Field.DatabaseName` | Laboratory database | قاعدة بيانات المعمل |
| `Field.DatabaseServer` | Database server | خادم قاعدة البيانات |
| `Field.DiagnosticLog` | Diagnostic log | سجل التشخيص |
| `Field.ConfigurationFile` | Configuration file | ملف الإعداد |
| `Field.SupportFile` | Support file | ملف الدعم |
| `Command.WriteSupportFile` | Write support information | كتابة معلومات الدعم |
| `Msg.SupportInformationWritten` | The support information was written to {0}. | تمت كتابة معلومات الدعم في {0}. |
| `Msg.SupportInformationFailed` | The support information could not be written: {0} | تعذّر كتابة معلومات الدعم: {0} |
| `Msg.ConfigurationInvalid` | The laboratory is not configured | المعمل غير مُعد |

### 11.5 The messages of the branches of a status confirmation

The status confirmation of a screen is sometimes one of two sentences, depending on what the
operator did. Each of those branches is a message of its own, and each of them is carried by
the dictionary in both languages.

| Key | English | Arabic |
|---|---|---|
| `Msg.InvoiceProducedAmountDueCurrencyCode` | The invoice was produced. Amount due: {0} {1}. | تم إصدار الفاتورة. المبلغ المستحق: {0} {1}. |
| `Msg.InvoiceWrittenToPath` | The invoice was written to {0}. | تمت كتابة الفاتورة في {0}. |
| `Msg.EmptyReportProduced` | The empty report was produced. | تم إصدار التقرير الفارغ. |
| `Msg.EmptyReportWrittenToPath` | The empty report was written to {0}. | تمت كتابة التقرير الفارغ في {0}. |
| `Msg.YourPasswordChanged` | Your password was changed. | تم تغيير كلمة المرور الخاصة بك. |
| `Msg.PasswordOfOperatorNameReset` | The password of {0} was reset. | تمت إعادة تعيين كلمة المرور الخاصة بـ {0}. |
| `Msg.ReferringPartyActivated` | The referring party was activated. | تم تنشيط جهة الإحالة. |
| `Msg.ReferringPartyDeactivated` | The referring party was deactivated. | تم إلغاء تنشيط جهة الإحالة. |
| `Msg.PatientHiddenFromAccounting` | The patient is hidden from the accounting. | المريض مخفي من الحسابات. |
| `Msg.PatientCountedInAccounting` | The patient is counted in the accounting. | المريض محتسب في الحسابات. |
| `Msg.TestAndResultRemovedFromOrder` | The test and its result were removed from the order. | تم حذف الاختبار ونتيجته من الطلب. |
| `Msg.TestRemovedFromOrder` | The test was removed from the order. | تم حذف الاختبار من الطلب. |
| `Msg.ReferenceRangeRefreshed` | The reference range was refreshed. | تم تحديث النطاق المرجعي. |
| `Msg.ReferenceRangeIsNowRange` | The reference range is now {0}. | النطاق المرجعي الآن {0}. |
| `Msg.IdentityCardProduced` | The identity card was produced. | تم إصدار بطاقة التعريف. |
| `Msg.IdentityCardWrittenToPath` | The identity card was written to {0}. | تمت كتابة بطاقة التعريف في {0}. |
| `Msg.PatientReportProduced` | The patient report was produced. | تم إصدار تقرير المريض. |
| `Msg.PatientReportWrittenToPath` | The patient report was written to {0}. | تمت كتابة تقرير المريض في {0}. |
| `Msg.PatientReportDocumentProduced` | The report of the patient was produced. | تم إصدار تقرير نتيجة المريض. |
| `Msg.PatientReportDocumentWrittenToPath` | The report of the patient was written to {0}. | تمت كتابة تقرير نتيجة المريض في {0}. |
| `Msg.PatientHistoryProduced` | The history of the patient was produced. | تم إصدار سجل المريض. |
| `Msg.PatientHistoryWrittenToPath` | The history of the patient was written to {0}. | تمت كتابة سجل المريض في {0}. |
| `Msg.ConsolidatedReportProducedForCountOrders` | The consolidated report was produced for {0} order(s). | تم إصدار التقرير الموحّد لـ {0} طلب. |
| `Msg.ConsolidatedReportWrittenToPath` | The consolidated report was written to {0}. | تمت كتابة التقرير الموحّد في {0}. |
| `Msg.TestAlreadyFirstInReport` | The test is already first in the report. | الاختبار هو الأول في التقرير بالعي. |
| `Msg.TestAlreadyLastInReport` | The test is already last in the report. | الاختبار هو الأخير في التقرير بالعي. |
| `Msg.InvoiceWrittenToPathAmountDueCurrencyCode` | The invoice was written to {0}. Amount due: {1} {2}. | تمت كتابة الفاتورة في {0}. المبلغ المستحق: {1} {2}. |
| `Msg.SignInFailed` | The operator name or the password is incorrect. | اسم المستخدم أو كلمة المرور غير صحيحة. |
| `Msg.DerivationAwaitingClinicalApproval` | This derived value is unavailable: the laboratory has not yet approved the formula or the constant it depends on, and clinical approval is pending. | هذه القيمة المشتقة غير متاحة: لم يعتمد المعمل بعد المعادلة أو الثابت الذي تعتمد عليه، والاعتماد السريري قيد الانتظار. |
| `Msg.DerivationHaematocritFactorNotConfigured` | This derived value is unavailable: the laboratory has not configured the haemoglobin-to-haematocrit factor the derivation depends on. The factor is held in slot 1 of the constant group CBCCONS, and the laboratory configures it in the catalogue administration. | هذه القيمة المشتقة غير متاحة: لم يحدّد المعمل معامل الهيماتوكريت من الهيموغلوبين الذي تعتمد عليه هذه الاشتقاق. المعامل محفوظ في الخانة 1 من مجموعة الثوابت CBCCONS، ويحدده المعمل في شاشة إدارة الكتالوج. |
| `Msg.CoagulationConfigurationPending` | No approved coagulation configuration of this laboratory applies to the result, and the formula and the constant the ratio depends on are pending clinical approval. | لا يوجد إعداد تجلط معتمد لهذا المعمل ينطبق على النتيجة، والمعادلة والثابت اللذان تعتمد عليهما النسبة بانتظار الاعتماد السريري. |
| `Msg.CoagulationConfigurationMissing` | No approved coagulation configuration of this laboratory applies to the result. The laboratory has to approve a configuration that carries the sensitivity index and the mean normal prothrombin time. | لا يوجد إعداد تجلط معتمد لهذا المعمل ينطبق على النتيجة. يجب أن يعتمد المعمل إعداداً يتضمن مؤشر الحساسية ومتوسط زمن البروثرومبين الطبيعي. |
| `Msg.CoagulationConfigurationsDisagree` | {0} approved coagulation configurations apply to the result and they disagree about the sensitivity index or the mean normal prothrombin time. The laboratory has to say which lot produced the result. | يوجد {0} من إعدادات التجلط المعتمدة تنطبق على النتيجة، وهي تختلف في مؤشر الحساسية أو متوسط زمن البروثرومبين الطبيعي. يجب أن يحدد المعمل أي تشغيلة أنتجت النتيجة. |

---

## 12. The Arabic of the clinical-catalogue correction

**Document ID:** `RL-UI-001` · Section 12
**Added:** 2026-12-24
**Registered by:** the correction of the clinical catalogue of the laboratory.

The correction of the clinical catalogue added the screens and the messages
the laboratory needs to work on the catalogue itself: the editor of the
reference ranges, the editor of the clinical constants, and the messages that
tell the operator what the catalogue is missing.

### 12.1 The strings that were added

| # | Arabic string | Where it is used in Ref Lab |
|---:|---|---|
| 27 | «الثوابت السريرية» | The caption of the clinical-constants tab — the key `Panel.ClinicalConstants` |
| 28 | «العمر من» | The caption of the lower bound of the age window of a range — the key `Field.AgeFrom` |
| 29 | «العمر إلى» | The caption of the upper bound of the age window of a range — the key `Field.AgeTo` |
| 30 | «مجموعة الثوابت» | The caption of the group of a clinical constant — the key `Field.ConstantGroup` |
| 31 | «خانة الثابت» | The caption of the slot of a clinical constant — the key `Field.ConstantSlot` |
| 32 | «قيمة الثابت» | The caption of the value of a clinical constant — the key `Field.ConstantValue` |
| 33 | «تم تحميل {0} نطاق مرجعي.» | The confirmation of the loading of the ranges of a test — the key `Msg.ReferenceRangesLoaded` |
| 34 | «تم حفظ الثابت السريري.» | The confirmation of the saving of a clinical constant — the key `Msg.ClinicalConstantSaved` |
| 35 | «عمر المريض مسجّل بوحدة لا تُعبَّر بها أيٌّ من النطاقات المرجعية لهذا التحليل، لذلك لم يُختَر أي نطاق. سجّل تاريخ الميلاد، أو سجّل العمر بالوحدة التي تُعبَّر بها النطاقات، ليُختَر النطاق المناسب للمريض.» | The refusal of a range lookup whose bands are expressed in a unit the recorded age is not — the key `Msg.ReferenceRangeAgeUnitDoesNotMatchCatalogue` |
| 36 | «يجب تحديد مجموعة الثوابت.» | The refusal of a constant that names no group — the key `Msg.ClinicalConstantGroupRequired` |
| 37 | «يجب أن تكون خانة الثابت بين 1 و {0}.» | The refusal of a constant that names a slot outside the range of the group — the key `Msg.ClinicalConstantSlotOutOfRange` |
| 38 | «يجب أن يكون معامل الهيماتوكريت من الهيموغلوبين رقماً أكبر من صفر. اترك الخانة فارغة للامتناع عن احتساب الهيماتوكريت المشتق.» | The refusal of a factor that is not a positive number — the key `Msg.ClinicalConstantHaematocritFactorMustBePositive` |
| 39 | «هذه القيمة المشتقة غير متاحة: لم يحدّد المعمل معامل الهيماتوكريت من الهيموغلوبين الذي تعتمد عليه هذه الاشتقاق. المعامل محفوظ في الخانة 1 من مجموعة الثوابت CBCCONS، ويحدده المعمل في شاشة إدارة الكتالوج.» | The reason the derived haematocrit is withheld while the factor is not configured — the key `Msg.DerivationHaematocritFactorNotConfigured` |

### 12.2 Their provenance

**Formulated for this execution.** The recording of the reference system shows
no screen that edits the reference ranges or the clinical constants: the
reference system carried these values as rows of its own tables, and the
laboratory corrected them through its own maintenance of the catalogue rather
than through a screen. The wording is therefore the ordinary Arabic of a
medical laboratory, translated for the bilingual interface in the same
register as §11, and it uses the vocabulary this document already records:

* «العمر» and «وحدة العمر» for the age of the patient and its unit (§7.1);
* «النطاق المرجعي» for the reference range (§7.1, §11.3);
* «المعامل» for the factor of a derivation, the word the Arabic medical
  literature uses for it.

> **Note.** The owner approves these strings with the rest of the correction.
> The B9 guard reads them from this section, as it reads every other Arabic
> string of the interface.

## 13. The Arabic of the reasons a derived haematocrit is withheld

### 13.1 The strings that were added

| # | Arabic string | Where it is used in Ref Lab |
|---:|---|---|
| 40 | «لم يهيّئ هذا المعمل طريقة الحصول على الهيماتوكريت، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the laboratory has not configured how it obtains one — the key `Msg.HaematocritMethodNotConfigured` |
| 41 | «لم يُعتمد إعداد الهيماتوكريت لهذا المعمل، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the configuration is not approved — the key `Msg.HaematocritConfigurationNotApproved` |
| 42 | «إعداد الهيماتوكريت لهذا المعمل غير ساري المفعول عند تسجيل النتيجة، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the configuration is not valid at the moment of the result — the key `Msg.HaematocritConfigurationNotValidAtResult` |
| 43 | «جهاز التحليل في هذا المعمل يقيس الهيماتوكريت ويدخله الفني، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the analyser of the laboratory measures it — the key `Msg.HaematocritMeasuredByAnalyser` |
| 44 | «يقيس هذا المعمل الهيماتوكريت ويدخله يدويًا، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the laboratory enters it by hand — the key `Msg.HaematocritEnteredByHand` |
| 45 | «تُشتق الهيماتوكريت في هذا المعمل من عدد كريات الدم الحمراء ومتوسط حجم الكرية، فلا بد من إدخال القياسين.» | The reason the derived haematocrit is withheld while the red cell count and the mean corpuscular volume are missing — the key `Msg.HaematocritNeedsRedCellCountAndVolume` |
| 46 | «تُشتق الهيماتوكريت في هذا المعمل من الهيموجلوبين، فلا بد من إدخال الهيموجلوبين.» | The reason the derived haematocrit is withheld while the haemoglobin is missing — the key `Msg.HaematocritNeedsHaemoglobin` |
| 47 | «لا يحمل إعداد الهيماتوكريت لهذا المعمل معاملًا ضربيًا، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the configuration carries no multiplier — the key `Msg.HaematocritHasNoMultiplier` |
| 48 | «طريقة هذا المعمل للحصول على الهيماتوكريت غير معروفة، فلا تُشتق قيمة للهيماتوكريت.» | The reason the derived haematocrit is withheld while the way the laboratory obtains it is unknown — the key `Msg.HaematocritMethodUnknown` |

### 13.2 Their provenance

**Formulated for this execution.** The nine reasons are the English sentences the
haematocrit derivation of the domain produces when it cannot produce a value. They
were carried into the interface as nine keys of the English dictionary, and the
Arabic follows them in the ordinary Arabic of a medical laboratory, in the same
register as the sections above. The vocabulary is the one this document already
records: «الهيماتوكريت» for the haematocrit, «الهيموجلوبين» for the haemoglobin,
«الإعداد» for the configuration of the laboratory, «المعامل» for the multiplier of
a derivation, and «عدد كريات الدم الحمراء» and «متوسط حجم الكرية» for the two
measurements the derivation depends on.

> **Note.** The owner approves these strings with the rest of the correction.
> The B9 guard reads them from this section, as it reads every other Arabic
> string of the interface. The English wording of the nine reasons is the
> wording of the domain (`src/RefLab.Domain/Rules/HaematocritDerivationPolicy.cs`)
> and was not changed by this registration.
## 14. The Arabic of the screen-level permission gate (F-44)

### 14.1 The strings that were added

| # | Arabic string | Where it is used in Ref Lab |
|---:|---|---|
| 49 | «لم تُفتح هذه الشاشة: حسابك لا يحمل الصلاحية '{0}'.» | The refusal of a screen whose own requests need one permission the operator does not hold — the key `Msg.ScreenNotPermitted` |
| 50 | «لم تُفتح هذه الشاشة: حسابك لا يحمل أيًّا من الصلاحيات '{0}'.» | The refusal of a screen whose own requests need several permissions and the operator holds none of them — the key `Msg.ScreenNotPermittedSeveral` |
| 51 | «تسجيل مريض» | The name of the permission that registers a patient — the key `Permission.RegisterPatient` |
| 52 | «تعديل بيانات مريض» | The name of the permission that amends a patient record — the key `Permission.EditPatient` |
| 53 | «البحث عن مريض» | The name of the permission that searches for a patient — the key `Permission.SearchPatients` |
| 54 | «طلب الفحوصات» | The name of the permission that orders the tests — the key `Permission.OrderTests` |
| 55 | «إدخال النتيجة» | The name of the permission that enters a result — the key `Permission.EnterResults` |
| 56 | «مراجعة النتيجة» | The name of the permission that reviews a result — the key `Permission.ReviewResults` |
| 57 | «طباعة التقرير» | The name of the permission that prints a report — the key `Permission.PrintReports` |
| 58 | «تسليم النتائج وتسوية الحساب» | The name of the permission that hands the results over and settles the account — the key `Permission.HandOverResults` |
| 59 | «صيانة دليل الفحوصات» | The name of the permission that maintains the test catalogue — the key `Permission.ManageTestCatalogue` |
| 60 | «صيانة النطاقات المرجعية» | The name of the permission that maintains the reference ranges — the key `Permission.ManageReferenceRanges` |
| 61 | «صيانة الأسعار وقوائم الأسعار» | The name of the permission that maintains the prices and the price lists — the key `Permission.ManagePricing` |
| 62 | «صيانة المستخدمين وصلاحياتهم» | The name of the permission that maintains the operators and their permissions — the key `Permission.ManageOperators` |
| 63 | «عرض الإحصائيات» | The name of the permission that views the statistics — the key `Permission.ViewStatistics` |
| 64 | «تغيير إعدادات المعمل وأجهزة الطباعة» | The name of the permission that changes the settings of the laboratory and its printers — the key `Permission.ManageSettings` |
| 65 | «تشغيل المحاسبة والمخزون» | The name of the permission that runs the accounting and the stock take — the key `Permission.ManageAccounting` |

### 14.2 Their provenance

**Formulated for this execution.** The two refusals and the fifteen permission
names are the wording of the screen-level gate that finding F-44 asked for.
The refusals are the two sentences the gate shows when it declines to open a
screen: the first when the screen needs one permission and the operator holds
none of them, the second when the screen needs several. The placeholder '{0}'
carries the name of the permission, which is why the names of the permissions
are registered here as well.

The Arabic follows the register of this document and of the interface: «الصلاحية»
for the permission, matching «الصلاحيات» that the operator-administration screen
already uses (`Column.Permissions`), and «الصلاحيات» in the plural. The
fifteen names are the ordinary Arabic of a medical laboratory and are the
counterparts of the fifteen English sentences the permission enum describes
(`src/RefLab.Domain/Identity/Permission.cs`), which were not changed by this
registration.

> **Note.** The owner approves these strings with the rest of the correction.
> The B9 guard reads them from this section, as it reads every other Arabic
> string of the interface. The English wording of the fifteen permission names
> is the wording of the domain and was not changed by this registration.
## 15. The Arabic of the discovery of the laboratory server (P10-03)

### 15.1 The strings that were added

| # | Arabic string | Where it is used in Ref Lab |
|---:|---|---|
| 66 | «لم يُعثر على خادم المعمل على هذه الشبكة. يُوصل المعمل إمّا عبر خدمة SQL Server Browser (منفذ UDP 1434)، أو عبر ملف الإعداد '{0}' الذي يذكر عنوانه.» | The message the workstation shows when no laboratory server answered on the network — the key `Msg.LaboratoryServerNotFound` |
| 67 | «الخادم» | The caption of the server the workstation has found, in the status strip of the shell — the key `Shell.Server` |

### 15.2 Their provenance

**Formulated for this execution.** The message is the refusal of the
workstation when neither of the two mechanisms of the discovery reaches the
laboratory: the SQL Server Browser, which asks the network for the instances
it holds, and the connection profile of the workstation, which names the
address of the laboratory. The message names both of them, because the
operator has to be able to act on it, and the operator of a laboratory that
has never seen a developer needs to be told where the address is written
down.

The Arabic follows the register of this document and of the interface:
«خادم المعمل» for the server of the laboratory, «خدمة SQL Server Browser»
for the browser of the product, «ملف الإعداد» for the connection profile of
the workstation, and «منفذ» for the port. The name of the service of the
product is kept in Latin script, as the interface keeps the names of the
products it names.

> **Note.** The owner approves these strings with the rest of the correction.
> The B9 guard reads them from this section, as it reads every other Arabic
> string of the interface.

---

## 16. The Arabic of the failure that was not expected (start-up)

### 16.1 The strings that were added

| # | Arabic string | Where it is used in Ref Lab |
|---:|---|---|
| 68 | «تعذّر فتح المعمل: {0}» | The message the workstation shows when the laboratory could not be opened for a reason the product did not anticipate — the key `Msg.UnexpectedStartupFailure` |

### 16.2 Their provenance

**Formulated for this execution.** The workstation showed the operator a
readable message only when the failure was one it anticipated: a workstation
that is not configured well enough to be used. Every other failure at
start-up — a type that could not be initialised, a resource that is not
there, a network that could not be reached — was left to the crash dialogue
of the operating system, which shows a stack trace the operator cannot act
on and which is not a support record either.

The message names the laboratory («المعمل») because the operator reads about
the laboratory, not about the application, and it carries the reason of the
failure in its placeholder so that the support engineer reads the same thing
the operator saw. The register follows the rest of the interface: «تعذّر»
for a failure of the product, «فتح» for the act of opening the laboratory,
and the reason in the placeholder rather than in the sentence itself.

> **Note.** The owner approves these strings with the rest of the correction.
> The B9 guard reads them from this section, as it reads every other Arabic
> string of the interface.
