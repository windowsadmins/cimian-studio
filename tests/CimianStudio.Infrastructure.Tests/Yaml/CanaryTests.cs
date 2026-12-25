namespace CimianStudio.Infrastructure.Tests.Yaml;

using CimianStudio.Infrastructure.Yaml;
using FluentAssertions;

/// <summary>
/// Local-only canary: load real production pkginfo files from deployment/,
/// run them through PackageYaml twice, assert the output stabilises after the
/// first save. This is the actual contract — option-A canonical normalisation
/// rewrites quoting / key ordering / line endings to a cleaner form once on
/// first save (matching the user's stated preference for minimal quoting and
/// consistent layout), then never churns again. Byte-identity against
/// arbitrarily-formatted wild files is NOT a goal.
/// Set CIMIAN_DEPLOYMENT_DIR to a deployment/ folder; skipped when unset (e.g. CI hosts).
/// </summary>
public class CanaryTests
{
    private static readonly string DeploymentRoot =
        Environment.GetEnvironmentVariable("CIMIAN_DEPLOYMENT_DIR") ?? string.Empty;

    public static IEnumerable<object[]> CanaryFiles =>
    [
        ["pkgsinfo/apps/dev/Git-x64-2.54.0.1.yaml"],
        ["pkgsinfo/apps/animation/Moho-14.4.yaml"],
        ["pkgsinfo/mgmt/ProvisioningManifestEnrollment.yaml"],
    ];

    [DeploymentTheory]
    [MemberData(nameof(CanaryFiles))]
    public void RealDeploymentFile_StabilisesAfterFirstSave(string relativePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(relativePath);
        var fullPath = Path.Combine(DeploymentRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(fullPath).Should().BeTrue($"CIMIAN_DEPLOYMENT_DIR should contain {relativePath}");

        var original = File.ReadAllText(fullPath);

        // First pass: option-A normalisation lands. Output may differ from original.
        var firstPkg = PackageYaml.Deserialize(original);
        firstPkg.Should().NotBeNull($"failed to parse {fullPath}");
        var firstSave = PackageYaml.Serialize(firstPkg!);

        // Second pass: should be a true no-op. If this ever diverges, we have a
        // genuine bug (the canonical form isn't its own fixed point).
        var secondPkg = PackageYaml.Deserialize(firstSave);
        secondPkg.Should().NotBeNull("re-parsing our own output must succeed");
        var secondSave = PackageYaml.Serialize(secondPkg!);

        // Drop side-by-side files for human inspection on failure.
        var tmp = Path.Combine(Path.GetTempPath(), "CimianStudio_Canary_" + Path.GetFileName(relativePath));
        File.WriteAllText(tmp + ".first.yaml", firstSave);
        File.WriteAllText(tmp + ".second.yaml", secondSave);

        secondSave.Should().Be(firstSave,
            $"second save must equal first save (idempotency). Compare: {tmp}.first.yaml vs {tmp}.second.yaml");
    }
}

/// <summary>A theory reported as skipped when CIMIAN_DEPLOYMENT_DIR is not set.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DeploymentTheoryAttribute : TheoryAttribute
{
    public DeploymentTheoryAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CIMIAN_DEPLOYMENT_DIR")))
        {
            Skip = "Set CIMIAN_DEPLOYMENT_DIR to a deployment/ folder to run the canaries.";
        }
    }
}
