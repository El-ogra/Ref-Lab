# Ref Lab — Supplementary Integration Delivery Manifest

**Document ID:** `RL-P7-MAN-001`
**Scope:** the supplementary work integrated into the delivered project, the
commercial improvements it carried, and the documentation work that went with
it.
**Baseline:** the archive `RefLab_Final_Improved_Project.zip`.
**Issued:** 2026-12-09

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
| Domain tests | **400 passed**, 0 failed |
| Application tests | **335 passed**, 0 failed |
| Infrastructure tests | **94 passed**, 0 failed |
| Integration tests | **73 passed**, 0 failed |
| Presentation tests | **30 not executed** — the project targets the Windows desktop runtime, which the build agent does not have |
| Total executed | **902 passed, 0 failed, 0 skipped** |
| Use-case inventory | 84 use cases (55 commands, 29 queries), 14 feature areas — was 80 |
| Tables | 31 — was 28 |
| Knowledge-base build | Exit 0 |
| Knowledge-base check | **SUCCESS**, 27 legacy warnings, 0 failures |
| Dictionary parity | **PARITY OK** — the two interface dictionaries carry the same 276 keys |
| Database schema | **one new migration**, `AddLaboratoryConfigurationAndQualitativeOutcomes`; no migration was modified or applied |
| Target framework | **.NET 8** — unchanged |

## 2. The file manifest

