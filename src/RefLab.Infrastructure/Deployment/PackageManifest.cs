using System.Security.Cryptography;
using System.Text;

namespace RefLab.Infrastructure.Deployment;

/// <summary>
/// The manifest of the offline package of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The package carries everything a laboratory machine needs, and a machine
/// of a laboratory may have no internet connection at all. The manifest
/// therefore names every file of the package with its digest, so that the
/// installer can prove that the package it was given is the package that was
/// built before it writes anything to the machine.
/// </para>
/// <para>
/// The manifest carries no credential and no secret; it carries digests.
/// </para>
/// </remarks>
public static class PackageManifest
{
    /// <summary>The name of the manifest of the package.</summary>
    public const string FileName = "package-manifest.sha256";

    /// <summary>
    /// Reads the manifest.
    /// </summary>
    /// <param name="path">The path of the manifest.</param>
    /// <returns>The entries of the manifest.</returns>
    public static IReadOnlyList<PackageManifestEntry> Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            return Array.Empty<PackageManifestEntry>();
        }

        var entries = new List<PackageManifestEntry>();

        foreach (var line in File.ReadAllLines(path))
        {
            var text = line.Trim();

            if (text.Length == 0)
            {
                continue;
            }

            // The digest and the path are separated by two spaces, and a
            // path of the package may carry spaces of its own.
            var parts = text.Split("  ", 2, StringSplitOptions.None);

            if (parts.Length < 2)
            {
                continue;
            }

            entries.Add(new PackageManifestEntry(parts[1], parts[0]));
        }

        return entries;
    }

    /// <summary>
    /// Writes the manifest of a folder.
    /// </summary>
    /// <param name="packageFolder">The folder of the package.</param>
    /// <param name="manifestPath">The path of the manifest.</param>
    /// <param name="relativePaths">The files the manifest names, relative to the folder.</param>
    public static void Write(string packageFolder, string manifestPath, IEnumerable<string> relativePaths)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);

        var text = new StringBuilder();

        foreach (var relative in relativePaths.OrderBy(path => path, StringComparer.Ordinal))
        {
            var file = Path.Combine(packageFolder, relative);

            if (!File.Exists(file))
            {
                continue;
            }

            text.AppendLine(DigestOf(file) + "  " + relative.Replace('\\', '/'));
        }

        File.WriteAllText(manifestPath, text.ToString(), new UTF8Encoding(false));
    }

    /// <summary>
    /// Verifies the files of a package against its manifest.
    /// </summary>
    /// <param name="packageFolder">The folder of the package.</param>
    /// <param name="manifestPath">The path of the manifest.</param>
    /// <returns>What the verification found.</returns>
    public static PackageManifestVerification Verify(string packageFolder, string manifestPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);

        var entries = Read(manifestPath);

        var problems = new List<string>();

        if (entries.Count == 0)
        {
            problems.Add("the manifest of the package names no file");

            return new PackageManifestVerification(0, 1, 0, problems);
        }

        var verified = 0;
        var missing = 0;
        var altered = 0;

        foreach (var entry in entries)
        {
            var file = Path.Combine(packageFolder, entry.RelativePath.Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(file))
            {
                missing++;
                problems.Add("the file '" + entry.RelativePath + "' of the package is missing");

                continue;
            }

            var digest = DigestOf(file);

            if (!string.Equals(digest, entry.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                altered++;
                problems.Add("the file '" + entry.RelativePath + "' of the package was altered");

                continue;
            }

            verified++;
        }

        return new PackageManifestVerification(verified, missing, altered, problems);
    }

    /// <summary>
    /// The digest of a file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The digest, in lower-case hexadecimal.</returns>
    public static string DigestOf(string path)
    {
        using var stream = File.OpenRead(path);

        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}

/// <summary>One file of the package, with its digest.</summary>
/// <param name="RelativePath">The path of the file, relative to the package.</param>
/// <param name="Sha256">The digest of the file.</param>
public sealed record PackageManifestEntry(string RelativePath, string Sha256);

/// <summary>What the verification of the manifest found.</summary>
/// <param name="Verified">The files that matched their digest.</param>
/// <param name="Missing">The files that were not there.</param>
/// <param name="Altered">The files whose digest was different.</param>
/// <param name="Problems">What was found, in plain words.</param>
public sealed record PackageManifestVerification(
    int Verified,
    int Missing,
    int Altered,
    IReadOnlyList<string> Problems)
{
    /// <summary>Whether the package is the package that was built.</summary>
    public bool IsIntact => Missing == 0 && Altered == 0;
}
