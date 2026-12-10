using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Results;

/// <summary>
/// A derived value is filed as a derived entry: it is classified like every
/// other result, and the record says that it was computed rather than
/// measured.
/// </summary>
public class DerivedEntryTests
{
    private const int NumeratorTestCode = 201;
    private const int DenominatorTestCode = 202;
    private const int RatioTestCode = 203;

    [Fact]
    public async Task A_derived_value_is_classified_and_audited_as_a_derived_entry()
    {
        using var host = new ApplicationTestHost();
        var (order, _, _, ratio) = SeedOrder(host);

        ratio.AttachReferenceSnapshot(ReferenceSnapshot.Capture(
            ReferenceRange.Create(
                id: 1,
                testCode: RatioTestCode,
                testSimpleName: "AST/ALT ratio",
                subGroupCode: 11,
                sexScope: SexScope.All,
                ageBand: AgeBand.Create(0m, 120m, AgeUnit.Years),
                interval: ReferenceInterval.Create(
                    lowLimit: 0.5m,
                    highLimit: 2m,
                    rangeText: "Up To 2")),
            TestData.Now));

        var result = await host.Sender.Send(
            new EnterDerivedRatioCommand(order.Id, NumeratorTestCode, DenominatorTestCode, RatioTestCode),
            CancellationToken.None);

        // The derived value is classified against the frozen range of the
        // ratio row, exactly like a measured result.
        Assert.Equal("High", result.Classification);
        Assert.Equal("Up To 2", result.NormalRangeText);

        // The record says that the value was derived and not measured, and
        // the comment is printed with the result.
        Assert.Equal(EnterDerivedRatioCommand.DerivedEntryComment, result.Comment);
        Assert.Equal(EnterDerivedRatioCommand.DerivedEntryComment, ratio.Comment);

        // And the amendment is recorded against the operator who filed it.
        Assert.Equal("lab.tech", ratio.EditedBy);
        Assert.Equal(TestData.Now, ratio.EditedAt);
    }

    [Fact]
    public async Task The_comment_of_the_operator_is_kept_next_to_the_derived_marker()
    {
        using var host = new ApplicationTestHost();
        var (order, _, _, _) = SeedOrder(host);

        var result = await host.Sender.Send(
            new EnterDerivedRatioCommand(
                order.Id,
                NumeratorTestCode,
                DenominatorTestCode,
                RatioTestCode,
                Comment: "computed on the bench"),
            CancellationToken.None);

        Assert.Equal(
            $"{EnterDerivedRatioCommand.DerivedEntryComment} computed on the bench",
            result.Comment);
    }

    private static (PatientOrder Order, OrderTest Numerator, OrderTest Denominator, OrderTest Ratio)
        SeedOrder(ApplicationTestHost host)
    {
        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);

        var numerator = TestData.CreateOrderTest(order, NumeratorTestCode, "SGOT (AST)");
        var denominator = TestData.CreateOrderTest(order, DenominatorTestCode, "SGPT (ALT)");
        var ratio = TestData.CreateOrderTest(order, RatioTestCode, "AST/ALT ratio");

        numerator.EnterResult(ResultValue.FromNumber(41m), TestData.Now, "lab.tech");
        denominator.EnterResult(ResultValue.FromNumber(12m), TestData.Now, "lab.tech");

        host.Db.Seed(patient, order, numerator, denominator, ratio);

        return (order, numerator, denominator, ratio);
    }
}
