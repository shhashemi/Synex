using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Profiles;
using Synex.Core.Settings.Viewing;

namespace Synex.Client.ViewModels;

/// <summary>One row of the change preview.</summary>
public sealed record DiffRow(string Name, string CurrentValue, string NewValue, string Note)
{
    public override string ToString() => $"{Name}: {CurrentValue} → {NewValue} {Note}".TrimEnd();
}

/// <summary>Shows what applying the ticked settings would change; <see cref="Run"/> applies them.</summary>
public sealed class DiffPageViewModel : PageViewModel
{
    private const string NoValue = "—";

    private readonly ILocalizationService _localization;
    private readonly ApplySession _session;
    private readonly SelectionContext _selection;
    private readonly BuiltInDefinitions _definitions;
    private readonly ILogger<DiffPageViewModel> _logger;
    private IReadOnlyList<DiffRow> _rows = [];
    private string _summary = string.Empty;
    private string _warning = string.Empty;

    public DiffPageViewModel(
        ILocalizationService localization,
        ApplySession session,
        SelectionContext selection,
        BuiltInDefinitions definitions,
        INavigationService navigation,
        ILogger<DiffPageViewModel> logger,
        ApplyRunViewModel run)
    {
        Run = run;
        Run.Applied += (_, _) => Refresh();
        _localization = localization;
        _session = session;
        _selection = selection;
        _definitions = definitions;
        _logger = logger;
        BackCommand = new RelayCommand(navigation.NavigateTo<ApplyPageViewModel>);
    }

    public override string Title => _localization.GetString("Diff.Title");

    public string BackText => _localization.GetString("Apply.Back");

    public string NameHeader => _localization.GetString("Diff.Setting");

    public string CurrentHeader => _localization.GetString("Diff.Current");

    public string NewHeader => _localization.GetString("Diff.New");

    public IRelayCommand BackCommand { get; }

    public ApplyRunViewModel Run { get; }

    public IReadOnlyList<DiffRow> Rows
    {
        get => _rows;
        private set => SetProperty(ref _rows, value);
    }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string Warning
    {
        get => _warning;
        private set => SetProperty(ref _warning, value);
    }

    // The game's files can change outside Synex, so every visit reads them again.
    public override void OnNavigatedTo()
    {
        Run.Reset();
        Refresh();
    }

    private void Refresh()
    {
        Run.Offer(null, 0);
        Rows = [];
        Summary = string.Empty;
        Warning = string.Empty;

        var current = _selection.Current;
        if (current is null || current.Definition.GameId != _session.Profile?.GameId)
        {
            Summary = _localization.GetString("Apply.NeedAccount");
            return;
        }

        try
        {
            var settings = CurrentSettingsReader.Read(
                current.Definition,
                current.Account,
                _definitions.GetCatalog(current.Definition.GameId));

            // Comparing against a partly read target would be misleading.
            if (settings.Failures.Count > 0)
            {
                Summary = _localization.GetString("Viewer.SomeFailed");
                return;
            }

            var preview = DiffPreview.Build(_session.Entries, settings.Entries, _session.Selection);
            Show(preview);
            Run.Offer(current, preview.ChangedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError("Building the preview failed: {Error}.", ex.GetType().Name);
            Summary = _localization.GetString("Diff.Failed");
        }
    }

    private void Show(DiffPreview preview)
    {
        var missingNote = _localization.GetString("Diff.Missing");
        var machineNote = _localization.GetString("Viewer.MachineSpecific");

        Rows = preview.Items
            .Select(item => new DiffRow(
                item.Entry.Label ?? item.Entry.Entry.Path.ToString(),
                item.CurrentValue ?? NoValue,
                item.NewValue,
                item.IsMissingInTarget ? missingNote : item.Entry.IsMachineSpecific ? machineNote : string.Empty))
            .ToList();

        Summary = string.Format(
            _localization.GetString("Diff.Summary"),
            preview.ChangedCount,
            preview.UnchangedCount);

        Warning = preview.MissingCount > 0
            ? string.Format(_localization.GetString("Diff.MissingCount"), preview.MissingCount)
            : string.Empty;
    }
}
