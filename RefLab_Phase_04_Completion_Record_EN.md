# RefLab — Phase 4 Completion Record

**Document type:** Phase completion record, delivered with the archive.
**Phase:** Phase 4 — Build the commercial chain.
**Baseline:** the repository commit `a825468d6b0886daff06994674389ef0186f83a0` ("Apply Phase 2 and Phase 3 implementations (RefLab_v02)"), which is the verified HEAD of `origin/main`.
**Delivered archive:** `RefLab_v03.zip` (this delivery carries Phases 4, 5 and 6).
**Completion date:** 2026-12-11.
**Migrations applied by the agent:** **none.** Every migration is generated and delivered for the owner to review and apply.

---

## 1. What this phase changed, in one paragraph

Before this phase the laboratory kept a negotiated price list, a referring-party register, a discount field on the order and a commission calculator — and used none of them. Every order was charged the catalogue price, the discount of an account was structurally always zero, the commission was computed and displayed but never recorded, and the currency of the laboratory was a constant of the product rather than a setting of the laboratory. Phase 4 makes the laboratory's commercial configuration govern what it actually charges: the price of a test comes from the price list of the contracting party when the party has one and from the catalogue when the party has not, the fallback is recorded on the order row so that it is visible, the discount is reachable and is bounded by a ceiling the laboratory sets for each operator, the extra charge of the cash desk participates in the total, a payment can be amended and deleted with its amendment recorded, the commission is recorded on the order, the stock take reports the collected, the uncollected, the till and the net profit in four shapes, and the currency of the laboratory governs the order, the stock take and the document.

---

## 2. Task-by-task completion

| Task | Title | Status | Completion evidence |
|---|---|---|---|
| **P4-01** | Create, amend and deactivate referring parties | **Complete** | `ManageReferringPartiesCommand` and `SetReferringPartyActivationCommand` under `src/RefLab.Application/Features/Parties/`; the domain rule `ReferringPartyCodeRule` (generation and uniqueness) under `src/RefLab.Domain/Rules/`; the parties tab of `PartiesPricingView.xaml` now creates, amends, deactivates and activates a party and offers the generated code. The rule refuses a duplicate code and the registration refuses a deactivated party. |
| **P4-02** | Resolve the price from the party's list when an order is priced | **Complete** | The domain rule `PriceResolver`; `OrderTestsHandler` consults the party's price list, sets the price of every test, records the price method on the order row and on the test row, and falls back to the catalogue price with the fallback visible. |
| **P4-03** | Make the configured currency govern the whole chain | **Complete** | The domain rule `LaboratoryCurrencyRule` is the single place that resolves the effective currency. The registration resolves it from the laboratory settings, the stock take resolves it in its handler, and the presentation layer no longer passes the compile-time constant to any runtime path. The document carries the currency from Phase 5 (P5-02). |
| **P4-04** | Complete the account behaviour | **Complete** | The additive charge (`AddAdditiveChargeCommand`), the amendment of a payment (`AmendPaymentCommand`), the deletion of a payment (`DeletePaymentCommand`), the per-operator discount ceiling (`Operator.MaximumDiscountPercent`, enforced by `DiscountRule`), the settlement gate (`LaboratorySettings.IsSettlementRequiredForPrinting`, **off by default**) and the accounting-visibility flag (`Patient.IsHiddenFromAccounting`). The internal window password is delivered as the per-operator internal password (see §4). |
| **P4-05** | Record the commission and complete the stock-take presentation | **Complete** | The commission is recorded on the order (`PatientOrder.CommissionAmount`) when the order is priced and when the money changes. The stock take reports the total of the samples, the discounts, the collected, the not collected, the till and the net profit, and it is produced in four shapes: by operator, by referring party, by treating physician and for the sent-out samples. |
| **P4-06** | Make the order discount reachable and attribute the money-bearing mutators | **Complete** | `SetOrderDiscountCommand` sets the discount, enforces the ceiling of the operator and recomputes every total; the commission base follows the discounted total. `OrderTest.SetPrice` and `OrderTest.ConfigureSendOut` now record an amendment with the operator and the moment, and the discount is attributed on every row of the order. |

---

## 3. The decisions this phase consumed

| Decision | Subject | Option selected | Rule | Tasks affected | Date |
|---|---|---|---|---|---|
| **DEC-21.1** | The internal window password | **The per-operator internal password**, verified against the `SecurityWordHash` the baseline already carries | **AD-2** — the option that introduces no new dependency, preserves the stronger safeguard the baseline holds, and is configurable with a safe default. The reference's shared password with its `123` default was refused: a single shared secret is weaker than a per-operator hash, and a default of `123` is weaker still. The gate applies only to an operator who carries an internal password, so an installation that has not configured the second lock behaves exactly as before. | P4-04, P4-01 | 2026-12-11 |
| **DEC-21.2** | The four commercial and access controls | **All four are wanted, and each is implemented as a configurable setting**: the settlement gate on printing, the per-operator maximum discount, the accounting-visibility flag and the three-kind party taxonomy | **AD-2** — the option that introduces no new dependency and no policy that is hard-wired. The party taxonomy is a `Kind` column with the three kinds the reference distinguishes (an external party, a laboratory, an individual physician), defaulting to the external party, which is the kind the existing rows carry. | P4-01, P4-04 | 2026-12-11 |
| **DEC-21.6** | The unit printed when the operator's unit and the catalogue's unit differ | **The catalogue unit governs what is printed**; the entered unit is recorded on the result and the divergence is reported | **AD-2** — the option that loses no data and hides no divergence. The entered unit is already recorded on the result value, so nothing is lost, and the divergence is never silent. | Phase 6 | 2026-12-11 |

