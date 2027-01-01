using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Accounts;
using Synex.Core.Profiles;
using Synex.Shared;

namespace Synex.Client.ViewModels;

/// <summary>Chooses which of a profile's settings to apply to the selected account.</summary>
public sealed class ApplyPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly ApplySession _session;
    private readonly SelectionContext _selection;
    private readonly BuiltInDefinitions _definitions;
    private readonly ILogger<ApplyPageViewModel> _logger;
    private string _heading = string.Empty;
    private string _target = string.Empty;
    private string _message = string.Empty;
    private string? _gameId;
    private string? _targetId;
    private readonly SteamAccountNames _steamNames;
    private readonly AccountNicknames _nicknames;

    public ApplyPageViewModel(
        ILocalizationService localization,
        ApplySession session,
        SelectionContext selection,
        BuiltInDefinitions definitions,
        INavigationService navigation,
        ILogger<ApplyPageViewModel> logger,
        SteamAccountNames steamNames,
        AccountNicknames nicknames)
    {
        _localization = localization;
        _session = session;
        _selection = selection;
        _definitions = definitions;
        _logger = logger;
        _steamNames = steamNames;
        _nicknames = nicknames;
        Tree = new SelectionTreeViewModel(localization);
        Tree.SelectionChanged += (_, _) => OnSelectionChanged();
        BackCommand = new RelayCommand(navigation.NavigateTo<ProfileLibraryPageViewModel>);
        PreviewCommand = new RelayCommand(
            navigation.NavigateTo<DiffPageViewModel>,
            () => _session.Selection.Count > 0);
    }

    public override string Title => _localization.GetString("Apply.Title");

    public string BackText => _localization.GetString("Apply.Back");

    public IRelayCommand BackCommand { get; }

    public string PreviewText => _localization.GetString("Apply.Preview");

    public IRelayCommand PreviewCommand { get; }

    public SelectionTreeViewModel Tree { get; }

    public string Heading
    {
        get => _heading;
        private set => SetProperty(ref _heading, value);
    }

    /// <summary>Which account would receive the settings.</summary>
    public string Target
    {
        get => _target;
        private set => SetProperty(ref _target, value);
    }

    /// <summary>Id of the target account if <see cref="Target"/> shows its name, else null.</summary>
    public string? TargetId
    {
        get => _targetId;
        private set => SetProperty(ref _targetId, value);
    }

    /// <summary>Game of the target account, for its icon.</summary>
    public string? GameId
    {
        get => _gameId;
        private set => SetProperty(ref _gameId, value);
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public override void OnNavigatedTo()
    {
        var profile = _session.Profile;
        Heading = profile?.Name ?? string.Empty;
        Target = string.Empty;
        TargetId = null;

        try
        {
            var definition = _definitions.All.FirstOrDefault(d => d.GameId == profile?.GameId);
            if (profile is null || definition is null)
            {
                Clear("Apply.Failed");
                return;
            }

            var current = _selection.Current;
            if (current is null || current.Definition.GameId != definition.GameId)
            {
                Clear("Apply.NeedAccount");
                return;
            }

            GameId = definition.GameId;

            var account = _nicknames.Identify(
                current.Account.Kind, current.Account.AccountId, _steamNames.Read());
            TargetId = account.Subtitle;

            // U+200E keeps the Latin account id in order inside the RTL text.
            Target = string.Format(
                _localization.GetString("Apply.Target"),
                GameName.InText(definition.DisplayName),
                "\u200E" + account.Title);

            // Coming back from the preview keeps the ticks; a new session has no entries yet.
            var keepTicks = _session.Entries.Count > 0;
            _session.Entries = ProfileEntries.Read(definition, profile, _definitions.GetCatalog(definition.GameId));
            Tree.Load(_session.Entries, keepTicks ? _session.Selection : ProfileEntries.DefaultSelection(_session.Entries));
        }
        catch (Exception ex)
        {
            _logger.LogError("Reading a profile failed: {Error}.", ex.GetType().Name);
            Clear("Apply.Failed");
        }
    }

    private void Clear(string messageKey)
    {
        _session.Entries = [];
        Tree.Load([], _session.Selection);
        Message = _localization.GetString(messageKey);
    }

    private void OnSelectionChanged()
    {
        _session.Selection = Tree.Selection;
        PreviewCommand.NotifyCanExecuteChanged();
        Message = string.Format(
            _localization.GetString("Apply.Count"), _session.Selection.Count, _session.Entries.Count);
    }
}
