using System.Collections.ObjectModel;
using System.Diagnostics;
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

    /// <summary>Whether there is a web page to look the name up on.</summary>
    public bool CanLookUp => AccountLookupPage.For(Account) is not null;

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
    private readonly SteamProfileNames _profileNames;
    private readonly AccountNicknames _nicknames;
    private readonly IProfileNameDialog _nameDialog;
    private readonly IConfirmDialog _confirm;
    private readonly INavigationService _navigation;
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
        SteamProfileNames profileNames,
        AccountNicknames nicknames,
        IProfileNameDialog nameDialog,
        SelectionContext selection,
        ILogger<HomePageViewModel> logger,
        IConfirmDialog confirm,
        PathOverrides overrides,
        IUserSettingsStore store,
        INavigationService navigation)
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
        _profileNames = profileNames;
        _nicknames = nicknames;
        _nameDialog = nameDialog;
        NicknameCommand = new RelayCommand<AccountItem>(EditNickname);
        _selection = selection;
        _logger = logger;
        _confirm = confirm;
        _navigation = navigation;
        OpenAccountCommand = new RelayCommand<AccountItem>(OpenAccount);
        LookUpCommand = new AsyncRelayCommand<AccountItem>(LookUpAsync);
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

    /// <summary>A click or Enter on an account row: opens its game settings.</summary>
    public IRelayCommand<AccountItem> OpenAccountCommand { get; }

    public string NicknameText => _localization.GetString("Picker.Nickname");

    public IRelayCommand<AccountItem> NicknameCommand { get; }

    public string LookUpText => _localization.GetString("Picker.LookUp");

    public IAsyncRelayCommand<AccountItem> LookUpCommand { get; }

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

    // Separate from the selection setter: the selection also changes on a rescan,
    // a nickname edit or a name lookup, and those must not leave this page.
    private void OpenAccount(AccountItem? item)
    {
        if (item is not { HasSettings: true })
        {
            return;
        }

        SelectedAccount = item;
        if (_selection.Current is null)
        {
            UseAccount(item);
        }

        _navigation.NavigateTo<CurrentSettingsPageViewModel>();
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
        var updated = item with
        {
            Identity = _nicknames.Identify(item.Account.Kind, item.Account.AccountId, _names),
        };
        Accounts[index] = updated;

        if (wasSelected)
        {
            SelectedAccount = updated;
        }
    }

    // Opening the page sends the id to that site, so the user agrees first (once).
    private async Task LookUpAsync(AccountItem? item)
    {
        if (item is null || AccountLookupPage.For(item.Account) is not { } page)
        {
            return;
        }

        try
        {
            var settings = await _store.LoadAsync();
            if (!settings.AccountLookupAllowed)
            {
                if (!_confirm.Confirm(LookUpText, _localization.GetString("Picker.LookUpConsent")))
                {
                    return;
                }

                await _store.SaveAsync(settings with { AccountLookupAllowed = true });
            }

            Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true });
            Message = _localization.GetString("Picker.LookUpOpened");
        }
        catch (Exception ex)
        {
            // Only the type: the message could contain the address with the id.
            _logger.LogWarning("Opening the lookup page failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Picker.LookUpFailed");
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
                _nicknames.Identify(item.Account.Kind, item.Account.AccountId, _names),
                _localization.GetString(item.HasSettings ? "Picker.HasSettings" : "Picker.NoSettings"),
                item.HasSettings));
        }

        Message = _localization.GetString(Accounts.Count == 0 ? "Picker.NoAccounts" : "Picker.ChooseAccount");
        _ = FillOnlineNamesAsync(SelectedGame);
    }

    // Local names are already shown; this only fills in the gaps (Steam accounts
    // that never signed in on this PC) with an online lookup, one at a time, and
    // only updates a row if the user is still looking at the same game.
    private async Task FillOnlineNamesAsync(GameItem? game)
    {
        if (game is null)
        {
            return;
        }

        var gameId = game.Scan.Definition.GameId;
        foreach (var item in game.Scan.Accounts)
        {
            if (AccountIdentity.From(item.Account).SecondaryId is not { } steamId64 || _names.ContainsKey(steamId64))
            {
                continue;
            }

            string? name;
            try
            {
                // GetAsync blocks briefly on disk/network, so it never starts on the UI thread.
                name = await Task.Run(() => _profileNames.GetAsync(steamId64));
            }
            catch (Exception ex)
            {
                // Only the type: the message could carry the id.
                _logger.LogWarning("Online name lookup failed: {Error}.", ex.GetType().Name);
                continue;
            }

            if (name is null || SelectedGame?.Scan.Definition.GameId != gameId)
            {
                // Consent withdrawn, unknown account, offline, or the user moved on.
                continue;
            }

            _names = new Dictionary<string, string>(_names) { [steamId64] = name };

            var index = Accounts.ToList().FindIndex(a =>
                a.Account.Kind == item.Account.Kind && a.Account.AccountId == item.Account.AccountId);
            if (index < 0)
            {
                continue;
            }

            var wasSelected = SelectedAccount == Accounts[index];
            var updated = Accounts[index] with
            {
                Identity = _nicknames.Identify(item.Account.Kind, item.Account.AccountId, _names),
            };
            Accounts[index] = updated;

            if (wasSelected)
            {
                SelectedAccount = updated;
            }
        }
    }
}
