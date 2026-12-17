using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.Patients;

/// <summary>
/// A result that has been reviewed, printed or handed over has been reported
/// to the patient, and may no longer be changed in place.
/// </summary>
/// <remarks>
/// The read side of the lifecycle was protected by the review guard; these
/// tests pin down the write side, mutator by mutator.
/// </remarks>
public class OrderTestReleaseGuardTests
{
    private static readonly DateTimeOffset Moment = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private static OrderTest Live()
    {
        var test = OrderTest.Create(Guid.NewGuid(), 56, "Hgb", 11, Moment, "lab.tech");
        test.EnterResult(ResultValue.FromNumber(13.4m), Moment, "lab.tech");
        return test;
    }

    private static OrderTest Reviewed()
    {
        var test = Live();
        test.ConfirmReviewed(Moment.AddMinutes(1), "lab.tech");
        return test;
    }

    private static OrderTest Printed()
    {
        var test = Reviewed();
        test.MarkPrinted("lab.tech", Moment.AddMinutes(2), 1984);
        return test;
    }

    private static OrderTest HandedOver()
    {
        var test = Reviewed();
        test.MarkGiven("reception", Moment.AddMinutes(2));
        return test;
    }

    private static ReferenceSnapshot Snapshot() =>
        ReferenceSnapshot.Capture(
            56,
            "Hgb",
            SexScope.Male,
            AgeBand.Create(0m, 120m, AgeUnit.Years),
            ReferenceInterval.Create(lowLimit: 12m, highLimit: 16m),
            Moment);

    [Fact]
    public void An_additional_result_slot_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetAdditionalResult(0, "value", Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetAdditionalResult(0, "value", Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetAdditionalResult(0, "value", Moment, "lab.tech"));

        var live = Live();
        live.SetAdditionalResult(0, "value", Moment, "lab.tech");

        Assert.Equal("value", live.AdditionalResults[0]);
    }

    [Fact]
    public void The_reference_snapshot_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().AttachReferenceSnapshot(Snapshot()));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().AttachReferenceSnapshot(Snapshot()));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().AttachReferenceSnapshot(Snapshot()));

        var live = Live();
        live.AttachReferenceSnapshot(Snapshot());

        Assert.NotNull(live.ReferenceSnapshot);
    }

    [Fact]
    public void The_send_out_destination_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().ConfigureSendOut("Central Lab", 300m, 350m, Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().ConfigureSendOut("Central Lab", 300m, 350m, Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().ConfigureSendOut("Central Lab", 300m, 350m, Moment, "lab.tech"));

        var live = Live();
        live.ConfigureSendOut("Central Lab", 300m, 350m, Moment, "lab.tech");

        Assert.Equal("Central Lab", live.OtherLabName);
    }

    [Fact]
    public void The_price_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetPrice(Money.Create(150m, "EGP"), Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetPrice(Money.Create(150m, "EGP"), Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetPrice(Money.Create(150m, "EGP"), Moment, "lab.tech"));

        var live = Live();
        live.SetPrice(Money.Create(150m, "EGP"), Moment, "lab.tech");

        Assert.Equal(150m, live.Price!.Amount);
    }

    [Fact]
    public void The_comment_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetComment("A comment", Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetComment("A comment", Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetComment("A comment", Moment, "lab.tech"));

        var live = Live();
        live.SetComment("A comment", Moment, "lab.tech");

        Assert.Equal("A comment", live.Comment);
    }

    [Fact]
    public void The_specimen_origin_is_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetSampleTakenOutsideLab(true, Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetSampleTakenOutsideLab(true, Moment, "lab.tech"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetSampleTakenOutsideLab(true, Moment, "lab.tech"));

        var live = Live();
        live.SetSampleTakenOutsideLab(true, Moment, "lab.tech");

        Assert.True(live.SampleTakenOutsideLab);
    }

    [Fact]
    public void The_reporting_snapshots_are_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetReportingSnapshots("Name", "Abbrev", "History", "u", "GRP"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetReportingSnapshots("Name", "Abbrev", "History", "u", "GRP"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetReportingSnapshots("Name", "Abbrev", "History", "u", "GRP"));

        var live = Live();
        live.SetReportingSnapshots("Name", "Abbrev", "History", "u", "GRP");

        Assert.Equal("Name", live.TestName);
    }

    [Fact]
    public void The_timing_fields_are_refused_after_the_release()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetTiming(10, "00:10", 12));

        Assert.Throws<InvalidPatientOrderException>(() =>
            Printed().SetTiming(10, "00:10", 12));

        Assert.Throws<InvalidPatientOrderException>(() =>
            HandedOver().SetTiming(10, "00:10", 12));

        var live = Live();
        live.SetTiming(10, "00:10", 12);

        Assert.Equal(10, live.TestTime);
    }

    [Fact]
    public void The_guard_names_the_test_that_was_already_released()
    {
        var exception = Assert.Throws<InvalidPatientOrderException>(() =>
            Reviewed().SetComment("A comment", Moment, "lab.tech"));

        Assert.Contains("56", exception.Message, StringComparison.Ordinal);
        Assert.Contains("released", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
