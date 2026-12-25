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

    /// <summary>
    /// A manifest that names no file is not a manifest.
    /// </summary>
    [Fact]
    public void A_manifest_that_names_no_file_is_not_intact()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-manifest-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            var manifestPath = Path.Combine(root, PackageManifest.FileName);

            File.WriteAllText(manifestPath, string.Empty);

            var verification = PackageManifest.Verify(root, manifestPath);

            Assert.False(verification.IsIntact);
            Assert.Contains(verification.Problems, problem => problem.Contains("names no file", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// A file of the package whose path carries a space is read.
    /// </summary>
    [Fact]
    public void A_path_of_the_package_that_carries_a_space_is_read()
    {
        var root = Path.Combine(Path.GetTempPath(), "reflab-manifest-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(root);

        try
        {
            Directory.CreateDirectory(Path.Combine(root, "docs"));
            File.WriteAllText(Path.Combine(root, "docs", "Ref Lab.md"), "documentation");

            var manifestPath = Path.Combine(root, PackageManifest.FileName);

            PackageManifest.Write(root, manifestPath, new[] { "docs/Ref Lab.md" });

            var entries = PackageManifest.Read(manifestPath);

            Assert.Single(entries);
            Assert.Equal("docs/Ref Lab.md", entries[0].RelativePath);

            var verification = PackageManifest.Verify(root, manifestPath);

            Assert.True(verification.IsIntact);
            Assert.Equal(1, verification.Verified);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
