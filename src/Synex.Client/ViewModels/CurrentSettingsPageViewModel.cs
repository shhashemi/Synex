using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Formatting;
using Synex.Core.Profiles;
using Synex.Core.Settings;
using Synex.Core.Settings.Apply;
using Synex.Core.Settings.Catalog;
using Synex.Core.Settings.Viewing;
using Synex.Core.Updates;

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

/// <summary>Shows the selected account's current settings and saves them as a profile.</summary>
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
    private string? _gameId;
    private readonly ProfileRepository _profiles;
    private readonly IFileSystem _fileSystem;
    private readonly IProfileNameDialog _nameDialog;
    private readonly ActivityTracker _activity;
    private readonly IJalaliDateService _dates;
    private GameSelection? _shown;
    private string _status = string.Empty;
    private int _loadVersion;

    public CurrentSettingsPageViewModel(
        ILocalizationService localization,
        BuiltInDefinitions definitions,
        SelectionContext selection,
        ILogger<CurrentSettingsPageViewModel> logger,
        ProfileRepository profiles,
        IFileSystem fileSystem,
        IProfileNameDialog nameDialog,
        IJalaliDateService dates,
        ActivityTracker activity)
    {
        _activity = activity;
        _profiles = profiles;
        _fileSystem = fileSystem;
        _nameDialog = nameDialog;
        _dates = dates;
        SaveProfileCommand = new AsyncRelayCommand(SaveProfileAsync, () => _shown is not null);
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

    public string SaveProfileText => _localization.GetString("Viewer.SaveProfile");

    /// <summary>Saves the shown account's settings files as a new local profile.</summary>
    public IAsyncRelayCommand SaveProfileCommand { get; }

    /// <summary>Result of the last save.</summary>
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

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

    /// <summary>Id of that game, for its icon.</summary>
    public string? GameId
    {
        get => _gameId;
        private set => SetProperty(ref _gameId, value);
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
        Status = string.Empty;
        SetShown(null);

        if (selection is null)
        {
            Heading = string.Empty;
            GameId = null;
            Show([]);
            Message = _localization.GetString("Viewer.NoSelection");
            return;
        }

        Heading = selection.Definition.DisplayName;
        GameId = selection.Definition.GameId;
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
            SetShown(result.Entries.Count > 0 ? selection : null);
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

    private void SetShown(GameSelection? selection)
    {
        _shown = selection;
        SaveProfileCommand.NotifyCanExecuteChanged();
    }

    private async Task SaveProfileAsync()
    {
        var selection = _shown;
        if (selection is null)
        {
            return;
        }

        // An update must not restart the app before the profile is saved.
        using var work = _activity.Begin();

        Status = string.Empty;
        var now = DateTimeOffset.UtcNow;
        var name = _nameDialog.Ask(
            // U+200F stops the Persian date digits from joining the Latin name.
            $"{selection.Definition.DisplayName}\u200F {_dates.FormatShortDate(now)}");
        if (name is null)
        {
            return;
        }

        try
        {
            var saved = await Task.Run(() =>
            {
                var documents = ProfileSnapshotBuilder.Capture(selection.Definition, selection.Account, _fileSystem);
                if (documents.Count == 0)
                {
                    return false;
                }

                _profiles.Save(GameProfile.Create(
                    Guid.NewGuid().ToString(), selection.Definition.GameId, name, now, documents));
                return true;
            });

            Status = _localization.GetString(saved ? "Save.Done" : "Viewer.Empty");
        }
        catch (Exception ex)
        {
            _logger.LogError("Saving a profile failed: {Error}.", ex.GetType().Name);
            Status = _localization.GetString("Save.Failed");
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
