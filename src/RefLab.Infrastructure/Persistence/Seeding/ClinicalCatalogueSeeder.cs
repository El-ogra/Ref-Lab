using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;

namespace RefLab.Infrastructure.Persistence.Seeding;

/// <summary>
/// How one catalogue fared.
/// </summary>
/// <param name="Received">Records the seeder was given.</param>
/// <param name="Eligible">Records that could be carried into the laboratory database.</param>
/// <param name="Seeded">Records written.</param>
/// <param name="AlreadyPresent">Records left alone because the laboratory already holds that key.</param>
/// <param name="Rejected">Records that could not be carried and were not written.</param>
public sealed record ClinicalCatalogueCounts(
    int Received,
    int Eligible,
    int Seeded,
    int AlreadyPresent,
    int Rejected)
{
    /// <summary>Existing rows whose missing Arabic name was filled by the repair.</summary>
    public int ArabicNamesFilled { get; init; }
}

/// <summary>
/// A record whose key already exists in the laboratory database but whose
/// content differs from the carried content.
/// </summary>
/// <param name="Catalogue">The catalogue the record belongs to.</param>
/// <param name="Key">The key that already exists.</param>
/// <param name="Difference">What differs, in plain words.</param>
public sealed record ClinicalSeedConflict(string Catalogue, string Key, string Difference)
{
    /// <summary>
    /// The names of the fields that differ.
    /// </summary>
    /// <remarks>
    /// A conflict that says only that "something" differs cannot be acted on.
    /// The laboratory has to know <em>which</em> field of the record it already
    /// holds differs from the carried content, so that it can decide whether the
    /// laboratory's own value or the carried one is the right one.
    /// </remarks>
    public IReadOnlyList<string> Fields { get; init; } = Array.Empty<string>();
}

/// <summary>
/// A record the seeder refused to carry.
/// </summary>
/// <param name="Catalogue">The catalogue the record belongs to.</param>
/// <param name="Key">The key of the refused record.</param>
/// <param name="Reason">Why it was refused.</param>
public sealed record ClinicalSeedRejection(string Catalogue, string Key, string Reason);

/// <summary>
/// The outcome of a catalogue seeding run.
/// </summary>
public sealed record ClinicalCatalogueSeedReport(
    ClinicalCatalogueCounts SubGroups,
    ClinicalCatalogueCounts Tests,
    ClinicalCatalogueCounts ReferenceRanges,
    ClinicalCatalogueCounts Units,
    ClinicalCatalogueCounts Conversions,
    ClinicalCatalogueCounts Abbreviations,
    ClinicalCatalogueCounts Constants,
    ClinicalCatalogueCounts Outcomes,
    IReadOnlyList<ClinicalSeedConflict> Conflicts,
    IReadOnlyList<ClinicalSeedRejection> Rejections,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// What the source held before anything was carried forward.
    /// </summary>
    /// <remarks>
    /// These are <em>extraction</em> statistics, not the outcome of the run. They
    /// are kept apart from the counts above so that a reader never mistakes the
    /// size of the source for the number of records the seeder wrote.
    /// </remarks>
    public ClinicalCatalogueSourceSummary? Source { get; init; }

    /// <summary>
    /// Where the qualitative outcome vocabulary came from.
    /// </summary>
    /// <remarks>
    /// The vocabulary of the qualitative tests is clinical content, and this
    /// content was supplied by the project owner. The report carries its
    /// provenance so that a laboratory reading the report can see which
    /// decision the content rests on.
    /// </remarks>
    public QualitativeOutcomeVocabulary? OutcomeVocabulary { get; init; }

    /// <summary>
    /// What the run states about the catalogue that is not a warning.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A warning is something the laboratory has to <em>do</em>: a record that
    /// was refused, a band whose age window the source never recorded, a
    /// factor the laboratory has to configure. Everything the run states about
    /// the shape of the catalogue itself is not a warning, and reporting it as
    /// one would train the reader to ignore the section.
    /// </para>
    /// <para>
    /// The information below is therefore a description of the catalogue that
    /// was carried forward: how many names were inherited from the analyte
    /// name, which bands carry the legacy condition marker, which bands are
    /// expressed in days or in months, and what the laboratory still has to
    /// confirm. It is kept in its own section so that the reader of the
    /// report can tell an action from a fact.
    /// </para>
    /// </remarks>
    public IReadOnlyList<string> Information { get; init; } = Array.Empty<string>();

    /// <summary>
    /// The physiological conditions the catalogue names.
    /// </summary>
    /// <remarks>
    /// A condition is the code a reference range and a patient name, and the
    /// catalogue of the conditions is what makes a condition-qualified band
    /// reachable at all.
    /// </remarks>
    public ClinicalCatalogueCounts Conditions { get; init; } = new(0, 0, 0, 0, 0);
}

/// <summary>
/// Writes the clinical catalogue into the laboratory database.
/// </summary>
/// <remarks>
/// <para>
/// Seeding the catalogue is a gated operation, exactly like applying a
/// migration: the laboratory owner decides when it runs and reads the report
/// it produces. The application never calls it at start-up.
/// </para>
/// <para>
/// The run is idempotent. A record whose key is already present is left alone,
/// so the operation can be repeated after an interrupted run without
/// duplicating anything. A record whose key is present but whose content
/// differs is <b>not</b> overwritten and is <b>not</b> treated as an ordinary
/// duplicate: it is reported as a conflict for the laboratory to resolve. The
/// one exception is a clinical sub-group that was seeded earlier with no Arabic
/// name: its approved Arabic name is filled by code, while any non-empty Arabic
/// name the laboratory already holds is preserved.
/// </para>
/// <para>
/// Nothing is invented. A record that cannot be carried faithfully is rejected,
/// counted and named, rather than being silently dropped or silently altered.
/// </para>
/// <para>
/// A dry run writes nothing and leaves nothing behind. It does not register a
/// single entity with the change tracker, so a dry run can never be committed
/// by accident afterwards.
/// </para>
/// </remarks>
public sealed class ClinicalCatalogueSeeder
{
    /// <summary>
    /// The first identifier the carried outcome vocabulary uses.
    /// </summary>
    /// <remarks>
    /// The laboratory allocates the identifier of an outcome it configures
    /// itself from the outcomes the test already holds, and from one for a test
    /// that has none. The carried vocabulary therefore starts above the
    /// identifiers the laboratory allocates from nothing, so that a carried
    /// outcome never takes an identifier the laboratory needs.
    /// </remarks>
    private const int OutcomeIdentifierBase = 10_000;

    /// <summary>
    /// The number of identifiers reserved for each test's outcome vocabulary.
    /// </summary>
    /// <remarks>
    /// The blocks of two tests are separated by this many identifiers, so that
    /// an outcome the laboratory adds to one test does not take the identifier
    /// of an outcome of another test.
    /// </remarks>
    private const int OutcomeIdentifierHeadroom = 100;

    /// <summary>
    /// The moment the project owner approved the qualitative outcome vocabulary.
    /// </summary>
    private static readonly DateTimeOffset OutcomeApprovalMoment =
        new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Who approved the qualitative outcome vocabulary.
    /// </summary>
    /// <remarks>
    /// The approval is the owner's recorded decision, and it is recorded as
    /// such. No person's name is invented for it.
    /// </remarks>
    private const string OutcomeApprovalBy = "Project owner (DEC-21.10 / OPT-B)";

    private readonly RefLabDbContext _context;

