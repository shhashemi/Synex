using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Accounts;
using Synex.Core.Detection;

namespace Synex.Client.ViewModels;

/// <summary>One game row in the picker.</summary>
public sealed record GameItem(GameScanResult Scan, string Name, string Status)
{
    // Screen readers announce list rows through ToString.
    public override string ToString() => $"{Name} {Status}";
}

/// <summary>One account row in the picker. The identity is personal data: never log it.</summary>
public sealed record AccountItem(GameAccount Account, AccountIdentity Identity, string Status, bool HasSettings)
{
    public string Id => Identity.AccountId;

    // Screen readers announce list rows through ToString; keeps paths out of it.
    public override string ToString() => $"{Identity.Title} {Identity.Subtitle} {Status}";
}

/// <summary>Start page: pick a game, then one of its accounts.</summary>
public sealed class HomePageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly BuiltInDefinitions _definitions;
    private readonly GameScanner _scanner;
    private readonly SteamAccountNames _steamNames;
    private readonly AccountNicknames _nicknames;
    private readonly IProfileNameDialog _nameDialog;
    private IReadOnlyDictionary<string, string> _names = new Dictionary<string, string>();
    private readonly SelectionContext _selection;
    private readonly ILogger<HomePageViewModel> _logger;
    private GameItem? _selectedGame;
    private AccountItem? _selectedAccount;
    private string _message = string.Empty;
    private bool _scanned;
    private readonly IUserSettingsStore _store;
    private bool _showWelcome;

    public HomePageViewModel(
        ILocalizationService localization,
        BuiltInDefinitions definitions,
        GameScanner scanner,
        SteamAccountNames steamNames,
        AccountNicknames nicknames,
        IProfileNameDialog nameDialog,
        SelectionContext selection,
        ILogger<HomePageViewModel> logger,
        PathOverrides overrides,
        IUserSettingsStore store)
    {
        // Other folders mean other accounts: drop the choice and scan again.
        overrides.Changed += (_, _) =>
        {
            SelectedAccount = null;
            selection.Current = null;
            _scanned = false;
        };
        _localization = localization;
        _definitions = definitions;
        _scanner = scanner;
        _steamNames = steamNames;
        _nicknames = nicknames;
        _nameDialog = nameDialog;
        NicknameCommand = new RelayCommand<AccountItem>(EditNickname);
        _selection = selection;
        _logger = logger;
        _store = store;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        DismissWelcomeCommand = new AsyncRelayCommand(DismissWelcomeAsync);
        _ = LoadWelcomeAsync();
    }

    public override string Title => _localization.GetString("Nav.Home");

    public string GamesHeader => _localization.GetString("Picker.Games");

    public string AccountsHeader => _localization.GetString("Picker.Accounts");

    public string RefreshText => _localization.GetString("Picker.Refresh");

    public IAsyncRelayCommand RefreshCommand { get; }

    public string NicknameText => _localization.GetString("Picker.Nickname");

    public IRelayCommand<AccountItem> NicknameCommand { get; }

    public string WelcomeTitle => _localization.GetString("Welcome.Title");

    public string WelcomeSteps => _localization.GetString("Welcome.Steps");

    public string DismissWelcomeText => _localization.GetString("Welcome.Dismiss");

    public IAsyncRelayCommand DismissWelcomeCommand { get; }

    /// <summary>The first-run guide; stays visible until the user closes it.</summary>
    public bool ShowWelcome
    {
        get => _showWelcome;
        private set => SetProperty(ref _showWelcome, value);
    }

    public ObservableCollection<GameItem> Games { get; } = [];

    public ObservableCollection<AccountItem> Accounts { get; } = [];

    /// <summary>Loading, empty, error or selection text below the lists.</summary>
    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public GameItem? SelectedGame
    {
        get => _selectedGame;
        set
        {
            if (SetProperty(ref _selectedGame, value))
            {
                ShowAccounts();
            }
        }
    }

    public AccountItem? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (!SetProperty(ref _selectedAccount, value))
            {
                return;
            }

            _selection.Current = null;

            // An account without settings files cannot be worked on.
            if (value is { HasSettings: true })
            {
                UseAccount(value);
            }
            else if (value is not null)
            {
                Message = _localization.GetString("Picker.NoSettings");
            }
        }
    }

    public override void OnNavigatedTo()
    {
        if (!_scanned)
        {
            RefreshCommand.Execute(null);
        }
    }

    // The user's nickname wins over the name Steam knows.
    private AccountIdentity Identify(GameAccount account)
    {
        var identity = AccountIdentity.From(account.Kind, account.AccountId, _names);
        var nickname = _nicknames.Get(account.Kind, account.AccountId);
        return nickname is null ? identity : identity with { DisplayName = nickname };
    }

    private void EditNickname(AccountItem? item)
    {
        if (item is null)
        {
            return;
        }

        var current = _nicknames.Get(item.Account.Kind, item.Account.AccountId) ?? string.Empty;
        var nickname = _nameDialog.AskNickname(current);
        if (nickname is null || nickname == current)
        {
            return;
        }

        if (!_nicknames.Set(item.Account.Kind, item.Account.AccountId, nickname))
        {
            Message = _localization.GetString("Picker.NicknameFailed");
            return;
        }

        var index = Accounts.IndexOf(item);
        if (index < 0)
        {
            return;
        }

        var wasSelected = SelectedAccount == item;
        var updated = item with { Identity = Identify(item.Account) };
        Accounts[index] = updated;

        if (wasSelected)
        {
            SelectedAccount = updated;
        }
    }

    private void UseAccount(AccountItem item)
    {
        if (SelectedGame is not { } game)
        {
            return;
        }

        _selection.Current = new GameSelection(game.Scan.Definition, item.Account);
        Message = _localization.GetString("Picker.Selected");
    }

    // The store handles unreadable files itself and returns the defaults.
    private async Task LoadWelcomeAsync() => ShowWelcome = !(await _store.LoadAsync()).WelcomeDismissed;

    private async Task DismissWelcomeAsync()
    {
        ShowWelcome = false;

        try
        {
            var settings = await _store.LoadAsync();
            await _store.SaveAsync(settings with { WelcomeDismissed = true });
        }
        catch (Exception ex)
        {
            // Not worth a message: the guide simply shows again next time.
            _logger.LogWarning("Saving the first-run choice failed: {Error}.", ex.GetType().Name);
        }
    }

    private async Task RefreshAsync()
    {
        var previousGame = SelectedGame?.Scan.Definition.GameId;
        var previousAccount = _selection.Current?.Account.AccountId;
        Message = _localization.GetString("Loading");

        try
        {
            // Registry and disk access stay off the UI thread.
            var (results, names) = await Task.Run(
                () => (_definitions.All.Select(_scanner.Scan).ToList(), _steamNames.Read()));
            _names = names;

            SelectedGame = null;
            Games.Clear();
            foreach (var result in results)
            {
                Games.Add(new GameItem(
                    result,
                    result.Definition.DisplayName,
                    _localization.GetString(result.IsInstalled ? "Picker.Installed" : "Picker.NotInstalled")));
            }

            _scanned = true;
            SelectedGame = Games.FirstOrDefault(g => g.Scan.Definition.GameId == previousGame)
                ?? Games.FirstOrDefault(g => g.Scan.Accounts.Any(a => a.HasSettings))
                ?? Games.FirstOrDefault();

            var again = Accounts.FirstOrDefault(a => a.Id == previousAccount);
            if (again is not null)
            {
                SelectedAccount = again;
            }
        }
        catch (Exception ex)
        {
            // Only the type: messages may contain paths with account ids.
            _logger.LogError("Game scan failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Picker.Failed");
        }
    }

    private void ShowAccounts()
    {
        SelectedAccount = null;
        Accounts.Clear();

        foreach (var item in SelectedGame?.Scan.Accounts ?? [])
        {
            Accounts.Add(new AccountItem(
                item.Account,
                Identify(item.Account),
                _localization.GetString(item.HasSettings ? "Picker.HasSettings" : "Picker.NoSettings"),
                item.HasSettings));
        }

        Message = _localization.GetString(Accounts.Count == 0 ? "Picker.NoAccounts" : "Picker.ChooseAccount");
    }
}
