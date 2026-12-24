using System.Globalization;
using RefLab.Application.Features.Patients;
using RefLab.Domain.Enums;
using RefLab.Domain.Patients;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Workflow;

/// <summary>
/// The round trip of the order identifier, through the real application and
/// the real database.
/// </summary>
/// <remarks>
/// <para>
/// The order identifier is the accession number the laboratory files the visit
/// under. The value the operator typed and the value the laboratory records
/// must be the same value, character for character, and the identifier that
/// is written must be the identifier that is read back.
/// </para>
/// <para>
/// Every value used here is synthetic.
/// </para>
/// </remarks>
public sealed class OrderIdentifierIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    /// <summary>
    /// An accession number that is unique within the test database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The identifier is thirteen characters long, as the domain requires. Its
    /// digits are drawn from a unique fragment, because the database holds one
    /// accession number per visit and the tests raise several visits: a fixed
    /// accession number collides with itself.
    /// </para>
    /// <para>
    /// The collision was invisible on SQLite, which does not enforce the
    /// unique index of the schema, and was a duplicate-key failure on SQL
    /// Server, which does.
    /// </para>
    /// </remarks>
    /// <returns>The segments of the identifier and the identifier itself.</returns>
    private static (string Leading, string PersonKey, string Middle, string DisplayCode, char Trailing, string Value)
        UniqueIdentifier()
    {
        var digits = Convert.ToInt64(SyntheticData.Unique(), 16)
            .ToString("D10", CultureInfo.InvariantCulture);

        return ("AB", digits[..2], digits[2..7], digits[7..10], '9', "AB" + digits + "9");
    }

    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public OrderIdentifierIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    /// <summary>
    /// The identifier that is attached to the order is the identifier that
    /// was typed, and it is the identifier that is read back.
    /// </summary>
    [Fact]
    public async Task The_attached_identifier_is_the_identifier_that_was_typed()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var order = await RegisterOrderAsync();

        var typed = UniqueIdentifier();

        var identifier = await Host.Mediator.Send(new AttachOrderIdentifierCommand(
            order.Id,
            typed.Leading,
            typed.PersonKey,
            typed.Middle,
            typed.DisplayCode,
            typed.Trailing));

        Assert.Equal(typed.Value, identifier.Value);
        Assert.Equal(typed.PersonKey, identifier.PersonKey);
        Assert.Equal(typed.DisplayCode, identifier.DisplayCode);

        // The order carries the identifier in the database.
        var stored = Host.ReadOne<PatientOrder>(candidate => candidate.Id == order.Id);

        Assert.NotNull(stored);
        Assert.NotNull(stored!.LegacyIdentifier);
        Assert.Equal(typed.Value, stored.LegacyIdentifier!.Value);

        // Positions 1-2 and 3-4 are read back correctly.
        Assert.Equal(typed.Leading, stored.LegacyIdentifier.LeadingSegment);
        Assert.Equal(typed.PersonKey, stored.LegacyIdentifier.PersonKey);
        Assert.Equal(typed.DisplayCode, stored.LegacyIdentifier.DisplayCode);
    }

    /// <summary>
    /// The allocate query and the attach command lay the identifier out in one
    /// positional order.
    /// </summary>
    [Fact]
    public async Task The_query_and_the_command_produce_the_same_identifier()
    {
        Host.EstablishSession(_fixture.OperatorId);

        var order = await RegisterOrderAsync();

        var typed = UniqueIdentifier();

        var allocated = await Host.Mediator.Send(new AllocateOrderIdentifierQuery(
            typed.Leading,
            typed.PersonKey,
            typed.Middle,
            typed.DisplayCode,
            typed.Trailing));

        var attached = await Host.Mediator.Send(new AttachOrderIdentifierCommand(
            order.Id,
            typed.Leading,
            typed.PersonKey,
            typed.Middle,
            typed.DisplayCode,
            typed.Trailing));

        Assert.Equal(typed.Value, allocated.Value);
        Assert.Equal(allocated.Value, attached.Value);
    }

    private async Task<PatientOrder> RegisterOrderAsync()
    {
        var suffix = SyntheticData.Unique();

        var registered = await Host.Mediator.Send(new RegisterPatientCommand(
            SyntheticData.PatientName(suffix),
            Sex.Male,
            40,
            AgeUnit.Years,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "EGP",
            CreateOrder: true));

        var order = Host.ReadOne<PatientOrder>(candidate => candidate.Id == registered.Id);

        Assert.NotNull(order);

        return order!;
    }
}
