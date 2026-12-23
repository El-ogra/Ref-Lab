using RefLab.Domain.Rules;
using RefLab.Presentation.Common;
using RefLab.Presentation.Tests.Fakes;

namespace RefLab.Presentation.Tests.ViewModels;

public sealed class DerivationProblemTextTests
{
    [Fact]
    public void A_known_reason_reads_from_the_dictionary()
    {
        TestDictionary.Register();

        Assert.Equal(
            UnapprovedClinicalDerivations.Reason,
            DerivationProblemText.Localize(UnapprovedClinicalDerivations.Reason));
    }

    [Fact]
    public void The_number_of_disagreeing_configurations_is_kept()
    {
        TestDictionary.Register();

        var reason = "2" + CoagulationProfileSelector.ConflictingConfigurationsSuffix;

        Assert.Equal(reason, DerivationProblemText.Localize(reason));
    }
}
