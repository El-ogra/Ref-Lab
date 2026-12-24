using RefLab.Infrastructure.Deployment;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The record of an installation.
/// </summary>
public sealed class InstallationRecordTests
{
    [Fact]
    public void The_record_of_an_installation_is_written_and_read_back()
    {
        var directory = Scratch.Folder();
        var path = InstallationRecordStore.PathOf(directory);

        var record = InstallationRecord.Create(
            InstallationRole.Server,
            "0.2.0",
            directory,
            DateTimeOffset.UtcNow);

        InstallationRecordStore.Write(record, path);

        var read = InstallationRecordStore.Read(path);

        Assert.NotNull(read);
        Assert.Equal(InstallationRole.Server, read!.Role);
        Assert.Equal("0.2.0", read.ProductVersion);
        Assert.Equal(directory, read.InstallDirectory);
    }

    [Fact]
    public void The_role_can_be_changed_without_reinstalling_the_application()
    {
        var directory = Scratch.Folder();
        var path = InstallationRecordStore.PathOf(directory);

        var created = InstallationRecord.Create(
            InstallationRole.Server,
            "0.2.0",
            directory,
            DateTimeOffset.UtcNow);

        InstallationRecordStore.Write(created, path);

        var changed = InstallationRecordStore.Read(path)!.WithRole(
            InstallationRole.Client,
            DateTimeOffset.UtcNow);

        InstallationRecordStore.Write(changed, path);

        var read = InstallationRecordStore.Read(path);

        Assert.Equal(InstallationRole.Client, read!.Role);
        Assert.Equal(created.CreatedOn, read.CreatedOn);
        Assert.NotNull(read.UpdatedOn);
    }

    [Fact]
    public void A_machine_that_carries_no_record_carries_none()
    {
        var directory = Scratch.Folder();

        Assert.Null(InstallationRecordStore.Read(InstallationRecordStore.PathOf(directory)));
    }

    [Theory]
    [InlineData("server", InstallationRole.Server)]
    [InlineData("SERVER", InstallationRole.Server)]
    [InlineData("laboratory server", InstallationRole.Server)]
    [InlineData("client", InstallationRole.Client)]
    [InlineData(" Workstation ", InstallationRole.Client)]
    public void The_role_is_read_from_what_the_operator_typed(string typed, InstallationRole expected)
    {
        Assert.True(InstallationRoleParser.TryParse(typed, out var role));
        Assert.Equal(expected, role);
    }

    [Theory]
    [InlineData("")]
    [InlineData("database")]
    [InlineData(null)]
    public void A_value_that_names_no_role_is_refused(string? typed)
    {
        Assert.False(InstallationRoleParser.TryParse(typed, out _));
    }
}
