# Ref Lab — Final Delivery Manifest

**Document ID:** `RL-P6-MAN-001`
**Scope:** the completed implementation work of this delivery — the operator
permission and operator security work, the catalogue-seeder reconciliation, the
age-scoped reference-range safety, the documentation integrity work and the
Arabic/English interface language switch.
**Baseline:** the archive `Final_Improved_Project.zip` that this delivery
continued from.
**Issued:** 2026-12-08

> The archive carries a single root folder, `Final_Improved_Project/`, and every
> path below is relative to that folder. The SHA-256 of every file below is the
> full 64-character digest of the file as it is delivered;
> `tools/verify_manifest.py` recomputes them over the extracted tree.
>
> The manifest does not list itself: a document cannot carry the digest of its
> own final text.

---

## 1. Verification status

| Gate | Result |
|---|---|
| Build `Release` | **0 errors, 0 warnings** |
| Domain tests | **354 passed**, 0 failed |
| Application tests | **322 passed**, 0 failed |
| Infrastructure tests | **90 passed**, 0 failed |
| Integration tests | **73 passed**, 0 failed |
| Presentation tests | **30 not executed** — the project targets the Windows desktop runtime, which the build agent does not have |
| Total executed | **839 passed, 0 failed, 0 skipped** |
| Use-case inventory | 80 use cases (53 commands, 27 queries), 14 feature areas — unchanged |
| Knowledge-base build | Exit 0 |
| Knowledge-base check | **SUCCESS**, 26 legacy warnings, 0 failures |
| Database schema | **unchanged** — no migration was created, modified or applied |
| Target framework | **.NET 8** — unchanged |

## 2. The file manifest

