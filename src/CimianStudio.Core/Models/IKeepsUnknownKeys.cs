namespace CimianStudio.Core.Models;

using YamlDotNet.RepresentationModel;

/// <summary>
/// A YAML mapping whose keys CimianStudio does not know are kept when the file is read, and
/// written back when it is saved. Without this, saving a file drops every key that is not a
/// property of its model.
/// </summary>
public interface IKeepsUnknownKeys
{
    /// <summary>The keys without a property, as they were in the file. Null when there are none.</summary>
    Dictionary<string, YamlNode>? UnknownKeys { get; set; }
}
