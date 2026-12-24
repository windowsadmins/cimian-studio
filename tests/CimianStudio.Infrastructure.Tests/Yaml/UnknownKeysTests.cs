namespace CimianStudio.Infrastructure.Tests.Yaml;

using CimianStudio.Core.Models.Manifests;
using CimianStudio.Core.Models.Packages;
using CimianStudio.Infrastructure.Yaml;
using FluentAssertions;

/// <summary>
/// Saving a file keeps the keys CimianStudio has no field for.
/// </summary>
public class UnknownKeysTests
{
    private const string PackageText = """
        name: Example
        version: "2.0"
        catalogs:
          - Testing
        force_install_after_date: 2026-01-15T17:00:00Z
        install_script: |
          Write-Host 'one'

          Write-Host 'two'
        installable_condition: ANY gpu_vendors == "NVIDIA"
        installer:
          type: exe
          location: apps/Example.exe
          success_codes:
            - 0
            - 3010
        installs:
          - type: file
            path: C:\Example\one.exe
          - type: msi
            product_code: '{A}'
            display_name: Example Two
        restart_action: RequireRestart
        unattended_install: true
        variables:
          product: "1.10"
        _metadata:
          created_by: tester
        """;

    [Fact]
    public void Package_KeepsUnknownKeysAtEveryLevel()
    {
        var package = PackageYaml.Deserialize(PackageText)!;
        package.Description = "Edited";

        var saved = PackageYaml.Serialize(package);

        saved.Should().Contain("description: Edited")
            .And.Contain("force_install_after_date: 2026-01-15T17:00:00Z\n")
            .And.Contain("install_script: |\n  Write-Host 'one'\n\n  Write-Host 'two'\n")
            .And.Contain("installable_condition: ANY gpu_vendors == \"NVIDIA\"\n")
            .And.Contain("restart_action: RequireRestart\n")
            .And.Contain("product: \"1.10\"\n");
        saved.IndexOf("variables:", StringComparison.Ordinal).Should().BeLessThan(saved.IndexOf("_metadata:", StringComparison.Ordinal));
        saved.Split("_metadata:").Should().HaveCount(2);

        var again = PackageYaml.Deserialize(saved)!;
        again.Installer!.UnknownKeys.Should().ContainKey("success_codes");
        again.Installs![0].UnknownKeys.Should().BeNull();
        again.Installs[1].UnknownKeys!["display_name"].ToString().Should().Be("Example Two");
        PackageYaml.Serialize(again).Should().Be(saved);
    }

    [Fact]
    public void Package_UnknownKeysFollowTheirDetectionRule()
    {
        var package = PackageYaml.Deserialize(PackageText)!;
        package.Installs!.RemoveAt(0);

        var again = PackageYaml.Deserialize(PackageYaml.Serialize(package))!;

        again.Installs.Should().ContainSingle().Which.UnknownKeys.Should().ContainKey("display_name");
    }

    [Fact]
    public void Manifest_KeepsNameAndUnknownKeys()
    {
        var manifest = CimianYaml.DeserializeManifest<Manifest>("""
            name: Lab
            catalogs:
              - Production
            managed_installs:
              - Example
            featured_items:
              - Example
            conditional_items:
              - condition: arch == "x64"
                managed_installs:
                  - Other
                note: kept
            """)!;
        manifest.ManagedInstalls!.Add("Second");

        CimianYaml.SerializeManifest(manifest).Should().Be("""
            name: Lab
            catalogs:
              - Production
            managed_installs:
              - Example
              - Second
            conditional_items:
              - condition: arch == "x64"
                managed_installs:
                  - Other
                note: kept
            featured_items:
              - Example

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Manifest_WithoutUnknownKeys_IsWrittenAsBefore()
    {
        var manifest = new Manifest { Catalogs = ["Production"], ManagedInstalls = ["Example"] };

        CimianYaml.SerializeManifest(manifest).Should().Be(CimianYaml.Serializer.Serialize(manifest));
    }
}
