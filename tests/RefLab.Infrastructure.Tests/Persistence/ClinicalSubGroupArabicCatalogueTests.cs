using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// The owner-approved Arabic names of the 48 clinical sub-groups.
/// </summary>
/// <remarks>
/// The code is the authoritative key of the legacy catalogue: codes 36 and 46
/// are absent, and the original English spelling is preserved exactly as it was
/// carried from the reference system. These tests exercise the loaded embedded
/// seed and the persistence path, including the repair of existing rows that
/// were seeded before the Arabic names were supplied.
/// </remarks>
public sealed class ClinicalSubGroupArabicCatalogueTests
{
    private static readonly (int Code, string English, string Arabic, bool DeleteProtected)[] Approved =
    [
        (1, "BLOOD GLUCOSE", "سكر الدم", true),
        (2, "KIDNEY FUNCTIONS", "وظائف الكلى", true),
        (3, "LIVER FUNCTIONS", "وظائف الكبد", true),
        (4, "LIPIDS PROFILE", "صورة الدهون", true),
        (5, "URINE EXAMINATION", "فحص البول", true),
        (6, "STOOL EXAMINATION", "فحص البراز", true),
        (7, "Autoimmune diseases", "أمراض المناعة الذاتية", true),
        (8, "BLOOD GROUP", "فصيلة الدم", true),
        (9, "Erythrocyte Sedimentation Rate", "سرعة ترسيب الدم", true),
        (10, "CULTURE AND SENSITIVITY", "المزرعة والحساسية", true),
        (11, "BLOOD PICTURE", "صورة الدم", true),
        (12, "SERODIAGNOSIS", "التشخيص المصلي", true),
        (13, "Hepatitis Markers", "دلالات الالتهاب الكبدي الفيروسي", true),
        (14, "TOXOPLASMOSOIS", "داء المقوسات (التوكسوبلازما)", true),
        (15, "HEMATOLOGY", "أمراض الدم", true),
        (16, "Thyroid Hormones", "هرمونات الغدة الدرقية", true),
        (17, "Antiphospholipid antibody syndrome", "متلازمة أضداد الفوسفوليبيد", true),
        (18, "Cardiac Markers", "دلالات القلب", true),
        (19, "TORCH Screen", "فحص التورش", true),
        (20, "Coagulation Profile", "ملف التجلط", true),
        (21, "Pancreas Hormones", "هرمونات البنكرياس", true),
        (22, "Separate", "تحاليل منفصلة", true),
        (23, "Semen Examination", "تحليل السائل المنوي", true),
        (24, "Tumors Markers", "دلالات الأورام", true),
        (25, "Serum Electrolytes", "أملاح المصل", true),
        (26, "Urine Electrolytes", "أملاح البول", true),
        (27, "CSF Electrolytes", "أملاح السائل النخاعي", true),
        (28, "Vitamins", "الفيتامينات", true),
        (29, "Trace Elements", "العناصر النزرة", true),
        (30, "Iron Tests", "تحاليل الحديد", true),
        (31, "Pregnancy Tests", "اختبارات الحمل", true),
        (32, "Fertlity Hormones", "هرمونات الخصوبة", true),
        (33, "Suprarenal Hormones", "هرمونات الغدة الكظرية", true),
        (34, "VIROLOGY", "علم الفيروسات", true),
        (35, "MOLECULAR BIOLOGY", "البيولوجيا الجزيئية", true),
        (37, "Drug Monitoring", "مراقبة تركيز الأدوية", true),
        (38, "Drugs of Abuse", "الكشف عن المواد المخدرة", true),
        (39, "Coagulation Factors", "عوامل التجلط", true),
        (40, "Immunoglobulins", "الغلوبولينات المناعية", true),
        (41, "Blood Gases", "غازات الدم", true),
        (42, "Hemoglobin electrophoresis", "الرحلان الكهربائي للهيموغلوبين", true),
        (43, "Protein electrophoresis", "الرحلان الكهربائي للبروتينات", true),
        (44, "Aminogram", "ملف الأحماض الأمينية", true),
        (45, "WBCs function", "وظائف كرات الدم البيضاء", false),
        (47, "Renal Failure", "الفشل الكلوي", false),
        (48, "Diabetes profile", "ملف السكري", false),
        (49, "Allergy Screen", "فحص الحساسية", false),
        (50, "CYTOPATHOLOGY", "الباثولوجيا الخلوية", false),
    ];

