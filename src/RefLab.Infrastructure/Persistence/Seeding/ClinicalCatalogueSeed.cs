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

    /// <summary>
    /// The resource the qualitative outcome vocabulary is carried in.
    /// </summary>
    public const string OutcomeResourceName =
        "RefLab.Infrastructure.Persistence.Seeding.SeedData.qualitative-outcomes.json";

    /// <summary>
    /// The qualitative outcome vocabulary the project owner supplied.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The vocabulary of a qualitative test is clinical content, and the content
    /// of this catalogue was supplied by the project owner for decision
    /// DEC-21.10 (option OPT-B). It is carried forward exactly as it was
    /// supplied: no wording is invented, no interpretation is generalised from
    /// one test to another, and a row that cannot be carried is refused and
    /// reported rather than approximated.
    /// </para>
    /// </remarks>
    public IReadOnlyList<SeedOutcome> Outcomes { get; init; } = Array.Empty<SeedOutcome>();

    /// <summary>
    /// The physiological conditions the carried catalogue names.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A band that is qualified by a condition names that condition by its
    /// code, and the code has to exist in the catalogue of the laboratory:
    /// a band that names a condition the laboratory does not hold can never
    /// be selected for a patient.
    /// </para>
    /// <para>
    /// The condition carried forward is the one the pregnancy bands of the
    /// catalogue name. The vocabulary of the conditions of the laboratory is
    /// the laboratory's own — the reference system filtered the bands of an
    /// analyte on the pregnancy or smoking state of the patient, but the
    /// values it compared were never traced — so the code is carried as the
    /// laboratory's own code and the laboratory adds the conditions it
    /// needs from the catalogue administration.
    /// </para>
    /// </remarks>
    public IReadOnlyList<SeedCondition> Conditions { get; init; } = Array.Empty<SeedCondition>();

    /// <summary>
    /// Where the qualitative outcome vocabulary came from.
    /// </summary>
    /// <remarks>
    /// The provenance of the vocabulary is kept beside the vocabulary itself, so
    /// that a laboratory reading the reconciliation report can see which
    /// decision the content rests on and who approved it.
    /// </remarks>
    public QualitativeOutcomeVocabulary? OutcomeVocabulary { get; init; }

    /// <summary>Reads the seed from the embedded resource.</summary>
    /// <returns>The catalogue.</returns>
    public static ClinicalCatalogueSeed Load()
    {
        var assembly = typeof(ClinicalCatalogueSeed).GetTypeInfo().Assembly;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(
                $"The clinical catalogue seed resource '{ResourceName}' is missing from the assembly.");

        var seed = JsonSerializer.Deserialize<ClinicalCatalogueSeed>(stream, options)
            ?? throw new InvalidOperationException("The clinical catalogue seed could not be read.");

        var outcomes = LoadOutcomes(assembly, options);

        return seed with
        {
            Outcomes = outcomes.Outcomes,
            OutcomeVocabulary = outcomes.Vocabulary,
        };
    }

    /// <summary>
    /// Reads the qualitative outcome vocabulary the owner supplied.
    /// </summary>
    /// <param name="assembly">The assembly the resource is carried in.</param>
    /// <param name="options">The serializer options.</param>
    /// <returns>The flattened vocabulary and its provenance.</returns>
    private static (IReadOnlyList<SeedOutcome> Outcomes, QualitativeOutcomeVocabulary Vocabulary) LoadOutcomes(
        System.Reflection.Assembly assembly,
        JsonSerializerOptions options)
    {
        using var stream = assembly.GetManifestResourceStream(OutcomeResourceName)
            ?? throw new InvalidOperationException(
                $"The qualitative outcome seed resource '{OutcomeResourceName}' is missing from the assembly.");

        var file = JsonSerializer.Deserialize<QualitativeOutcomeFile>(stream, options)
            ?? throw new InvalidOperationException("The qualitative outcome seed could not be read.");

        var outcomes = new List<SeedOutcome>();

        foreach (var test in file.Outcomes)
        {
            foreach (var entry in test.Outcomes)
            {
                outcomes.Add(new SeedOutcome(
                    test.TestCode,
                    test.TestName,
                    entry.Text,
                    entry.Classification,
                    entry.DisplayOrder));
            }
        }

        var vocabulary = new QualitativeOutcomeVocabulary(
            file.SchemaVersion,
            file.Source,
            file.Note,
            file.Decision);

        return (outcomes, vocabulary);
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
    int ReferenceRangesWithNoAgeUnit = 0,
    int UnitNamesUsedByConversionFactorsWithoutAUnitRow = 0);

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

