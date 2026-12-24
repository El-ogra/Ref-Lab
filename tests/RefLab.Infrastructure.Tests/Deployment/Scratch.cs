namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// A throw-away folder for a test.
/// </summary>
internal static class Scratch
{
    /// <summary>
    /// Creates a folder that the test owns and that is removed when it ends.
    /// </summary>
    /// <returns>The path of the folder.</returns>
    public static string Folder()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "reflab-deployment-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(path);

        return path;
    }
}