    [Fact]
    public void The_loaded_seed_carries_exactly_the_48_approved_sub_groups()
    {
        var seed = ClinicalCatalogueSeed.Load();

        Assert.Equal(48, seed.SubGroups.Count);
        Assert.Equal(48, Approved.Length);
        Assert.Equal(48, seed.SubGroups.Select(group => group.Code).Distinct().Count());
        Assert.DoesNotContain(36, seed.SubGroups.Select(group => group.Code));
        Assert.DoesNotContain(46, seed.SubGroups.Select(group => group.Code));

        foreach (var expected in Approved)
        {
            var actual = Assert.Single(seed.SubGroups, group => group.Code == expected.Code);

            Assert.Equal(expected.English, actual.Name);
            Assert.Equal(expected.Arabic, actual.ArabicName);
            Assert.Equal(expected.DeleteProtected, actual.IsDeleteProtected);
        }

        Assert.Equal(Approved.Select(row => row.Code), seed.SubGroups.Select(group => group.Code));
        Assert.All(seed.SubGroups, group =>
            Assert.False(string.IsNullOrWhiteSpace(group.ArabicName),
                $"The sub-group {group.Code} must carry an approved Arabic name."));
    }

    [Fact]
    public async Task Seeding_persists_all_48_approved_names_and_preserves_test_relationships()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(48, report.SubGroups.Seeded);
        Assert.Equal(0, report.SubGroups.ArabicNamesFilled);
        Assert.Empty(report.Conflicts);

        var persisted = await context.ClinicalSubGroups
            .AsNoTracking()
            .OrderBy(group => group.Code)
            .ToListAsync();

        Assert.Equal(48, persisted.Count);

        foreach (var expected in Approved)
        {
            var actual = Assert.Single(persisted, group => group.Code == expected.Code);
            Assert.Equal(expected.English, actual.Name);
            Assert.Equal(expected.Arabic, actual.ArabicName);
            Assert.Equal(expected.DeleteProtected, actual.IsDeleteProtected);
        }

