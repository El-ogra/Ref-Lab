# Ref Lab — Final Delivery Report

**Document ID:** `RL-P6-RPT-001`
**Companion manifest:** `Docs/RL-P6-MAN-001-Final-Delivery-Manifest.md`
**Issued:** 2026-12-08

---

## 1. What this delivery did

The assignment was to complete the remaining implementation work on the project
carried in `Final_Improved_Project.zip`: the operator permission workflow, the
separation of the two password operations, the reconciliation of the catalogue
seeder, the documentation integrity, the age-scoped selection of a reference
range, and the Arabic/English interface language.

| Task | What was implemented |
|---|---|
| **A — operator permissions** | The screen now refuses to act before an operator has signed in; the operator and the submitted permission set are read before the request is sent, so a selection that changed while the request was in flight cannot be aimed at another account; the set that is displayed is the set that is submitted, and the screen says so whenever a tick changes it; the operator is re-read from the laboratory after every write. |
| **B — password authorisation** | The administrative reset refuses to aim at the signed-in operator: changing one's own password is the self-service operation, which asks for the current password. The navigation history is a stack that is emptied when the session ends, `GoBack` reports whether a screen was really returned to, and the shell ends the session through the one session helper. |
| **C — seeder reconciliation** | A dry run no longer registers a single entity with the change tracker, so it cannot be committed afterwards. The seeder detects a same-key/different-content conflict for the conversion factors and the clinical constants as well as for the other catalogues, names the fields that differ, refuses a key that the carried content holds twice, reports the refused identifiers as ranges, and keeps the extraction statistics apart from the counts of the run. |
| **D — documentation integrity** | The generated manifest now names the revision it was verified against — the fingerprint of the source tree when there is no checkout — and a new check fails when it does not. The top-level documentation is checked against the generated indexes, the historical document is excluded on purpose and the exclusion is reported, and the delivery has a manifest of its own whose hashes match the delivered files. |
| **E — age-scoped reference ranges** | An age without a unit is no longer read as years: the registration validator refuses it, the catalogue seeder refuses a row whose age unit is empty or unknown, the patient panel shows the unit that was recorded, and the resolution of a range reports accurately what it could not select. |
| **Language** | The interface has an Arabic and an English language, chosen by the operator from the shell. The language changes the text of the interface and nothing else; the clinical catalogue stays in English. |

## 2. The clinical data

Four clinical questions were left open rather than answered. They are written
down in `Docs/CLINICAL-DISCREPANCIES.md`, with the evidence that would resolve
each one:

* the haematocrit factor of the `CBCCONS` constant group — the shipped table
  holds `0` where the clinical rule catalogue states `3.3`, and the derivation
  refuses to run rather than reporting either value;
* the international normalised ratio — the standard calculation is not
  implemented, and the parameters it would need are the laboratory's own to
  configure;
* the interpretation of a qualitative result — no universal rule that a
  positive result is abnormal;
* the unit of an age — never assumed.

## 3. What was not done, and why

| | |
|---|---|
| **The INR is not reportable** | The mean normal prothrombin time and the sensitivity index are reagent-specific, and the evidence does not establish which values apply to which reagent. The capability to configure them is preserved; the reporting of the result is not offered. |
| **The Arabic interface is partial** | The Arabic wording of a label may only come from `Docs/ui-labels-verified.md`. Every label that document approves is in Arabic; the labels it does not cover keep their English wording, because inventing Arabic wording for them is not allowed. |
| **The default currency of a new order is EGP** | The currency of an order is a field of the order and the operator can change it, but the value a new order starts with is a constant of the presentation layer. Making it a laboratory setting needs a change of the laboratory-settings table and therefore a migration, which this delivery does not carry. |
| **The 30 presentation tests are not executed here** | The presentation test project targets the Windows desktop runtime, which the build agent does not have. The tests are compiled and delivered; they run on a Windows workstation. |
| **No migration was created** | No schema change was needed by the work. The clinical catalogue is unchanged, and the laboratory's own content is never overwritten by the seeder. |

## 4. The verification

```
dotnet build RefLab.sln -c Release      # 0 errors, 0 warnings
DOTNET_ROLL_FORWARD=Major dotnet test RefLab.sln -c Release
python scripts/kb_build.py              # exit 0
python scripts/kb_check.py              # SUCCESS, 26 legacy warnings, 0 failures
python tools/verify_manifest.py --root . --manifest Docs/RL-P6-MAN-001-Final-Delivery-Manifest.md
```

The knowledge-base check reports **26 warnings**, all of them of the kind
`[V2]`, and all of them about the two legacy documents `Docs/KB/legacy/`
naming identifiers of the reference laboratory system that are not identifiers of
this one. They are legacy warnings, not failures: the check exits with
SUCCESS and no check failed.

