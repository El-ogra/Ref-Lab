using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.ValueObjects;
using RefLab.Infrastructure.Persistence;
using RefLab.Infrastructure.Persistence.Seeding;

namespace RefLab.Infrastructure.Tests.Persistence;

/// <summary>
/// Every string the shipped catalogue carries has to fit the column it is
/// written to.
/// </summary>
/// <remarks>
/// <para>
/// The catalogue is clinical content: it is carried forward exactly as it
/// was extracted, and it may not be shortened, renamed or dropped to make a
/// column fit. A column that is narrower than the content it has to hold
/// therefore refuses the write, and the laboratory is left with a catalogue
/// that cannot be seeded at all.
/// </para>
/// <para>
/// SQLite does not enforce the length of a column, so the catalogue suite
/// cannot see this defect; only a real SQL Server refuses the write. The
/// guard is therefore written against the model, which every provider builds
/// its schema from: it compares the content the catalogue carries with the
/// width the model declares, and it holds on every provider.
/// </para>
/// </remarks>
public sealed class ClinicalCatalogueColumnWidthTests
{
    /// <summary>The width of the abbreviation and of the barcode symbol.</summary>
    private const int CatalogueLabelWidth = 64;

    /// <summary>The width of a unit name carried by a conversion factor.</summary>
    private const int UnitNameWidth = 32;

    /// <summary>
    /// Every string the catalogue carries fits the column it is written to.
    /// </summary>
    [Fact]
    public void Every_carried_catalogue_string_fits_the_column_it_is_written_to()
    {
        using var context = CreateSqlServerContext();

        var seed = ClinicalCatalogueSeed.Load();

        var test = context.Model.FindEntityType(typeof(TestDefinition))!;
        var range = context.Model.FindEntityType(typeof(ReferenceRange))!;
        var interval = Owned(range, "Interval");
        var conversion = context.Model.FindEntityType(typeof(ConversionFactor))!;
        var unit = context.Model.FindEntityType(typeof(TestUnit))!;
        var abbreviation = context.Model.FindEntityType(typeof(Abbreviation))!;
        var subGroup = context.Model.FindEntityType(typeof(ClinicalSubGroup))!;

        // The tests of the catalogue.
        AssertFits(seed.Tests.Select(row => row.Abbreviation), test, nameof(TestDefinition.Abbreviation));
        AssertFits(seed.Tests.Select(row => row.BarcodeSymbol), test, nameof(TestDefinition.BarcodeSymbol));
        AssertFits(seed.Tests.Select(row => row.SimpleName), test, nameof(TestDefinition.SimpleName));
        AssertFits(seed.Tests.Select(row => row.Name), test, nameof(TestDefinition.Name));
        AssertFits(seed.Tests.Select(row => row.ArabicName), test, nameof(TestDefinition.ArabicName));
        AssertFits(seed.Tests.Select(row => row.SampleType), test, nameof(TestDefinition.SampleType));
        AssertFits(seed.Tests.Select(row => row.WorkSheetName), test, nameof(TestDefinition.WorkSheetName));
        AssertFits(seed.Tests.Select(row => row.WorkSheetName2), test, nameof(TestDefinition.WorkSheetName2));
        AssertFits(seed.Tests.Select(row => row.HistoryName), test, nameof(TestDefinition.HistoryName));
        AssertFits(seed.Tests.Select(row => row.OtherLabName), test, nameof(TestDefinition.OtherLabName));
        AssertFits(seed.Tests.Select(row => row.Description), test, nameof(TestDefinition.Description));
        AssertFits(seed.Tests.Select(row => row.Effect), test, nameof(TestDefinition.Effect));
        AssertFits(seed.Tests.Select(row => row.Usage), test, nameof(TestDefinition.Usage));

        // The reference ranges.
        AssertFits(seed.ReferenceRanges.Select(row => row.TestSimpleName), range, nameof(ReferenceRange.TestSimpleName));
        AssertFits(seed.ReferenceRanges.Select(row => row.ReferenceRangeType), range, nameof(ReferenceRange.ReferenceRangeType));
        AssertFits(seed.ReferenceRanges.Select(row => row.ConditionCode), range, nameof(ReferenceRange.ConditionCode));
        AssertFits(seed.ReferenceRanges.Select(row => row.Unit), interval, "Unit");
        AssertFits(seed.ReferenceRanges.Select(row => row.RangeText), interval, "RangeText");
        AssertFits(seed.ReferenceRanges.Select(row => row.LowExceptionText), interval, "LowExceptionText");
        AssertFits(seed.ReferenceRanges.Select(row => row.HighExceptionText), interval, "HighExceptionText");
        AssertFits(seed.ReferenceRanges.Select(row => row.LowComment), interval, "LowComment");
        AssertFits(seed.ReferenceRanges.Select(row => row.HighComment), interval, "HighComment");

        // The conversion factors.
        AssertFits(seed.Conversions.Select(row => row.TestSimpleName), conversion, nameof(ConversionFactor.TestSimpleName));
        AssertFits(seed.Conversions.Select(row => row.FromUnit), conversion, nameof(ConversionFactor.FromUnit));
        AssertFits(seed.Conversions.Select(row => row.ToUnit), conversion, nameof(ConversionFactor.ToUnit));

        // The units, the abbreviations and the sub-groups.
        AssertFits(seed.Units.Select(row => row.Name), unit, nameof(TestUnit.Name));
        AssertFits(seed.Abbreviations.Select(row => row.Abbreviation), abbreviation, nameof(Abbreviation.Text));
        AssertFits(seed.Abbreviations.Select(row => row.Meaning), abbreviation, nameof(Abbreviation.Meaning));
        AssertFits(seed.SubGroups.Select(row => row.Name), subGroup, nameof(ClinicalSubGroup.Name));
        AssertFits(seed.SubGroups.Select(row => row.ArabicName), subGroup, nameof(ClinicalSubGroup.ArabicName));
    }

