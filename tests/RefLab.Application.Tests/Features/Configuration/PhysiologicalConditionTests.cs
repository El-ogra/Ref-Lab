using RefLab.Application.Common;
using RefLab.Application.Features.Configuration;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Application.Tests.Features.Configuration;

public class CreatePhysiologicalConditionTests
{
    [Fact]
    public async Task The_condition_is_added_to_the_laboratory_catalogue()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new CreatePhysiologicalConditionCommand("PREGNANT", "Pregnant"),
            CancellationToken.None);

        Assert.Equal("PREGNANT", result.Code);
        Assert.Equal("Pregnant", result.DisplayName);
        Assert.True(result.IsActive);
        Assert.Single(host.Db.Items<PhysiologicalCondition>());
    }

    [Fact]
    public async Task A_condition_without_a_code_is_rejected_by_validation()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new CreatePhysiologicalConditionCommand(" ", "Pregnant"),
                CancellationToken.None));
    }

    [Fact]
    public async Task A_condition_that_already_exists_is_rejected()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(PhysiologicalCondition.Create(1, "PREGNANT", "Pregnant"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new CreatePhysiologicalConditionCommand("pregnant", "Pregnant"),
                CancellationToken.None));
    }
}

public class UpdatePhysiologicalConditionTests
{
    [Fact]
    public async Task The_condition_is_renamed_and_retired()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(PhysiologicalCondition.Create(1, "PREGNANT", "Pregnant"));

        var result = await host.Sender.Send(
            new UpdatePhysiologicalConditionCommand(1, "Pregnant patient", false, 2),
            CancellationToken.None);

        Assert.Equal("Pregnant patient", result.DisplayName);
        Assert.False(result.IsActive);
        Assert.Equal(2, result.SortOrder);
        Assert.Equal("PREGNANT", result.Code);
    }

    [Fact]
    public async Task An_unknown_condition_is_rejected()
    {
        using var host = new ApplicationTestHost();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            host.Sender.Send(
                new UpdatePhysiologicalConditionCommand(99, "Pregnant patient"),
                CancellationToken.None));
    }
}

public class GetPhysiologicalConditionsTests
{
    [Fact]
    public async Task The_active_conditions_are_listed_in_their_order()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(
            PhysiologicalCondition.Create(1, "SMOKER", "Smoker", sortOrder: 2),
            PhysiologicalCondition.Create(2, "PREGNANT", "Pregnant", sortOrder: 1));

        var result = await host.Sender.Send(
            new GetPhysiologicalConditionsQuery(),
            CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("PREGNANT", result[0].Code);
        Assert.Equal("SMOKER", result[1].Code);
    }

    [Fact]
    public async Task A_retired_condition_is_hidden_unless_the_whole_catalogue_is_asked_for()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(
            PhysiologicalCondition.Create(1, "SMOKER", "Smoker", isActive: false),
            PhysiologicalCondition.Create(2, "PREGNANT", "Pregnant"));

        var active = await host.Sender.Send(
            new GetPhysiologicalConditionsQuery(),
            CancellationToken.None);

        var all = await host.Sender.Send(
            new GetPhysiologicalConditionsQuery(IncludeRetired: true),
            CancellationToken.None);

        Assert.Single(active);
        Assert.Equal(2, all.Count);
    }
}
