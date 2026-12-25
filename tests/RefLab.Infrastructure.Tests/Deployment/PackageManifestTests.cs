using RefLab.Infrastructure.Deployment;

namespace RefLab.Infrastructure.Tests.Deployment;

/// <summary>
/// The manifest of the offline package of the laboratory.
/// </summary>
public sealed class PackageManifestTests
{
    [Fact]
    public void The_manifest_names_every_file_of_the_package()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-manifest-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            File.WriteAllText(Path.Combine(root, "RefLab.exe"), "application");
            Directory.CreateDirectory(Path.Combine(root, "docs"));
            File.WriteAllText(Path.Combine(root, "docs", "runbook.md"), "runbook");

            var manifestPath = Path.Combine(root, PackageManifest.FileName);

            PackageManifest.Write(root, manifestPath, new[] { "RefLab.exe", "docs/runbook.md" });

            var entries = PackageManifest.Read(manifestPath);

            Assert.Equal(2, entries.Count);

            var verification = PackageManifest.Verify(root, manifestPath);

            Assert.True(verification.IsIntact);
            Assert.Equal(2, verification.Verified);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void A_file_that_was_altered_is_found()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-manifest-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            File.WriteAllText(Path.Combine(root, "RefLab.exe"), "application");

            var manifestPath = Path.Combine(root, PackageManifest.FileName);

            PackageManifest.Write(root, manifestPath, new[] { "RefLab.exe" });

            File.WriteAllText(Path.Combine(root, "RefLab.exe"), "something else");

            var verification = PackageManifest.Verify(root, manifestPath);

            Assert.False(verification.IsIntact);
            Assert.Equal(1, verification.Altered);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void A_file_that_is_missing_is_found()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-manifest-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            File.WriteAllText(Path.Combine(root, "RefLab.exe"), "application");

            var manifestPath = Path.Combine(root, PackageManifest.FileName);

            PackageManifest.Write(root, manifestPath, new[] { "RefLab.exe" });

            File.Delete(Path.Combine(root, "RefLab.exe"));

            var verification = PackageManifest.Verify(root, manifestPath);

            Assert.False(verification.IsIntact);
            Assert.Equal(1, verification.Missing);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