    /// <summary>Initialises a new seeder.</summary>
    /// <param name="context">The context to seed.</param>
    public ClinicalCatalogueSeeder(RefLabDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    /// <summary>Writes the catalogue.</summary>
    /// <param name="seed">The catalogue to write.</param>
    /// <param name="dryRun">
    /// When true the run computes what it would do and writes nothing. Nothing is
    /// registered with the change tracker either, so the run leaves no pending
    /// entity change that a later save could commit.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The reconciliation report.</returns>
    public async Task<ClinicalCatalogueSeedReport> SeedAsync(
        ClinicalCatalogueSeed seed,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var conflicts = new List<ClinicalSeedConflict>();
        var rejections = new List<ClinicalSeedRejection>();
        var warnings = new List<string>();
        var information = new List<string>();

        var existingSubGroups = await _context.ClinicalSubGroups
            .Select(g => new { g.Code, g.Name, g.ArabicName })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingTests = await _context.TestDefinitions
            .Select(t => new
            {
                t.Code,
                t.Name,
                t.SimpleName,
                t.SubGroupCode,
                t.PatientPrice,
                t.LabPrice,
                t.OtherLabPrice,
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingRanges = await _context.ReferenceRanges
            .Select(r => new
            {
                r.Id,
                r.TestCode,
                r.TestSimpleName,
                r.SexScope,
                r.Interval.LowLimit,
                r.Interval.HighLimit,
                r.Interval.RangeText,
                r.Interval.Unit,
                r.ReferenceRangeType,
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingUnits = await _context.TestUnits
            .Select(u => new { u.Id, u.Name })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingConversions = await _context.ConversionFactors
            .Select(c => new { c.TestSimpleName, c.FromUnit, c.ToUnit, c.Factor, c.FromDecimals, c.ToDecimals })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingAbbreviations = await _context.Abbreviations
            .Select(a => new { a.Id, a.Text, a.Meaning })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingConstants = await _context.ClinicalConstants
            .Select(c => new { c.GroupName, c.Values })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingConditions = await _context.PhysiologicalConditions
            .Select(condition => new
            {
                condition.Id,
                condition.Code,
                condition.DisplayName,
                condition.IsActive,
                condition.SortOrder,
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var existingOutcomes = await _context.TestOutcomes
            .Select(outcome => new
            {
                outcome.Id,
                outcome.TestCode,
                outcome.OutcomeText,
                outcome.Classification,
                outcome.DisplayOrder,
                outcome.IsActive,
                outcome.ReviewState,
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var subGroupByCode = existingSubGroups.ToDictionary(row => row.Code);
        var testByCode = existingTests.ToDictionary(row => row.Code);
        var rangeById = existingRanges.ToDictionary(row => row.Id);
        var unitById = existingUnits.ToDictionary(row => row.Id);
        var abbreviationById = existingAbbreviations.ToDictionary(row => row.Id);

        var conversionByKey = new Dictionary<(string, string, string), (decimal Factor, int FromDecimals, int ToDecimals)>();
        foreach (var row in existingConversions)
        {
            conversionByKey[(row.TestSimpleName, row.FromUnit, row.ToUnit)] =
                (row.Factor, row.FromDecimals, row.ToDecimals);
        }

        var constantByGroup = existingConstants.ToDictionary(row => row.GroupName, row => row.Values);

        // The key of an outcome is the test it belongs to together with the
        // wording of the outcome. The wording is compared without regard to
        // case, because that is how the laboratory looks an outcome up when it
        // classifies a result: the same word means the same thing whatever
        // case it was written in.
        var outcomeByKey = new Dictionary<(int TestCode, string OutcomeText), (OutcomeClassification Classification, int DisplayOrder)>(
            OutcomeKeyComparer.Instance);

        foreach (var row in existingOutcomes)
        {
            outcomeByKey[(row.TestCode, row.OutcomeText)] = (row.Classification, row.DisplayOrder);
        }

        // The identifiers the laboratory already holds. The seeder never writes
        // an identifier that is taken.
        var usedOutcomeIdentifiers = new HashSet<int>(existingOutcomes.Select(row => row.Id));


        var subGroupsSeeded = 0;
        var subGroupsArabicNamesFilled = 0;
        var subGroupArabicFills = new List<(int Code, string ArabicName)>();
        var testsSeeded = 0;
        var rangesSeeded = 0;
        var unitsSeeded = 0;
        var conversionsSeeded = 0;
        var abbreviationsSeeded = 0;
        var constantsSeeded = 0;
        var outcomesSeeded = 0;

        var subGroupsPresent = 0;
        var testsPresent = 0;
        var rangesPresent = 0;
        var unitsPresent = 0;
        var conversionsPresent = 0;
        var abbreviationsPresent = 0;
        var constantsPresent = 0;
        var outcomesPresent = 0;

        var subGroupsRejected = 0;
        var testsRejected = 0;
        var rangesRejected = 0;
        var rangesWithUnresolvedUnit = 0;
        var unitsRejected = 0;
        var conversionsRejected = 0;
        var abbreviationsRejected = 0;
        var constantsRejected = 0;
        var outcomesRejected = 0;

        var rejectedRangeIds = new List<int>();
        var rangesWithUnresolvedUnitKeys = new List<string>();
        var rejectedTestCodes = new List<int>();
        var rejectedUnitIds = new List<int>();
        var rejectedAbbreviationIds = new List<int>();
        var rejectedGroupNames = new List<string>();
        var rejectedOutcomeKeys = new List<string>();

        var knownTestCodes = seed.Tests.Select(t => t.Code).ToHashSet();

        // The tests an outcome may belong to: the tests of the carried
        // catalogue and the tests the laboratory already holds. An outcome that
        // names a test neither catalogue knows is refused and reported.
        var knownOutcomeTestCodes = knownTestCodes.ToHashSet();
        knownOutcomeTestCodes.UnionWith(existingTests.Select(row => row.Code));

        // The keys the carried content uses. A key that occurs twice inside the
        // carried content cannot be written twice: the second occurrence is
        // refused and reported, rather than being written and failing the save
        // with a duplicate-key error.
        var carriedSubGroupCodes = new HashSet<int>();
        var carriedTestCodes = new HashSet<int>();
        var carriedRangeIds = new HashSet<int>();
        var carriedUnitIds = new HashSet<int>();
        var carriedAbbreviationIds = new HashSet<int>();
        var carriedConversionKeys = new HashSet<(string, string, string)>();
        var carriedConstantGroups = new HashSet<string>(StringComparer.Ordinal);
        var carriedOutcomeKeys = new HashSet<(int TestCode, string OutcomeText)>(OutcomeKeyComparer.Instance);

        foreach (var row in seed.SubGroups)
        {
            if (!carriedSubGroupCodes.Add(row.Code))
            {
                subGroupsRejected++;
                rejections.Add(new ClinicalSeedRejection(
                    "Clinical sub-groups",
                    row.Code.ToString(CultureInfo.InvariantCulture),
                    "the carried content holds this code more than once"));
                continue;
            }

            if (subGroupByCode.TryGetValue(row.Code, out var existing))
            {
                subGroupsPresent++;

                var differing = new List<string>();

                if (!string.Equals(existing.Name, row.Name, StringComparison.Ordinal))
                {
                    differing.Add("Name");
                }

                if (!string.Equals(existing.ArabicName, row.ArabicName, StringComparison.Ordinal))
                {
                    if (string.IsNullOrWhiteSpace(existing.ArabicName) &&
                        !string.IsNullOrWhiteSpace(row.ArabicName))
                    {
                        // A sub-group that was seeded before the approved
                        // translations were supplied receives its Arabic name
                        // by code. A non-empty Arabic name belongs to the
                        // laboratory and is never replaced.
                        subGroupsArabicNamesFilled++;
                        subGroupArabicFills.Add((row.Code, row.ArabicName));
                    }
                    else
                    {
                        differing.Add("ArabicName");
                    }
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Clinical sub-groups",
                        row.Code.ToString(CultureInfo.InvariantCulture),
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: field == "Name" ? existing.Name : (existing.ArabicName ?? "nothing"),
                                    Carried: field == "Name" ? row.Name : (row.ArabicName ?? "nothing")))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var subGroup = ClinicalSubGroup.Create(
                row.Code,
                row.Name,
                row.ArabicName,
                row.IsDeleteProtected);

            if (!dryRun)
            {
                _context.ClinicalSubGroups.Add(subGroup);
            }

            subGroupsSeeded++;
        }

        // Fill the Arabic names of sub-groups that an earlier run already
        // inserted without one. The entity is re-read before the update so a
        // name the laboratory entered in the meantime is still preserved.
        if (subGroupArabicFills.Count > 0 && !dryRun)
        {
            foreach (var (code, arabicName) in subGroupArabicFills)
            {
                var subGroup = await _context.ClinicalSubGroups
                    .SingleAsync(candidate => candidate.Code == code, cancellationToken)
                    .ConfigureAwait(false);

                if (string.IsNullOrWhiteSpace(subGroup.ArabicName))
                {
                    subGroup.UpdateArabicName(arabicName);
                }
            }
        }

        foreach (var row in seed.Tests)
        {
            if (!carriedTestCodes.Add(row.Code))
            {
                testsRejected++;
                rejectedTestCodes.Add(row.Code);
                rejections.Add(new ClinicalSeedRejection(
                    "Tests",
                    row.Code.ToString(CultureInfo.InvariantCulture),
                    "the carried content holds this code more than once"));
                continue;
            }

            if (testByCode.TryGetValue(row.Code, out var existing))
            {
                testsPresent++;

                var differing = new List<string>();

                if (!string.Equals(existing.Name, row.Name, StringComparison.Ordinal))
                {
                    differing.Add("Name");
                }

                if (!string.Equals(existing.SimpleName, row.SimpleName, StringComparison.Ordinal))
                {
                    differing.Add("SimpleName");
                }

                if (existing.SubGroupCode != row.SubGroupCode)
                {
                    differing.Add("SubGroupCode");
                }

                if (existing.PatientPrice != row.PatientPrice)
                {
                    differing.Add("PatientPrice");
                }

                if (existing.LabPrice != row.LabPrice)
                {
                    differing.Add("LabPrice");
                }

                if (existing.OtherLabPrice != row.OtherLabPrice)
                {
                    differing.Add("OtherLabPrice");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Tests",
                        row.Code.ToString(CultureInfo.InvariantCulture),
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: field switch
                                    {
                                        "Name" => existing.Name,
                                        "SimpleName" => existing.SimpleName,
                                        "PatientPrice" => existing.PatientPrice.ToString(CultureInfo.InvariantCulture),
                                        "LabPrice" => existing.LabPrice.ToString(CultureInfo.InvariantCulture),
                                        "OtherLabPrice" => existing.OtherLabPrice.ToString(CultureInfo.InvariantCulture),
                                        _ => existing.SubGroupCode.ToString(CultureInfo.InvariantCulture),
                                    },
                                    Carried: field switch
                                    {
                                        "Name" => row.Name,
                                        "SimpleName" => row.SimpleName,
                                        "PatientPrice" => row.PatientPrice.ToString(CultureInfo.InvariantCulture),
                                        "LabPrice" => row.LabPrice.ToString(CultureInfo.InvariantCulture),
                                        "OtherLabPrice" => row.OtherLabPrice.ToString(CultureInfo.InvariantCulture),
                                        _ => row.SubGroupCode.ToString(CultureInfo.InvariantCulture),
                                    }))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var definition = TestDefinition.Create(
                row.Code,
                row.Name,
                row.SimpleName,
                row.SubGroupCode,
                row.ArrangementNumber);

            definition.UpdateDetails(
                row.SimpleName,
                row.Abbreviation,
                null,
                row.SampleType,
                SharedUnitOf(seed, row.Code),
                row.Description,
                row.Effect,
                row.Usage);

            definition.SetArabicName(row.ArabicName);
            definition.UpdatePrices(row.PatientPrice, row.LabPrice, row.OtherLabPrice);
            definition.ConfigureSendOut(row.IsSendOut, row.OtherLabName);

            if (!row.IsActive)
            {
                definition.Deactivate();
            }

            if (!dryRun)
            {
                _context.TestDefinitions.Add(definition);
            }

            testsSeeded++;
        }

        foreach (var row in seed.ReferenceRanges)
        {
            if (!carriedRangeIds.Add(row.Id))
            {
                rangesRejected++;
                rejectedRangeIds.Add(row.Id);
                rejections.Add(new ClinicalSeedRejection(
                    "Reference ranges",
                    row.Id.ToString(CultureInfo.InvariantCulture),
                    "the carried content holds this identifier more than once"));
                continue;
            }

            if (row.TestCode is null || !knownTestCodes.Contains(row.TestCode.Value))
            {
                rangesRejected++;
                rejectedRangeIds.Add(row.Id);
                rejections.Add(new ClinicalSeedRejection(
                    "Reference ranges",
                    row.Id.ToString(CultureInfo.InvariantCulture),
                    "the range names no test that the carried catalogue contains"));
                continue;
            }

            // The age unit of a range is established only when the source
            // established the age window it belongs to. A row whose window is
            // absent, or is the empty window the legacy columns hold when no
            // window was recorded, is carried forward with no unit at all: it
            // is inert, it never matches a patient, and it says why.
            var windowEstablished = row.AgeFrom.HasValue &&
                                  row.AgeTo.HasValue &&
                                  row.AgeFrom.Value != row.AgeTo.Value;

            AgeUnit? ageUnit = null;

            if (windowEstablished)
            {
                // A unit the domain does not know cannot be compared with the
                // age of a patient, because the unit of the patient's age is
                // not established either. Such a row is refused rather than
                // being given a unit it does not carry.
                if (!TryMapAgeUnit(row.AgeUnit, out var mapped))
                {
                    rangesRejected++;
                    rejectedRangeIds.Add(row.Id);
                    rejections.Add(new ClinicalSeedRejection(
                        "Reference ranges",
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        $"the age unit '{row.AgeUnit}' is not one of Years, Months or Days"));
                    continue;
                }

                ageUnit = mapped;
            }
            else
            {
                rangesWithUnresolvedUnit++;
                rangesWithUnresolvedUnitKeys.Add(
                    row.Id.ToString(CultureInfo.InvariantCulture) +
                    " (" + row.TestSimpleName + ")");
            }

            if (rangeById.TryGetValue(row.Id, out var existing))
            {
                rangesPresent++;

                var differing = new List<string>();

                if (existing.TestCode != row.TestCode.Value)
                {
                    differing.Add("TestCode");
                }

                if (!string.Equals(existing.TestSimpleName, row.TestSimpleName, StringComparison.Ordinal))
                {
                    differing.Add("TestSimpleName");
                }

                if (existing.SexScope != MapSexScope(row.SexScope))
                {
                    differing.Add("SexScope");
                }

                if (existing.LowLimit != row.LowLimit)
                {
                    differing.Add("LowLimit");
                }

                if (existing.HighLimit != row.HighLimit)
                {
                    differing.Add("HighLimit");
                }

                if (!string.Equals(existing.RangeText, row.RangeText, StringComparison.Ordinal))
                {
                    differing.Add("RangeText");
                }

                if (!string.Equals(existing.Unit, row.Unit, StringComparison.Ordinal))
                {
                    differing.Add("Unit");
                }

                if (!string.Equals(existing.ReferenceRangeType, row.ReferenceRangeType, StringComparison.Ordinal))
                {
                    differing.Add("ReferenceRangeType");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Reference ranges",
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: DescribeRangeField(
                                        field,
                                        existing.TestCode,
                                        existing.TestSimpleName,
                                        existing.SexScope,
                                        existing.LowLimit,
                                        existing.HighLimit,
                                        existing.RangeText,
                                        existing.Unit,
                                        existing.ReferenceRangeType),
                                    Carried: DescribeRangeField(field, row)))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var range = ReferenceRange.Create(
                row.Id,
                row.TestCode.Value,
                row.TestSimpleName,
                row.SubGroupCode,
                MapSexScope(row.SexScope),
                AgeBand.Create(row.AgeFrom, row.AgeTo, ageUnit),
                ReferenceInterval.Create(
                    row.LowLimit,
                    row.HighLimit,
                    row.LowExceptionText,
                    row.HighExceptionText,
                    row.LowComment,
                    row.HighComment,
                    row.RangeText,
                    row.Unit),
                row.ReferenceRangeType,
                row.PregnancySmokingFactor,
                row.ConditionCode);

            if (!dryRun)
            {
                _context.ReferenceRanges.Add(range);
            }

            rangesSeeded++;
        }

        foreach (var row in seed.Units)
        {
            if (!carriedUnitIds.Add(row.Id))
            {
                unitsRejected++;
                rejectedUnitIds.Add(row.Id);
                rejections.Add(new ClinicalSeedRejection(
                    "Units of measurement",
                    row.Id.ToString(CultureInfo.InvariantCulture),
                    "the carried content holds this identifier more than once"));
                continue;
            }

            if (unitById.TryGetValue(row.Id, out var existing))
            {
                unitsPresent++;

                if (!string.Equals(existing.Name, row.Name, StringComparison.Ordinal))
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Units of measurement",
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        DescribeDifference(("Name", existing.Name, row.Name)))
                    {
                        Fields = new[] { "Name" },
                    });
                }

                continue;
            }

            var unit = TestUnit.Create(row.Id, row.Name);

            if (!dryRun)
            {
                _context.TestUnits.Add(unit);
            }

            unitsSeeded++;
        }

        foreach (var row in seed.Conversions)
        {
            var key = (row.TestSimpleName, row.FromUnit, row.ToUnit);

            if (!carriedConversionKeys.Add(key))
            {
                conversionsRejected++;
                rejections.Add(new ClinicalSeedRejection(
                    "Conversion factors",
                    DescribeConversion(row.TestSimpleName, row.FromUnit, row.ToUnit),
                    "the carried content holds this conversion more than once"));
                continue;
            }

            if (conversionByKey.TryGetValue(key, out var existing))
            {
                conversionsPresent++;

                var differing = new List<string>();

                if (existing.Factor != row.Factor)
                {
                    differing.Add("Factor");
                }

                if (existing.FromDecimals != row.FromDecimals)
                {
                    differing.Add("FromDecimals");
                }

                if (existing.ToDecimals != row.ToDecimals)
                {
                    differing.Add("ToDecimals");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Conversion factors",
                        DescribeConversion(row.TestSimpleName, row.FromUnit, row.ToUnit),
                        "the laboratory holds the factor " + existing.Factor.ToString(CultureInfo.InvariantCulture) +
                        " with " + existing.FromDecimals + " and " + existing.ToDecimals + " decimals" +
                        " and the carried content holds the factor " + row.Factor.ToString(CultureInfo.InvariantCulture) +
                        " with " + row.FromDecimals + " and " + row.ToDecimals + " decimals" +
                        " (" + string.Join(", ", differing) + ")")
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var conversion = ConversionFactor.Create(
                row.TestSimpleName,
                row.FromUnit,
                row.ToUnit,
                row.Factor,
                row.FromDecimals,
                row.ToDecimals);

            if (!dryRun)
            {
                _context.ConversionFactors.Add(conversion);
            }

            conversionsSeeded++;
        }

        foreach (var row in seed.Abbreviations)
        {
            if (!carriedAbbreviationIds.Add(row.Id))
            {
                abbreviationsRejected++;
                rejectedAbbreviationIds.Add(row.Id);
                rejections.Add(new ClinicalSeedRejection(
                    "Abbreviations",
                    row.Id.ToString(CultureInfo.InvariantCulture),
                    "the carried content holds this identifier more than once"));
                continue;
            }

            if (abbreviationById.TryGetValue(row.Id, out var existing))
            {
                abbreviationsPresent++;

                var differing = new List<string>();

                if (!string.Equals(existing.Text, row.Abbreviation, StringComparison.Ordinal))
                {
                    differing.Add("Abbreviation");
                }

                if (!string.Equals(existing.Meaning, row.Meaning, StringComparison.Ordinal))
                {
                    differing.Add("Meaning");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Abbreviations",
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: field == "Abbreviation" ? existing.Text : existing.Meaning,
                                    Carried: field == "Abbreviation" ? row.Abbreviation : row.Meaning))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var abbreviation = Abbreviation.Create(row.Id, row.Abbreviation, row.Meaning);

            if (!dryRun)
            {
                _context.Abbreviations.Add(abbreviation);
            }

            abbreviationsSeeded++;
        }

        foreach (var row in seed.Constants)
        {
            if (!carriedConstantGroups.Add(row.GroupName))
            {
                constantsRejected++;
                rejectedGroupNames.Add(row.GroupName);
                rejections.Add(new ClinicalSeedRejection(
                    "Clinical constants",
                    row.GroupName,
                    "the carried content holds this group more than once"));
                continue;
            }

            if (constantByGroup.TryGetValue(row.GroupName, out var existing))
            {
                constantsPresent++;

                var differing = new List<string>();

                for (var slot = 1; slot <= ClinicalConstant.SlotCount; slot++)
                {
                    var held = slot <= existing.Count ? existing[slot - 1] : null;
                    var carried = slot <= row.Values.Count ? row.Values[slot - 1] : null;

                    // A slot the carried content leaves empty makes no claim
                    // about it. The factor of the haemoglobin-to-haematocrit
                    // derivation ships empty on purpose: the laboratory owns
                    // it, and the value the laboratory wrote there is not a
                    // difference for the laboratory to resolve.
                    if (string.IsNullOrWhiteSpace(carried))
                    {
                        continue;
                    }

                    if (!string.Equals(held, carried, StringComparison.Ordinal))
                    {
                        differing.Add("Slot" + slot.ToString(CultureInfo.InvariantCulture));
                    }
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Clinical constants",
                        row.GroupName,
                        "the laboratory holds " + DescribeConstants(existing) +
                        " and the carried content holds " + DescribeConstants(row.Values) +
                        " (" + string.Join(", ", differing) + ")")
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var constant = ClinicalConstant.Create(row.GroupName, row.Values.ToArray());

            if (!dryRun)
            {
                _context.ClinicalConstants.Add(constant);
            }

            constantsSeeded++;
        }

        // The outcome vocabulary the project owner supplied.

        // The identifiers of the carried vocabulary are allocated per test, and
        // the block of one test is separated from the block of the next. The
        // laboratory allocates the identifier of an outcome it configures itself
        // from the outcomes the test already holds, so the room above a test's
        // block is what keeps an outcome the laboratory adds from colliding
        // with an outcome of another test. The blocks themselves start above
        // the identifiers the laboratory allocates from nothing, so that a
        // carried outcome never takes the identifier of a laboratory one.
        var outcomeIdentifierBase = new Dictionary<int, int>();
        var nextOutcomeIdentifier = new Dictionary<int, int>();
        var outcomeTestOrdinal = 0;

        foreach (var row in seed.Outcomes)
        {
            if (outcomeIdentifierBase.ContainsKey(row.TestCode))
            {
                continue;
            }

            outcomeIdentifierBase[row.TestCode] =
                OutcomeIdentifierBase + (outcomeTestOrdinal * OutcomeIdentifierHeadroom);

            nextOutcomeIdentifier[row.TestCode] = outcomeIdentifierBase[row.TestCode];

            outcomeTestOrdinal++;
        }

        foreach (var row in seed.Outcomes)
        {
            if (string.IsNullOrWhiteSpace(row.OutcomeText))
            {
                outcomesRejected++;
                rejectedOutcomeKeys.Add(DescribeOutcomeKey(row));
                rejections.Add(new ClinicalSeedRejection(
                    "Test outcomes",
                    DescribeOutcomeKey(row),
                    "the outcome carries no wording"));
                continue;
            }

            if (!TryMapOutcomeClassification(row.Classification, out var classification))
            {
                outcomesRejected++;
                rejectedOutcomeKeys.Add(DescribeOutcomeKey(row));
                rejections.Add(new ClinicalSeedRejection(
                    "Test outcomes",
                    DescribeOutcomeKey(row),
                    $"the classification '{row.Classification}' is not one the outcome vocabulary knows"));
                continue;
            }

            if (!knownOutcomeTestCodes.Contains(row.TestCode))
            {
                outcomesRejected++;
                rejectedOutcomeKeys.Add(DescribeOutcomeKey(row));
                rejections.Add(new ClinicalSeedRejection(
                    "Test outcomes",
                    DescribeOutcomeKey(row),
                    "the outcome names no test that the catalogue contains"));
                continue;
            }

            if (!carriedOutcomeKeys.Add((row.TestCode, row.OutcomeText)))
            {
                outcomesRejected++;
                rejectedOutcomeKeys.Add(DescribeOutcomeKey(row));
                rejections.Add(new ClinicalSeedRejection(
                    "Test outcomes",
                    DescribeOutcomeKey(row),
                    "the carried content holds this outcome more than once"));
                continue;
            }

            if (outcomeByKey.TryGetValue((row.TestCode, row.OutcomeText), out var existing))
            {
                outcomesPresent++;

                var differing = new List<string>();

                if (existing.Classification != classification)
                {
                    differing.Add("Classification");
                }

                if (existing.DisplayOrder != row.DisplayOrder)
                {
                    differing.Add("DisplayOrder");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Test outcomes",
                        DescribeOutcomeKey(row),
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: field == "Classification"
                                        ? existing.Classification.ToString()
                                        : existing.DisplayOrder.ToString(CultureInfo.InvariantCulture),
                                    Carried: field == "Classification"
                                        ? classification.ToString()
                                        : row.DisplayOrder.ToString(CultureInfo.InvariantCulture)))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var identifier = nextOutcomeIdentifier[row.TestCode];

            while (usedOutcomeIdentifiers.Contains(identifier))
            {
                identifier++;
            }

            nextOutcomeIdentifier[row.TestCode] = identifier + 1;
            usedOutcomeIdentifiers.Add(identifier);

            var outcome = TestOutcome.Create(
                identifier,
                row.TestCode,
                row.OutcomeText,
                classification,
                row.DisplayOrder);

            // The owner approved this vocabulary on the day the decision was
            // taken, and the approval is the owner's recorded decision rather
            // than the name of a person.
            outcome.Approve(OutcomeApprovalMoment, OutcomeApprovalBy);

            if (!dryRun)
            {
                _context.TestOutcomes.Add(outcome);

                // The domain gives the origin of an outcome a private setter,
                // because an outcome the laboratory configures is configured by
                // the laboratory. A carried outcome is imported, and the change
                // tracker is the one place that can say so without the domain
                // having to know about the seeder.
                _context.Entry(outcome)
                    .Property(candidate => candidate.Origin)
                    .CurrentValue = CatalogueDataOrigin.Imported;
            }

            outcomesSeeded++;
        }

        // The physiological conditions the carried catalogue names. A band
        // that is qualified by a condition names it by its code, and the
        // code has to exist in the catalogue of the laboratory, or the band
        // can never be selected for a patient.
        var conditionsSeeded = 0;
        var conditionsPresent = 0;
        var conditionsRejected = 0;
        var rejectedConditionCodes = new List<string>();

        var conditionsByCode = existingConditions
            .GroupBy(condition => condition.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        foreach (var row in seed.Conditions)
        {
            if (row.Id <= 0 || string.IsNullOrWhiteSpace(row.Code) ||
                string.IsNullOrWhiteSpace(row.DisplayName))
            {
                conditionsRejected++;
                rejectedConditionCodes.Add(row.Id.ToString(CultureInfo.InvariantCulture));
                rejections.Add(new ClinicalSeedRejection(
                    "Physiological conditions",
                    row.Id.ToString(CultureInfo.InvariantCulture),
                    "the carried condition carries no identifier, no code or no name"));
                continue;
            }

            if (conditionsByCode.TryGetValue(row.Code, out var existing))
            {
                conditionsPresent++;

                var differing = new List<string>();

                if (!string.Equals(existing.DisplayName, row.DisplayName, StringComparison.Ordinal))
                {
                    differing.Add("DisplayName");
                }

                if (existing.IsActive != row.IsActive)
                {
                    differing.Add("IsActive");
                }

                if (existing.SortOrder != row.SortOrder)
                {
                    differing.Add("SortOrder");
                }

                if (differing.Count > 0)
                {
                    conflicts.Add(new ClinicalSeedConflict(
                        "Physiological conditions",
                        row.Code,
                        DescribeDifference(
                            differing
                                .Select(field => (
                                    field,
                                    Held: DescribeConditionField(
                                        field,
                                        existing.DisplayName,
                                        existing.IsActive,
                                        existing.SortOrder),
                                    Carried: DescribeConditionField(field, row)))
                                .ToArray()))
                    {
                        Fields = differing,
                    });
                }

                continue;
            }

            var condition = PhysiologicalCondition.Create(
                row.Id,
                row.Code,
                row.DisplayName,
                row.IsActive,
                row.SortOrder);

            if (!dryRun)
            {
                _context.PhysiologicalConditions.Add(condition);
            }

            conditionsSeeded++;
        }

        warnings.AddRange(Describe(
            seed,
            rangesRejected,
            rejectedRangeIds,
            rangesWithUnresolvedUnit,
            rangesWithUnresolvedUnitKeys,
            testsRejected,
            rejectedTestCodes,
            unitsRejected,
            rejectedUnitIds,
            abbreviationsRejected,
            rejectedAbbreviationIds,
            constantsRejected,
            rejectedGroupNames,
            outcomesRejected,
            rejectedOutcomeKeys,
            conditionsRejected,
            rejectedConditionCodes));

        information.AddRange(DescribeInformation(seed));

        if (subGroupsArabicNamesFilled > 0)
        {
            warnings.Add($"{subGroupsArabicNamesFilled} clinical sub-groups carried no Arabic name and were filled from the approved catalogue; non-empty Arabic names were left unchanged.");
        }

        if (!dryRun)
        {
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return new ClinicalCatalogueSeedReport(
            new ClinicalCatalogueCounts(
                seed.SubGroups.Count,
                seed.SubGroups.Count - subGroupsRejected,
                subGroupsSeeded,
                subGroupsPresent,
                subGroupsRejected)
            {
                ArabicNamesFilled = subGroupsArabicNamesFilled,
            },
            new ClinicalCatalogueCounts(
                seed.Tests.Count,
                seed.Tests.Count - testsRejected,
                testsSeeded,
                testsPresent,
                testsRejected),
            new ClinicalCatalogueCounts(
                seed.ReferenceRanges.Count,
                seed.ReferenceRanges.Count - rangesRejected,
                rangesSeeded,
                rangesPresent,
                rangesRejected),
            new ClinicalCatalogueCounts(
                seed.Units.Count,
                seed.Units.Count - unitsRejected,
                unitsSeeded,
                unitsPresent,
                unitsRejected),
            new ClinicalCatalogueCounts(
                seed.Conversions.Count,
                seed.Conversions.Count - conversionsRejected,
                conversionsSeeded,
                conversionsPresent,
                conversionsRejected),
            new ClinicalCatalogueCounts(
                seed.Abbreviations.Count,
                seed.Abbreviations.Count - abbreviationsRejected,
                abbreviationsSeeded,
                abbreviationsPresent,
                abbreviationsRejected),
            new ClinicalCatalogueCounts(
                seed.Constants.Count,
                seed.Constants.Count - constantsRejected,
                constantsSeeded,
                constantsPresent,
                constantsRejected),
            new ClinicalCatalogueCounts(
                seed.Outcomes.Count,
                seed.Outcomes.Count - outcomesRejected,
                outcomesSeeded,
                outcomesPresent,
                outcomesRejected),
            conflicts,
            rejections,
            warnings)
        {
            Source = seed.SourceSummary,
            OutcomeVocabulary = seed.OutcomeVocabulary,
            Information = information,
            Conditions = new ClinicalCatalogueCounts(
                seed.Conditions.Count,
                seed.Conditions.Count - conditionsRejected,
                conditionsSeeded,
                conditionsPresent,
                conditionsRejected),
        };
    }

    private static SexScope MapSexScope(string value) => value switch
    {
        "Male" => SexScope.Male,
        "Female" => SexScope.Female,
        _ => SexScope.All,
    };

    /// <summary>
    /// Maps the age unit of a carried range onto the unit of the domain.
    /// </summary>
    /// <param name="value">The age unit as it was carried.</param>
    /// <param name="unit">The unit of the domain, when the carried value is one the domain knows.</param>
    /// <returns>
    /// <see langword="true"/> when the carried unit is one the domain knows;
    /// <see langword="false"/> when it is empty or unrecognised.
    /// </returns>
    /// <remarks>
    /// An empty or an unrecognised age unit is <b>not</b> read as years. A range
    /// that carries no unit cannot be compared with the age of a patient, whose
    /// own unit is not established either, and reading it as years would put an
    /// infant band on an adult. Such a range is refused by the caller and
    /// reported.
    /// </remarks>
    public static bool TryMapAgeUnit(string? value, out AgeUnit unit)
    {
        unit = AgeUnit.Years;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim())
        {
            case "Years":
                unit = AgeUnit.Years;
                return true;
            case "Months":
                unit = AgeUnit.Months;
                return true;
            case "Days":
                unit = AgeUnit.Days;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Maps the classification of a carried outcome onto the interpretation the
    /// domain knows.
    /// </summary>
    /// <param name="value">The classification as it was carried.</param>
    /// <param name="classification">
    /// The interpretation of the domain, when the carried value is one the
    /// domain knows.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the carried value is one the domain knows;
    /// <see langword="false"/> when it is empty or unrecognised.
    /// </returns>
    /// <remarks>
    /// A classification the domain does not know is <b>not</b> read as
    /// unclassified. An outcome the laboratory cannot interpret is a gap in the
    /// laboratory's own vocabulary, and a gap that is reported is one the
    /// laboratory can close; a gap that is quietly read as "unclassified" is
    /// one the laboratory never learns about.
    /// </remarks>
    public static bool TryMapOutcomeClassification(string? value, out OutcomeClassification classification)
    {
        classification = OutcomeClassification.Unclassified;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim())
        {
            case "Normal":
                classification = OutcomeClassification.Normal;
                return true;
            case "Abnormal":
                classification = OutcomeClassification.Abnormal;
                return true;
            case "Critical":
                classification = OutcomeClassification.Critical;
                return true;
            case "Invalid":
                classification = OutcomeClassification.Invalid;
                return true;
            case "NeedsReview":
                classification = OutcomeClassification.NeedsReview;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Everything the laboratory has to <em>do</em> before it relies on the
    /// content, in plain words.
    /// </summary>
    /// <remarks>
    /// A statement belongs here when the laboratory has to act on it: a
    /// record that was refused, a band whose window the source never recorded,
    /// a name the laboratory has to supply. What the run states about the
    /// shape of the catalogue itself is not an action, and is described by
    /// <see cref="DescribeInformation"/> and reported beside the warnings
    /// rather than inside them.
    /// </remarks>
    private static IEnumerable<string> Describe(
        ClinicalCatalogueSeed seed,
        int rangesRejected,
        IReadOnlyList<int> rejectedRangeIds,
        int rangesWithUnresolvedUnit,
        IReadOnlyList<string> rangesWithUnresolvedUnitKeys,
        int testsRejected,
        IReadOnlyList<int> rejectedTestCodes,
        int unitsRejected,
        IReadOnlyList<int> rejectedUnitIds,
        int abbreviationsRejected,
        IReadOnlyList<int> rejectedAbbreviationIds,
        int constantsRejected,
        IReadOnlyList<string> rejectedGroupNames,
        int outcomesRejected,
        IReadOnlyList<string> rejectedOutcomeKeys,
        int conditionsRejected,
        IReadOnlyList<string> rejectedConditionCodes)
    {
        if (rangesRejected > 0)
        {
            yield return $"{rangesRejected} reference ranges were not written. Their identifiers are {DescribeIdentifiers(rejectedRangeIds)}. A range is refused when it names no test that the catalogue contains, when the carried content holds its identifier more than once, or when its age unit is neither years, months nor days.";
        }

        if (rangesWithUnresolvedUnit > 0)
        {
            yield return $"{rangesWithUnresolvedUnit} reference ranges carry an age window the source never recorded, so they are carried forward with no age unit at all. They are: {string.Join(", ", rangesWithUnresolvedUnitKeys.Take(12))}{(rangesWithUnresolvedUnitKeys.Count > 12 ? " ..." : string.Empty)}. A band with no unit matches no patient, and the laboratory has to say what the window means before the range can be used. The laboratory gives each of them its window and its age unit from the catalogue administration, without a developer.";
        }

        if (testsRejected > 0)
        {
            yield return $"{testsRejected} tests were not written. Their codes are {DescribeIdentifiers(rejectedTestCodes)}. A test is refused when the carried content holds its code more than once.";
        }

        if (unitsRejected > 0)
        {
            yield return $"{unitsRejected} units of measurement were not written. Their identifiers are {DescribeIdentifiers(rejectedUnitIds)}. A unit is refused when the carried content holds its identifier more than once.";
        }

        if (abbreviationsRejected > 0)
        {
            yield return $"{abbreviationsRejected} abbreviations were not written. Their identifiers are {DescribeIdentifiers(rejectedAbbreviationIds)}. An abbreviation is refused when the carried content holds its identifier more than once.";
        }

        if (constantsRejected > 0)
        {
            yield return $"{constantsRejected} clinical constant groups were not written: {string.Join(", ", rejectedGroupNames)}. A group is refused when the carried content holds it more than once.";
        }

        if (outcomesRejected > 0)
        {
            yield return $"{outcomesRejected} qualitative outcomes were not written. Their keys are {string.Join(", ", rejectedOutcomeKeys.Take(12))}{(rejectedOutcomeKeys.Count > 12 ? " ..." : string.Empty)}. An outcome is refused when it names no test that the catalogue contains, when the carried content holds it more than once, when its wording is empty, or when its classification is not one the outcome vocabulary knows.";
        }

        if (conditionsRejected > 0)
        {
            yield return $"{conditionsRejected} physiological conditions were not written: {string.Join(", ", rejectedConditionCodes)}. A condition is refused when it carries no identifier, no code or no name.";
        }

        // A band whose limit is not in its own printed sentence is a band
        // that contradicts itself: the sentence is what the report prints and
        // the limit is what the flag is made against. Which of the two is
        // right is a clinical judgement, and the seeder does not make it: it
        // names every band that disagrees with itself.
        var contradictory = seed.ReferenceRanges
            .Where(range => !string.IsNullOrWhiteSpace(range.RangeText))
            .Where(LimitsNotInSentence)
            .ToArray();

        if (contradictory.Length > 0)
        {
            yield return $"{contradictory.Length} carried reference ranges carry a limit that their own printed sentence does not state: {string.Join(", ", contradictory.Take(12).Select(DescribeRangeKey))}{(contradictory.Length > 12 ? " ..." : string.Empty)}. The limit decides the flag and the sentence is what the report prints, so the two disagree. The laboratory decides which of the two is right; the seeder changes no clinical value.";
        }

        // A band that carries the pregnancy or smoking factor but names no
        // condition can never be selected: it is removed from the bands that
        // compete for a patient, and the condition branch of the selector
        // accepts only a band that names the condition of the patient.
        var unreachable = seed.ReferenceRanges
            .Where(range => range.PregnancySmokingFactor is not null and not 0m)
            .Where(range => string.IsNullOrWhiteSpace(range.ConditionCode))
            .ToArray();

        if (unreachable.Length > 0)
        {
            yield return $"{unreachable.Length} carried reference ranges carry the pregnancy or smoking factor but name no condition: {string.Join(", ", unreachable.Take(12).Select(DescribeRangeKey))}{(unreachable.Length > 12 ? " ..." : string.Empty)}. Such a band is removed from the bands that compete for a patient, and the condition branch of the selector accepts only a band that names the condition of the patient, so the band can never be selected for anybody.";
        }

        // The qualitative outcomes the project owner supplied were carried
        // forward from the mapping the owner gave, and each of them was
        // recorded as imported and as approved by the owner. That is a
        // successful operation and not something the laboratory has to look
        // at, so it is not reported as a warning: the report's outcome row
        // shows how many outcomes were written, and the report carries the
        // provenance of the vocabulary beside it.

        var unnamedSubGroups = seed.SubGroups.Count(g => string.IsNullOrWhiteSpace(g.ArabicName));
        if (unnamedSubGroups > 0)
        {
            yield return $"{unnamedSubGroups} clinical sub-groups carry no Arabic name. The sub-group name appears on the request form, the work sheet and the printed report, so these have to come from the laboratory's own terminology.";
        }

        var namedTests = seed.Tests.Count(t => !string.IsNullOrWhiteSpace(t.ArabicName));

        if (namedTests < seed.Tests.Count)
        {
            yield return $"{seed.Tests.Count - namedTests} of {seed.Tests.Count} tests carry no Arabic name. They inherit the English name, which is not an Arabic translation, and the laboratory gives each of them its Arabic name from the catalogue administration, without a developer.";
        }

        var unitlessRanges = seed.ReferenceRanges.Count(r => r.AgeUnit is not ("Years" or "Months" or "Days"));
        if (unitlessRanges > 0)
        {
            yield return $"{unitlessRanges} reference ranges carry no age unit, or an age unit the laboratory system does not know. They are refused rather than being read as years, because a range with no unit cannot be compared with an age whose own unit is not established.";
        }

        var unitNames = seed.Units.Select(u => u.Name).ToHashSet(StringComparer.Ordinal);
        var orphanUnits = seed.Conversions
            .SelectMany(c => new[] { c.FromUnit, c.ToUnit })
            .Where(u => !unitNames.Contains(u))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (orphanUnits.Length > 0)
        {
            yield return $"{orphanUnits.Length} unit names used by the conversion factors have no row in the unit catalogue: {string.Join(", ", orphanUnits.Take(12))}{(orphanUnits.Length > 12 ? " ..." : string.Empty)}. The factors are carried forward as they stand; the missing unit rows are the laboratory's to add.";
        }

        // The unit names the conversion factors refer to, and that the unit
        // table of the source held no row of, were added with the exact
        // spelling the factors use, so that every conversion factor refers to
        // a unit that exists. That is a successful operation and not
        // something the laboratory has to look at, so it is not reported as
        // a warning: the report's unit row shows how many units were written.

        var ptc = seed.Constants.FirstOrDefault(c => string.Equals(c.GroupName, "PTCONS", StringComparison.OrdinalIgnoreCase));
        if (ptc is not null && ptc.Values.Count > 2 && ptc.Values[2] is { } isi && isi.Length > 6 && isi.Contains('.'))
        {
            yield return $"The constant group '{ptc.GroupName}' slot 3 carries '{isi}', which is the stored form of 1.33 and carries the rounding error of the value it was written from. The value is carried forward exactly as shipped.";
        }
    }

    /// <summary>
    /// What the run states about the catalogue that is not a warning.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A warning is something the laboratory has to <em>do</em>. A fact about
    /// the shape of the catalogue is not a warning, and reporting it as one
    /// would train the reader of the report to ignore the section that
    /// carries the actions.
    /// </para>
    /// <para>
    /// The statements below describe the content that was carried forward: the
    /// names that were inherited from the analyte name, the bands that carry
    /// the legacy condition marker, the bands that are expressed in days or
    /// in months, the constant the laboratory still has to configure, and the
    /// bands whose factor is carried for fidelity alone. They are reported
    /// beside the warnings so that the reader of the report can tell an
    /// action from a fact.
    /// </para>
    /// </remarks>
    private static IEnumerable<string> DescribeInformation(ClinicalCatalogueSeed seed)
    {
        var namedTests = seed.Tests.Count(t => !string.IsNullOrWhiteSpace(t.ArabicName));

        if (namedTests == seed.Tests.Count)
        {
            yield return $"Every one of the {seed.Tests.Count} tests carries an Arabic name. The Arabic names were translated from the English names of the reference catalogue and are carried for the laboratory's review; the laboratory confirms each of them from the catalogue administration, without a developer.";
        }

        var inheritedNames = seed.Tests.Count(t => !t.NameWasExplicit);
        if (inheritedNames > 0)
        {
            yield return $"{inheritedNames} tests carry no explicit English name in the reference catalogue; their name is the analyte name, which is the label the laboratory works with and the key the conversion factors use.";
        }

        var conditionBands = seed.ReferenceRanges.Count(r => r.ReferenceRangeType == "1");
        if (conditionBands > 0)
        {
            yield return $"{conditionBands} reference ranges carry the condition marker of the reference catalogue but no condition code. Such a band answers the general query of its analyte, as the reference system did, and it is qualified by no condition until the laboratory supplies the condition vocabulary.";
        }

        var sexConditionBands = seed.ReferenceRanges.Count(r => r.ReferenceRangeType == "3");
        yield return sexConditionBands == 0
            ? "The reference catalogue contains no range carrying the sex-and-condition marker, so the sex-and-condition branch of the range selector is not reachable with the shipped content."
            : $"{sexConditionBands} reference ranges carry the sex-and-condition marker.";

        var nonYearRanges = seed.ReferenceRanges.Count(r => r.AgeUnit is "Months" or "Days");
        if (nonYearRanges > 0)
        {
            yield return $"{nonYearRanges} reference ranges are expressed in days or months. A patient's age is compared in one unit only, because no conversion rule has been approved, so such a range is selected for a patient whose age is known in that unit — a patient whose date of birth is recorded, or whose age was recorded in that unit — and not for a patient whose age is recorded only in years. The laboratory records the date of birth of a child, so that the paediatric bands of the catalogue can be selected.";
        }

        var cbc = seed.Constants.FirstOrDefault(c => string.Equals(c.GroupName, "CBCCONS", StringComparison.OrdinalIgnoreCase));
        if (cbc is not null && cbc.Values.Count > 0 && !string.Equals(cbc.Values[0], "3.3", StringComparison.Ordinal))
        {
            var carried = string.IsNullOrWhiteSpace(cbc.Values[0]) ? "no factor" : $"'{cbc.Values[0]}'";

            yield return $"The constant group '{cbc.GroupName}' slot 1 carries {carried}. The clinical rule catalogue in the domain states that the haemoglobin-to-haematocrit factor is held in that slot. The constant table of the reference laboratory held the slot empty, and the evidence of the haematology literature does not support the factor the vendor manual states — the relationship it states implies a mean corpuscular haemoglobin concentration below the reference interval of that index — so no factor is carried forward. The haematocrit derivation waits for the laboratory to configure the factor its own method justifies and refuses to run until it does. The laboratory configures it in the catalogue administration, without a developer.";
        }

        var pregnancyBands = seed.ReferenceRanges.Count(r => r.PregnancySmokingFactor is not null and not 0m);
        if (pregnancyBands > 0)
        {
            var named = seed.ReferenceRanges.Count(
                r => r.PregnancySmokingFactor is not null and not 0m && !string.IsNullOrWhiteSpace(r.ConditionCode));

            yield return $"{pregnancyBands} reference ranges carry a pregnancy or smoking factor. {named} of them name the condition that qualifies them and are selected for a patient who carries that condition; the rest carry the factor for fidelity alone.";
        }

        if (seed.Conditions.Count > 0)
        {
            yield return $"The catalogue names {seed.Conditions.Count} physiological condition{(seed.Conditions.Count == 1 ? "" : "s")}: {string.Join(", ", seed.Conditions.Select(condition => condition.Code))}. A band that names a condition is selected for a patient who carries it, and a patient carries it when the laboratory records it at the registration of the patient. The laboratory adds the conditions it needs from the catalogue administration.";
        }
    }

    /// <summary>
    /// Writes a set of identifiers as ranges, so that a long list of refused
    /// identifiers stays readable.
    /// </summary>
    /// <param name="identifiers">The identifiers to write.</param>
    /// <returns>The identifiers, with a run of consecutive ones written as a range.</returns>
    private static string DescribeIdentifiers(IReadOnlyList<int> identifiers)
    {
        if (identifiers.Count == 0)
        {
            return string.Empty;
        }

        var ordered = identifiers.Distinct().OrderBy(value => value).ToArray();
        var parts = new List<string>();
        var start = ordered[0];
        var previous = ordered[0];

        for (var index = 1; index <= ordered.Length; index++)
        {
            var current = index < ordered.Length ? ordered[index] : int.MinValue;

            if (current == previous + 1)
            {
                previous = current;
                continue;
            }

            parts.Add(start == previous
                ? start.ToString(CultureInfo.InvariantCulture)
                : start.ToString(CultureInfo.InvariantCulture) + "-" + previous.ToString(CultureInfo.InvariantCulture));

            if (index < ordered.Length)
            {
                start = current;
                previous = current;
            }
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Writes the fields that differ, naming each one and both values.
    /// </summary>
    private static string DescribeDifference(params (string Field, string Held, string Carried)[] differences) =>
        string.Join(
            "; ",
            differences.Select(difference =>
                difference.Field + ": " + difference.Held + " (laboratory) / " + difference.Carried + " (carried)"));

    /// <summary>
    /// Writes the value of one field of a reference range the laboratory holds.
    /// </summary>
    private static string DescribeRangeField(
        string field,
        int testCode,
        string testSimpleName,
        SexScope sexScope,
        decimal? lowLimit,
        decimal? highLimit,
        string? rangeText,
        string? unit,
        string? referenceRangeType) =>
        field switch
        {
            "TestCode" => Describe(testCode),
            "TestSimpleName" => Describe(testSimpleName),
            "SexScope" => Describe(sexScope),
            "LowLimit" => Describe(lowLimit),
            "HighLimit" => Describe(highLimit),
            "RangeText" => Describe(rangeText),
            "Unit" => Describe(unit),
            "ReferenceRangeType" => Describe(referenceRangeType),
            _ => string.Empty,
        };

    /// <summary>
    /// Writes the value of one field of a carried reference range.
    /// </summary>
    private static string DescribeRangeField(string field, SeedReferenceRange carried) =>
        field switch
        {
            "TestCode" => Describe(carried.TestCode),
            "TestSimpleName" => Describe(carried.TestSimpleName),
            "SexScope" => Describe(carried.SexScope),
            "LowLimit" => Describe(carried.LowLimit),
            "HighLimit" => Describe(carried.HighLimit),
            "RangeText" => Describe(carried.RangeText),
            "Unit" => Describe(carried.Unit),
            "ReferenceRangeType" => Describe(carried.ReferenceRangeType),
            _ => string.Empty,
        };

    private static string Describe(object? value) =>
        value switch
        {
            null => "nothing",
            decimal number => number.ToString(CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "nothing",
        };

    private static string DescribeConstants(IReadOnlyList<string?> values) =>
        string.Join(", ", values.Select(value => value ?? string.Empty));

    private static string DescribeConversion(string testSimpleName, string fromUnit, string toUnit) =>
        testSimpleName + ": " + fromUnit + " -> " + toUnit;

    /// <summary>
    /// The measurement unit the carried ranges of one test share.
    /// </summary>
    /// <remarks>
    /// The unit of a test is the unit its reference ranges are expressed in.
    /// When the ranges of a test disagree, the test carries no unit: the
    /// laboratory then states the unit it wants on the test itself.
    /// </remarks>
    private static string? SharedUnitOf(ClinicalCatalogueSeed seed, int testCode)
    {
        var units = seed.ReferenceRanges
            .Where(range => range.TestCode == testCode && !string.IsNullOrWhiteSpace(range.Unit))
            .Select(range => range.Unit!.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return units.Length == 1 ? units[0] : null;
    }

    /// <summary>
    /// Whether a carried range carries a limit that its own printed
    /// sentence does not state.
    /// </summary>
    /// <param name="range">The carried range.</param>
    /// <returns>
    /// <see langword="true"/> when the range contradicts itself.
    /// </returns>
    /// <remarks>
    /// The numbers of the sentence are read as numbers, so that a sentence
    /// that writes "6.0" states the limit 6.0 and not the limit 6.
    /// </remarks>
    private static bool LimitsNotInSentence(SeedReferenceRange range)
    {
        var numbers = NumbersIn(range.RangeText!);

        return (range.LowLimit.HasValue && !numbers.Contains(range.LowLimit.Value)) ||
               (range.HighLimit.HasValue && !numbers.Contains(range.HighLimit.Value));
    }

    /// <summary>
    /// The numbers a printed sentence states.
    /// </summary>
    /// <param name="text">The sentence.</param>
    /// <returns>The numbers of the sentence.</returns>
    private static HashSet<decimal> NumbersIn(string text) =>
        new(Regex.Matches(text, @"\d+(?:[.,]\d+)?")
            .Select(match => decimal.Parse(
                match.Value.Replace(',', '.'),
                CultureInfo.InvariantCulture)));

    /// <summary>
    /// The key of a carried range, so that it can be named.
    /// </summary>
    /// <param name="row">The carried range.</param>
    /// <returns>The identifier of the range and the analyte it belongs to.</returns>
    private static string DescribeRangeKey(SeedReferenceRange row) =>
        row.Id.ToString(CultureInfo.InvariantCulture) + " (" + row.TestSimpleName + ")";

    /// <summary>
    /// The value of one field of a condition the laboratory holds.
    /// </summary>
    private static string DescribeConditionField(
        string field,
        string displayName,
        bool isActive,
        int sortOrder) =>
        field switch
        {
            "DisplayName" => Describe(displayName),
            "IsActive" => Describe(isActive),
            "SortOrder" => Describe(sortOrder),
            _ => string.Empty,
        };

    /// <summary>
    /// The value of one field of a carried condition.
    /// </summary>
    private static string DescribeConditionField(string field, SeedCondition carried) =>
        field switch
        {
            "DisplayName" => Describe(carried.DisplayName),
            "IsActive" => Describe(carried.IsActive),
            "SortOrder" => Describe(carried.SortOrder),
            _ => string.Empty,
        };

    /// <summary>
    /// Writes the key of a carried outcome, so that a refused or a conflicting
    /// outcome can be named.
    /// </summary>
    /// <param name="row">The carried outcome.</param>
    /// <returns>The test code and the wording of the outcome.</returns>
    private static string DescribeOutcomeKey(SeedOutcome row) =>
        row.TestCode.ToString(CultureInfo.InvariantCulture) + ": " + row.OutcomeText;

    /// <summary>
    /// Compares the key of an outcome without regard to the case of its
    /// wording.
    /// </summary>
    /// <remarks>
    /// The laboratory looks an outcome up by its wording when it classifies a
    /// textual result, and it looks it up without regard to case. The key of
    /// the seeder is therefore compared the same way, so that the row the
    /// laboratory already holds is the row the seeder finds and leaves alone.
    /// </remarks>
    private sealed class OutcomeKeyComparer : IEqualityComparer<(int TestCode, string OutcomeText)>
    {
        /// <summary>The one comparer.</summary>
        public static OutcomeKeyComparer Instance { get; } = new();

        /// <inheritdoc />
        public bool Equals((int TestCode, string OutcomeText) left, (int TestCode, string OutcomeText) right) =>
            left.TestCode == right.TestCode &&
            string.Equals(left.OutcomeText, right.OutcomeText, StringComparison.OrdinalIgnoreCase);

        /// <inheritdoc />
        public int GetHashCode((int TestCode, string OutcomeText) key) =>
            HashCode.Combine(key.TestCode, StringComparer.OrdinalIgnoreCase.GetHashCode(key.OutcomeText));
    }
}
