using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Tests.ClinicalKnowledge;

/// <summary>
/// The physiological condition is laboratory data: the laboratory decides which
/// conditions exist, and the code a range or a patient names a condition by is
/// fixed once the condition has been created.
/// </summary>
public class PhysiologicalConditionTests
{
    [Fact]
    public void A_condition_carries_its_code_and_its_name()
    {
        var condition = PhysiologicalCondition.Create(1, "PREGNANT", "Pregnant");

        Assert.Equal(1, condition.Id);
        Assert.Equal("PREGNANT", condition.Code);
        Assert.Equal("Pregnant", condition.DisplayName);
        Assert.True(condition.IsActive);
    }

    [Fact]
    public void A_condition_can_be_renamed_and_retired()
    {
        var condition = PhysiologicalCondition.Create(1, "PREGNANT", "Pregnant");

        condition.Rename("Pregnant patient");
        condition.SetActive(false);
        condition.SetSortOrder(3);

        Assert.Equal("Pregnant patient", condition.DisplayName);
        Assert.False(condition.IsActive);
        Assert.Equal(3, condition.SortOrder);
    }

    [Fact]
    public void A_condition_without_an_identifier_a_code_or_a_name_is_rejected()
    {
        Assert.Throws<InvalidPhysiologicalConditionException>(() =>
            PhysiologicalCondition.Create(0, "PREGNANT", "Pregnant"));

        Assert.Throws<InvalidPhysiologicalConditionException>(() =>
            PhysiologicalCondition.Create(1, " ", "Pregnant"));

        Assert.Throws<InvalidPhysiologicalConditionException>(() =>
            PhysiologicalCondition.Create(1, "PREGNANT", " "));
    }

    [Fact]
    public void A_condition_cannot_be_renamed_to_an_empty_name()
    {
        var condition = PhysiologicalCondition.Create(1, "PREGNANT", "Pregnant");

        Assert.Throws<InvalidPhysiologicalConditionException>(() => condition.Rename(" "));
    }
}
