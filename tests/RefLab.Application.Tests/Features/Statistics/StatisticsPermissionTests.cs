using RefLab.Application.Common;
using RefLab.Application.Features.Statistics;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Identity;

namespace RefLab.Application.Tests.Features.Statistics;

/// <summary>
/// The gates of the statistics module.
/// </summary>
/// <remarks>
/// The statistics and the performance figures read the whole laboratory, so
/// they are gated with the statistics permission. The permission existed and
/// nothing used it; the module is what it was written for.
/// </remarks>
public class StatisticsPermissionTests
{
    private static readonly DateTimeOffset From = new(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 3, 2, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task The_laboratory_statistics_are_refused_without_the_statistics_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new GetLaboratoryStatisticsQuery(From, To), CancellationToken.None));
    }

    [Fact]
    public async Task The_laboratory_statistics_are_permitted_with_the_statistics_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.Permissions.Add(Permission.ViewStatistics);

        var result = await host.Sender.Send(
            new GetLaboratoryStatisticsQuery(From, To),
            CancellationToken.None);

        Assert.NotNull(result);
    }

    [Fact]
    public async Task The_performance_statistics_are_refused_without_the_statistics_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            host.Sender.Send(new GetPerformanceStatisticsQuery(From, To), CancellationToken.None));
    }

    [Fact]
    public async Task The_performance_statistics_are_permitted_with_the_statistics_permission()
    {
        using var host = new ApplicationTestHost(grantAllPermissions: false);
        host.User.Permissions.Add(Permission.ViewStatistics);

        var result = await host.Sender.Send(
            new GetPerformanceStatisticsQuery(From, To),
            CancellationToken.None);

        Assert.NotNull(result);
    }

    [Fact]
    public async Task An_operator_who_holds_every_permission_is_permitted()
    {
        using var host = new ApplicationTestHost();

        var statistics = await host.Sender.Send(
            new GetLaboratoryStatisticsQuery(From, To),
            CancellationToken.None);

        var performance = await host.Sender.Send(
            new GetPerformanceStatisticsQuery(From, To),
            CancellationToken.None);

        Assert.NotNull(statistics);
        Assert.NotNull(performance);
    }
}
