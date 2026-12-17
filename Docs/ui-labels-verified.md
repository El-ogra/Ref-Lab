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