/// <summary>
/// A physiological condition of the laboratory.
/// </summary>
/// <param name="Id">The identity of the condition.</param>
/// <param name="Code">The code a reference range or a patient names it by.</param>
/// <param name="DisplayName">The name the laboratory displays for it.</param>
/// <param name="IsActive">Whether the condition may still be assigned.</param>
/// <param name="SortOrder">The position of the condition in the list.</param>
public sealed record SeedCondition(
    int Id,
    string Code,
    string DisplayName,
    bool IsActive,
    int SortOrder);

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

/// <summary>
/// One outcome of one qualitative test, as the project owner supplied it.
/// </summary>
/// <param name="TestCode">The test the outcome belongs to.</param>
/// <param name="TestName">
/// The name of the test, exactly as the owner wrote it. It is carried for the
/// laboratory's reading; it is never written into the laboratory's catalogue,
/// whose test names are the laboratory's own.
/// </param>
/// <param name="OutcomeText">The wording of the outcome, exactly as the owner wrote it.</param>
/// <param name="Classification">
/// The interpretation the owner assigned to the outcome, exactly as the owner
/// wrote it. It is carried as written rather than as an enumeration, so that a
/// classification the laboratory does not know is refused and reported instead
/// of being read as one the laboratory does.
/// </param>
/// <param name="DisplayOrder">The order the outcome is offered in.</param>
public sealed record SeedOutcome(
    int TestCode,
    string TestName,
    string OutcomeText,
    string Classification,
    int DisplayOrder);

/// <summary>
/// The provenance of the qualitative outcome vocabulary.
/// </summary>
/// <param name="SchemaVersion">The version of the vocabulary the owner supplied.</param>
/// <param name="Source">Where the vocabulary came from.</param>
/// <param name="Note">What the owner stated about the vocabulary.</param>
/// <param name="Decision">The decision of the project owner the vocabulary rests on.</param>
public sealed record QualitativeOutcomeVocabulary(
    int SchemaVersion,
    string Source,
    string Note,
    string Decision);

/// <summary>
/// The owner's outcome vocabulary, as it is carried in the resource.
/// </summary>
/// <param name="SchemaVersion">The version of the vocabulary.</param>
/// <param name="Source">Where the vocabulary came from.</param>
/// <param name="Note">What the owner stated about the vocabulary.</param>
/// <param name="Decision">The decision of the project owner the vocabulary rests on.</param>
/// <param name="Outcomes">The vocabulary, one entry per test.</param>
public sealed record QualitativeOutcomeFile(
    int SchemaVersion,
    string Source,
    string Note,
    string Decision,
    IReadOnlyList<QualitativeOutcomeTest> Outcomes);

/// <summary>
/// The outcome vocabulary of one test, as the owner supplied it.
/// </summary>
/// <param name="TestCode">The test the vocabulary belongs to.</param>
/// <param name="TestName">The name of the test, exactly as the owner wrote it.</param>
/// <param name="Outcomes">The outcomes of the test.</param>
public sealed record QualitativeOutcomeTest(
    int TestCode,
    string TestName,
    IReadOnlyList<QualitativeOutcomeEntry> Outcomes);

/// <summary>
/// One outcome, as the owner supplied it.
/// </summary>
/// <param name="Text">The wording of the outcome, exactly as the owner wrote it.</param>
/// <param name="Classification">The interpretation the owner assigned to it, exactly as it was written.</param>
/// <param name="DisplayOrder">The order the outcome is offered in.</param>
public sealed record QualitativeOutcomeEntry(
    string Text,
    string Classification,
    int DisplayOrder);
