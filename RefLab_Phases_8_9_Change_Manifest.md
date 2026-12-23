# Ref Lab — Change Manifest of the Phase 8 and Phase 9 delivery

**Baseline:** commit `b56fb990f66cc996e6b6a47b3f9cba8cdd9423d6` (the head of `origin/main` when the work began)
**Delivery:** build 0.2.0, 2026-12-17
**Patch:** `RefLab_Phases_8_9.patch` — the reviewable diff against the baseline (135 files changed, 10032 insertions, 534 deletions)

| | Files |
|---|---|
| Files added | 39 |
| Files modified | 94 |
| Files removed | 0 |

No file of the repository was removed, and no file outside the scope of the two phases was renamed.

## 1. The files added

| File | What changed | Task |
|---|---|---|
| `RefLab_Deployment_Runbook_EN.md` | The deployment runbook: the configuration, the schema deployment, the catalogue seeding, the first administrator, the diagnostic log, the backup and the restore, and the release. | P9-01, P9-02, P9-03, P9-04, P9-05, P9-06 |
| `RefLab_Phase_08_09_Completion_Record_EN.md` | The completion record of the two phases. | P8-01 to P9-06 |
| `RefLab_Phases_8_9_Change_Manifest.md` | (see the patch of the delivery) |  |
| `RefLab_Phases_8_9_Implementation_Handoff.md` | (see the patch of the delivery) |  |
| `RefLab_Release_Notes_EN.md` | The release notes of build 0.2.0. | P9-06 |
| `reflab.workstation.json.template` | The template of the configuration file of a workstation. It carries no credential. | P9-01 |
| `scripts/deploy_laboratory.ps1` | The owner-run deployment script: the schema, the catalogue dry run, the catalogue and the first administrator. | P9-02, P9-03 |
| `src/RefLab.Application/Abstractions/ICultureProvider.cs` | The abstraction of the culture the laboratory operates in. | P8-03 |
| `src/RefLab.Application/Common/InvariantCultureProvider.cs` | The culture of an installation that has not chosen one: the invariant culture with the date form of the product. | P8-03 |
| `src/RefLab.Application/Common/ReportText.cs` | The Arabic wording the laboratory prints on its documents, and the Arabic title of the laboratory report. | P8-03 |
| `src/RefLab.Application/Features/Patients/PatientAgeResolver.cs` | The one mechanism that advances a recorded age to the encounter date. | DEC-21.8 |
| `src/RefLab.Domain/Rules/UnapprovedClinicalDerivations.cs` | The marker of the derivations the laboratory has not approved, and the reason that is reported. | DEC-21.7 |
| `src/RefLab.Infrastructure/Configuration/` | (see the patch of the delivery) |  |
| `src/RefLab.Infrastructure/Logging/` | (see the patch of the delivery) |  |
| `src/RefLab.Infrastructure/Persistence/Migrations/20261217212909_AddPatientAgeRecordingDateAndTestUnit.Designer.cs` | The model snapshot of that migration. | DEC-21.6, DEC-21.8 |
| `src/RefLab.Infrastructure/Persistence/Migrations/20261217212909_AddPatientAgeRecordingDateAndTestUnit.cs` | The additive migration of the delivery: the recording date of the age and the unit of the test. Generated, not applied. | DEC-21.6, DEC-21.8 |
| `src/RefLab.Presentation/Bootstrap/WorkstationDatabase.cs` | The laboratory database the workstation is attached to, as the status strip shows it. | P9-01 |
| `src/RefLab.Presentation/Bootstrap/WorkstationPaths.cs` | The paths of the workstation: the diagnostic log and the configuration file. | P9-01, P9-04, P9-06 |
| `src/RefLab.Presentation/Common/ILayoutDirectionService.cs` | The rule that binds the layout direction to the language. | P8-02 |
| `src/RefLab.Presentation/Common/IUiCultureService.cs` | The culture of the workstation, and the culture provider of the Application layer. | P8-03 |
| `src/RefLab.Presentation/Common/LayoutDirectionService.cs` | That rule: Arabic is laid out right to left, English left to right. | P8-02 |
| `src/RefLab.Presentation/Common/SupportInformation.cs` | The support information of the workstation: the version, the build, the database, the log and the configuration. | P9-06 |
| `src/RefLab.Presentation/Common/UiCultureService.cs` | That culture: it follows the language and it carries the documents of the laboratory. | P8-03 |
| `src/RefLab.Presentation/Common/UiText.cs` | The resolver of the runtime messages through the dictionary of the running application. | P8-01 |
| `src/RefLab.Presentation/ViewModels/AboutViewModel.cs` | The view model of the about screen, and the command that writes the support information. | P9-06 |
| `src/RefLab.Presentation/Views/AboutView.xaml` | The about screen. | P9-06 |
| `src/RefLab.Presentation/Views/AboutView.xaml.cs` | The code-behind of the about screen. | P9-06 |
| `tests/RefLab.Application.Tests/Fakes/FixedCultureProvider.cs` | The fake that stands in for the culture of the workstation. | P8-03 |
| `tests/RefLab.Application.Tests/Features/Reporting/ReportCultureTests.cs` | The tests that the dates of the documents follow the culture of the laboratory. | P8-03 |
| `tests/RefLab.Domain.Tests/ValueObjects/PatientAgeFromRecordedAgeTests.cs` | (see the patch of the delivery) |  |
| `tests/RefLab.Infrastructure.Tests/Configuration/` | (see the patch of the delivery) |  |
| `tests/RefLab.Infrastructure.Tests/Logging/` | (see the patch of the delivery) |  |
| `tests/RefLab.Integration.Tests/Presentation/BuildIdentifiabilityContractTests.cs` | The contract that the version is on the status strip and in the support information. | P9-06 |
| `tests/RefLab.Integration.Tests/Presentation/LayoutDirectionContractTests.cs` | The contract that no view hard-codes a direction. | P8-02 |
| `tests/RefLab.Integration.Tests/Presentation/RuntimeMessageFormatTests.cs` | The contract that every message placeholder is positional in both dictionaries. | P8-01 |
| `tests/RefLab.Integration.Tests/Presentation/RuntimeMessageLiteralTests.cs` | The contract that no runtime message is an English literal and that every key exists in both dictionaries. | P8-01 |
| `tests/RefLab.Integration.Tests/Reporting/ArabicReportBodyTests.cs` | The tests that the Arabic title of the document and the Arabic clinical data are rendered. | P8-03 |
| `tests/RefLab.Presentation.Tests/Fakes/TestDictionary.cs` | The fake that loads the dictionary of the interface into the tests of the presentation layer. | P8-01 |
| `tests/RefLab.Presentation.Tests/ViewModels/LayoutDirectionServiceTests.cs` | The tests of the direction service. | P8-02 |

