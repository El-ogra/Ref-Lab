# Ref-Lab — Application, Infrastructure & scripts read-only inspection

**Repo:** `/workspace/work/repo/Ref-Lab` · **Commit:** `c61ed014ea07bf4394361dd1d0e34f0142aa3a4b` (branch `main`)
**Method:** read / grep / glob only. No file modified (`git status --porcelain` empty at end). No `dotnet`, no `dotnet ef`, and no script under `scripts/` was executed. Counts were reproduced by re-implementing the generator's own regexes in an out-of-repo scratch script (`/workspace/work/analysis/`).

---

## 0. Headline answers

| Question | Answer |
|---|---|
| How many use cases exist at this commit? | **79** (52 commands, 27 queries, 14 feature areas) |
| Is `EXPECTED_TOTAL = 78` correct? | **No — it is off by one.** `scripts/generate_use_case_inventory.py:27` must be `79`. Today the script prints `use cases found: 79 (expected 78)` and exits **1**. |
| Was the previous handoff's "79" right? | **Yes.** 79 is the true count and matches the KB's own generated index. |
| Do `Docs/` and `.kb-backup/` inventories agree? | **No** — and neither matches the source. `Docs/USE_CASE_INVENTORY.md` = **74** (stale), `.kb-backup/USE_CASE_INVENTORY.md` = **70** (older), source = **79**, `Docs/KB/generated/usecase-index.csv` = **79** (current). |

---

## 1. APPLICATION LAYER — `src/RefLab.Application/` (129 `.cs`)

### 1.1 Folder layout

```text
src/RefLab.Application/
├── RefLab.Application.csproj          (1)  MediatR 12.5.0, FluentValidation 11.11.0
├── ApplicationServiceCollectionExtensions.cs (1)  DI wiring — the only file outside a folder
├── Abstractions/     (8)  ports to the outside world
├── Behaviors/        (4)  MediatR pipeline behaviours
├── Common/          (10)  exceptions, result types, report models
├── Features/        (92)  14 feature areas
└── Validation/      (14)  FluentValidation validators
```

Public type declarations in `Features/`: **214** = 79 request records + 79 handler classes + **56 DTO/other types** (49 of them in `Dtos.cs` files, 7 declared inline in use-case files: `Catalogue/GetClinicalRuleDefinitions.cs`, `Catalogue/GetTestProfile.cs`, `Results/EnterResultAndIssueReport.cs`, `Results/PrintPatientResultReport.cs` ×3, `Results/PrintResultReport.cs`). Exactly **one request record per file** and exactly **79** `IRequestHandler<` implementations.

### 1.2 COMPLETE use-case enumeration — 79 (52 commands / 27 queries)

All paths are `src/RefLab.Application/Features/<Area>/<File>.cs`.

