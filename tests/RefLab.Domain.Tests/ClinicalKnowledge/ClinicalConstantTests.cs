using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Tests.ClinicalKnowledge;

/// <summary>
/// The clinical constants are held as data, not as code, so that a laboratory
/// can correct a factor without a software change.
/// </summary>
public class ClinicalConstantTests
{
    [Fact]
    public void Create_stores_the_values_in_their_slots()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3", "6.25", "6.75", "7.5", "8.25");

        Assert.Equal("CBCCONS", group.GroupName);
        Assert.Equal("3.3", group.GetText(1));
        Assert.Equal("8.25", group.GetText(5));
    }

    [Fact]
    public void GetNumber_reads_a_numeric_slot()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3", "6.25");

        Assert.Equal(3.3m, group.GetNumber(1));
        Assert.Equal(6.25m, group.GetNumber(2));
    }

    [Fact]
    public void GetNumber_rejects_a_slot_that_does_not_hold_a_number()
    {
        var group = ClinicalConstant.Create("PTCONS", "12", "35", "1.33", "2CVJW");

        Assert.Throws<InvalidClinicalConstantException>(() => group.GetNumber(4));
    }

    [Fact]
    public void TryGetNumber_reports_whether_a_slot_holds_a_number()
    {
        var group = ClinicalConstant.Create("PTCONS", "12", "35", "1.33", "2CVJW");

        Assert.True(group.TryGetNumber(3, out var value));
        Assert.Equal(1.33m, value);

        Assert.False(group.TryGetNumber(4, out _));
    }

    [Fact]
    public void A_slot_outside_the_available_range_is_rejected()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3");

        Assert.Throws<ArgumentOutOfRangeException>(() => group.GetText(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => group.GetText(8));
    }

    [Fact]
    public void A_group_may_not_exceed_the_available_number_of_slots()
    {
        var values = new string?[ClinicalConstant.SlotCount + 1];

        Assert.Throws<InvalidTestDefinitionException>(() => ClinicalConstant.Create("X", values));
    }

    /// <summary>
    /// The laboratory may write a factor into a slot of its own.
    /// </summary>
    /// <remarks>
    /// The factor of the haemoglobin-to-haematocrit derivation is the one the
    /// laboratory configures for itself, and the factor is read from the
    /// constant group rather than from the code.
    /// </remarks>
    [Fact]
    public void A_slot_may_be_written_by_the_laboratory()
    {
        var group = ClinicalConstant.Create("CBCCONS", null, "6.25");

        group.SetValue(1, "3");

        Assert.Equal("3", group.GetText(1));
        Assert.Equal(3m, group.GetNumber(1));
    }

    [Fact]
    public void A_slot_may_be_emptied_by_the_laboratory()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3");

        group.SetValue(1, null);

        Assert.Null(group.GetText(1));
        Assert.False(group.TryGetNumber(1, out _));
    }

    [Fact]
    public void A_slot_that_holds_no_number_is_not_a_positive_number()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3");

        Assert.True(group.HoldsPositiveNumber(1));

        group.SetValue(1, "0");

        Assert.False(group.HoldsPositiveNumber(1));

        group.SetValue(1, "not a number");

        Assert.False(group.HoldsPositiveNumber(1));
    }

    [Fact]
    public void A_slot_outside_the_available_range_may_not_be_written()
    {
        var group = ClinicalConstant.Create("CBCCONS", "3.3");

        Assert.Throws<ArgumentOutOfRangeException>(() => group.SetValue(0, "3"));
        Assert.Throws<ArgumentOutOfRangeException>(() => group.SetValue(8, "3"));
    }

    /// <summary>
    /// A group separator is not a decimal point.
    /// </summary>
    /// <remarks>
    /// The style that carries the group separator reads "3,3" as
    /// thirty-three and "6,25" as six hundred and twenty-five. An operator
    /// who types a decimal comma — the way half the world writes a decimal —
    /// would store a factor a hundred times too large, and every derived
    /// haematocrit of the laboratory would be wrong without an error and
    /// without a warning.
    /// </remarks>
    [Theory]
    [InlineData("3,3")]
    [InlineData("6,25")]
    [InlineData("0,5")]
    [InlineData("1,234.5")]
    public void A_slot_that_carries_a_group_separator_holds_no_number(string value)
    {
        var group = ClinicalConstant.Create("CBCCONS", value);

        Assert.False(group.TryGetNumber(1, out _));
        Assert.False(group.HoldsPositiveNumber(1));
        Assert.Throws<InvalidClinicalConstantException>(() => group.GetNumber(1));
    }

    /// <summary>
    /// A number written with a decimal point is still a number.
    /// </summary>
    [Theory]
    [InlineData("3.3", 3.3)]
    [InlineData("33", 33)]
    [InlineData("6.25", 6.25)]
    [InlineData("-3.3", -3.3)]
    public void A_number_written_with_a_decimal_point_is_still_a_number(string value, decimal expected)
    {
        var group = ClinicalConstant.Create("CBCCONS", value);

        Assert.True(group.TryGetNumber(1, out var number));
        Assert.Equal(expected, number);
        Assert.Equal(expected, group.GetNumber(1));
    }
}