| # | Path | Change | Bytes | SHA-256 |
|---:|---|---|---:|---|
| 1 | `IMPLEMENTATION_SUMMARY.md` | Replaced | 13139 | `6dabbc158f6fde2e885554ed8391ebae0c1c451dfd048a7e7ee0bd48758bf802` |
| 2 | `README.md` | Replaced | 19220 | `8e677296e1f154fb2163fcf0b138c7c2bbe2eda80f92d9e6856c5a2525e8d30f` |
| 3 | `Docs/CLINICAL-DISCREPANCIES.md` | Replaced | 12344 | `abf1d3b07807ccb6c1cafd5dcb7c3ff46f61a0a42131e97aa8197714b0314343` |
| 4 | `Docs/RL-P7-RPT-001-Supplementary-Integration-Delivery-Report.md` | Added | 12107 | `9ae05ba622797f9ca92edf6ef0416d702897405525d57d1e647ed407214ccbd6` |
| 5 | `Docs/ui-labels-verified.md` | Replaced | 42002 | `85ccb6827487b19d620a25d75c1319d26f7a26d12f8433c6e90151faa23927b9` |
| 6 | `Docs/KB/CONVENTIONS.md` | Replaced | 11688 | `e3f2628536cf1d2dbf764489e44a2721dcec47409b62cea437fff5225d2f7979` |
| 7 | `Docs/KB/DATA-MODEL.md` | Replaced | 9022 | `bf1a617ddac742ff9c4c06cbebea138b22e8561b243341e8db9c7350dacd18fd` |
| 8 | `Docs/KB/START-HERE.md` | Replaced | 9441 | `79f33763e294b06b6e67f93b923ddd3e563c58616800540364c80aaf42f40599` |
| 9 | `Docs/KB/features/Catalogue.md` | Replaced | 15678 | `8dc3aa23e71fa73a09ed505e6eb22eab51fe6ecb919598e52f563a36c27b1ef7` |
| 10 | `Docs/KB/features/Configuration.md` | Replaced | 8801 | `01f23fbd03a916cfbe95a331008a29d81511befd982d578e7ced9677708e01ea` |
| 11 | `Docs/KB/features/Identity.md` | Replaced | 8369 | `cfa41215675440366ba325bf9db11a6459f492ab78d456a2a0d5f06c4ec6b046` |
| 12 | `Docs/KB/features/Patients.md` | Replaced | 10028 | `68b79d93e75e88b0e1c92b4650dd3c832d82c2c6243a7c6b0526078a97ff4c44` |
| 13 | `Docs/KB/features/Results.md` | Replaced | 10051 | `7575748e7bef5fde565f6f31193ec2762e8712e5d9804b0d5e5b143bb01856da` |
| 14 | `Docs/KB/generated/db-entity-index.csv` | Replaced | 10033 | `00ac8ebfc979d70d424b353d4a0763ac475c67999e6ee383c3211b401d2e07f9` |
| 15 | `Docs/KB/generated/dependency-edges.csv` | Replaced | 17314 | `0f3574040d370efb8b847e7ec094b62787e9b12bb7d96a1b68781e5fa2388742` |
| 16 | `Docs/KB/generated/file-inventory.csv` | Replaced | 52551 | `e95f1c7dd3597c5ffe3e1741f9ce938aaca2d0df942433e7d180a88ab55d82ff` |
| 17 | `Docs/KB/generated/kb-manifest.json` | Replaced | 6522 | `18927ee1dfefb77355c8255baa2eee0ff8ff3276176a6ef0399a4017f7926929` |
| 18 | `Docs/KB/generated/legacy-corpus-index.csv` | Replaced | 2906 | `25fe8646b79ff7a958ad95f932191251db0aa45afd9a879071580ef54f5792ab` |
| 19 | `Docs/KB/generated/screen-index.csv` | Replaced | 3562 | `29b458549c32b1e0a339dfbab93354fcc88d1322b9985ac3eaf57323c447f142` |
| 20 | `Docs/KB/generated/symbol-index.csv` | Replaced | 95977 | `11357677176b30dd87ccb4a9f4a687924d8e65c62698c601572e9f047237010a` |
| 21 | `Docs/KB/generated/usecase-index.csv` | Replaced | 92156 | `d87aacf5a698d3921db0d22377dc581aaf2e983cb33cffce532c76703fca037f` |
| 22 | `evidence/test-results/README.md` | Added | 1132 | `d365a8cd74245ccc714d01b89352394674923aa3e85a231ed32f96f0f277f490` |
| 23 | `evidence/test-results/RefLab.Application.Tests.trx` | Added | 520979 | `0e70b20c162d0c97d2a654e0f0ccf9b9787a8eb6ee13708bb18fd32d08ad487a` |
| 24 | `evidence/test-results/RefLab.Domain.Tests.trx` | Added | 594810 | `9df86f1eefc3be16b47818b743360c63cf9781835b12bdd65000e5df04987122` |
| 25 | `evidence/test-results/RefLab.Infrastructure.Tests.trx` | Added | 147607 | `dfc43a934046a4e0cd6d3d1094ecec3e68f56a3d6302f4ae0b7a27f9646e0a39` |
| 26 | `evidence/test-results/RefLab.Integration.Tests.trx` | Added | 1061388 | `8021c0aecf10468e083027af812634cdc36dffc3f142b6d97644030394a8e32b` |
| 27 | `scripts/check_dict_parity.py` | Added | 4041 | `b34c39a1cbe399989e78274189ed07a28e884b49b6edb39e3d5dd29c74c37704` |
| 28 | `scripts/kb_check.py` | Replaced | 37253 | `b91d50201bff4617e6b67b25419c8e47364625985fa3faf51641aa33d9a6e099` |
| 29 | `src/RefLab.Application/Features/Catalogue/CalculateInternationalNormalisedRatio.cs` | Added | 3051 | `c28f6b11cd6f84f66294c5d2bfc1616383ca0545d6e796956abe9a99f0afbeca` |
| 30 | `src/RefLab.Application/Features/Catalogue/Dtos.cs` | Replaced | 4996 | `8deaf53c0e4a93bad6ceaf6e3ea536f0d543448a12a587222a68c4547a1df2aa` |
| 31 | `src/RefLab.Application/Features/Catalogue/ManageLaboratoryProfiles.cs` | Added | 10673 | `d4e90839235d8c1e60794c781c898fa09b53ac847feec73d4d30e7d285d0ae22` |
| 32 | `src/RefLab.Application/Features/Catalogue/ManageTestOutcomes.cs` | Added | 5576 | `094d679105eddb472d0213ac40b2dafe9b007d6c58c6e21e0acf97275229c5b5` |
| 33 | `src/RefLab.Application/Features/Configuration/ConfigureLaboratorySettings.cs` | Replaced | 3307 | `b8c3cc9ea1d67bb99a558fea95ae2880c1bec1372b898c9d9fe1329d3a7c59d9` |
| 34 | `src/RefLab.Application/Features/Configuration/Dtos.cs` | Replaced | 2940 | `f63d470c2b8e9f698cee61a52e6c219495dfc4f2d9c712ba1f9efd1efddfe142` |
| 35 | `src/RefLab.Application/Features/Configuration/GetLaboratorySettings.cs` | Added | 1671 | `5bdab457fa15fe34af89705e0b4ac853f3b6d11b569bb0f2a9c714653e3375d3` |
| 36 | `src/RefLab.Application/Features/Results/EnterResult.cs` | Replaced | 3069 | `7cc52ecff42d86eaae226a7c3c7b058990009bd9ad623cb690403adb5f8b6624` |
| 37 | `src/RefLab.Domain/ClinicalKnowledge/CoagulationProfile.cs` | Added | 9254 | `59eaf62f397f8da4752ef606a823afd130fb2202ada00e2f2770c575a5f02492` |
| 38 | `src/RefLab.Domain/ClinicalKnowledge/HaematocritProfile.cs` | Added | 6848 | `2bee87e032691eaf7716bf39ff83bc492ef33e9dcb6385b716c542fa04cf5c0e` |
| 39 | `src/RefLab.Domain/ClinicalKnowledge/ReferenceRange.cs` | Replaced | 13023 | `53faae0abf050c06b170f3b59d47535506e33dabe3ba830479e6b43c288b9e00` |
| 40 | `src/RefLab.Domain/ClinicalKnowledge/TestOutcome.cs` | Added | 5635 | `64118a75eeaeff0dc9f35762ac756de0fd3776cf59a8239d7e8c9cfeabb8fed9` |
| 41 | `src/RefLab.Domain/Configuration/LaboratorySettings.cs` | Replaced | 15167 | `fbce0e74c19fb7760c106d89f065972452be1d954f835e4c47cd18c3c6d67c3e` |
| 42 | `src/RefLab.Domain/Enums/CatalogueDataOrigin.cs` | Added | 763 | `780d40c97a325b1e87003ae01272ec078df9bd33e532ee09cfae172798c814c1` |
| 43 | `src/RefLab.Domain/Enums/CatalogueReviewState.cs` | Added | 872 | `46230a67435fd06bc0bcaf5bfe1a41cfed579373f90ec68dcfc8ce829e5f49ed` |
| 44 | `src/RefLab.Domain/Enums/HaematocritMethodKind.cs` | Added | 905 | `5fe85ba3f97dcc19eb1367143b6ab82b52b2937f79e5257547b97ccb81ec52d8` |
| 45 | `src/RefLab.Domain/Enums/OutcomeClassification.cs` | Added | 1204 | `b74489d00fa3cb6d52c15865c082037f4fc6f63ea7fa27b67546d5d8a2ff41f4` |
| 46 | `src/RefLab.Domain/Enums/ResultClassification.cs` | Replaced | 2214 | `6f597a33fd96b4da8d8b4114b61d3b269287ecb839d202849ecc7917dda98b1c` |
| 47 | `src/RefLab.Domain/Exceptions/ReferenceRangeExceptions.cs` | Replaced | 4005 | `2dea0a864874383f4ee6d1ffd025b8c6ff59272bbac1ac496cb136eb5c704b28` |
| 48 | `src/RefLab.Domain/Patients/OrderTest.cs` | Replaced | 18520 | `cd2da5145b7bffc288b3604182ee3314ac62e9e6d1f88c9721d93cef71b24979` |
| 49 | `src/RefLab.Domain/Rules/CoagulationProfileSelector.cs` | Added | 4477 | `27f67c61a5c98cd97747b1e852a36f7f2f1bfcb8e355af6ccd1219ffb3240dc2` |
| 50 | `src/RefLab.Domain/Rules/HaematocritDerivation.cs` | Added | 2574 | `de90ba6edb796a58be62f83daf5767b91abc141b5be5728f2765917b708bdf27` |
| 51 | `src/RefLab.Domain/Rules/HaematocritDerivationPolicy.cs` | Added | 6289 | `95374e15b1c592ac90381efd728264d839e03518085f2e9f89f9a4472bf3ec36` |
| 52 | `src/RefLab.Domain/Rules/InternationalNormalisedRatio.cs` | Added | 2227 | `d100b957d143482a2ccdab223fa980732942717f9e066273a58c44c5f9784e1d` |
| 53 | `src/RefLab.Domain/Rules/ReferenceRangeSelector.cs` | Replaced | 17704 | `4c14dc42d413df465bdc77b046a961da9ccbce9096e91e43fa50c7e9c0b10ede` |
| 54 | `src/RefLab.Domain/Rules/ResultClassificationPolicy.cs` | Replaced | 4905 | `38f6046d46753c0c056d461f38ec9b44472e647a9360fbb3ff05816d5d7998db` |
| 55 | `src/RefLab.Domain/ValueObjects/AgeBand.cs` | Replaced | 4862 | `bbd7f584d5b944262a440320abaed04116bb1edd8d6b9358d6ae6fb652c00b4d` |
| 56 | `src/RefLab.Domain/ValueObjects/PatientAge.cs` | Added | 7230 | `a3c03b1e7f937ea70b3ecb651a56312a12a05e714d5ff72499d73c77ff380335` |
| 57 | `src/RefLab.Infrastructure/Persistence/RefLabDbContext.cs` | Replaced | 7575 | `fcfa23b1e771087a2d1d7bf0017bc9ed33bcd4e5829fc9213997a11433b7895f` |
| 58 | `src/RefLab.Infrastructure/Persistence/Configurations/IdentityConfigurations.cs` | Replaced | 4914 | `d77547ed688aaeb12b10effb3b7794e7d08e1ff0e2032cfb52df8e8ecc9e9f60` |
| 59 | `src/RefLab.Infrastructure/Persistence/Configurations/LaboratoryConfigurationConfigurations.cs` | Added | 5090 | `6ea5f16634d9f6b84541f5216e1a3db841aad5710908bc02f286a06249038de5` |
| 60 | `src/RefLab.Infrastructure/Persistence/Configurations/PatientConfigurations.cs` | Replaced | 12363 | `fb91218a0c9dabdbd2d2618343bcefd138962a53ada6e4e84449737bc0af6de3` |
| 61 | `src/RefLab.Infrastructure/Persistence/Configurations/ValueObjectConfigurations.cs` | Replaced | 10431 | `baf5b244ba7992f159f6f23679ee256c8e8d451d2c0a42f1fc221f3ccff4f9e2` |
| 62 | `src/RefLab.Infrastructure/Persistence/Migrations/20261209081303_AddLaboratoryConfigurationAndQualitativeOutcomes.Designer.cs` | Added | 87002 | `3b1d9f433ab2dfa7ab265cddb9eff56ca7eaac1899590af774d8396a84046ee6` |
| 63 | `src/RefLab.Infrastructure/Persistence/Migrations/20261209081303_AddLaboratoryConfigurationAndQualitativeOutcomes.cs` | Added | 7633 | `368f3a857331474e86f9b042ed9a4b898bcf5c0b79baad259498aa47a48bfc36` |
| 64 | `src/RefLab.Infrastructure/Persistence/Migrations/RefLabDbContextModelSnapshot.cs` | Replaced | 86834 | `f1aafa89baad8757a1d989ea60a9ef6de1840ef4f85040ad8b6d4f46df066499` |
| 65 | `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeed.cs` | Replaced | 6871 | `053c072e288afe2500004cef4fcbef395d4d663302d33bd975ddad3fb832038b` |
| 66 | `src/RefLab.Infrastructure/Persistence/Seeding/ClinicalCatalogueSeeder.cs` | Replaced | 46257 | `50376c2ad8ce4be28b26410a14f0206950d5efc76d340fe02113e3d15503fdb8` |
| 67 | `src/RefLab.Infrastructure/Persistence/Seeding/SeedData/clinical-catalogue.json` | Replaced | 978338 | `91bb85b10739619f8a30c4cc538e4f1937d3e46cf9557b72f02ea89c675093e2` |
| 68 | `src/RefLab.Presentation/Common/LabCurrency.cs` | Replaced | 1650 | `03a0c8d865d741bb199bc1bf90d065c0e8a39463550895c49cafd35f4e0412e5` |
| 69 | `src/RefLab.Presentation/Resources/Strings.ar.xaml` | Replaced | 24154 | `7e422faa8e9dc264e6186b9669359da012f82b930612b23b2e486a9243572bba` |
| 70 | `src/RefLab.Presentation/Resources/Strings.xaml` | Replaced | 21092 | `86006c6d9000b8b6cfe4860780451659fe65804cb9f0cc9a0e6f89544dff8a38` |
| 71 | `src/RefLab.Presentation/ViewModels/LaboratorySettingsViewModel.cs` | Replaced | 4663 | `acafb43977b6cc7f163b594c31495fcbdcf0ebf05f30772a0a8b39738678190c` |
| 72 | `src/RefLab.Presentation/ViewModels/PatientWorkViewModel.cs` | Replaced | 25182 | `6f9fcb5ad9ec55c9804ca24458a08ed3d690effadbb6d03c996cf919668e822f` |
| 73 | `src/RefLab.Presentation/Views/LaboratorySettingsView.xaml` | Replaced | 3876 | `e0a3b34b4fdf1b916513fc65c2a3172171a364e496a6609f9b3823c380a8ffaa` |
| 74 | `tests/RefLab.Application.Tests/Features/Catalogue/LaboratoryConfigurationTests.cs` | Added | 9381 | `c91ec120ff03218a4dc21ebdae8a8656544eff0778544edceaa991c9c77a5e66` |
| 75 | `tests/RefLab.Application.Tests/Features/Configuration/LaboratoryCurrencyTests.cs` | Added | 3867 | `dc647c11a39baf7fa3f2d345a255f2d23741d421109a853235832651dbdc90c8` |
| 76 | `tests/RefLab.Application.Tests/Features/Results/ResultHandlerTests.cs` | Replaced | 16044 | `2ba687d9428809bbfe3cf9964d3d4a1f663f184becd5b2d770cae5fcf6ee1385` |
| 77 | `tests/RefLab.Domain.Tests/ClinicalKnowledge/TestOutcomeTests.cs` | Added | 5112 | `8ce434fd8c335d54115d5f8568aeacca71c7dc89fc4a00d032fdb27a9f0e86d6` |
| 78 | `tests/RefLab.Domain.Tests/Rules/HaematocritDerivationTests.cs` | Added | 7966 | `98726e786fef1f95712403fbce3e885d35637d772677108b58405e6674002452` |
| 79 | `tests/RefLab.Domain.Tests/Rules/InternationalNormalisedRatioTests.cs` | Added | 7250 | `2a3d17089d5e8937f123c16a12ec21cdccd6a78d29c46c53446edd818ad1e7db` |
| 80 | `tests/RefLab.Domain.Tests/Rules/ReferenceRangeAgeSelectionTests.cs` | Replaced | 6600 | `8dd698682649aede74097672a8c589229b9364d5e13d104ddc447a074e1cfaf2` |
| 81 | `tests/RefLab.Domain.Tests/Rules/ReferenceRangeAmbiguityTests.cs` | Added | 7658 | `2832f6df0c2887ffdb1cca83105b7e7897b508d6be877f30bf92ffeb213f7add` |
| 82 | `tests/RefLab.Domain.Tests/ValueObjects/PatientAgeTests.cs` | Added | 7204 | `85757c66bc7ca1e9b0ff24b8538aa20d31ed598bb279084fe66bfc41af37cc5b` |
| 83 | `tests/RefLab.Infrastructure.Tests/Persistence/ClinicalCatalogueReconciliationTests.cs` | Replaced | 20330 | `df011355e5e2207c082abcbfb26cc223c4942ccdfff12b4d31ef53d58c0c1f19` |
| 84 | `tests/RefLab.Infrastructure.Tests/Persistence/MigrationTests.cs` | Replaced | 14107 | `b11326dc1b3203d3da808013c1fef9c7535393f4dcde11a1e6acf910a28e00db` |
| 85 | `tests/RefLab.Infrastructure.Tests/Persistence/RefLabDbContextTests.cs` | Replaced | 5402 | `a8010062ac2ec5bab7b0207ec4fbec91d130fce356222a5ed8d30b9431585d9c` |
| 86 | `tests/RefLab.Integration.Tests/Persistence/PersistenceMappingTests.cs` | Replaced | 16227 | `c88a0fc0b021f0c9c638b634e62e40b6f723341899441fbf86e450c09923e87f` |
| 87 | `tests/RefLab.Integration.Tests/Presentation/DesignSystemResourceTests.cs` | Replaced | 20034 | `6a06347ab71416ee7974463942b90444952c13e4f55143d21bd17b481ee32d3a` |