| # | Path | Change | Bytes | SHA-256 |
|---:|---|---|---:|---|
| 1 | `Docs/CLINICAL-DISCREPANCIES.md` | Added | 9346 | `ea77cf2e5949d854f41d7734ed65d75266f643b14a1f7cd855bb34fb4f6f99d0` |
| 2 | `Docs/KB/ARCHITECTURE.md` | Replaced | 18782 | `dbff844a06768a8da2124b9b517b7a8b36c0aa81d5fd343627227aff492765b0` |
| 3 | `Docs/KB/CONVENTIONS.md` | Replaced | 11688 | `fb8db09b2215405d86364590cc0ccd81740269e31c84a92843f45bc7634437ec` |
| 4 | `Docs/KB/features/Billing.md` | Replaced | 7933 | `7a4c4628fde732f6a9fc931cd807c249100d0d3ad3d966dcc27d21792bb44905` |
| 5 | `Docs/KB/features/Catalogue.md` | Replaced | 13660 | `7095e674b8690c18cd1ec63d015b151655bb0011508966503954dc9bcc57afbf` |
| 6 | `Docs/KB/features/Identity.md` | Replaced | 8369 | `482d353c04e1cf5b66620eb9fdf266f441f0c1fc6312dc731833eee159acab50` |
| 7 | `Docs/KB/features/Patients.md` | Replaced | 9941 | `451dec7882ec6928f1205f626466a10e381baec8741980fe1ef8d7acf5ca69ad` |
| 8 | `Docs/KB/generated/db-entity-index.csv` | Replaced | 8994 | `ca90decafecfca2f987f6c14ac8c9515e85571a849ab9c3309fa628d6203069b` |
| 9 | `Docs/KB/generated/dependency-edges.csv` | Replaced | 17263 | `8c23f20134b2b32515de44a9cbe7b684d468a0156d1c3ea45b2635ba129b2e9e` |
| 10 | `Docs/KB/generated/file-inventory.csv` | Replaced | 49623 | `8dd732785af29487bf793e421774a696ab641f82bd95f39bb0f56d6b6e9e581f` |
| 11 | `Docs/KB/generated/kb-manifest.json` | Replaced | 6522 | `cbc8fa5b71d7d92ffa7f6dd663b8621e8af0463d684daf282ced46f1f8a7cf68` |
| 12 | `Docs/KB/generated/legacy-corpus-index.csv` | Replaced | 2906 | `07a7ea7fa1d18cdc5a5a41094c5fc00df09cfc8e298d66735a41f0215715b9ed` |
| 13 | `Docs/KB/generated/screen-index.csv` | Replaced | 3494 | `c9ab3dfeb7c23d3155315fab84a4dad8d1ded69157ddba190e3d4c5e65d302f5` |
| 14 | `Docs/KB/generated/symbol-index.csv` | Replaced | 89881 | `beefcce5544cb4b868acd6f8a7b4d82072ea3787075cf3b015e63d2eef0b8c4c` |
| 15 | `Docs/KB/generated/usecase-index.csv` | Replaced | 84917 | `5d8adde1cc8d5d4f2bd40fda27c4cfc4ebb69c48ea916f118945766893d54456` |
| 16 | `Docs/RL-P6-RPT-001-Final-Delivery-Report.md` | Added | 5760 | `cbdd6e04590003178da71fe88e490fa1b9d2d26ded1ce7ef2fcc2d39d5bb0da5` |
| 17 | `Docs/USE_CASE_INVENTORY.md` | Replaced | 36406 | `129e32f52c54a5fb7dbd95e079db5dc0030f7d8a01222c9b664de0b36419cd20` |
| 18 | `README.md` | Replaced | 19220 | `547ca8839671965f2127da2df252d25884e63453aa2f287a166443818306f294` |
| 19 | `scripts/kb_build.py` | Replaced | 46625 | `abe43e336bb8a101080c03184ab2f63aff9d5f3d8652c180ca813f9830edbbd1` |
| 20 | `scripts/kb_check.py` | Replaced | 35769 | `b165eef62d4bec1deceb7e39c4203afd8760c4acdafbb38b96754442aa285304` |
| 21 | `src/RefLab.Application/Features/Catalogue/GetReferenceRangeForPatient.cs` | Replaced | 3702 | `70f0bb93f44cb60d11b822527a91bf93c55668a8c3b981ee1e2030e85fe9bc87` |
| 22 | `src/RefLab.Application/Features/Identity/ResetOperatorPassword.cs` | Replaced | 3461 | `f64996a2d54c5a3f4b2464de4d622d4ebc4a29c2c15b55d11e428675e13b6131` |
| 23 | `src/RefLab.Application/Validation/PatientValidators.cs` | Replaced | 8898 | `9ccc82a4dfb67def8c82b428787577a1e22933e17b73fc17f4ac5e4e95e1f9b2` |
| 24 | `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs` | Replaced | 43627 | `744a1efd59881aab13da4a6356b448704ab17d70f2b28c67ba90f328140790fc` |
| 25 | `src/RefLab.Presentation/App.xaml` | Replaced | 1572 | `cd5a9d1f3e457382be366f47b5d9f4d7b539d61a0e693e07df65d1463448ab06` |
| 26 | `src/RefLab.Presentation/Bootstrap/PresentationServiceCollectionExtensions.cs` | Replaced | 3570 | `4829491dbf434d4390591177cd25398bbdbcc02f7f207d5fc82490714c3f547e` |
| 27 | `src/RefLab.Presentation/Common/IUiLanguageService.cs` | Added | 871 | `450c57963e39e965e14899a354f207917a55194c258e50c22ab0d232870f1ad4` |
| 28 | `src/RefLab.Presentation/Common/OperatorSession.cs` | Replaced | 3691 | `6afee0d1e3aa6fd3ad3126627744e4039d21c3a27abc524d556e0b734b74761a` |
| 29 | `src/RefLab.Presentation/Common/UiLanguage.cs` | Added | 723 | `52963dc2d3580179400962d705b4e748c0942d49d9cec2b5122790999b507a59` |
| 30 | `src/RefLab.Presentation/Common/UiLanguageService.cs` | Added | 2431 | `72647fa50ff60c2e0ba48c942b0e7afe85a74cc0cf94a69f2614cc5424fe9ee5` |
| 31 | `src/RefLab.Presentation/MainWindow.xaml` | Replaced | 10960 | `1b5a5dac0e8349bf2938f421a244fd4dbd5516f0dcda2de1095f588c37f685f2` |
| 32 | `src/RefLab.Presentation/Navigation/INavigationService.cs` | Replaced | 1477 | `a183483dd49d72d5846ac0d2033ce0e3e9997581bc1565615ae563af061f0629` |
| 33 | `src/RefLab.Presentation/Navigation/NavigationService.cs` | Replaced | 4595 | `237e343b8367cf15309f15b947f958630be3b0d8deab3a9274007b7a82d23619` |
| 34 | `src/RefLab.Presentation/Resources/Strings.ar.xaml` | Replaced | 8473 | `3f36575e4ff363448f6933c40b8a2a7374c414f0a92c28cc0b05a18ae8cc9193` |
| 35 | `src/RefLab.Presentation/Resources/Strings.xaml` | Replaced | 21012 | `21cc117fac7a72c38e022c6e5fe5bbf87862f80c25b430fad7a668d958a0b359` |
| 36 | `src/RefLab.Presentation/ViewModels/OperatorAdministrationViewModel.cs` | Replaced | 15028 | `5408f6d488783199e63f95d26a63e6aceb8af210131a7ca73769a05a925cc24a` |
| 37 | `src/RefLab.Presentation/ViewModels/PatientPanelViewModel.cs` | Replaced | 5585 | `71c171fc6bee6a402a04a97a4c351a1176e9feadd1ba1e9bb86d46e9940fa23a` |
| 38 | `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` | Replaced | 24012 | `77b6735a799eaae00605fd4d90da37fbb18c68c7f8cec237f81bfab2b62f5d8f` |
| 39 | `src/RefLab.Presentation/ViewModels/PermissionChoice.cs` | Replaced | 1677 | `da7ff6b0c8646031ec84ad7e8648442c8099a2407478b34c11b8ba503b1e55d4` |
| 40 | `src/RefLab.Presentation/ViewModels/ShellViewModel.cs` | Replaced | 5813 | `f86afb40dac5e2ce4de5f4bfbf6a1ef4812dfcef9d7544f0fc7d7079104035b1` |
| 41 | `src/RefLab.Presentation/Views/AccountingView.xaml` | Replaced | 5760 | `9aa51423c004d5a329d4cc22c167c6937c5dabe6429d69a0acd5c8ea77a26f11` |
| 42 | `src/RefLab.Presentation/Views/AuditView.xaml` | Replaced | 3291 | `ef21c68ddcaf95e50ed6b45d0f1cb5d8c146e1e5e076887eaac8000053c8a33a` |
| 43 | `src/RefLab.Presentation/Views/CatalogueAdministrationView.xaml` | Replaced | 13885 | `c490389c6c0dd1acb2ff3ad5d21c286a4a1118e9ba6590535a44d87a4af10a80` |
| 44 | `src/RefLab.Presentation/Views/Controls/CataloguePanelControl.xaml` | Replaced | 4862 | `024a002abd402aaad7a46612869e907d2655661c3aa04ce24b0886cc3f66b71c` |
| 45 | `src/RefLab.Presentation/Views/Controls/PatientPanelControl.xaml` | Replaced | 13844 | `474215597d37374c258d8056c2c08923c93cd048e5e9dd739a7816e997a3328e` |
| 46 | `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml` | Replaced | 2792 | `7464eb1c1b857ebf834469b5ed7aa12cb735efc6bb601b2df753fa26660557d1` |
| 47 | `src/RefLab.Presentation/Views/LaboratorySettingsView.xaml` | Replaced | 3613 | `19d76696631d962a2115517e4d4d7aa0c9bd25c1b87ddccdd3a353db2a794cd3` |
| 48 | `src/RefLab.Presentation/Views/MicrobiologyView.xaml` | Replaced | 5777 | `646010c6b3cea63aa15727a7439ede273271586397f115f572e8db988802209e` |
| 49 | `src/RefLab.Presentation/Views/OperatorAdministrationView.xaml` | Replaced | 6925 | `8398e4972a6b98d02b65d2f8be38e5b555f3d3a16d41fdcc2a066de22de01410` |
| 50 | `src/RefLab.Presentation/Views/Panels/DerivationPanelView.xaml` | Replaced | 4275 | `2e4b23c54b3176894dc91e93e88a5430ef6ef0c07170d848aafd342eb0f1fe67` |
| 51 | `src/RefLab.Presentation/Views/Panels/MethodSheetPanelView.xaml` | Replaced | 2209 | `4b86e5cc28816f61bc5968a50ef0b952406e42f462e1e6ce3610a091dc5eb092` |
| 52 | `src/RefLab.Presentation/Views/PartiesPricingView.xaml` | Replaced | 6015 | `26c734f8a6a889b914c02fc4c74074b7c763c4d06e936018347c9dbc6ce36cbc` |
| 53 | `src/RefLab.Presentation/Views/PatientWorkView.xaml` | Replaced | 15443 | `de1d1febfe0025263f6f9b73c6ee178f555ae6501f7475069da00f20cbb3978a` |
| 54 | `src/RefLab.Presentation/Views/ReceptionView.xaml` | Replaced | 6167 | `ffd211e1d20e6eeb22d460963acbbf0f758ffd3c6c617f44c3057d44fede7762` |
| 55 | `src/RefLab.Presentation/Views/ReportSetupView.xaml` | Replaced | 8468 | `77c4653b6d70940a5c0971223e9e9337354fb2ba534e0094b1eb516cf916136e` |
| 56 | `src/RefLab.Presentation/Views/SendOutQueueView.xaml` | Replaced | 5166 | `ffe0a154a48a14ed745db2596982acd55d1869885f00057cfce63d96b9714955` |
| 57 | `src/RefLab.Presentation/Views/SignInView.xaml` | Replaced | 4808 | `93db4fbeb40c1e385d5149d7fac598b672bb1be397dad1af66da74b97153516c` |
| 58 | `src/RefLab.Presentation/Views/StatisticsView.xaml` | Replaced | 10454 | `15a9a5dd12c430f7fda31da2bf855e876790950ee76f0825c38dc8028023f469` |
| 59 | `src/RefLab.Presentation/Views/TestCatalogueView.xaml` | Replaced | 4222 | `6ca934f1a3169394110fcc72ab372bc4fcce8174ba876ceb2ce2f4e28d4af91a` |
| 60 | `tests/RefLab.Application.Tests/Architecture/PresentationLayerBoundaryTests.cs` | Replaced | 25709 | `657610a1a5bc471ba8fcab5c4ba24e66aec2b6a0f6d380575400216cc30f3c0a` |
| 61 | `tests/RefLab.Application.Tests/Features/Catalogue/CatalogueHandlerTests.cs` | Replaced | 5679 | `8afa4de5f249849a46ab802be3ceb74eff8acbf7b667d8eb9276b745ca245822` |
| 62 | `tests/RefLab.Application.Tests/Features/Identity/ChangeOwnPasswordHandlerTests.cs` | Replaced | 5212 | `e30eea87b01920a5ba2b59d55fc89ee5dd35daa160fe26305bab6cad0d6a65b8` |
| 63 | `tests/RefLab.Application.Tests/Features/Identity/IdentityCommandContractTests.cs` | Added | 2825 | `af8946251b5a8147bda647f71f500c739e3776eb86f60f1e3f140d0aa383b929` |
| 64 | `tests/RefLab.Application.Tests/Features/Identity/OperatorPermissionAssignmentTests.cs` | Replaced | 6405 | `3e742806bf04b29398b1154031f10ecaac991619c03378965e74d37ea849f719` |
| 65 | `tests/RefLab.Application.Tests/Features/Patients/PatientHandlerTests.cs` | Replaced | 8330 | `524b43ce11183f44307f15297582fbc1d6512bb7f05a06976ccbccfa920fe75e` |
| 66 | `tests/RefLab.Domain.Tests/Rules/ReferenceRangeAgeSelectionTests.cs` | Replaced | 6590 | `9cab7ae4cfdf7a595defd21f5c2d0489547974207869db2fd5868e8ad8b92f09` |
| 67 | `tests/RefLab.Infrastructure.Tests/Persistence/ClinicalCatalogueReconciliationTests.cs` | Added | 16464 | `b735b0f1dfdedc0c1779be2271ef188f9f35bfea2811cae50e42fe36f7db073b` |
| 68 | `tests/RefLab.Integration.Tests/Presentation/DesignSystemResourceTests.cs` | Replaced | 18585 | `186985b52d1c56d9e7be554fe4f9f71b0ec0d24e527d94802e3c7ee00d4e2ac5` |
| 69 | `tests/RefLab.Integration.Tests/Presentation/FoundationalPhaseContractTests.cs` | Replaced | 5703 | `44624ef0ff59dd0e499f814a8b81c457199a5ab203667f103f719090a7ea463a` |
| 70 | `tests/RefLab.Integration.Tests/Presentation/LanguageSwitchContractTests.cs` | Added | 5475 | `3c1d9141226ff0e4429e0c897f52b39852033f1004d077b6355155c278c3c997` |
| 71 | `tests/RefLab.Integration.Tests/Presentation/OperatorAdministrationContractTests.cs` | Added | 6218 | `35054720efb8aa905405b058f343d3a233f21b84b295b24cc4ddaf5b23056233` |
| 72 | `tests/RefLab.Presentation.Tests/Fakes/PresentationTestHost.cs` | Replaced | 3735 | `0bb9e136f7b9df9d9ddb05bdf905a448758010d173a940d23a79df59f649474e` |
| 73 | `tests/RefLab.Presentation.Tests/Fakes/RecordingNavigationService.cs` | Replaced | 2078 | `f37996258160ec2ac67abe7ffdde7889c80c8a58917df7feda4d645088a518b8` |
| 74 | `tests/RefLab.Presentation.Tests/ViewModels/OperatorAdministrationViewModelTests.cs` | Replaced | 9403 | `90c25a11ec3d0fff8b08e36b1e119f41a28b6f67fe91105ee09249dc9a156bb3` |
| 75 | `tests/RefLab.Presentation.Tests/ViewModels/UiLanguageServiceTests.cs` | Added | 1455 | `9e286d832e763c4f404c3e4ae0c9fc07f48ceaf0688c4f34f6b990dab54f1e47` |
