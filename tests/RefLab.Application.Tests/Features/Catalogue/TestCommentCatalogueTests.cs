using RefLab.Application.Features.Catalogue;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Application.Tests.Features.Catalogue;

/// <summary>
/// The reusable comment catalogue of the laboratory.
/// </summary>
public sealed class TestCommentCatalogueTests
{
    [Fact]
    public async Task A_comment_is_registered_against_an_analyte()
    {
        using var host = new ApplicationTestHost();

        var result = await host.Sender.Send(
            new ManageTestCommentsCommand(1, 56, "Sample is haemolysed"),
            CancellationToken.None);

        Assert.Equal(56, result.TestCode);
        Assert.Equal("Sample is haemolysed", result.Text);
    }

    [Fact]
    public async Task Several_comments_may_coexist_for_one_analyte()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(new ManageTestCommentsCommand(1, 56, "First"), CancellationToken.None);
        await host.Sender.Send(new ManageTestCommentsCommand(2, 56, "Second"), CancellationToken.None);

        var comments = await host.Sender.Send(new GetTestCommentsQuery(56), CancellationToken.None);

        Assert.Equal(2, comments.Count);
    }

    [Fact]
    public async Task The_comment_of_another_analyte_is_not_offered()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(new ManageTestCommentsCommand(1, 56, "First"), CancellationToken.None);

        var comments = await host.Sender.Send(new GetTestCommentsQuery(57), CancellationToken.None);

        Assert.Empty(comments);
    }

    [Fact]
    public async Task A_comment_is_amended_in_place()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(new ManageTestCommentsCommand(1, 56, "First"), CancellationToken.None);

        var result = await host.Sender.Send(
            new ManageTestCommentsCommand(1, 56, "Amended"),
            CancellationToken.None);

        Assert.Equal("Amended", result.Text);
        Assert.Single(host.Db.Items<TestComment>());
    }

    [Fact]
    public async Task A_comment_is_removed_from_the_register()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(new ManageTestCommentsCommand(1, 56, "First"), CancellationToken.None);

        await host.Sender.Send(new DeleteTestCommentCommand(1), CancellationToken.None);

        Assert.Empty(host.Db.Items<TestComment>());
    }
}
