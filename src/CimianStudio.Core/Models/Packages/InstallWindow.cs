namespace CimianStudio.Core.Models.Packages;

using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;

/// <summary>
/// Time window during which an installation is allowed.
/// Mirrors <c>cli/makecatalogs/Models/PkgsInfo.cs::InstallWindow</c>.
/// </summary>
public sealed class InstallWindow : IKeepsUnknownKeys
{
    [YamlMember(Alias = "start")]
    public string? Start { get; set; }

    [YamlMember(Alias = "end")]
    public string? End { get; set; }

    [YamlMember(Alias = "weekdays")]
    public List<string>? Weekdays { get; set; }

    /// <inheritdoc />
    [YamlIgnore]
    public Dictionary<string, YamlNode>? UnknownKeys { get; set; }
}