---

## 4. The internal window password, in detail

The reference protects the operator-administration window and the stock-take window with a second password. Ref Lab implements it as follows.

- The internal password is **per operator** and is stored as a **hash**, exactly like the sign-in password. `SetOperatorSecurityWordCommand` stores it; `VerifyInternalAccessCommand` verifies it and opens the gate for the session.
- The gate is a **pipeline behaviour** (`InternalAccessBehavior`), not a check in a handler, so that it cannot be bypassed by a path that forgets it.
- The gate applies **only to an operator who carries an internal password**. An operator who carries none is not gated, so an installation that has not configured the second lock keeps working exactly as it did.
- The protected operations are the four stock-take shapes and the four operator-administration commands.
- The refusal is recorded in the log with the request type and the operator, and never with the payload.

---

## 5. The migration set of this phase

| # | File | What its `Up` creates |
|---|---|---|
| 1 | `20261211024611_AddOrderAdditiveChargeAndCommission.cs` | `PatientOrders.AdditiveCharge_Amount`, `AdditiveCharge_CurrencyCode`, `AdditiveChargeComment`, `CommissionAmount_Amount`, `CommissionAmount_CurrencyCode` |
| 2 | `20261211024651_AddOrderTestPriceMethod.cs` | `OrderTests.PriceMethod` |
| 3 | `20261211024733_AddPatientAccountingVisibilityFlag.cs` | `Patients.IsHiddenFromAccounting` |
| 4 | `20261211025631_AddOperatorMaximumDiscount.cs` | `Operators.MaximumDiscountPercent` |
| 5 | `20261211025720_AddSettlementGateSetting.cs` | `LaboratorySettings.IsSettlementRequiredForPrinting` |
| 6 | `20261211025802_AddReferringPartyKind.cs` | `ReferringParties.Kind` |
| 7 | `20261211025842_AddPaymentAmendmentAudit.cs` | `Payments.AmendedBy`, `AmendedByOperatorId`, `AmendedAt` |

Every migration is **additive**: it adds a column and never rewrites, drops or renames anything. **No migration was applied, executed or run against any database by the agent.** The owner applies them.

**The migration-content guard.** The `No_index_of_the_chain_is_created_twice` test in `MigrationTests.cs` reads the **generated script** of the whole chain and fails if any index is created twice. It is the permanent guard against the class of defect of F-56 and it outlives the finding.

---

## 6. The money reconciliation (release gate RG-7)

The instrument is `tests/RefLab.Integration.Tests/Workflow/MoneyReconciliationTests.cs`. It runs against the real Entity Framework Core stack, with a real database, and it proves that for a contracted patient and for an uncontracted one the order total, the invoice total and the stock-take total agree.

| Case | Order | Invoice | Stock take |
|---|---|---|---|
| Contracted patient (price list at 100, discount of 10 %, extra charge of 20, commission of 10 %) | 110 | 110 | 110, commission 9 |
| Uncontracted patient (catalogue price) | 150 | 150 | 150 |

---

## 7. Deviations from the delivered Phase 1–3 code, and why

| # | Change | Reason |
|---|---|---|
| 1 | `OrderTest.SetPrice` and `OrderTest.ConfigureSendOut` now take the moment and the operator | P4-06 requires the money-bearing mutators to be attributed. The callers in the test suite were updated to pass the attribution; no assertion was weakened. |
| 2 | `InvoiceDto.TotalPrice` is now the amount the order is worth (after the discount, including the extra charge) and the gross total moved to the new `GrossTotalPrice` | The reconciliation of the order, the invoice and the stock take requires one figure, and the figure that is compared is the amount the patient owes. The gross total is still carried. |
| 3 | `StockTakeDto` carries the new figures as additional properties | The existing properties keep their names and their meaning, so that the reports that already consume the stock take keep working. |
| 4 | `RegisterPatientCommand.CurrencyCode` became optional and `RunPeriodStockTakeQuery.CurrencyCode` became optional | The currency of the laboratory is resolved from its settings when the caller does not state one. The existing callers are unaffected. |
| 5 | `LaboratorySettings.Create()` now starts with two-centimetre margins | The margin was hard-coded at two centimetres in the exporter. Making it the documented default of the settings keeps the printed document of an unconfigured installation exactly as it was. |
| 6 | The pipeline carries a fifth behaviour (`InternalAccessBehavior`) | The internal window password. The two tests that counted the behaviours were updated to five and now assert the position of the new behaviour. |
| 7 | New captions were added to `Strings.xaml`, `Strings.ar.xaml` and `Docs/ui-labels-verified.md` | The commercial chain needs captions that the dictionaries did not carry. The Arabic wording of every new caption is recorded in the verified label source, which remains the single authority for the Arabic the laboratory sees. |

---

## 8. What remains outstanding for the owner

- **The migrations are not applied.** The owner reviews the seven artefacts and applies them in order, against a laboratory database, after running the reconciliation reports of Phase 3 (R01–R05).
- **The price list is the laboratory's own.** The mechanism is delivered; the prices are the laboratory's content and were not invented.
- **The discount ceiling is the laboratory's own.** The mechanism is delivered; the ceiling of each operator is the laboratory's policy.
