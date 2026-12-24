namespace CimianStudio.Views;

using System.Text;
using CimianStudio.Core.Models.Manifests;
using CimianStudio.Core.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ContextOption = CimianStudio.Views.ContextualChipList.ContextOption;
using ChipEntry = CimianStudio.Views.ContextualChipList.ChipEntry;

public sealed partial class ManifestEditor : UserControl
{
    private readonly IManifestService _manifestService;
    private readonly ICatalogService _catalogService;
    private readonly IPackageService _packageService;
    private readonly IGitService _gitService;
    private readonly IRepositoryService _repositoryService;
    private readonly ISessionState _sessionState;
    private Manifest? _manifest;
    private bool _suppressDirty;
    private IReadOnlyList<string> _knownCatalogs = [];
    private IReadOnlyList<string> _knownPackageNames = [];
    private IReadOnlyList<string> _knownManifestNames = [];

    public ManifestEditor()
        : this(
            App.Resolve<IManifestService>(),
            App.Resolve<ICatalogService>(),
            App.Resolve<IPackageService>(),
            App.Resolve<IGitService>(),
            App.Resolve<IRepositoryService>(),
            App.Resolve<ISessionState>())
    {
    }

    public ManifestEditor(
        IManifestService manifestService,
        ICatalogService catalogService,
        IPackageService packageService,
        IGitService gitService,
        IRepositoryService repositoryService,
        ISessionState sessionState)
    {
        ArgumentNullException.ThrowIfNull(manifestService);
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(packageService);
        ArgumentNullException.ThrowIfNull(gitService);
        ArgumentNullException.ThrowIfNull(repositoryService);
        ArgumentNullException.ThrowIfNull(sessionState);
        _manifestService = manifestService;
        _catalogService = catalogService;
        _packageService = packageService;
        _gitService = gitService;
        _repositoryService = repositoryService;
        _sessionState = sessionState;
        InitializeComponent();
        _sessionState.Changed += OnSessionStateChanged;
        Unloaded += (_, _) => _sessionState.Changed -= OnSessionStateChanged;
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        if (_manifest is null) return;
        var sessionDirty = _sessionState.IsManifestDirty(_manifest);
        if (sessionDirty != IsDirty)
        {
            IsDirty = sessionDirty;
            if (!sessionDirty) Populate(_manifest);
        }
    }

    public bool IsDirty
    {
        get;
        private set
        {
            field = value;
            DirtyIndicator.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            SaveButton.IsEnabled = value && _manifest is not null;
            RevertButton.IsEnabled = value && _manifest is not null;
        }
    }

