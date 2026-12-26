using RefLab.Application.Common;
using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The clinical computation constants, as the laboratory writes them.
/// </summary>
/// <remarks>
/// <para>
/// The factor the laboratory corrects most often is the haemoglobin-to-
/// haematocrit factor, and it multiplies the haemoglobin of every report of
/// the discipline. A factor that is written with a decimal comma would be
/// read as a number a hundred times too large, and every derived
/// haematocrit of the laboratory would be wrong without an error and
/// without a warning — so the value is refused instead.
/// </para>
/// </remarks>
public class ClinicalConstantManagementTests
{
    /// <summary>
    /// A factor written with a group separator is refused.
    /// </summary>
    [Theory]
    [InlineData("3,3")]
    [InlineData("6,25")]
    [InlineData("0,5")]
    public async Task A_factor_written_with_a_group_separator_is_refused(string value)
    {
        using var host = new ApplicationTestHost();

        host.Db.Seed(ClinicalConstant.Create(ClinicalConstant.CbcGroupName, null, "6.25"));

        var exception = await Assert.ThrowsAsync<LocalizedRefusalException>(() =>
            host.Sender.Send(
                new ManageClinicalConstantsCommand(ClinicalConstant.CbcGroupName, 1, value),
                CancellationToken.None));

        Assert.Equal("Msg.ClinicalConstantHaematocritFactorMustBePositive", exception.ResourceKey);
    }

    /// <summary>
    /// A factor written with a decimal point is accepted.
    /// </summary>
    [Theory]
    [InlineData("3.3")]
    [InlineData("33")]
    public async Task A_factor_written_with_a_decimal_point_is_accepted(string value)
    {
        using var host = new ApplicationTestHost();

        host.Db.Seed(ClinicalConstant.Create(ClinicalConstant.CbcGroupName, null, "6.25"));

        var constants = await host.Sender.Send(
            new ManageClinicalConstantsCommand(ClinicalConstant.CbcGroupName, 1, value),
            CancellationToken.None);

        var group = constants.Groups.Single(candidate =>
            string.Equals(candidate.GroupName, ClinicalConstant.CbcGroupName, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(value, group.Values[0]);
    }
}