    /// <summary>
    /// The columns the content of the catalogue overflowed are wide enough
    /// for the content they carry.
    /// </summary>
    /// <remarks>
    /// The widths are the ones the migration widens the columns to. The
    /// longest abbreviation the catalogue carries is fifty characters and the
    /// longest unit name is thirty, so the columns hold them with room to
    /// spare.
    /// </remarks>
    [Fact]
    public void The_columns_the_catalogue_overflowed_are_wide_enough_for_it()
    {
        using var context = CreateSqlServerContext();

        var seed = ClinicalCatalogueSeed.Load();

        var test = context.Model.FindEntityType(typeof(TestDefinition))!;
        var conversion = context.Model.FindEntityType(typeof(ConversionFactor))!;

        Assert.Equal(
            CatalogueLabelWidth,
            test.FindProperty(nameof(TestDefinition.Abbreviation))!.GetMaxLength());
        Assert.Equal(
            CatalogueLabelWidth,
            test.FindProperty(nameof(TestDefinition.BarcodeSymbol))!.GetMaxLength());
        Assert.Equal(
            UnitNameWidth,
            conversion.FindProperty(nameof(ConversionFactor.FromUnit))!.GetMaxLength());
        Assert.Equal(
            UnitNameWidth,
            conversion.FindProperty(nameof(ConversionFactor.ToUnit))!.GetMaxLength());

        // The evidence the widths were taken from.
        var longestAbbreviation = seed.Tests
            .Select(row => row.Abbreviation)
            .Where(value => value is not null)
            .Max(value => value!.Length);
        var longestBarcodeSymbol = seed.Tests
            .Select(row => row.BarcodeSymbol)
            .Where(value => value is not null)
            .Max(value => value!.Length);
        var longestUnitName = seed.Conversions
            .SelectMany(row => new[] { row.FromUnit, row.ToUnit })
            .Max(value => value.Length);

        Assert.True(longestAbbreviation <= CatalogueLabelWidth);
        Assert.True(longestBarcodeSymbol <= CatalogueLabelWidth);
        Assert.True(longestUnitName <= UnitNameWidth);
    }

    private static RefLabDbContext CreateSqlServerContext()
    {
        var options = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer("Server=localhost;Database=RefLab;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new RefLabDbContext(options);
    }

    private static IEntityType Owned(IEntityType type, string navigation) =>
        type.GetNavigations()
            .Single(candidate => candidate.Name == navigation)
            .TargetEntityType;

    private static void AssertFits(IEnumerable<string?> values, IEntityType type, string propertyName)
    {
        var property = type.FindProperty(propertyName);

        Assert.NotNull(property);

        var maxLength = property!.GetMaxLength();

        Assert.NotNull(maxLength);

        var carried = values.Where(value => value is not null).ToArray();

        if (carried.Length == 0)
        {
            return;
        }

        var longest = carried.MaxBy(value => value!.Length)!;

        Assert.True(
            longest.Length <= maxLength,
            $"The catalogue carries '{longest}' — {longest.Length} characters — for {type.ClrType.Name}.{propertyName}, "
            + $"and the column holds {maxLength}. The column has to be widened; the content may not be shortened.");
    }
}