    public async void SetManifest(Manifest? manifest)
    {
        // Session-scoped auto-save: flush in-memory edits to the outgoing
        // manifest before switching, so clicking another row in the tree never
        // discards typing. See PackageEditor.SetPackage for the parallel logic.
        if (_manifest is not null && IsDirty)
        {
            ApplyEditsTo(_manifest);
            _sessionState.MarkManifestDirty(_manifest);
        }

        _manifest = manifest;

        if (manifest is null)
        {
            EditorRoot.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Visible;
            return;
        }

        EditorRoot.Visibility = Visibility.Visible;
        EmptyState.Visibility = Visibility.Collapsed;

        try
        {
            _knownCatalogs = await _catalogService.GetCatalogNamesAsync().ConfigureAwait(true);
        }
        catch (Exception)
        {
            _knownCatalogs = [];
        }

        try
        {
            var allPackages = await _packageService.GetAllPackagesAsync().ConfigureAwait(true);
            _knownPackageNames = (string[])[.. allPackages
                .Select(p => p.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception)
        {
            _knownPackageNames = [];
        }

        try
        {
            var allManifests = await _manifestService.GetAllManifestsAsync().ConfigureAwait(true);
            _knownManifestNames = (string[])[.. allManifests
                .Select(m => m.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception)
        {
            _knownManifestNames = [];
        }

        ManagedInstallsPicker.Suggestions = _knownPackageNames;
        ManagedUninstallsPicker.Suggestions = _knownPackageNames;
        ManagedUpdatesPicker.Suggestions = _knownPackageNames;
        OptionalInstallsPicker.Suggestions = _knownPackageNames;
        DefaultInstallsPicker.Suggestions = _knownPackageNames;
        IncludedPicker.Suggestions = _knownManifestNames;

        Populate(manifest);
        IsDirty = _sessionState.IsManifestDirty(manifest);
        StatusBar.IsOpen = false;
        await RefreshDiskChangedAsync(manifest).ConfigureAwait(true);
    }

    private async Task RefreshDiskChangedAsync(Manifest manifest)
    {
        DiskChangedIndicator.Visibility = Visibility.Collapsed;
        if (string.IsNullOrEmpty(manifest.FilePath)) return;
        var repo = _repositoryService.CurrentRepository;
        if (repo is null) return;
        try
        {
            var info = await _gitService.DiscoverAsync(repo.RootPath).ConfigureAwait(true);
            if (info is null) return;
            var modified = await _gitService.IsFileModifiedAsync(info, manifest.FilePath).ConfigureAwait(true);
            DiskChangedIndicator.Visibility = modified ? Visibility.Visible : Visibility.Collapsed;
        }
        catch
        {
            DiskChangedIndicator.Visibility = Visibility.Collapsed;
        }
    }

    private void Populate(Manifest manifest)
    {
        _suppressDirty = true;
        try
        {
            DisplayNameText.Text = string.IsNullOrWhiteSpace(manifest.DisplayName)
                ? manifest.Name ?? string.Empty
                : manifest.DisplayName!;
            NameText.Text = manifest.Name ?? string.Empty;
            FilePathText.Text = ToRepoRelativePath(manifest.FilePath);
            TimestampsText.Text = TimestampFormatter.FormatCreatedModified(manifest.Created, manifest.LastModified);

            DisplayNameField.Text = manifest.DisplayName ?? string.Empty;
            BuildCatalogChecklist(manifest.Catalogs);
            NotesField.Text = manifest.Notes ?? string.Empty;

            // One unified context list for all pickers — every conditional defined in the
            // manifest is a valid target for any field, even if its current bucket is null.
            // Picking a non-top-level option moves the chip into that conditional's bucket
            // for the picker's field on save. If the manifest has no conditional_items, the
            // list has only "(top level)" and ContextualChipList hides the dropdown.
            var contexts = BuildContexts(manifest.ConditionalItems);
            ManagedInstallsPicker.SetContexts(contexts);
            ManagedUninstallsPicker.SetContexts(contexts);
            ManagedUpdatesPicker.SetContexts(contexts);
            OptionalInstallsPicker.SetContexts(contexts);
            IncludedPicker.SetContexts(contexts);

            var hasConditionals = contexts.Count > 1;
            ManagedConditionalHeader.Visibility = hasConditionals ? Visibility.Visible : Visibility.Collapsed;
            IncludedHeaderRow.Visibility = hasConditionals ? Visibility.Visible : Visibility.Collapsed;

            ManagedInstallsPicker.SetItems(CollectChipEntries(manifest.ConditionalItems, manifest.ManagedInstalls, c => c.ManagedInstalls));
            ManagedUninstallsPicker.SetItems(CollectChipEntries(manifest.ConditionalItems, manifest.ManagedUninstalls, c => c.ManagedUninstalls));
            ManagedUpdatesPicker.SetItems(CollectChipEntries(manifest.ConditionalItems, manifest.ManagedUpdates, c => c.ManagedUpdates));
            OptionalInstallsPicker.SetItems(CollectChipEntries(manifest.ConditionalItems, manifest.OptionalInstalls, c => c.OptionalInstalls));
            IncludedPicker.SetItems(CollectChipEntries(manifest.ConditionalItems, manifest.IncludedManifests, c => c.IncludedManifests));
            DefaultInstallsPicker.SetItems(manifest.DefaultInstalls);

            RenderConditionsList(manifest);
        }
        finally
        {
            _suppressDirty = false;
        }
    }

    private void BuildCatalogChecklist(IReadOnlyCollection<string>? selected)
    {
        CatalogsContainer.Children.Clear();
        // YAML files commonly emit `catalogs:` with no value, which YamlDotNet binds to
        // null even though the property's default is []. Treat null as "no catalogs
        // selected" so we don't NRE and abort the rest of Populate.
        selected ??= [];

        var union = new HashSet<string>(_knownCatalogs, StringComparer.OrdinalIgnoreCase);
        foreach (var c in selected)
        {
            if (!string.IsNullOrWhiteSpace(c) && !string.Equals(c, "All", StringComparison.OrdinalIgnoreCase))
            {
                union.Add(c);
            }
        }

        var selectedSet = new HashSet<string>(selected, StringComparer.OrdinalIgnoreCase);
        foreach (var name in CimianStudio.Models.CatalogOrdering.Sort(union))
        {
            var box = new CheckBox
            {
                Content = name,
                IsChecked = selectedSet.Contains(name),
                Tag = name,
                MinWidth = 120,
            };
            box.Click += OnFieldChanged;
            CatalogsContainer.Children.Add(box);
        }
    }

    private List<string> ReadCatalogs()
    {
        var result = new List<string>();
        foreach (var child in CatalogsContainer.Children)
        {
            if (child is CheckBox box && box.IsChecked == true && box.Tag is string name)
            {
                result.Add(name);
            }
        }
        return result;
    }

    private void OnFieldChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressDirty)
        {
            return;
        }
        IsDirty = true;
        if (_manifest is not null) _sessionState.MarkManifestDirty(_manifest);
    }

    private async void OnAddConditionalClicked(object sender, RoutedEventArgs e)
    {
        await EditConditionAsync(null).ConfigureAwait(true);
    }

    /// <summary>
    /// Pops the predicate editor for either a new condition (<paramref name="target"/> = null)
    /// or an existing one. On confirmation, the condition expression is written back to
    /// the model and the editor is fully repopulated (so chip context dropdowns refresh).
    /// </summary>
    private async Task EditConditionAsync(ConditionalItem? target)
    {
        if (_manifest is null) return;

        var dialog = new PredicateEditorDialog(target?.Condition)
        {
            XamlRoot = XamlRoot,
        };
        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary) return;

        var expr = (dialog.Predicate ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(expr)) return;

        ApplyEditsTo(_manifest);
        _manifest.ConditionalItems ??= [];
        if (target is null)
        {
            _manifest.ConditionalItems.Add(new ConditionalItem { Condition = expr });
        }
        else
        {
            target.Condition = expr;
        }
        Populate(_manifest);
        IsDirty = true;
    }

    private void RenderConditionsList(Manifest manifest)
    {
        var items = manifest.ConditionalItems ?? [];
        NoConditionsText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var rows = new List<Grid>(items.Count);
        foreach (var c in items)
        {
            rows.Add(BuildConditionRow(c));
        }
        ConditionsList.ItemsSource = rows;
    }

    private Grid BuildConditionRow(ConditionalItem item)
    {
        // Edit / Delete sit on the LEFT for quick scanning; the expression flows to the
        // right and fills the remaining width. Matches MunkiAdmin's row layout style.
        var grid = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 2, 0, 2) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var editButton = new Button { Content = "Edit" };
        editButton.Click += async (_, _) => await EditConditionAsync(item).ConfigureAwait(true);
        Grid.SetColumn(editButton, 0);
        grid.Children.Add(editButton);

        var deleteButton = new Button
        {
            Content = new FontIcon { Glyph = "", FontSize = 14 },
        };
        ToolTipService.SetToolTip(deleteButton, new TextBlock { Text = "Remove condition" });
        deleteButton.Click += (_, _) => RemoveCondition(item);
        Grid.SetColumn(deleteButton, 1);
        grid.Children.Add(deleteButton);

        var expr = new TextBlock
        {
            Text = string.IsNullOrEmpty(item.Condition) ? "(no expression)" : item.Condition!,
            FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Cascadia Mono, Consolas"),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(8, 0, 0, 0),
        };
        Grid.SetColumn(expr, 2);
        grid.Children.Add(expr);

        return grid;
    }

