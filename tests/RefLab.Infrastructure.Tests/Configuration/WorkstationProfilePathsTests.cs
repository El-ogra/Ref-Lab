using RefLab.Infrastructure.Configuration;

namespace RefLab.Infrastructure.Tests.Configuration;

/// <summary>
/// Where the connection profile of a workstation lives.
/// </summary>
/// <remarks>
/// <para>
/// A laboratory installs the product under Program Files, and that folder is
/// writable by the administrators of the machine alone. A client workstation
/// that was installed there therefore cannot write the profile of its own
/// laboratory into the folder of the application, and a client installation
/// that failed to do so with an unhandled exception would leave a
/// workstation that cannot reach the laboratory at all.
/// </para>
/// <para>
/// The profile is therefore written to the folder of the application when
/// that folder can be written, and to the application data folder of the
/// operator when it cannot; and it is read from the folder of the
/// application first, and from the folder of the operator second.
/// </para>
/// </remarks>
public sealed class WorkstationProfilePathsTests
{
    /// <summary>
    /// The profile of the workstation is written beside the application when
    /// that folder can be written.
    /// </summary>
    [Fact]
    public void The_profile_is_written_beside_the_application_when_that_folder_can_be_written()
    {
        Assert.Equal(
            Path.Combine(AppContext.BaseDirectory, WorkstationConfiguration.FileName),
            WorkstationProfilePaths.PathFor(primaryIsWritable: true));
    }

    /// <summary>
    /// The profile of the workstation is written into the application data
    /// folder of the operator when the folder of the application cannot be
    /// written.
    /// </summary>
    [Fact]
    public void The_profile_is_written_into_the_folder_of_the_operator_when_it_cannot()
    {
        var fallback = WorkstationProfilePaths.PathFor(primaryIsWritable: false);

        Assert.Equal(WorkstationProfilePaths.Fallback, fallback);
        Assert.Equal(WorkstationConfiguration.FileName, Path.GetFileName(fallback));
        Assert.Contains("RefLab", fallback, StringComparison.Ordinal);
    }

    /// <summary>
    /// A folder that can be written is measured, not assumed.
    /// </summary>
    [Fact]
    public void A_folder_that_can_be_written_is_measured()
    {
        var folder = Path.Combine(Path.GetTempPath(), "reflab-probe-" + Guid.NewGuid().ToString("N"));

        try
        {
            Assert.True(WorkstationProfilePaths.IsWritableDirectory(folder));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// A folder that cannot be created is not writable.
    /// </summary>
    [Fact]
    public void A_folder_that_cannot_be_created_is_not_writable()
    {
        var blocker = Path.Combine(Path.GetTempPath(), "reflab-blocker-" + Guid.NewGuid().ToString("N"));

        File.WriteAllText(blocker, "this is a file, not a folder");

        try
        {
            Assert.False(WorkstationProfilePaths.IsWritableDirectory(Path.Combine(blocker, "RefLab")));
        }
        finally
        {
            if (File.Exists(blocker))
            {
                File.Delete(blocker);
            }
        }
    }

    /// <summary>
    /// The profile of the workstation is read from the folder of the
    /// application when it holds one.
    /// </summary>
    [Fact]
    public void The_profile_is_read_from_the_folder_of_the_application()
    {
        var path = Path.Combine(AppContext.BaseDirectory, WorkstationConfiguration.FileName);

        File.WriteAllText(path, """{ "connectionString": "Server=.;Database=RefLabDb" }""");

        try
        {
            Assert.Equal(path, WorkstationProfilePaths.ReadPath());

            // The configuration of the workstation is read from it.
            var configuration = WorkstationConfiguration.Read();

            Assert.Equal("Server=.;Database=RefLabDb", configuration.ConnectionString);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