**Auditing — 2 (1 cmd / 1 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 1 | `GetPrintAuditTrailQuery` | Query | Auditing/GetPrintAuditTrail.cs | GetPrintAuditTrailHandler | `PagedResult<PrintAuditDto>` |
| 2 | `RecordAttendanceCommand` | Command | Auditing/RecordAttendance.cs | RecordAttendanceHandler | `AttendanceEntryDto` |

**Billing — 7 (2 cmd / 5 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 3 | `ComputeCommissionQuery` | Query | Billing/ComputeCommission.cs | ComputeCommissionHandler | `CommissionDto` |
| 4 | `GetPaymentsQuery` | Query | Billing/GetPayments.cs | GetPaymentsHandler | `IReadOnlyList<PaymentDto>` |
| 5 | `GetReferringPartiesQuery` | Query | Billing/GetReferringParty.cs *(file name ≠ use case name)* | GetReferringPartiesHandler | `IReadOnlyList<ReferringPartyDto>` |
| 6 | `RecordPaymentCommand` | Command | Billing/RecordPayment.cs | RecordPaymentHandler | `PaymentDto` |
| 7 | `RunPeriodStockTakeQuery` | Query | Billing/RunPeriodStockTake.cs | RunPeriodStockTakeHandler | `StockTakeDto` |
| 8 | `RunStockTakeByPhysicianOrPartyQuery` | Query | Billing/RunStockTakeByPhysicianOrParty.cs | RunStockTakeByPhysicianOrPartyHandler | `StockTakeDto` |
| 9 | `SetDefaultAccountTypeCommand` | Command | Billing/SetDefaultAccountType.cs | SetDefaultAccountTypeHandler | `LaboratorySettingsDto` |

**Catalogue — 12 (8 cmd / 4 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 10 | `CreateReferenceRangeCommand` | Command | Catalogue/CreateReferenceRange.cs | CreateReferenceRangeHandler | `ReferenceRangeDto` |
| 11 | `CreateTestDefinitionCommand` | Command | Catalogue/CreateTestDefinition.cs | CreateTestDefinitionHandler | `TestDefinitionDto` |
| 12 | `CreateTestGroupCommand` | Command | Catalogue/CreateTestGroup.cs | CreateTestGroupHandler | `ClinicalSubGroupDto` |
| 13 | `GetClinicalRuleDefinitionsQuery` | Query | Catalogue/GetClinicalRuleDefinitions.cs | GetClinicalRuleDefinitionsHandler | `IReadOnlyList<ClinicalRuleDefinitionDto>` |
| 14 | `GetReferenceRangeForPatientQuery` | Query | Catalogue/GetReferenceRangeForPatient.cs | GetReferenceRangeForPatientHandler | `ReferenceRangeDto` |
| 15 | `GetTestCatalogueQuery` | Query | Catalogue/GetTestCatalogue.cs | GetTestCatalogueHandler | `PagedResult<TestDefinitionDto>` |
| 16 | `GetTestProfileQuery` | Query | Catalogue/GetTestProfile.cs | GetTestProfileHandler | `TestProfileDto` |
| 17 | `ManageAbbreviationsCommand` | Command | Catalogue/ManageAbbreviations.cs | ManageAbbreviationsHandler | `AbbreviationDto` |
| 18 | `ManageClinicalSubGroupsCommand` | Command | Catalogue/ManageClinicalSubGroups.cs | ManageClinicalSubGroupsHandler | `ClinicalSubGroupDto` |
| 19 | `ManageUnitsAndConversionsCommand` | Command | Catalogue/ManageUnitsAndConversions.cs | ManageUnitsAndConversionsHandler | `UnitsAndConversionsDto` |
| 20 | `UpdateReferenceRangeCommand` | Command | Catalogue/UpdateReferenceRange.cs | UpdateReferenceRangeHandler | `ReferenceRangeDto` |
| 21 | `UpdateTestDefinitionCommand` | Command | Catalogue/UpdateTestDefinition.cs | UpdateTestDefinitionHandler | `TestDefinitionDto` |

**Configuration — 6 (5 cmd / 1 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 22 | `ConfigureConnectionReceiptCommand` | Command | Configuration/ConfigureConnectionReceipt.cs | ConfigureConnectionReceiptHandler | `LaboratorySettingsDto` |
| 23 | `ConfigureLaboratorySettingsCommand` | Command | Configuration/ConfigureLaboratorySettings.cs | ConfigureLaboratorySettingsHandler | `LaboratorySettingsDto` |
| 24 | `CreatePhysiologicalConditionCommand` | Command | Configuration/CreatePhysiologicalCondition.cs | CreatePhysiologicalConditionHandler | `PhysiologicalConditionDto` |
| 25 | `CustomiseReportLayoutCommand` | Command | Configuration/CustomiseReportLayout.cs | CustomiseReportLayoutHandler | `LaboratorySettingsDto` |
| 26 | `GetPhysiologicalConditionsQuery` | Query | Configuration/GetPhysiologicalConditions.cs | GetPhysiologicalConditionsHandler | `IReadOnlyList<PhysiologicalConditionDto>` |
| 27 | `UpdatePhysiologicalConditionCommand` | Command | Configuration/UpdatePhysiologicalCondition.cs | UpdatePhysiologicalConditionHandler | `PhysiologicalConditionDto` |

**Derivation — 4 (0 cmd / 4 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 28 | `DeriveHematocritQuery` | Query | Derivation/DeriveHematocrit.cs | DeriveHematocritHandler | `DerivationResultDto` |
| 29 | `DeriveHemoglobinPercentageQuery` | Query | Derivation/DeriveHemoglobinPercentage.cs | DeriveHemoglobinPercentageHandler | `DerivationResultDto` |
| 30 | `DeriveInternationalSensitivityIndexQuery` | Query | Derivation/DeriveInternationalSensitivityIndex.cs | DeriveInternationalSensitivityIndexHandler | `DerivationResultDto` |
| 31 | `InterpolateProthrombinControlQuery` | Query | Derivation/InterpolateProthrombinControl.cs | InterpolateProthrombinControlHandler | `DerivationResultDto` |

**Identity — 6 (5 cmd / 1 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 32 | `AssignOperatorPermissionsCommand` | Command | Identity/AssignOperatorPermissions.cs | AssignOperatorPermissionsHandler | `OperatorDto` |
| 33 | `ChangePasswordCommand` | Command | Identity/ChangePassword.cs | ChangePasswordHandler | `NoResult` |
| 34 | `CreateOperatorCommand` | Command | Identity/CreateOperator.cs | CreateOperatorHandler | `OperatorDto` |
| 35 | `GetOperatorsQuery` | Query | Identity/GetOperators.cs | GetOperatorsHandler | `IReadOnlyList<OperatorDto>` |
| 36 | `SignInCommand` | Command | Identity/SignIn.cs | SignInHandler | `SignInResultDto` |
| 37 | `UpdateOperatorCommand` | Command | Identity/UpdateOperator.cs | UpdateOperatorHandler | `OperatorDto` |

**Microbiology — 4 (3 cmd / 1 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 38 | `GetCultureResultsQuery` | Query | Microbiology/GetCultureResults.cs | GetCultureResultsHandler | `IReadOnlyList<CultureResultDto>` |
| 39 | `ManageAntibioticCatalogueCommand` | Command | Microbiology/ManageAntibioticCatalogue.cs | ManageAntibioticCatalogueHandler | `AntibioticDto` |
| 40 | `ManageFarmResultsCommand` | Command | Microbiology/ManageFarmResults.cs | ManageFarmResultsHandler | `FarmTransactionDto` |
| 41 | `RecordCultureResultCommand` | Command | Microbiology/RecordCultureResult.cs | RecordCultureResultHandler | `CultureResultDto` |

**Parties — 3 (3 cmd / 0 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 42 | `ManagePriceListsCommand` | Command | Parties/ManagePriceLists.cs | ManagePriceListsHandler | `PriceListDto` |
| 43 | `ManageTreatingPhysiciansCommand` | Command | Parties/ManageTreatingPhysicians.cs | ManageTreatingPhysiciansHandler | `TreatingPhysicianDto` |
| 44 | `PrintPriceListCommand` | Command | Parties/PrintPriceList.cs | PrintPriceListHandler | `RenderedDocumentDto` |

**Patients — 9 (4 cmd / 5 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 45 | `AllocateOrderIdentifierQuery` | Query | Patients/AllocateOrderIdentifier.cs | AllocateOrderIdentifierHandler | `OrderIdentifierDto` |
| 46 | `AttachOrderIdentifierCommand` | Command | Patients/AttachOrderIdentifier.cs | AttachOrderIdentifierHandler | `OrderIdentifierDto` |
| 47 | `AttachPatientPictureCommand` | Command | Patients/AttachPatientPicture.cs | AttachPatientPictureHandler | `PatientPictureDto` |
| 48 | `FollowUpCaseQuery` | Query | Patients/FollowUpCase.cs | FollowUpCaseHandler | `IReadOnlyList<CaseFollowUpDto>` |
| 49 | `GeneratePatientBarcodeCommand` | Command | Patients/GeneratePatientBarcode.cs | GeneratePatientBarcodeHandler | `BarcodeDto` |
| 50 | `GetPatientHistoryQuery` | Query | Patients/GetPatientHistory.cs | GetPatientHistoryHandler | `IReadOnlyList<PatientHistoryDto>` |
| 51 | `GetPatientOrderQuery` | Query | Patients/GetPatientOrder.cs | GetPatientOrderHandler | `PatientOrderDto` |
| 52 | `RegisterPatientCommand` | Command | Patients/RegisterPatient.cs | RegisterPatientHandler | `PatientOrderDto` |
| 53 | `SearchPatientsQuery` | Query | Patients/SearchPatients.cs | SearchPatientsHandler | `PagedResult<PatientDto>` |

**Reporting — 6 (6 cmd / 0 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 54 | `ConfigurePrintersCommand` | Command | Reporting/ConfigurePrinters.cs | ConfigurePrintersHandler | `LaboratorySettingsDto` |
| 55 | `ConfigureReportHeaderFooterCommand` | Command | Reporting/ConfigureReportHeaderFooter.cs | ConfigureReportHeaderFooterHandler | `LaboratorySettingsDto` |
| 56 | `PrintPatientIdCardCommand` | Command | Reporting/PrintPatientIdCard.cs | PrintPatientIdCardHandler | `IdCardDto` |
| 57 | `PrintPatientInvoiceCommand` | Command | Reporting/PrintPatientInvoice.cs | PrintPatientInvoiceHandler | `InvoiceDto` |
| 58 | `ProduceConsolidatedReportCommand` | Command | Reporting/ProduceConsolidatedReport.cs | ProduceConsolidatedReportHandler | `ConsolidatedReportDto` |
| 59 | `ProduceEmptyReportCommand` | Command | Reporting/ProduceEmptyReport.cs | ProduceEmptyReportHandler | `EmptyReportDto` |

**Results — 11 (9 cmd / 2 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 60 | `EnterAdditionalResultCommand` | Command | Results/EnterAdditionalResult.cs | EnterAdditionalResultHandler | `OrderTestDto` |
| 61 | `EnterDerivedRatioCommand` | Command | Results/EnterDerivedRatio.cs | EnterDerivedRatioHandler | `OrderTestDto` |
| 62 | `EnterResultCommand` | Command | Results/EnterResult.cs | EnterResultHandler | `OrderTestDto` |
| 63 | `EnterResultAndIssueReportCommand` | Command | Results/EnterResultAndIssueReport.cs | EnterResultAndIssueReportHandler | `EnterResultAndIssueReportDto` |
| 64 | `GetCriticalValuesQuery` | Query | Results/GetCriticalValues.cs | GetCriticalValuesHandler | `CriticalValueDto` |
| 65 | `GetMethodSheetQuery` | Query | Results/GetMethodSheet.cs | GetMethodSheetHandler | `MethodSheetDto` |
| 66 | `HandOverResultsCommand` | Command | Results/HandOverResults.cs | HandOverResultsHandler | `IReadOnlyList<OrderTestDto>` |
| 67 | `OrderTestsCommand` | Command | Results/OrderTests.cs | OrderTestsHandler | `IReadOnlyList<OrderTestDto>` |
| 68 | `PrintPatientResultReportCommand` | Command | Results/PrintPatientResultReport.cs | PrintPatientResultReportHandler | `PatientResultReportDto` |
| 69 | `PrintResultReportCommand` | Command | Results/PrintResultReport.cs | PrintResultReportHandler | `PrintResultReportDto` |
| 70 | `ReviewResultCommand` | Command | Results/ReviewResult.cs | ReviewResultHandler | `OrderTestDto` |

**SendOut — 5 (4 cmd / 1 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 71 | `CreateSendOutRequestCommand` | Command | SendOut/CreateSendOutRequest.cs | CreateSendOutRequestHandler | `SendOutRequestDto` |
| 72 | `DispatchSendOutSampleCommand` | Command | SendOut/DispatchSendOutSample.cs | DispatchSendOutSampleHandler | `SendOutState` |
| 73 | `GetSendOutQueueQuery` | Query | SendOut/GetSendOutQueue.cs | GetSendOutQueueHandler | `IReadOnlyList<SendOutRequestDto>` |
| 74 | `SettleSendOutSampleCommand` | Command | SendOut/SettleSendOutSample.cs | SettleSendOutSampleHandler | `SendOutState` |
| 75 | `SplitOrWithdrawSampleCommand` | Command | SendOut/SplitOrWithdrawSample.cs | SplitOrWithdrawSampleHandler | `SampleDispositionDto` |

**Statistics — 2 (0 cmd / 2 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 76 | `GetLaboratoryStatisticsQuery` | Query | Statistics/GetLaboratoryStatistics.cs | GetLaboratoryStatisticsHandler | `LaboratoryStatisticsDto` |
| 77 | `GetPerformanceStatisticsQuery` | Query | Statistics/GetPerformanceStatistics.cs | GetPerformanceStatisticsHandler | `PerformanceStatisticsDto` |

**Worksheets — 2 (2 cmd / 0 qry)**

| # | Use case | Kind | File | Handler | Response |
|---|---|---|---|---|---|
| 78 | `BuildPatientGroupWorkSheetCommand` | Command | Worksheets/BuildPatientGroupWorkSheet.cs | BuildPatientGroupWorkSheetHandler | `WorkSheetDto` |
| 79 | `BuildTestGroupWorkSheetCommand` | Command | Worksheets/BuildTestGroupWorkSheet.cs | BuildTestGroupWorkSheetHandler | `WorkSheetDto` |

**Non-use-case files in `Features/` (13):** 12 `*Dtos.cs` (Auditing, Billing, Catalogue, Configuration, Identity, Microbiology, Microbiology/FarmDtos, Patients, Results, SendOut, Statistics, Worksheets — **Parties and Reporting have no Dtos.cs**) + `Results/LaboratoryReportBuilder.cs` (146 lines, added in the last commit; a shared builder consumed by `EnterResultAndIssueReport` and `PrintResultReport`).

### 1.3 MediatR / CQRS wiring

`src/RefLab.Application/ApplicationServiceCollectionExtensions.cs` — the single registration point:
- `services.AddMediatR(configuration => { RegisterServicesFromAssembly(assembly); AddOpenBehavior(...) ×4 })`
- `services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true)`

**Pipeline behaviours (4, registered in this order → execution order):**

| Order | Behaviour | File | Effect |
|---|---|---|---|
| 1 | `ValidationBehavior<TRequest,TResponse>` | Behaviors/ValidationBehavior.cs | Runs all `IValidator<TRequest>` in parallel; collects error messages; throws `RequestValidationException(failures)` |
| 2 | `AuthorizationBehavior<TRequest,TResponse>` | Behaviors/AuthorizationBehavior.cs | If the request implements `IRequirePermission` (declared in this same file) and the operator lacks the permission → `ForbiddenException` |
| 3 | `LoggingBehavior<TRequest,TResponse>` | Behaviors/LoggingBehavior.cs | `Stopwatch`; LogInformation start + duration; LogError + rethrow on failure |
| 4 | `DomainExceptionBehavior<TRequest,TResponse>` | Behaviors/DomainExceptionBehavior.cs | Catches `RefLab.Domain.Exceptions.DomainException` → rethrows as `ConflictException` (domain exceptions never escape the layer) |

- **Interceptors / pre-processors / post-processors: none.** Zero hits for `IRequestInterceptor`, `IRequestPreProcessor`, `IRequestPostProcessor`, `IStreamPipelineBehavior`.
- **Notifications / domain events: none.** Zero `IDomainEvent` types in `RefLab.Domain`; no `INotification` handler in Application.
- **Mapping: no mapping library.** No AutoMapper/Mapster package or reference anywhere in `src/`. Mapping is hand-written — DTOs expose static `FromDomain(...)` factories (e.g. `Features/Patients/Dtos.cs:37`) and handlers project inline LINQ.

**Validators (FluentValidation):** **77** validator classes across 14 files in `Validation/`. Per-file counts: Auditing 2, Billing 7, Catalogue 11, Configuration 5, Derivation 4, Identity 6, Microbiology 4, Parties 3, PatientValidators.cs 9, Reporting 6, ResultValidators.cs 11, SendOut 5, Statistics 2, WorksheetValidators.cs 2.
**Two use cases have no validator** (both new in the last commit): `GetClinicalRuleDefinitionsQuery` and `GetPhysiologicalConditionsQuery`. Every validator class maps to exactly one use case; there are no orphan validators.

### 1.4 Application-level abstractions — 8 interfaces in `Abstractions/`

| Interface | File | Purpose | Infrastructure implementation |
|---|---|---|---|
| `IAppDbContext` | Abstractions/IAppDbContext.cs | Read side: `IQueryable<T> Set<T>()` — deliberately *not* `DbSet<T>` so Application never sees EF | `RefLabDbContext` (explicit impl) |
| `IUnitOfWork` | Abstractions/IUnitOfWork.cs | Write side: `Add/Update/Remove/SaveChangesAsync` | `RefLabDbContext` (explicit impl) |
| `ICurrentUser` | Abstractions/ICurrentUser.cs | `OperatorId`, `OperatorName`, `IsAuthenticated`, `HasPermission(Permission)` | `Infrastructure/Session/SessionCurrentUser.cs` |
| `IClock` | Abstractions/IClock.cs | `DateTimeOffset UtcNow` | `Infrastructure/Time/SystemClock.cs` |
| `IPasswordHasher` | Abstractions/IPasswordHasher.cs | `Hash` / `Verify` | `Infrastructure/Security/Pbkdf2PasswordHasher.cs` |
| `IPdfExporter` | Abstractions/IPdfExporter.cs | `ExportAsync(ReportDocument, dir) → ExportedDocument` | `Infrastructure/Reports/QuestPdfExporter.cs` |
| `IReportRenderer` | Abstractions/IReportRenderer.cs | `RenderLaboratoryReport(ReportRenderRequest) → ReportDocument` | `Infrastructure/Reports/QuestPdfReportRenderer.cs` |
| `IPrintSequenceGenerator` | Abstractions/IPrintSequenceGenerator.cs | `long Next()` | `Infrastructure/Reports/PrintSequenceGenerator.cs` |

The architectural invariant is stated in `RefLab.Application.csproj`: the Application layer must not reference a persistence engine; `IAppDbContext` exposes `IQueryable<T>` for that reason.

### 1.5 DTOs, result types, shared contracts

- **Request contracts**: `public sealed record XCommand(...) : IRequest<TResponse>` (plus `IRequirePermission` where a permission is needed). **51 of 79** use cases require a permission.
- **Response contracts**: hand-written DTO records; `PagedResult<T>` for 3 queries (`GetPrintAuditTrailQuery`, `GetTestCatalogueQuery`, `SearchPatientsQuery`); `NoResult` for 1 (`ChangePasswordCommand`); the rest return a DTO or `IReadOnlyList<Dto>`.
- **`Common/` (10 files)**: `ApplicationException` (abstract base), `NotFoundException`, `ConflictException`, `ForbiddenException`, `ConcurrencyException`, `RequestValidationException` (all exceptions), `NoResult`, `PageRequest` (`MaximumPageSize = 200`, `Skip`/`Take`/`First()`), `PagedResult<T>` (`TotalPages`, `HasPreviousPage`, `HasNextPage`, `Map<>`), `ReportModels.cs` (`ReportRow`, `ReportSection`, `ReportDocument`, `ReportRenderRequest`, `ExportedDocument`, `RenderedDocumentDto`).

### 1.6 Exception types & error-handling conventions

| Exception | File | Shape |
|---|---|---|
| `ApplicationException` (abstract) | Common/ApplicationException.cs | Base of every Application-layer exception; separates expected operational failure from infrastructure fault |
| `NotFoundException` | Common/NotFoundException.cs | `(string entityName, object key)`; exposes `EntityName`, `Key` |
| `ConflictException` | Common/ConflictException.cs | `(string message)` |
| `ForbiddenException` | Common/ForbiddenException.cs | `(string message)` |
| `ConcurrencyException` | Common/ConcurrencyException.cs | `(string entityName, object key)`; exposes `EntityName`, `Key` |
| `RequestValidationException` | Common/RequestValidationException.cs | `(IReadOnlyList<string> errors)`; exposes `Errors` |

Conventions observed: Domain exceptions never escape (translated by `DomainExceptionBehavior`); handlers use `?? throw new NotFoundException(nameof(Entity), id)`; `SaveChangesAsync` is only ever reached via `_unitOfWork.SaveChangesAsync` (0 violations); the Application layer contains **no** `DbContext` usage (the word appears only in the `IAppDbContext` interface name).

---

## 2. INFRASTRUCTURE LAYER — `src/RefLab.Infrastructure/` (29 `.cs`)

### 2.1 Folder layout

```text
src/RefLab.Infrastructure/
├── RefLab.Infrastructure.csproj          (1)  EF Core 8.0.33 (+Design/Relational/SqlServer), QuestPDF 2026.9.1
├── InfrastructureServiceCollectionExtensions.cs (1)
├── Persistence/
│   ├── RefLabDbContext.cs                 (1)  28 DbSet + 28 Configure*()
│   ├── RefLabDbContextFactory.cs          (1)  design-time factory
│   ├── DatabaseInitializer.cs             (1)  operator tool
│   ├── Configurations/                    (6)  Billing, ClinicalKnowledge, Identity, Operational, Patient, ValueObject
│   ├── Converters/PersistenceConverters.cs (1)
│   └── Migrations/                       (11)  5 migrations × 2 + model snapshot
├── Reports/                               (4)  PrintSequenceGenerator, QuestPdfExporter, QuestPdfReportRenderer, ReportBranding
├── Security/Pbkdf2PasswordHasher.cs       (1)
├── Session/SessionCurrentUser.cs          (1)
└── Time/SystemClock.cs                    (1)
```

### 2.2 EF Core

- **One DbContext**: `RefLabDbContext : DbContext, IAppDbContext, IUnitOfWork` — `Persistence/RefLabDbContext.cs`. Both Application interfaces are implemented **explicitly** (`IQueryable<T> IAppDbContext.Set<T>()` etc.), so Application only ever sees `IQueryable<T>`.
- **28 `DbSet<T>`** and **28 `modelBuilder.Configure*()`** calls in `OnModelCreating` — 1:1.
- **Entity configurations are NOT `IEntityTypeConfiguration<T>` classes.** Zero occurrences of `IEntityTypeConfiguration` in the whole of `src/`. Mapping uses **static extension methods on `ModelBuilder`** (e.g. `public static void ConfigurePayment(this ModelBuilder modelBuilder)` at `Persistence/Configurations/BillingConfigurations.cs:14`) — 28 methods across 6 files.

**Complete mapped-entity / table list — 28 tables** (from `Persistence/Migrations/RefLabDbContextModelSnapshot.cs`: 28 `b.ToTable(...)` calls, cross-checked against the `Configure*()` calls and the `InitialCreate` migration):

| # | Table | Entity (Domain) | DbSet property | Config file |
|---|---|---|---|---|
| 1 | `Operators` | `RefLab.Domain.Identity.Operator` | Operators | IdentityConfigurations.cs |
| 2 | `LaboratorySettings` | `RefLab.Domain.Configuration.LaboratorySettings` | LaboratorySettings | IdentityConfigurations.cs |
| 3 | `TestDefinitions` | `RefLab.Domain.ClinicalKnowledge.TestDefinition` | TestDefinitions | ClinicalKnowledgeConfigurations.cs |
| 4 | `ReferenceRanges` | `RefLab.Domain.ClinicalKnowledge.ReferenceRange` | ReferenceRanges | ClinicalKnowledgeConfigurations.cs |
| 5 | `ClinicalConstants` | `RefLab.Domain.ClinicalKnowledge.ClinicalConstant` | ClinicalConstants | ClinicalKnowledgeConfigurations.cs |
| 6 | `ClinicalSubGroups` | `RefLab.Domain.ClinicalKnowledge.ClinicalSubGroup` | ClinicalSubGroups | ClinicalKnowledgeConfigurations.cs |
| 7 | `PhysiologicalConditions` | `RefLab.Domain.ClinicalKnowledge.PhysiologicalCondition` | PhysiologicalConditions | ClinicalKnowledgeConfigurations.cs |
| 8 | `TestUnits` | `RefLab.Domain.ClinicalKnowledge.TestUnit` | TestUnits | ClinicalKnowledgeConfigurations.cs |
| 9 | `ConversionFactors` | `RefLab.Domain.ClinicalKnowledge.ConversionFactor` | ConversionFactors | ClinicalKnowledgeConfigurations.cs |
| 10 | `Abbreviations` | `RefLab.Domain.ClinicalKnowledge.Abbreviation` | Abbreviations | ClinicalKnowledgeConfigurations.cs |
| 11 | `ProthrombinControlCalibrations` | `RefLab.Domain.ClinicalKnowledge.ProthrombinControlCalibration` | ProthrombinControlCalibrations | ClinicalKnowledgeConfigurations.cs |
| 12 | `Patients` | `RefLab.Domain.Patients.Patient` | Patients | PatientConfigurations.cs |
| 13 | `PatientOrders` | `RefLab.Domain.Patients.PatientOrder` | PatientOrders | PatientConfigurations.cs |
| 14 | `OrderTests` | `RefLab.Domain.Patients.OrderTest` | OrderTests | PatientConfigurations.cs |
| 15 | `PatientHistories` | `RefLab.Domain.Patients.PatientHistory` | PatientHistories | PatientConfigurations.cs |
| 16 | `PatientPictures` | `RefLab.Domain.Patients.PatientPicture` | PatientPictures | PatientConfigurations.cs |
| 17 | `Payments` | `RefLab.Domain.Billing.Payment` | Payments | BillingConfigurations.cs |
| 18 | `PriceLists` | `RefLab.Domain.Billing.PriceList` | PriceLists | BillingConfigurations.cs |
| 19 | `ReferringParties` | `RefLab.Domain.Billing.ReferringParty` | ReferringParties | BillingConfigurations.cs |
| 20 | `TreatingPhysicians` | `RefLab.Domain.Billing.TreatingPhysician` | TreatingPhysicians | BillingConfigurations.cs |
| 21 | `Antibiotics` | `RefLab.Domain.Microbiology.Antibiotic` | Antibiotics | OperationalConfigurations.cs |
| 22 | `CultureResults` | `RefLab.Domain.Microbiology.CultureResult` | CultureResults | OperationalConfigurations.cs |
| 23 | `SendOutRequests` | `RefLab.Domain.SendOut.SendOutRequest` | SendOutRequests | OperationalConfigurations.cs |
| 24 | `SampleDispositions` | `RefLab.Domain.SendOut.SampleDisposition` | SampleDispositions | OperationalConfigurations.cs |
| 25 | `PrintAudits` | `RefLab.Domain.Auditing.PrintAudit` | PrintAudits | OperationalConfigurations.cs |
| 26 | `AttendanceEntries` | `RefLab.Domain.Auditing.AttendanceEntry` | AttendanceEntries | OperationalConfigurations.cs |
| 27 | `Farms` | `RefLab.Domain.Farming.Farm` | Farms | OperationalConfigurations.cs |
| 28 | `FarmTransactions` | `RefLab.Domain.Farming.FarmTransaction` | FarmTransactions | OperationalConfigurations.cs |

Value objects are mapped as **owned types** through shared helpers in `Persistence/Configurations/ValueObjectConfigurations.cs` (`ConfigureMoney<T>`, `ConfigurePercentage<T>`, `ConfigureCriticalInterval<T>`, `ConfigureAgeBand<T>`, `ConfigureReferenceInterval<T>`, `ConfigureResultValue<T>`, `ConfigureOrderIdentifier<T>`) — they occupy columns inside the owning table and add no `ToTable` (the snapshot has 42 `modelBuilder.Entity("` declarations vs 28 `ToTable` calls; `OwnedNavigationBuilder` count in the snapshot = 0 because owned types are declared inline via `b.OwnsOne(...)`). Value-object ↔ column conversion lives in `Persistence/Converters/PersistenceConverters.cs` (`PatientIdConverter`, `NullableStringListConverter`, JSON-backed lists).

### 2.3 Migrations — 5 migrations + 1 snapshot (11 `.cs`)

| Migration file | Timestamp | What it adds |
|---|---|---|
| `20261110103458_InitialCreate.cs` | 2026-11-10 10:34:58 | **27 tables** (all but `PhysiologicalConditions`), primary keys, foreign keys, indexes |
| `20261111083113_AddReportFooterAndLayoutText.cs` | 2026-11-11 08:31:13 | `LaboratorySettings.LayoutText` nvarchar(2048), `LaboratorySettings.ReportFooterText` nvarchar(2048) |
| `20261111122338_AddReportBrandingAndSampleOrigin.cs` | 2026-11-11 12:23:38 | `OrderTests.SampleTakenOutsideLab` bit; `LaboratorySettings`: `DoctorName` nvarchar(128), `DoctorSignature` nvarchar(512), `HeadingMode` int, `LabLogoPath` nvarchar(2048), `LogoHeightPx` int, `LogoWidthPx` int, `ReportLogoPath` nvarchar(2048), `ThanksText` |
| `20261129163335_AddReferenceRangePhysiologicalCondition.cs` | 2026-11-29 16:33:35 | `ReferenceRanges.ConditionCode` nvarchar(16), `Patients.ConditionCode` nvarchar(16), `OrderTests.ReferenceSnapshot_BandKind` int, `OrderTests.ReferenceSnapshot_ConditionCode` nvarchar(16) |
| `20261206134727_AddPhysiologicalConditionCatalogue.cs` | 2026-12-06 13:47:27 | **Creates table `PhysiologicalConditions`** (Id int PK, Code nvarchar(16), DisplayName nvarchar(128), IsActive bit, SortOrder int) + unique index `IX_PhysiologicalConditions_Code` + index `IX_PhysiologicalConditions_SortOrder` |
| `RefLabDbContextModelSnapshot.cs` | — | Current model snapshot: 28 `ToTable`, 42 entity declarations |

Each migration ships with an `.Designer.cs` sibling (5 + 5 + snapshot = 11 files). Every `Up` has a matching `Down`. `DatabaseInitializer` (`Persistence/DatabaseInitializer.cs`) applies pending migrations via `GetPendingMigrationsAsync` + `MigrateAsync`; it is registered in DI but **never resolved by the shell** (owner-gated operation — asserted by `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs:362`).

### 2.4 Connection-string configuration

- **There is no `appsettings.json` anywhere in the repository** (`find . -name 'appsettings*.json'` → 0 results; only `Directory.Build.props` and `global.json`).
- Resolution order (documented in `Docs/KB/CONVENTIONS.md` §18): **explicit argument → `REFLAB_CONNECTION_STRING` env var → fallback**.
  - Runtime: `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs:40` (`public const string ConnectionStringVariable = "REFLAB_CONNECTION_STRING"`) and `ResolveConnectionString` at the bottom of the same file; fallback `Server=(localdb)\\mssqllocaldb;Database=RefLab;Trusted_Connection=True;TrustServerCertificate=True`.
  - Design-time (EF tools/migrations): `src/RefLab.Infrastructure/Persistence/RefLabDbContextFactory.cs:26` — same variable name, same LocalDB fallback; the factory never touches a live DB, it only shapes the model.
  - SQL Server is the production provider: `AddPersistenceLayer(IServiceCollection, string connectionString)` → `UseSqlServer(...)`; a second overload `AddPersistenceLayer(Action<DbContextOptionsBuilder>)` exists for the integration tests (in-memory SQLite).

### 2.5 External service / integration adapters

| Adapter | File | What it does |
|---|---|---|
| `QuestPdfReportRenderer` | Reports/QuestPdfReportRenderer.cs | Implements `IReportRenderer`; renders the A4 PDF document model via QuestPDF (Community license) |
| `QuestPdfExporter` | Reports/QuestPdfExporter.cs | Implements `IPdfExporter`; writes the PDF to disk, builds the filename, reads an optional lab logo (a missing/unreadable logo does not stop the document) |
| `ReportBranding` | Reports/ReportBranding.cs | Arabic/English branding block; registers an Arabic-capable OS font from a candidate list (Windows: tahoma/arial/segoeui/calibri; Linux: DejaVu/FreeSerif/Liberation) — if none is found the Arabic lines are omitted rather than rendered as boxes |
| `PrintSequenceGenerator` | Reports/PrintSequenceGenerator.cs | Implements `IPrintSequenceGenerator`; **in-memory** counter starting at 1984 (legacy `SETTING.ini reportstart=1984`) |
| `Pbkdf2PasswordHasher` | Security/Pbkdf2PasswordHasher.cs | PBKDF2-HMAC-SHA256, 210 000 iterations, format `pbkdf2$sha256$<iterations>$<salt>$<hash>`, constant-time comparison |
| `SessionCurrentUser` | Session/SessionCurrentUser.cs | In-process session; `SignIn(Operator, DateTimeOffset?)` / `SignOut()`; holds a `HashSet<Permission>` |
| `SystemClock` | Time/SystemClock.cs | `DateTimeOffset.UtcNow` |

**External delivery — explicit statement:** there is **NO SMS, NO email, NO HTTP/REST client, and no Result.com / NATIGH.COM / webhook integration anywhere in `src/`**.
- `grep -rniE 'sms|twilio|smtp|sendgrid|httpclient|webhook' src/` → no functional hits; `System.Net.Http` / `HttpClient` / `Socket` → **0** matches in all of `src/`.
- `Email` exists only as a **stored data field** on `Patient` (`src/RefLab.Domain/Patients/Patient.cs:61`) and `ReferringParty` (`src/RefLab.Domain/Billing/ReferringParty.cs:59`) — nothing sends it.
- SMS and NATIGH.COM result delivery were **removed from scope by the owner**: see `src/RefLab.Domain/Identity/Permission.cs` (17 legacy `grant1..grant17` bits → 15 named permissions; bit 17 = digital delivery, removed) and the generator's own "Removed from scope" section (`V2-REQ-047/048` NATIGH.COM, `V2-REQ-049/050` SMS).
- The only mentions of an external system in code are doc comments about the legacy `Bullzip PDF Printer` (`Abstractions/IPdfExporter.cs:11`, `Reports/QuestPdfReportRenderer.cs:15`) — replaced by the in-process QuestPDF path.
- **Printing**: output is a PDF **file on disk**. There is no direct printer/spooler/driver integration and no barcode/label-printer adapter; `GeneratePatientBarcodeCommand` produces a barcode *value/DTO*, not a printed label.

---

## 3. USE-CASE INVENTORY DISCREPANCY — resolution

### 3.1 Where `EXPECTED_TOTAL` lives and how it is used

`scripts/generate_use_case_inventory.py`:

```text
27: EXPECTED_TOTAL = 78
...
85: RECORD   = re.compile(r"public sealed record (\w+)(Command|Query)")
86: HANDLER = re.compile(r"public sealed class (\w+)Handler\s*:\s*IRequestHandler<(\w+)(?:Command|Query),\s*([\w<>,\s\.]+)>")
87: PERMISSION = re.compile(r"public Permission Permission => Permission\.(\w+);")
...
179: def summarise():            # returns (entries, totals) — the single shared extraction
...
317: output = os.path.join(ROOT, "Docs", "USE_CASE_INVENTORY.md")   # written BEFORE the check
322: print(f"use cases found: {len(entries)} (expected {EXPECTED_TOTAL})")
325: if len(entries) != EXPECTED_TOTAL:
326:     print("FAILURE: the use-case count does not match the expected total.", file=sys.stderr)
327:     return 1
329: unmapped = [...]      → return 3 if any entry has no LEGACY mapping
335: without_tests = [...] → return 2 if any entry has no test reference
```

The extraction rule (identical in `summarise()` at line 179 and in `main()`): for every `src/RefLab.Application/Features/<Area>/*.cs` **except `Dtos.cs`**, a file counts as one use case **iff** it contains a `public sealed record X(Command|Query)` **and** a `public sealed class XHandler : IRequestHandler<X(Command|Query), TResponse>`.

**`EXPECTED_TOTAL` is referenced in exactly one place in the whole repository** — the generator's own `main()` (lines 322 and 325). `kb_build.py` and `kb_check.py` do **not** use it.

### 3.2 What `kb_build.py` and `kb_check.py` do

**`scripts/kb_build.py` (1083 lines) — the knowledge-base *index generator*.**
- Imports the generator's extraction rather than duplicating it: line 54 `from generate_use_case_inventory import summarise`; line 376 `entries, _ = summarise()` inside `build_usecase_index()` (line 375).
- `main()` (line 931) writes **8 artefacts** into `Docs/KB/generated/`: `file-inventory.csv`, `symbol-index.csv`, `usecase-index.csv`, `db-entity-index.csv`, `screen-index.csv`, `dependency-edges.csv`, `legacy-corpus-index.csv`, `kb-manifest.json`; and rewrites only the `<!-- BEGIN GENERATED FACTS -->` block inside each `Docs/KB/features/<Area>.md` (markers at lines 787-788).
- `kb-manifest.json` embeds `counts` (source_files, symbols, **use_cases**, **tables**, screens, panels, dependency_edges, feature_areas), a `source_tree_fingerprint`, `verified_against_commit`, and sha256 + provenance class for 15 curated documents.
- `source_fingerprint()` (line 739): SHA-256 over the sorted `(path, content-hash)` list of every `src/**/*.{cs,xaml}` + `tests/**/*.cs`, with CRLF/CR normalised to LF first — deliberately platform-independent.

**`scripts/kb_check.py` (733 lines) — the knowledge-base *gate*.** Ten checks: V1 path existence, V2 symbol existence, V3 index freshness (fingerprint vs `kb-manifest.json`, line 327), **V4 use-case drift** (line 349: compares the names in `usecase-index.csv` against a *fresh* `summarise()` run — line 361 — and fails if the counts or the name sets differ), V5 coverage (every source file and use case claimed by exactly one feature file), V6 broken links, V7 duplicate paragraphs (report only), V8 budgets + generated-block integrity, V9 numeric claims in prose vs generated counts, V10 convention guards. **It never reads `EXPECTED_TOTAL`** (grep: 0 hits) — it is an *independent* second extraction, which is why it agrees with the source rather than with the hard-coded constant.

### 3.3 The count, derived by the generator's own method

Re-running the generator's exact regexes and iteration order over `src/RefLab.Application/Features/`:

> **79 use cases — 52 commands, 27 queries, 14 feature areas.** Nothing was skipped by the filter: the only excluded files are the 12 `*Dtos.cs` files (`Dtos.cs` + `FarmDtos.cs`), `Results/LaboratoryReportBuilder.cs` (helper, no request record) and `Microbiology/FarmDtos.cs` (no request record). All 79 base names are **unique** — no duplicates, no aliasing.

Cross-checks, all independent:

| Source | Value | Agrees? |
|---|---|---|
| My re-implementation of the generator's regexes over HEAD | 79 | — |
| `Docs/KB/generated/usecase-index.csv` (`UC-001`…`UC-079`, 79 data rows) | 79 | ✅ |
| `Docs/KB/generated/kb-manifest.json` → `counts.use_cases` | 79 | ✅ |
| `Docs/KB/CONVENTIONS.md` (updated **in the same commit**): "**51 من 79** حالة استخدام تطلب صلاحية" | 79 | ✅ (my recount of permission-bearing use cases = 51) |
| `Docs/KB/OPERATIONS.md` (updated **in the same commit**): "واليوم **79**" | 79 | ✅ |
| `scripts/generate_use_case_inventory.py:27` | **78** | ❌ |

### 3.4 Root cause of the discrepancy

```text
$ git log -L '/^EXPECTED_TOTAL/,+1:scripts/generate_use_case_inventory.py'
c61ed01  -EXPECTED_TOTAL = 74   +EXPECTED_TOTAL = 78
67cbbc2  -EXPECTED_TOTAL = 73   +EXPECTED_TOTAL = 74
46b8ad7  -EXPECTED_TOTAL = 70   +EXPECTED_TOTAL = 73
366aeb4  +EXPECTED_TOTAL = 70   (initial commit)
```

- At the parent commit `67cbbc2` the code held **74** use cases and the constant said **74** — the guard was correct.
- Commit `c61ed01` added **five** new use-case files (confirmed via `git show --name-status c61ed01 -- src/RefLab.Application/Features`): `Catalogue/GetClinicalRuleDefinitions.cs`, `Configuration/CreatePhysiologicalCondition.cs`, `Configuration/GetPhysiologicalConditions.cs`, `Configuration/UpdatePhysiologicalCondition.cs`, `Results/EnterResultAndIssueReport.cs` (plus `Results/LaboratoryReportBuilder.cs` as a helper and a refactor of `Results/PrintResultReport.cs`, which **remains** a counted use case).
- 74 + 5 = **79**. The author bumped the constant by only **+4** (74 → 78) while adding **5** `LEGACY` mappings and writing "79" into two KB documents in the same commit.

**Verdict: 79 is correct; 78 is a plain off-by-one typo in the guard constant.** It is *not* an excluded use case, *not* a duplicate, and *not* a legacy-mapping artefact — verified explicitly:
- All 79 base names appear in the `LEGACY` dict (79 keys parsed, 0 unmatched) → the generator's "unmapped" exit code 3 cannot trigger.
- All 79 are referenced by a test under `tests/RefLab.Application.Tests/Features/` → exit code 2 cannot trigger.
- No two files share a base name → no duplicate.
- The parent-commit tree, extracted read-only with `git archive`, yields exactly **74** under the same method — so the +5 arithmetic is confirmed from both ends.

**Consequence today:** `python scripts/generate_use_case_inventory.py` writes `Docs/USE_CASE_INVENTORY.md` with 79 rows **first** (line 317 precedes the check at line 325) and *then* exits **1** with `FAILURE: the use-case count does not match the expected total.` The pre-commit gate in `Docs/KB/CONVENTIONS.md` §19 therefore **fails at this commit**. After changing line 27 to `79`, the script would exit **0** (no unmapped and no untested use case).

### 3.5 Do the two inventory documents agree?

| File | Use cases | Commands | Queries | Last changed | Verdict |
|---|---|---|---|---|---|
| `Docs/USE_CASE_INVENTORY.md` | **74** | 49 | 25 | `67cbbc2` (not touched by `c61ed01`) | **Stale** — 5 behind the source |
| `.kb-backup/USE_CASE_INVENTORY.md` | **70** | 45 | 25 | older backup | **Stale** — 9 behind |
| `.kb-backup/generate_use_case_inventory.py:21` | `EXPECTED_TOTAL = 70` | — | — | older backup | **Stale + dangerous** (see §5.3) |
| `Docs/KB/generated/usecase-index.csv` | **79** | 52 | 27 | regenerated 2026-12-06T14:55:33Z | **Current** ✅ |
| Source (HEAD) | **79** | 52 | 27 | `c61ed01` | **Current** ✅ |

The two documents do **not** agree with each other, and **neither agrees with the source**. Note that `kb-manifest.json` still records `verified_against_commit: 67cbbc2…` — the index was regenerated from the *working tree* shortly before the commit was created, so it contains 79 use cases while pointing at the parent commit. I recomputed `source_fingerprint()` over HEAD and it **matches** the manifest exactly (`174839ae0b97f6afcdd527ab91e27e32f95f621eb2c79feab7e090d68980c17a`), so `kb_check.py` V3 **passes** and V4 **passes** (index = 79 = source). The only failing gate is the `EXPECTED_TOTAL` constant.

---

## 4. Exact file counts

| Project | `.cs` | other files |
|---|---:|---|
| `src/RefLab.Application` | **129** | 1 `.csproj` |
| `src/RefLab.Domain` | **70** | 1 `.csproj` |
| `src/RefLab.Infrastructure` | **29** | 1 `.csproj` |
| `src/RefLab.Presentation` | **59** | 26 `.xaml` + 1 `.csproj` |
| **src total** | **287** | **317 files** (287 + 26 + 4 csproj) |
| `tests/RefLab.Application.Tests` | **42** | 1 csproj |
| `tests/RefLab.Domain.Tests` | **43** | 1 csproj |
| `tests/RefLab.Infrastructure.Tests` | **9** | 1 csproj |
| `tests/RefLab.Integration.Tests` | **15** | 1 csproj |
| `tests/RefLab.Presentation.Tests` | **7** | 1 csproj |
| **tests total** | **116** | **121 files** |
| **repo total** | **403 `.cs`** | 1136 tracked files |

Breakdown of the two in-scope layers: Application = Features 92 + Validation 14 + Abstractions 8 + Behaviors 4 + Common 10 + root 1. Infrastructure = Persistence 21 (Configurations 6, Converters 1, DatabaseInitializer 1, Migrations 11, DbContext 1, Factory 1) + Reports 4 + Security 1 + Session 1 + Time 1 + root 1.

---

## 5. Incomplete, stubbed, TODO or technically unfinished

**No `TODO`, `FIXME`, `HACK`, `XXX`, `NotImplementedException`, `NotSupportedException` or empty `{ }` bodies exist in `src/`** (all searches return 0 hits). The real gaps are structural:

### 5.1 High priority

1. **`EXPECTED_TOTAL = 78` is wrong (should be 79)** — `scripts/generate_use_case_inventory.py:27`. The pre-commit gate `Docs/KB/CONVENTIONS.md` §19 fails today. One-line fix; the same commit's own KB documents already say 79.
2. **`Docs/USE_CASE_INVENTORY.md` is stale (74)** — not regenerated by `c61ed01`. `kb_check.py` does **not** cover it (it is absent from `CURATED_DOCS`, line 61), so nothing in the toolchain flags the staleness — only `generate_use_case_inventory.py` would regenerate it, and that script exits 1.
3. **Report sequence numbers are not persisted and the configured origin is ignored.** `Infrastructure/Reports/PrintSequenceGenerator.cs` holds `_next = 1984` in a process-wide singleton and never reads the persisted, user-configurable `LaboratorySettings.ReportSequenceStart` (`src/RefLab.Domain/Configuration/LaboratorySettings.cs:89`; column `LaboratorySettings.ReportSequenceStart` int, mapped in `IdentityConfigurations.cs:59`, settable via `ConfigureLaboratorySettingsCommand`). Consequence: the counter resets to 1984 on every application start → duplicate report sequence numbers, and the "a gap in the sequence reveals a missing report" property claimed by `IPrintSequenceGenerator`'s own doc comment is broken. The comment still says "**until Phase 4 persists it alongside the laboratory settings**" although Phase 4 is delivered.

### 5.2 Medium

4. **Two use cases have no FluentValidation validator**: `GetClinicalRuleDefinitionsQuery` (Catalogue) and `GetPhysiologicalConditionsQuery` (Configuration) — both added in `c61ed01`. 77 validators for 79 use cases. Neither query takes an input that obviously needs validation (one is parameterless, the other a single bool), so this may be deliberate, but it breaks the "every use case has a validator" shape that the inventory's *With a FluentValidation validator* metric reports (the previous inventory said 74 of 74).
5. **`EnterResultAndIssueReport` coexists with `EnterResult` + `PrintResultReport`** — three code paths now enter results and/or issue reports (`Results/EnterResult.cs`, `Results/PrintResultReport.cs`, `Results/EnterResultAndIssueReport.cs`), all three writing a `PrintAudit`. The combined command was an approved decision (commit message: "R-03 combined enter-results and issue-report"), but the duplication is a live consolidation target.
6. **`DatabaseInitializer` is registered but never resolved by the shell** (`InfrastructureServiceCollectionExtensions.cs:108` vs `CompositionRoot.cs:32`). This is **by design** (owner-gated schema change) and is asserted by `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs:362`, but it means **no migration is ever applied automatically** — an operational procedure, not a code gap.

### 5.3 Low / hygiene

7. **`.kb-backup/generate_use_case_inventory.py` is a landmine**: `EXPECTED_TOTAL = 70` (line 21) and it writes to lowercase **`docs`** (line 302). On a case-sensitive filesystem, running it would create a **second** `docs/` folder and leave the tracked `Docs/USE_CASE_INVENTORY.md` untouched — exactly the bug the current script's docstring (`scripts/generate_use_case_inventory.py:11-16`) warns about. No lowercase `docs/` directory currently exists. `.kb-backup/` also holds a stale `USE_CASE_INVENTORY.md` (70) and a stale `README.md`.
8. **`scripts/kb_fix_links.py` is a writer, not a checker** — it rewrites Markdown links in `Docs/KB/**.md` in place (`with open(path, "w", encoding="utf-8")`). It is the only script in `scripts/` that mutates tracked documentation.
9. **`scripts/local_only_folder.ps1` hardcodes an absolute Windows path**: `$repo = "C:\Users\LAP LINK\source\repos\Ref Lab"` — fails on any other machine. (`scripts/redact_credentials.ps1` uses `Get-Location` and is portable.)
10. **Two empty 0-byte files tracked in `scripts/`**: `مستند نصي جديد (2).txt` and `مستند نصي جديد.txt`.
11. **Configuration is env-var only** — no `appsettings.json` anywhere; a workstation without `REFLAB_CONNECTION_STRING` silently falls back to LocalDB `(localdb)\mssqllocaldb`.
12. **`ReportBranding` font availability is filesystem-dependent** — the Arabic report lines are silently omitted when no Arabic-capable font is found (by design, documented in the file).
13. **EF Core mapping style deviates from the common `IEntityTypeConfiguration<T>` pattern** (0 occurrences in `src/`); all 28 entities are configured by static `ModelBuilder` extension methods. Functionally fine, but it is a maintainability / inventory-consistency point — the codebase does not use `IEntityTypeConfiguration<T>` classes at all.

---

## Appendix — reproducing the count (read-only)

```bash
# the generator's own extraction, re-implemented outside the repo (no repo script executed)
python3 - <<'PY'
import os, re
F = 'src/RefLab.Application/Features'
R = re.compile(r'public sealed record (\w+)(Command|Query)')
H = re.compile(r'public sealed class (\w+)Handler\s*:\s*IRequestHandler<(\w+)(?:Command|Query),\s*([\w<>,\s\.]+)>')
n = c = q = 0
for a in sorted(os.listdir(F)):
    d = os.path.join(F, a)
    if not os.path.isdir(d):
        continue
    for f in sorted(os.listdir(d)):
        if not f.endswith('.cs') or f == 'Dtos.cs':
            continue
        t = open(os.path.join(d, f), encoding='utf-8').read()
        r = R.search(t)
        h = H.search(t)
        if r and h:
            n += 1
            c += r.group(2) == 'Command'
            q += r.group(2) == 'Query'
print(n, c, q)   # -> 79 52 27
PY
```
