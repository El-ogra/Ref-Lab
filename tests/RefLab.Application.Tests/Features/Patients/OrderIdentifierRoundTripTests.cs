using RefLab.Application.Common;
using RefLab.Application.Features.Patients;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Application.Tests.Features.Patients;

/// <summary>
/// The round trip of the order identifier.
/// </summary>
/// <remarks>
/// <para>
/// The order identifier is the accession number the laboratory files the visit
/// under, and it is the value printed on the specimen label as the barcode.
/// Its layout is thirteen characters long, and positions 1-2 and 3-4 are a
/// positional protocol: they are not interchangeable.
/// </para>
/// <para>
/// The allocate query used to declare its first two segments in the opposite
/// order to the attach command and to the domain allocator, so a caller that
/// constructed it positionally transposed the two segments silently. These
/// tests are the guard against that: the value the operator typed and the
/// value the application allocates must be the same value, character for
/// character.
/// </para>
/// </remarks>
public class OrderIdentifierRoundTripTests
{
    /// <summary>The identifier the operator typed.</summary>
    private const string Typed = "AB12345678909";

    /// <summary>Positions 1-2 of the typed identifier.</summary>
    private const string LeadingSegment = "AB";

    /// <summary>Positions 3-4 of the typed identifier.</summary>
    private const string PersonKey = "12";

    /// <summary>Positions 5-9 of the typed identifier.</summary>
    private const string MiddleSegment = "34567";

    /// <summary>Positions 10-12 of the typed identifier.</summary>
    private const string DisplayCode = "890";

    /// <summary>Position 13 of the typed identifier.</summary>
    private const char TrailingCharacter = '9';

    [Fact]
    public async Task The_allocated_identifier_is_character_for_character_the_value_that_was_typed()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new AllocateOrderIdentifierQuery(
                LeadingSegment,
                PersonKey,
                MiddleSegment,
                DisplayCode,
                TrailingCharacter),
            CancellationToken.None);

        Assert.Equal(Typed, result.Value);
    }

    [Fact]
    public async Task The_positions_of_the_allocated_identifier_are_read_back_correctly()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new AllocateOrderIdentifierQuery(
                LeadingSegment,
                PersonKey,
                MiddleSegment,
                DisplayCode,
                TrailingCharacter),
            CancellationToken.None);

        // Positions 1-2 are the leading segment and positions 3-4 the person
        // key. The transposition that the reordered query exists to prevent
        // would swap exactly these two.
        Assert.Equal(LeadingSegment, result.Value.Substring(0, 2));
        Assert.Equal(PersonKey, result.Value.Substring(2, 2));
        Assert.Equal(PersonKey, result.PersonKey);
        Assert.Equal(MiddleSegment, result.Value.Substring(4, 5));
        Assert.Equal(DisplayCode, result.Value.Substring(9, 3));
        Assert.Equal(DisplayCode, result.DisplayCode);
        Assert.Equal(TrailingCharacter, result.Value[12]);
    }

    [Fact]
    public async Task The_query_and_the_domain_allocate_the_identifier_in_one_positional_order()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new AllocateOrderIdentifierQuery(
                LeadingSegment,
                PersonKey,
                MiddleSegment,
                DisplayCode,
                TrailingCharacter),
            CancellationToken.None);

        var allocated = IdentifierAllocator.Allocate(
            LeadingSegment,
            PersonKey,
            MiddleSegment,
            DisplayCode,
            TrailingCharacter);

        Assert.Equal(allocated.Value, result.Value);
        Assert.Equal(Typed, allocated.Value);
    }

    [Fact]
    public async Task A_twelve_character_entry_is_refused()
    {
        using var host = new ApplicationTestHost();

        const string twelve = "AB1234567890";

        // The domain refuses the value itself.
        Assert.Throws<InvalidOrderIdentifierException>(() => OrderIdentifier.Create(twelve));

        // And the segments of a twelve-character value do not fill the
        // layout, so the query refuses them rather than assembling a short
        // identifier.
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            host.Sender.Send(
                new AllocateOrderIdentifierQuery("AB", "12", "3456", "890", '9'),
                CancellationToken.None));
    }

    [Fact]
    public async Task A_fourteen_character_entry_is_refused()
    {
        using var host = new ApplicationTestHost();

        const string fourteen = "AB123456789099";

        // The domain refuses the value itself.
        Assert.Throws<InvalidOrderIdentifierException>(() => OrderIdentifier.Create(fourteen));

        // The layout has thirteen positions and the allocator takes one
        // trailing character, so the character that does not fit cannot be
        // carried: the identifier that comes back is the thirteen characters
        // the layout holds, and it is not the value that was typed.
        var result = await host.Sender.Send(
            new AllocateOrderIdentifierQuery(
                LeadingSegment,
                PersonKey,
                MiddleSegment,
                DisplayCode,
                TrailingCharacter),
            CancellationToken.None);

        Assert.Equal(13, result.Value.Length);
        Assert.NotEqual(fourteen, result.Value);
    }
}
