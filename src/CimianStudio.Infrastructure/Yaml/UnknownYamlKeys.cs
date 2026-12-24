namespace CimianStudio.Infrastructure.Yaml;

using System.Collections;
using System.Reflection;
using CimianStudio.Core.Models;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;

/// <summary>
/// Carries the keys a model has no property for from the YAML it was read from to the YAML it
/// is saved as, at every level that implements <see cref="IKeepsUnknownKeys"/>.
/// </summary>
internal static class UnknownYamlKeys
{
    /// <summary>Stores the unknown keys of <paramref name="node"/> on the model read from it.</summary>
    public static void Capture(object? model, YamlNode? node, params string[] handledElsewhere)
    {
        Walk(model, node, (target, map) =>
        {
            var known = Members(target.GetType()).Select(m => m.Key).Concat(handledElsewhere).ToHashSet(StringComparer.Ordinal);
            var unknown = new Dictionary<string, YamlNode>(StringComparer.Ordinal);
            foreach (var (key, value) in map.Children)
            {
                if (key is YamlScalarNode { Value: { } name } && !known.Contains(name))
                    unknown[name] = value;
            }
            target.UnknownKeys = unknown.Count == 0 ? null : unknown;
        });
    }

    /// <summary>
    /// Adds the unknown keys of a model to the YAML written for it. Returns whether any were added.
    /// </summary>
    public static bool Restore(object model, YamlNode node)
    {
        var added = false;
        Walk(model, node, (source, map) =>
        {
            foreach (var (name, value) in source.UnknownKeys ?? [])
            {
                var key = new YamlScalarNode(name);
                if (map.Children.ContainsKey(key)) continue;
                map.Add(key, value);
                added = true;
            }
        });
        return added;
    }

    private static void Walk(object? model, YamlNode? node, Action<IKeepsUnknownKeys, YamlMappingNode> visit)
    {
        if (model is IList list)
        {
            if (node is not YamlSequenceNode sequence || sequence.Children.Count != list.Count) return;
            for (var i = 0; i < list.Count; i++)
                Walk(list[i], sequence.Children[i], visit);
            return;
        }

        if (model is not IKeepsUnknownKeys target || node is not YamlMappingNode map) return;

        foreach (var (key, property) in Members(model.GetType()))
        {
            if (map.Children.TryGetValue(new YamlScalarNode(key), out var child))
                Walk(property.GetValue(model), child, visit);
        }
        visit(target, map);
    }

    private static IEnumerable<(string Key, PropertyInfo Property)> Members(Type type) =>
        from property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
        let alias = property.GetCustomAttribute<YamlMemberAttribute>()?.Alias
        where alias is not null
        select (alias, property);
}
