using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The laboratory maintains the clinical catalogue itself: the reference
/// ranges, their windows and their units, and the factors of the clinical
/// derivations.
/// </summary>
/// <remarks>
/// <para>
/// The corrections of the clinical catalogue are made by the laboratory, from
/// the application, without a developer. These tests prove that the
/// operations exist, that they carry what the laboratory asks for, and that
/// they refuse what the domain refuses.
/// </para>
/// </remarks>
public sealed class ClinicalCatalogueEditingTests
{
    [Fact]
    public async Task The_laboratory_may_give_a_reference_range_its_age_window_and_its_unit()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferenceRange(id: 1));

        var updated = await host.Sender.Send(
            new UpdateReferenceRangeCommand(
                1,
                AgeBand: new AgeBandUpdate(1m, 120m, AgeUnit.Days)),
            CancellationToken.None);

        Assert.Equal(AgeUnit.Days, updated.AgeUnit);
        Assert.Equal(1m, updated.AgeFrom);
        Assert.Equal(120m, updated.AgeTo);
    }

    [Fact]
    public async Task The_laboratory_may_give_a_reference_range_the_sexes_it_applies_to()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferenceRange(id: 1, sexScope: SexScope.All));

        var updated = await host.Sender.Send(
            new UpdateReferenceRangeCommand(1, SexScope: SexScope.Female),
            CancellationToken.None);

        Assert.Equal(SexScope.Female, updated.SexScope);
    }

    [Fact]
    public async Task The_limits_of_a_range_are_left_alone_when_they_are_not_supplied()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferenceRange(id: 1, low: 12m, high: 16m));

        var updated = await host.Sender.Send(
            new UpdateReferenceRangeCommand(1, SexScope: SexScope.Male),
            CancellationToken.None);

        Assert.Equal(12m, updated.LowLimit);
        Assert.Equal(16m, updated.HighLimit);
    }

    [Fact]
    public async Task The_laboratory_may_configure_the_haematocrit_factor()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var constants = await host.Sender.Send(
            new ManageClinicalConstantsCommand("CBCCONS", 1, "3"),
            CancellationToken.None);

        var group = Assert.Single(constants.Groups);

        Assert.Equal("CBCCONS", group.GroupName);
        Assert.Equal("3", group.Values[0]);
    }

    [Fact]
    public async Task A_factor_that_is_not_a_positive_number_is_refused()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var exception = await Assert.ThrowsAsync<LocalizedRefusalException>(() =>
            host.Sender.Send(
                new ManageClinicalConstantsCommand("CBCCONS", 1, "0"),
                CancellationToken.None));

        Assert.Equal("Msg.ClinicalConstantHaematocritFactorMustBePositive", exception.ResourceKey);
    }

    [Fact]
    public async Task The_laboratory_may_empty_the_factor_and_withhold_the_derived_haematocrit()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var constants = await host.Sender.Send(
            new ManageClinicalConstantsCommand("CBCCONS", 1, null),
            CancellationToken.None);

        var group = Assert.Single(constants.Groups);

        Assert.Null(group.Values[0]);
    }

    [Fact]
    public async Task A_slot_outside_the_range_of_the_group_is_refused()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var exception = await Assert.ThrowsAsync<LocalizedRefusalException>(() =>
            host.Sender.Send(
                new ManageClinicalConstantsCommand("CBCCONS", 9, "3"),
                CancellationToken.None));

        Assert.Equal("Msg.ClinicalConstantSlotOutOfRange", exception.ResourceKey);
    }

    [Fact]
    public async Task The_clinical_constants_are_read()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var constants = await host.Sender.Send(
            new ManageClinicalConstantsCommand(),
            CancellationToken.None);

        var group = Assert.Single(constants.Groups);

        Assert.Equal("CBCCONS", group.GroupName);
        Assert.Equal("3.3", group.Values[0]);
    }

    [Fact]
    public async Task A_range_lookup_whose_units_do_not_match_is_refused_with_the_localized_message()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient(sex: Sex.Male, age: 0m, ageUnit: AgeUnit.Years);

        host.Db.Seed(patient);
        host.Db.Seed(ReferenceRange.Create(
            1,
            56,
            "Hgb",
            11,
            SexScope.All,
            AgeBand.Create(1m, 120m, AgeUnit.Days),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m)));

        var exception = await Assert.ThrowsAsync<LocalizedRefusalException>(() =>
            host.Sender.Send(new GetReferenceRangeForPatientQuery(patient.Id.Value, 56), CancellationToken.None));

        Assert.Equal("Msg.ReferenceRangeAgeUnitDoesNotMatchCatalogue", exception.ResourceKey);
    }
}