    private void RemoveCondition(ConditionalItem item)
    {
        if (_manifest is null) return;
        ApplyEditsTo(_manifest);
        _manifest.ConditionalItems?.Remove(item);
        Populate(_manifest);
        IsDirty = true;
    }

    private async void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        if (_manifest is null)
        {
            return;
        }

        ApplyEditsTo(_manifest);

        try
        {
            await _manifestService.SaveManifestAsync(_manifest).ConfigureAwait(true);
            _sessionState.MarkManifestClean(_manifest);
            IsDirty = false;
            ShowStatus(InfoBarSeverity.Success, "Saved", $"Wrote {_manifest.FilePath}");
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, "Save failed", ex.Message);
        }
    }

    private void OnRevertClicked(object sender, RoutedEventArgs e)
    {
        if (_manifest is null)
        {
            return;
        }
        Populate(_manifest);
        _sessionState.MarkManifestClean(_manifest);
        IsDirty = false;
        StatusBar.IsOpen = false;
    }

    private async void OnDeleteClicked(object sender, RoutedEventArgs e)
    {
        if (_manifest is null)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "Delete this manifest?",
            Content = $"This permanently deletes:\n\n{_manifest.FilePath}",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            await _manifestService.DeleteManifestAsync(_manifest).ConfigureAwait(true);
            _sessionState.MarkManifestClean(_manifest);
            _manifest = null;
            EditorRoot.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Visible;
            ShowStatus(InfoBarSeverity.Success, "Deleted", "Manifest removed.");
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, "Delete failed", ex.Message);
        }
    }

    private void ApplyEditsTo(Manifest manifest)
    {
        manifest.DisplayName = NullIfBlank(DisplayNameField.Text);
        manifest.Catalogs = ReadCatalogs();
        manifest.Notes = NullIfBlank(NotesField.Text);
        manifest.DefaultInstalls = NullIfEmpty(DefaultInstallsPicker.GetItems());

        // For each managed list, walk the chip entries and write them either to the
        // top-level manifest or to the conditional item identified by ContextId. Lists
        // are cleared first so deletions stick.
        ClearAllManagedLists(manifest);
        DistributeChipEntries(manifest, ManagedInstallsPicker.GetItems(),
            top => manifest.ManagedInstalls = AppendOrCreate(manifest.ManagedInstalls, top),
            (cond, name) => cond.ManagedInstalls = AppendOrCreate(cond.ManagedInstalls, name));
        DistributeChipEntries(manifest, ManagedUninstallsPicker.GetItems(),
            top => manifest.ManagedUninstalls = AppendOrCreate(manifest.ManagedUninstalls, top),
            (cond, name) => cond.ManagedUninstalls = AppendOrCreate(cond.ManagedUninstalls, name));
        DistributeChipEntries(manifest, ManagedUpdatesPicker.GetItems(),
            top => manifest.ManagedUpdates = AppendOrCreate(manifest.ManagedUpdates, top),
            (cond, name) => cond.ManagedUpdates = AppendOrCreate(cond.ManagedUpdates, name));
        DistributeChipEntries(manifest, OptionalInstallsPicker.GetItems(),
            top => manifest.OptionalInstalls = AppendOrCreate(manifest.OptionalInstalls, top),
            (cond, name) => cond.OptionalInstalls = AppendOrCreate(cond.OptionalInstalls, name));
        DistributeChipEntries(manifest, IncludedPicker.GetItems(),
            top => manifest.IncludedManifests = AppendOrCreate(manifest.IncludedManifests, top),
            (cond, name) => cond.IncludedManifests = AppendOrCreate(cond.IncludedManifests, name));
    }

    private void ShowStatus(InfoBarSeverity severity, string title, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }

    private static List<string>? NullIfEmpty(List<string> list) =>
        list.Count == 0 ? null : list;

    private static string? NullIfBlank(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string ToRepoRelativePath(string? fullPath)
    {
        if (string.IsNullOrEmpty(fullPath)) return string.Empty;
        var repo = App.Resolve<IRepositoryService>().CurrentRepository;
        if (repo is null || string.IsNullOrEmpty(repo.RootPath)) return fullPath;
        if (!fullPath.StartsWith(repo.RootPath, StringComparison.OrdinalIgnoreCase)) return fullPath;
        var rel = Path.GetRelativePath(repo.RootPath, fullPath);
        return rel.Replace(Path.DirectorySeparatorChar, '/');
    }

    private const string TopLevelContextId = "";

    /// <summary>
    /// Builds the unified context list for every picker on this manifest: top-level plus
    /// every conditional_items entry (recursively, indented for nesting). All pickers share
    /// the same list so the user can move any chip into any conditional, even when the
    /// conditional's current bucket for that field is null.
    /// </summary>
    private static List<ContextOption> BuildContexts(List<ConditionalItem>? conditionals)
    {
        // Top-level uses an empty label so the closed ComboBox renders nothing — most
        // chips live at top-level and we don't want every row repeating "(top level)".
        // In the popup, that empty row is still the first/selectable option that means
        // "remove from any conditional".
        var list = new List<ContextOption>
        {
            new(TopLevelContextId, string.Empty, 0),
        };
        if (conditionals is null) return list;

        void Walk(List<ConditionalItem> items, string parentPath, int indent)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var path = parentPath.Length == 0
                    ? i.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : $"{parentPath}.{i.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

                var label = ConditionalLabel(item);
                list.Add(new ContextOption(path, new string(' ', indent * 4) + label, indent));

                if (item.NestedConditionalItems is { Count: > 0 } nested)
                {
                    Walk(nested, path, indent + 1);
                }
            }
        }

        Walk(conditionals, string.Empty, 1);
        return list;
    }

    private static string ConditionalLabel(ConditionalItem item)
    {
        if (!string.IsNullOrEmpty(item.Condition)) return item.Condition!;
        return $"{item.Fact ?? "?"} {item.Operator ?? "=="} {item.Value}";
    }

    private static IEnumerable<ChipEntry> CollectChipEntries(
        List<ConditionalItem>? conditionals,
        List<string>? topLevel,
        Func<ConditionalItem, List<string>?> selector)
    {
        if (topLevel is { Count: > 0 })
        {
            foreach (var name in topLevel)
            {
                yield return new ChipEntry { Name = name, ContextId = TopLevelContextId };
            }
        }
        if (conditionals is null) yield break;

        IEnumerable<ChipEntry> Walk(List<ConditionalItem> items, string parentPath)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var path = parentPath.Length == 0
                    ? i.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : $"{parentPath}.{i.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                var bucket = selector(items[i]);
                if (bucket is { Count: > 0 })
                {
                    foreach (var name in bucket)
                    {
                        yield return new ChipEntry { Name = name, ContextId = path };
                    }
                }
                if (items[i].NestedConditionalItems is { Count: > 0 } nested)
                {
                    foreach (var entry in Walk(nested, path))
                    {
                        yield return entry;
                    }
                }
            }
        }

        foreach (var entry in Walk(conditionals, string.Empty))
        {
            yield return entry;
        }
    }

    private static void DistributeChipEntries(
        Manifest manifest,
        IEnumerable<ChipEntry> entries,
        Action<string> writeTopLevel,
        Action<ConditionalItem, string> writeConditional)
    {
        foreach (var entry in entries)
        {
            if (string.IsNullOrEmpty(entry.ContextId))
            {
                writeTopLevel(entry.Name);
                continue;
            }
            var target = ResolveConditional(manifest.ConditionalItems, entry.ContextId);
            if (target is null)
            {
                // Path no longer exists (e.g. someone deleted a conditional in another tool);
                // fall back to top-level so we don't lose the item.
                writeTopLevel(entry.Name);
            }
            else
            {
                writeConditional(target, entry.Name);
            }
        }
    }

    private static ConditionalItem? ResolveConditional(List<ConditionalItem>? root, string path)
    {
        if (root is null || string.IsNullOrEmpty(path)) return null;
        var parts = path.Split('.');
        List<ConditionalItem>? current = root;
        ConditionalItem? node = null;
        foreach (var part in parts)
        {
            if (current is null) return null;
            if (!int.TryParse(part, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var idx)) return null;
            if (idx < 0 || idx >= current.Count) return null;
            node = current[idx];
            current = node.NestedConditionalItems;
        }
        return node;
    }

    private static void ClearAllManagedLists(Manifest manifest)
    {
        manifest.ManagedInstalls = null;
        manifest.ManagedUninstalls = null;
        manifest.ManagedUpdates = null;
        manifest.OptionalInstalls = null;
        manifest.IncludedManifests = null;

        if (manifest.ConditionalItems is null) return;
        WalkClear(manifest.ConditionalItems);

        static void WalkClear(List<ConditionalItem> items)
        {
            foreach (var c in items)
            {
                c.ManagedInstalls = null;
                c.ManagedUninstalls = null;
                c.ManagedUpdates = null;
                c.OptionalInstalls = null;
                c.IncludedManifests = null;
                if (c.NestedConditionalItems is { Count: > 0 } nested)
                {
                    WalkClear(nested);
                }
            }
        }
    }

    private static List<string> AppendOrCreate(List<string>? existing, string value)
    {
        var list = existing ?? [];
        list.Add(value);
        return list;
    }
}
