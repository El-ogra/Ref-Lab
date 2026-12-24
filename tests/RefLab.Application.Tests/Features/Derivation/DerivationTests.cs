using RefLab.Application.Common;
using RefLab.Application.Features.Derivation;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;

namespace RefLab.Application.Tests.Features.Derivation;

public class DerivationTests
{
    /// <summary>
    /// The haematocrit factor is not configured, so the derivation is withheld.
    /// </summary>
    /// <remarks>
    /// The owner decided on 2026-12-17 that the derived value is unavailable
    /// until the laboratory approves the factor: no value is produced, and
    /// the reason is reported so that the operator is told why the value is
    /// missing rather than shown a number nobody approved. The factor is the
    /// one the laboratory configures for itself, and the constant group of the
    /// reference installation holds the slot empty.
    /// </remarks>
    [Fact]
    public async Task The_haematocrit_is_withheld_while_the_laboratory_has_not_configured_the_factor()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(ClinicalConstant.Create(
            ClinicalConstant.CbcGroupName,
            null,
            "6.25",
            "6.75",
            "7.5",
            "8.25"));

        var result = await host.Sender.Send(new DeriveHematocritQuery(14m), CancellationToken.None);

        Assert.Null(result.Value);
        Assert.Equal("Hct", result.Name);
        Assert.False(result.HasValue);
        Assert.NotNull(result.Problem);
        Assert.Contains("has not configured the factor", result.Problem!, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The haematocrit is derived from the factor the laboratory configured.
    /// </summary>
    /// <remarks>
    /// The factor is read from the constant group, never from the code, so
    /// that a laboratory corrects it without a software change.
    /// </remarks>
    [Fact]
    public async Task The_haematocrit_is_derived_from_the_factor_the_laboratory_configured()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var result = await host.Sender.Send(new DeriveHematocritQuery(14m), CancellationToken.None);

        Assert.True(result.HasValue);
        Assert.Equal(46.2m, result.Value!.Value);
        Assert.Equal("Hct", result.Name);
        Assert.Null(result.Problem);
    }

    [Fact]
    public async Task A_missing_constant_group_does_not_produce_a_haematocrit()
    {
        using var host = new ApplicationTestHost();

        // The constant group of the legacy installation is not read while the
        // derivation is withheld, so its absence is not an error: the query
        // answers with the reason the value is missing.
        var result = await host.Sender.Send(new DeriveHematocritQuery(14m), CancellationToken.None);

        Assert.Null(result.Value);
        Assert.NotNull(result.Problem);
    }

    [Fact]
    public async Task A_negative_haemoglobin_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new DeriveHematocritQuery(-1m), CancellationToken.None));
    }

    [Fact]
    public async Task The_haemoglobin_percentage_uses_the_adult_male_factor()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var result = await host.Sender.Send(
            new DeriveHemoglobinPercentageQuery(14m, Sex.Male, 30m),
            CancellationToken.None);

        Assert.Equal(87.5m, result.Value);
    }

    [Fact]
    public async Task The_haemoglobin_percentage_uses_the_infant_factor_below_one_year()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CbcConstants());

        var result = await host.Sender.Send(
            new DeriveHemoglobinPercentageQuery(10m, Sex.Female, 0.5m),
            CancellationToken.None);

        Assert.Equal(82.5m, result.Value);
    }

    /// <summary>
    /// The formula of the international sensitivity index is not approved, so
    /// the derivation is withheld.
    /// </summary>
    [Fact]
    public async Task The_international_sensitivity_index_is_withheld_until_the_laboratory_approves_the_formula()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new DeriveInternationalSensitivityIndexQuery(20m, 12m, 18m, 1.33m),
            CancellationToken.None);

        Assert.Null(result.Value);
        Assert.Equal("ISI", result.Name);
        Assert.False(result.HasValue);
        Assert.NotNull(result.Problem);
        Assert.Contains("clinical approval is pending", result.Problem!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_prothrombin_time_that_is_not_positive_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(new DeriveInternationalSensitivityIndexQuery(0m, 12m, 18m, 1.33m), CancellationToken.None));
    }

    [Fact]
    public async Task The_control_concentration_is_interpolated_from_the_calibration_curve()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.ControlPoint(1, 12m, 100m), TestData.ControlPoint(2, 12.5m, 92m));

        var result = await host.Sender.Send(new InterpolateProthrombinControlQuery(12.25m), CancellationToken.None);

        Assert.Equal(96m, result.Value);
    }

    [Fact]
    public async Task A_missing_calibration_curve_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new InterpolateProthrombinControlQuery(12m), CancellationToken.None));
    }

    [Fact]
    public async Task A_control_time_outside_the_calibrated_range_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.ControlPoint(1, 12m, 100m), TestData.ControlPoint(2, 12.5m, 92m));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(new InterpolateProthrombinControlQuery(30m), CancellationToken.None));
    }
}
