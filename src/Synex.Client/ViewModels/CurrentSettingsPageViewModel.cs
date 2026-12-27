using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Settings;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Viewing;

namespace Synex.Client.ViewModels;

/// <summary>One category chip; a null category means all settings.</summary>
public sealed record CategoryItem(SettingCategory? Category, string Name)
{
    public override string ToString() => Name;
}

/// <summary>One row of the settings list.</summary>
public sealed record SettingRow(string Name, string Value, string Key, string Note)
{
    public override string ToString() => $"{Name} {Value}";
}

/// <summary>Read-only view of the selected account's current settings.</summary>
public sealed class CurrentSettingsPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly BuiltInDefinitions _definitions;
    private readonly SelectionContext _selection;
    private readonly ILogger<CurrentSettingsPageViewModel> _logger;
    private IReadOnlyList<ClassifiedSettingEntry> _entries = [];
    private IReadOnlyList<CategoryItem> _categories = [];
    private IReadOnlyList<SettingRow> _rows = [];
    private CategoryItem? _selectedCategory;
    private string _query = string.Empty;
    private string _message = string.Empty;
    private string _warning = string.Empty;
    private string _heading = string.Empty;
    private int _loadVersion;

    public CurrentSettingsPageViewModel(
        ILocalizationService localization,
        BuiltInDefinitions definitions,
        SelectionContext selection,
        ILogger<CurrentSettingsPageViewModel> logger)
    {
        _localization = localization;
        _definitions = definitions;
        _selection = selection;
        _logger = logger;
        RefreshCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
    }

    public override string Title => _localization.GetString("Nav.Current");

    public string SearchLabel => _localization.GetString("Viewer.Search");

    public string RefreshText => _localization.GetString("Viewer.Refresh");

    public IAsyncRelayCommand RefreshCommand { get; }

    public IReadOnlyList<CategoryItem> Categories
    {
        get => _categories;
        private set => SetProperty(ref _categories, value);
    }

    public IReadOnlyList<SettingRow> Rows
    {
        get => _rows;
        private set => SetProperty(ref _rows, value);
    }

    public CategoryItem? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                ApplyFilter();
            }
        }
    }

    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>The game whose settings are shown.</summary>
    public string Heading
    {
        get => _heading;
        private set => SetProperty(ref _heading, value);
    }

    /// <summary>Loading, empty or result-count text.</summary>
    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    /// <summary>Set when some files could not be read.</summary>
    public string Warning
    {
        get => _warning;
        private set => SetProperty(ref _warning, value);
    }

    // Files can change outside Synex, so every visit reads them again.
    public override void OnNavigatedTo() => RefreshCommand.Execute(null);

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var selection = _selection.Current;
        Warning = string.Empty;

        if (selection is null)
        {
            Heading = string.Empty;
            Show([]);
            Message = _localization.GetString("Viewer.NoSelection");
            return;
        }

        Heading = selection.Definition.DisplayName;
        Message = _localization.GetString("Loading");

        try
        {
            var result = await Task.Run(() => CurrentSettingsReader.Read(
                selection.Definition,
                selection.Account,
                _definitions.GetCatalog(selection.Definition.GameId)));

            // A newer load has started; its result wins.
            if (version != _loadVersion)
            {
                return;
            }

            foreach (var failure in result.Failures)
            {
                _logger.LogWarning("Could not read {Document}: {Error}.", failure.DocumentKind, failure.Error);
            }

            Show(result.Entries);
            Warning = result.Failures.Count > 0 ? _localization.GetString("Viewer.SomeFailed") : string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError("Loading settings failed: {Error}.", ex.GetType().Name);
            if (version == _loadVersion)
            {
                Show([]);
                Message = _localization.GetString("Viewer.Failed");
            }
        }
    }

    private void Show(IReadOnlyList<ClassifiedSettingEntry> entries)
    {
        var previous = SelectedCategory?.Category;
        _entries = entries;

        var categories = new List<CategoryItem>();
        if (entries.Count > 0)
        {
            categories.Add(Chip(null, entries.Count));
            categories.AddRange(entries
                .GroupBy(e => e.Category)
                .OrderBy(g => g.Key)
                .Select(g => Chip(g.Key, g.Count())));
        }

        Categories = categories;
        _selectedCategory = categories.FirstOrDefault(c => c.Category == previous) ?? categories.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedCategory));
        ApplyFilter();
    }

    private CategoryItem Chip(SettingCategory? category, int count)
    {
        var name = _localization.GetString($"Category.{category?.ToString() ?? "All"}");
        return new CategoryItem(category, $"{name} ({count})");
    }

    private void ApplyFilter()
    {
        var machineNote = _localization.GetString("Viewer.MachineSpecific");

        // Known settings first, in catalog categories; raw keys follow.
        Rows = SettingsSearch.Filter(_entries, SelectedCategory?.Category, Query)
            .OrderBy(e => !e.IsKnown)
            .ThenBy(e => e.Category)
            .Select(e => new SettingRow(
                e.Label ?? e.Entry.Path.ToString(),
                e.Entry.RawValue,
                e.Entry.Path.ToString(),
                e.IsMachineSpecific ? machineNote : string.Empty))
            .ToList();

        Message = Rows.Count > 0
            ? string.Empty
            : _localization.GetString(_entries.Count == 0 ? "Viewer.Empty" : "Viewer.NoMatch");
    }
}
