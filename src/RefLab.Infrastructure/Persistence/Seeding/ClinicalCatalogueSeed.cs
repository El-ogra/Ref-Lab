using System.Reflection;
using System.Text.Json;

namespace RefLab.Infrastructure.Persistence.Seeding;

/// <summary>
/// The clinical catalogue carried forward from the reference laboratory system.
/// </summary>
/// <remarks>
/// <para>
/// The content is the shipped catalogue of the reference laboratory system:
/// 48 clinical sub-groups, 503 named tests, 1,152 reference ranges, 70 units of
/// measurement, 167 conversion factors, 650 abbreviations and 2 groups of
/// clinical constants. It is stored as data, not as code, so that the
/// laboratory owns it.
/// </para>
/// <para>
/// <b>Three adjustments were made when the rows were extracted</b>, and none of
/// them invents content:
/// </para>
/// <list type="bullet">
/// <item><description>
/// 357 of the 503 tests carry no explicit English name in the legacy row; the
/// analyte name is used instead. The legacy catalogue simply left that column
/// empty for most rows, and the analyte name is the label the laboratory
/// actually works with — it is also the key the conversion factors use.
/// </description></item>
/// <item><description>
/// Unit names in the legacy conversion table are stored with the code page's
/// escape characters in place of the micro sign and the superscript digits.
/// They are restored to their proper characters so that a conversion factor
/// refers to the same unit row as the unit catalogue.
/// </description></item>
/// <item><description>
/// 106 catalogue rows carried no name at all and were therefore not carried
/// forward. They were excluded when the data was extracted, before the seeder
/// saw them; the seeder reports the number from
/// <see cref="SourceSummary"/> rather than counting them itself.
/// </description></item>
/// </list>
/// <para>
/// Nothing else was changed. No name, limit, factor, constant or identifier was
/// invented, and every row that could not be carried faithfully is reported by
/// the seeder rather than dropped silently.
/// </para>
/// </remarks>
public sealed record ClinicalCatalogueSeed(
    int SchemaVersion,
    string Source,
    string Note,
    ClinicalCatalogueSourceSummary SourceSummary,
    IReadOnlyList<SeedSubGroup> SubGroups,
    IReadOnlyList<SeedTest> Tests,
    IReadOnlyList<SeedReferenceRange> ReferenceRanges,
    IReadOnlyList<SeedUnit> Units,
    IReadOnlyList<SeedConversion> Conversions,
    IReadOnlyList<SeedAbbreviation> Abbreviations,
    IReadOnlyList<SeedConstant> Constants)
{
    /// <summary>The resource the seed is carried in.</summary>
    public const string ResourceName = "RefLab.Infrastructure.Persistence.Seeding.SeedData.clinical-catalogue.json";

    /// <summary>Reads the seed from the embedded resource.</summary>
    /// <returns>The catalogue.</returns>
    public static ClinicalCatalogueSeed Load()
    {
        var assembly = typeof(ClinicalCatalogueSeed).GetTypeInfo().Assembly;

        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(
                $"The clinical catalogue seed resource '{ResourceName}' is missing from the assembly.");

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        return JsonSerializer.Deserialize<ClinicalCatalogueSeed>(stream, options)
            ?? throw new InvalidOperationException("The clinical catalogue seed could not be read.");
    }
}

/// <summary>
/// What the source held before anything was carried forward.
/// </summary>
/// <param name="Note">What these numbers are.</param>
/// <param name="TestsReceived">Test records read from the source.</param>
/// <param name="TestsExcludedBecauseTheyCarriedNoName">
/// Test records that carried no name at all and were excluded when the data
/// was extracted. They are not part of the seed and the seeder does not count
/// them.
/// </param>
/// <param name="ReferenceRangesReceived">Reference range records read from the source.</param>
/// <param name="SubGroupsReceived">Sub-group records read from the source.</param>
/// <param name="UnitsReceived">Unit records read from the source.</param>
/// <param name="ConversionsReceived">Conversion factor records read from the source.</param>
/// <param name="AbbreviationsReceived">Abbreviation records read from the source.</param>
/// <param name="ConstantsReceived">Clinical constant records read from the source.</param>
public sealed record ClinicalCatalogueSourceSummary(
    string Note,
    int TestsReceived,
    int TestsExcludedBecauseTheyCarriedNoName,
    int ReferenceRangesReceived,
    int SubGroupsReceived,
    int UnitsReceived,
    int ConversionsReceived,
    int AbbreviationsReceived,
    int ConstantsReceived,
    int ReferenceRangesWithNoAgeUnit = 0);

/// <summary>A clinical sub-group.</summary>
public sealed record SeedSubGroup(int Code, string Name, string? ArabicName, bool IsDeleteProtected);

/// <summary>A test in the catalogue.</summary>
public sealed record SeedTest(
    int Code,
    string Name,
    string SimpleName,
    bool NameWasExplicit,
    int SubGroupCode,
    int ArrangementNumber,
    string? Abbreviation,
    string? ArabicName,
    string? WorkSheetName,
    string? WorkSheetName2,
    string? HistoryName,
    string? BarcodeSymbol,
    string? SampleType,
    string? Description,
    string? Effect,
    string? Usage,
    decimal PatientPrice,
    decimal LabPrice,
    decimal OtherLabPrice,
    bool IsActive,
    bool IsSendOut,
    string? OtherLabName,
    string? ReferenceRangeType);

/// <summary>A reference range.</summary>
public sealed record SeedReferenceRange(
    int Id,
    int? TestCode,
    string TestSimpleName,
    int SubGroupCode,
    string SexScope,
    decimal? AgeFrom,
    decimal? AgeTo,
    string? AgeUnit,
    decimal? LowLimit,
    decimal? HighLimit,
    string? LowExceptionText,
    string? HighExceptionText,
    string? LowComment,
    string? HighComment,
    string? RangeText,
    string? Unit,
    string? ReferenceRangeType,
    decimal? PregnancySmokingFactor,
    string? ConditionCode);

/// <summary>A unit of measurement.</summary>
public sealed record SeedUnit(int Id, string Name);

/// <summary>A conversion factor between two units.</summary>
public sealed record SeedConversion(
    string TestSimpleName,
    string FromUnit,
    string ToUnit,
    decimal Factor,
    int FromDecimals,
    int ToDecimals);

/// <summary>An abbreviation and its meaning.</summary>
public sealed record SeedAbbreviation(int Id, string Abbreviation, string Meaning);

/// <summary>A group of clinical constants.</summary>
public sealed record SeedConstant(string GroupName, IReadOnlyList<string?> Values);