## 2. The files modified

| File | What changed | Task |
|---|---|---|
| `Directory.Build.props` | The version of the build: 0.2.0. | P9-06 |
| `Docs/ui-labels-verified.md` | The Arabic of the 181 runtime messages, of the about screen and of the support information is recorded here. | P8-01, P9-06 |
| `RefLab_Final_Development_Roadmap_EN.md` | The status of Phase 8 and of Phase 9. | P8, P9 |
| `src/RefLab.Application/ApplicationServiceCollectionExtensions.cs` | The registration of the culture of an installation that has chosen none. | P8-03 |
| `src/RefLab.Application/Features/Catalogue/CalculateInternationalNormalisedRatio.cs` | The derived ratio is unavailable until the laboratory approves the formula. | DEC-21.7 |
| `src/RefLab.Application/Features/Catalogue/Dtos.cs` | The unit of the test is carried by the DTO of the test definition. | DEC-21.6 |
| `src/RefLab.Application/Features/Catalogue/GetReferenceRangeForPatient.cs` | The reference range is selected through the age that the resolver produces. | DEC-21.8 |
| `src/RefLab.Application/Features/Catalogue/UpdateTestDefinition.cs` | The unit of the test is updated with the test. | DEC-21.6 |
| `src/RefLab.Application/Features/Derivation/DeriveHematocrit.cs` | The derived haematocrit is unavailable until the laboratory approves the factor. | DEC-21.7 |
| `src/RefLab.Application/Features/Derivation/DeriveInternationalSensitivityIndex.cs` | The derived sensitivity index is unavailable until the laboratory approves the formula. | DEC-21.7 |
| `src/RefLab.Application/Features/Parties/PrintPriceList.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Patients/RegisterPatient.cs` | The recording date of the age is registered with the patient. | DEC-21.8 |
| `src/RefLab.Application/Features/Reporting/PrintPatientIdCard.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Reporting/PrintPatientInvoice.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Reporting/ProduceConsolidatedReport.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Reporting/ProducePatientHistoryReport.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Reporting/ProducePatientReport.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Results/Dtos.cs` | The unit of the test is carried by the DTO of the result. | DEC-21.6 |
| `src/RefLab.Application/Features/Results/EnterResultAndIssueReport.cs` | The document of the laboratory report is composed in the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs` | The dates and the ages of the report are written in the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Results/OrderTests.cs` | The reference range is selected through the age that the resolver produces. | DEC-21.8 |
| `src/RefLab.Application/Features/Results/PrintPatientResultReport.cs` | The document of the laboratory report is composed in the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Results/PrintResultReport.cs` | The document of the laboratory report is composed in the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Worksheets/BuildPatientGroupWorkSheet.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Application/Features/Worksheets/BuildPeriodCensus.cs` | The dates, the numbers and the amounts of the document follow the culture of the laboratory. | P8-03 |
| `src/RefLab.Domain/ClinicalKnowledge/TestDefinition.cs` | The unit of the test is part of the test definition, and it is updated with it. | DEC-21.6 |
| `src/RefLab.Domain/Patients/Patient.cs` | The recording date of the age is kept with the patient. | DEC-21.8 |
| `src/RefLab.Domain/ValueObjects/PatientAge.cs` | The age is advanced from the recorded age and its date with calendar arithmetic. | DEC-21.8 |
| `src/RefLab.Infrastructure/InfrastructureServiceCollectionExtensions.cs` | (see the patch of the delivery) |  |
| `src/RefLab.Infrastructure/Persistence/Configurations/ClinicalKnowledgeConfigurations.cs` | The unit of the test is mapped. | DEC-21.6 |
| `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs` | The recording date of the age is mapped. | DEC-21.8 |
| `src/RefLab.Infrastructure/Persistence/Migrations/RefLabDbContextModelSnapshot.cs` | The model snapshot carries the two new columns. | DEC-21.6, DEC-21.8 |
| `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs` | The unit of a test is carried from the catalogue, so that the configured unit governs the report. | DEC-21.6 |
| `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs` | The document carries the Arabic title of the laboratory report, and Arabic clinical data is written with the Arabic-capable font and from right to left. | P8-03 |
| `src/RefLab.Infrastructure/Reports/ReportBranding.cs` | The detector of the Arabic characters of a text. | P8-03 |
| `src/RefLab.Presentation/App.xaml.cs` | A workstation that is not configured fails with a message the operator can act on. | P9-01 |
| `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs` | The configuration file is read and validated, and the diagnostic log is registered. | P9-01, P9-04 |
| `src/RefLab.Presentation/Bootstrap/PresentationServiceCollectionExtensions.cs` | The culture, the direction and the about screen are registered. | P8-02, P8-03, P9-06 |
| `src/RefLab.Presentation/Common/RequestExecutor.cs` | The sentences of the executor are carried by the dictionary. | P8-01 |
| `src/RefLab.Presentation/Common/UiLanguageService.cs` | The language carries the culture of the workstation with it. | P8-02, P8-03 |
| `src/RefLab.Presentation/MainWindow.xaml` | The database and the version are named in the status strip, and the about screen is reachable. | P9-01, P9-06 |
| `src/RefLab.Presentation/MainWindow.xaml.cs` | The window carries the direction and the culture of the language. | P8-02, P8-03 |
| `src/RefLab.Presentation/Navigation/ScreenKeys.cs` | The key of the about screen. | P9-06 |
| `src/RefLab.Presentation/Navigation/ScreenRegistry.cs` | The about screen is registered. | P9-06 |
| `src/RefLab.Presentation/Resources/Strings.ar.xaml` | The Arabic of the 181 runtime messages and of the about screen. | P8-01, P9-06 |
| `src/RefLab.Presentation/Resources/Strings.xaml` | The English of the 181 runtime messages and of the about screen; every placeholder is positional. | P8-01, P9-06 |
| `src/RefLab.Presentation/SignInWindow.xaml` | The sign-in window no longer hard-codes a direction. | P8-02 |
| `src/RefLab.Presentation/SignInWindow.xaml.cs` | The sign-in window carries the direction and the culture of the language. | P8-02, P8-03 |
| `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/AuditViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/CatalogueAdministrationViewModel.cs` | The unit of a test is chosen and saved in the catalogue administration screen. | DEC-21.6 |
| `src/RefLab.Presentation/ViewModels/LaboratorySettingsViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/MicrobiologyViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/Panels/DerivationPanelViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/PartiesPricingViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/ReceptionViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/ReportSetupViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/SendOutQueueViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/ShellViewModel.cs` | The database and the version are shown by the shell; the dates of the strip follow the culture. | P8-03, P9-01, P9-06 |
| `src/RefLab.Presentation/ViewModels/SignInViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/StatisticsViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/TestCatalogueViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/ViewModels/WorkSheetViewModel.cs` | The runtime messages of the screen are resolved through the dictionary instead of being written as English literals. | P8-01 |
| `src/RefLab.Presentation/Views/AccountingView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/AuditView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/CatalogueAdministrationView.xaml` | The screen of the catalogue administration carries the new unit of a test. | DEC-21.6 |
| `src/RefLab.Presentation/Views/Controls/CataloguePanelControl.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/LaboratorySettingsView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/MicrobiologyView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/OperatorAdministrationView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/Panels/DerivationPanelView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/Panels/MethodSheetPanelView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/PartiesPricingView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/PatientWorkView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/ReceptionView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/ReportSetupView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/SendOutQueueView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/SignInView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/StatisticsView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/TestCatalogueView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `src/RefLab.Presentation/Views/WorkSheetView.xaml` | The hard-coded direction of the screen was removed; the direction is inherited from the root. | P8-02 |
| `tests/RefLab.Application.Tests/Architecture/CommandReachabilityTests.cs` | The about view model is paired with its view. | P9-06 |
| `tests/RefLab.Application.Tests/Architecture/ScreenWiringTests.cs` | The product has fifteen screens. | P9-06 |
| `tests/RefLab.Application.Tests/Fakes/ApplicationTestHost.cs` | The host of the Application tests carries a culture. | P8-03 |
| `tests/RefLab.Application.Tests/Features/Derivation/DerivationTests.cs` | The tests of the derivations assert the approved contract: no value and the reason. | DEC-21.7 |
| `tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs` | The chain of migrations holds the migration of this delivery. | DEC-21.6, DEC-21.8 |
| `tests/RefLab.Integration.Tests/Presentation/ScreenParityContractTests.cs` | The product has fifteen screens. | P9-06 |
| `tests/RefLab.Presentation.Tests/Fakes/PresentationTestHost.cs` | The host of the presentation tests carries the culture and the database. | P8-03, P9-01 |
| `tests/RefLab.Presentation.Tests/ViewModels/PatientWorkViewModelTests.cs` | (see the patch of the delivery) |  |
| `tests/RefLab.Presentation.Tests/ViewModels/UiLanguageServiceTests.cs` | The language service carries the culture. | P8-03 |
| `tools/RefLab.Provisioning/Program.cs` | The owner-run deployment: the migrations, the catalogue dry run, the catalogue and the first administrator. | P9-02, P9-03 |

## 3. The schema

One additive migration was generated and **not applied**:

~~~
20261217212909_AddPatientAgeRecordingDateAndTestUnit
  + Patients.AgeRecordedOn      date, nullable
  + TestDefinitions.Unit         nvarchar(16), nullable
~~~

## 4. The verification of the delivery

| Item | Result |
|---|---|
| `dotnet build RefLab.sln -c Release` | 0 errors, 0 warnings |
| RefLab.Domain.Tests | 494 passed |
| RefLab.Application.Tests | 504 passed |
| RefLab.Infrastructure.Tests | 139 passed |
| RefLab.Integration.Tests | 148 passed, 4 skipped (the owner SQL Server) |
| RefLab.Presentation.Tests | compiles; the Windows desktop runtime is absent on the build agent |
| `scripts/check_dict_parity.py` | PARITY OK — 521 keys in both dictionaries |
