using RefLab.Application.Common;
using RefLab.Application.Features.Billing;
using RefLab.Application.Features.Parties;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Billing;
using RefLab.Domain.Exceptions;

namespace RefLab.Application.Tests.Features.Parties;

/// <summary>
/// The management of the parties on the register.
/// </summary>
public sealed class ReferringPartyManagementTests
{
    [Fact]
    public async Task A_party_is_created_with_its_data()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new ManageReferringPartiesCommand(
                21,
                "CL-21",
                "Clinic Twenty One",
                ContactPersonName: "Dr Smith",
                Phone: "123456",
                CommissionRate: 7.5m,
                PriceMethod: "Contract A"),
            CancellationToken.None);

        Assert.Equal("CL-21", result.Code);
        Assert.Equal("Clinic Twenty One", result.Name);
        Assert.Equal("Dr Smith", result.ContactPersonName);
        Assert.Equal(7.5m, result.CommissionRate);
        Assert.Equal("Contract A", result.PriceMethod);
        Assert.True(result.IsActive);

        var party = host.Db.Items<ReferringParty>().Single();

        Assert.Equal("CL-21", party.Code);
    }

    [Fact]
    public async Task An_existing_party_is_amended_in_place()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferringParty());

        var result = await host.Sender.Send(
            new ManageReferringPartiesCommand(19, "CL-01", "Clinic One Renamed", CommissionRate: 12m),
            CancellationToken.None);

        Assert.Equal("Clinic One Renamed", result.Name);
        Assert.Equal(12m, result.CommissionRate);
        Assert.Single(host.Db.Items<ReferringParty>());
    }

    [Fact]
    public async Task A_code_that_is_already_on_the_register_is_refused()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferringParty());

        await Assert.ThrowsAsync<ConflictException>(() =>
            host.Sender.Send(
                new ManageReferringPartiesCommand(20, "CL-01", "Another Clinic"),
                CancellationToken.None));
    }

    [Fact]
    public async Task A_party_can_be_deactivated_and_activated_again()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferringParty());

        var deactivated = await host.Sender.Send(
            new SetReferringPartyActivationCommand(19, false),
            CancellationToken.None);

        Assert.False(deactivated.IsActive);

        var activated = await host.Sender.Send(
            new SetReferringPartyActivationCommand(19, true),
            CancellationToken.None);

        Assert.True(activated.IsActive);
    }

    [Fact]
    public async Task The_kind_of_a_party_is_recorded()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new ManageReferringPartiesCommand(22, "LAB-1", "Central Lab", Kind: PartyKind.Laboratory),
            CancellationToken.None);

        Assert.Equal(PartyKind.Laboratory, result.Kind);
    }

    [Fact]
    public async Task A_deactivated_party_is_excluded_from_the_active_listing()
    {
        using var host = new ApplicationTestHost();
        host.Db.Seed(TestData.CreateReferringParty());

        await host.Sender.Send(new SetReferringPartyActivationCommand(19, false), CancellationToken.None);

        var all = await host.Sender.Send(new GetReferringPartiesQuery(), CancellationToken.None);
        var active = await host.Sender.Send(new GetReferringPartiesQuery(ActiveOnly: true), CancellationToken.None);

        Assert.Single(all);
        Assert.Empty(active);
    }
}