        var tests = await context.TestDefinitions.AsNoTracking().ToListAsync();
        Assert.Equal(503, tests.Count);
        Assert.Equal(6, tests.Count(test => test.SubGroupCode == 0));
        Assert.All(tests.Where(test => test.SubGroupCode != 0), test =>
            Assert.Contains(test.SubGroupCode, persisted.Select(group => group.Code)));
    }

    [Fact]
    public async Task A_previously_seeded_catalogue_with_missing_arabic_names_is_repaired_by_code()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        foreach (var expected in Approved)
        {
            context.ClinicalSubGroups.Add(
                ClinicalSubGroup.Create(expected.Code, expected.English, null, expected.DeleteProtected));
        }

        await context.SaveChangesAsync();

        using var dryContext = database.CreateContext();
        var dry = await new ClinicalCatalogueSeeder(dryContext)
            .SeedAsync(ClinicalCatalogueSeed.Load(), dryRun: true);

        Assert.Equal(48, dry.SubGroups.ArabicNamesFilled);
        Assert.Equal(0, dry.SubGroups.Seeded);
        Assert.Equal(48, dry.SubGroups.AlreadyPresent);
        Assert.Empty(dryContext.ChangeTracker.Entries());
        Assert.All(await context.ClinicalSubGroups.ToListAsync(),
            group => Assert.Null(group.ArabicName));

        var seeder = new ClinicalCatalogueSeeder(context);
        var report = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(48, report.SubGroups.ArabicNamesFilled);
        Assert.Equal(0, report.SubGroups.Seeded);
        Assert.Equal(48, report.SubGroups.AlreadyPresent);
        Assert.Empty(report.Conflicts);

        var repaired = await context.ClinicalSubGroups.AsNoTracking().ToListAsync();
        Assert.Equal(48, repaired.Count);

        foreach (var expected in Approved)
        {
            var actual = Assert.Single(repaired, group => group.Code == expected.Code);
            Assert.Equal(expected.English, actual.Name);
            Assert.Equal(expected.Arabic, actual.ArabicName);
            Assert.Equal(expected.DeleteProtected, actual.IsDeleteProtected);
        }

        var repeat = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(0, repeat.SubGroups.ArabicNamesFilled);
        Assert.Equal(0, repeat.SubGroups.Seeded);
        Assert.Equal(48, repeat.SubGroups.AlreadyPresent);
        Assert.Empty(repeat.Conflicts);
        Assert.Equal(48, await context.ClinicalSubGroups.CountAsync());
    }

    [Fact]
    public async Task Non_empty_arabic_names_are_preserved_while_whitespace_only_names_are_filled()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var customCode = 11;
        var customArabic = "صورة دم مخصصة";
        var approvedForCustom = Approved.Single(row => row.Code == customCode);
        var whitespaceCode = 14;
        var approvedForWhitespace = Approved.Single(row => row.Code == whitespaceCode);

        foreach (var expected in Approved)
        {
            var arabic = expected.Code switch
            {
                var code when code == customCode => customArabic,
                var code when code == whitespaceCode => "   ",
                _ => null,
            };

            context.ClinicalSubGroups.Add(
                ClinicalSubGroup.Create(expected.Code, expected.English, arabic, expected.DeleteProtected));
        }

        await context.SaveChangesAsync();

        var report = await new ClinicalCatalogueSeeder(context)
            .SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(48, report.SubGroups.AlreadyPresent);
        Assert.Equal(47, report.SubGroups.ArabicNamesFilled);
        Assert.Equal(48, await context.ClinicalSubGroups.CountAsync());

        var conflict = Assert.Single(
            report.Conflicts,
            item => item.Catalogue == "Clinical sub-groups" && item.Key == customCode.ToString());
        Assert.Contains("ArabicName", conflict.Fields);

        var custom = await context.ClinicalSubGroups.SingleAsync(group => group.Code == customCode);
        Assert.Equal(customArabic, custom.ArabicName);
        Assert.NotEqual(approvedForCustom.Arabic, custom.ArabicName);

        var whitespace = await context.ClinicalSubGroups.SingleAsync(group => group.Code == whitespaceCode);
        Assert.Equal(approvedForWhitespace.Arabic, whitespace.ArabicName);
    }

    [Fact]
    public async Task An_existing_empty_arabic_name_is_filled_without_overwriting_a_custom_name()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var emptyCode = 1;
        var customCode = 2;
        var customArabic = "اسم عربي من المختبر";

        context.ClinicalSubGroups.Add(ClinicalSubGroup.Create(emptyCode, "BLOOD GLUCOSE", "", true));
        context.ClinicalSubGroups.Add(ClinicalSubGroup.Create(customCode, "KIDNEY FUNCTIONS", customArabic, true));
        await context.SaveChangesAsync();

        var seeder = new ClinicalCatalogueSeeder(context);
        var report = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());

        Assert.Equal(2, report.SubGroups.AlreadyPresent);
        Assert.Equal(1, report.SubGroups.ArabicNamesFilled);
        Assert.Equal(Approved.Single(row => row.Code == emptyCode).Arabic,
            (await context.ClinicalSubGroups.SingleAsync(group => group.Code == emptyCode)).ArabicName);
        Assert.Equal(customArabic,
            (await context.ClinicalSubGroups.SingleAsync(group => group.Code == customCode)).ArabicName);

        var repeat = await seeder.SeedAsync(ClinicalCatalogueSeed.Load());
        Assert.Equal(0, repeat.SubGroups.ArabicNamesFilled);
        Assert.Single(repeat.Conflicts, item => item.Catalogue == "Clinical sub-groups" && item.Key == "2");
    }
}
