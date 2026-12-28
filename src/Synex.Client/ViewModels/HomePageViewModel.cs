using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Client.Services;
using Synex.Core.Detection;
using Synex.Core.Online;

namespace Synex.Client.ViewModels;

/// <summary>One game row in the picker.</summary>
public sealed record GameItem(GameScanResult Scan, string Name, string Status)
{
    // Screen readers announce list rows through ToString.
    public override string ToString() => $"{Name} {Status}";
}

/// <summary>One account row in the picker. <paramref name="Id"/> is personal data: never log it.</summary>
public sealed record AccountItem(GameAccount Account, string Id, string Status, bool HasSettings)
{
    // Screen readers announce list rows through ToString; keeps paths out of it.
    public override string ToString() => $"{Id} {Status}";
}

/// <summary>Start page: pick a game, then one of its accounts.</summary>
public sealed class HomePageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly BuiltInDefinitions _definitions;
    private readonly GameScanner _scanner;
    private readonly SelectionContext _selection;
    private readonly ILogger<HomePageViewModel> _logger;
    private GameItem? _selectedGame;
    private AccountItem? _selectedAccount;
    private string _message = string.Empty;
    private bool _scanned;
    private readonly IUserSettingsStore _store;
    private bool _showWelcome;
    private readonly PlanService _plans;
    private readonly AccountSlots _slots;

    public HomePageViewModel(
        ILocalizationService localization,
        BuiltInDefinitions definitions,
        GameScanner scanner,
        SelectionContext selection,
        ILogger<HomePageViewModel> logger,
        PathOverrides overrides,
        IUserSettingsStore store,
        PlanService plans,
        AccountSlots slots)
    {
        _plans = plans;
        _slots = slots;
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

            // Nothing is selected until the plan allows this account.
            _selection.Current = null;

            // An account without settings files cannot be worked on.
            if (value is { HasSettings: true })
            {
                _ = UseAccountAsync(value);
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
        else if (SelectedAccount is { HasSettings: true } account)
        {
            // The plan may have changed since the account was picked.
            _ = UseAccountAsync(account);
        }
    }

    private async Task UseAccountAsync(AccountItem item)
    {
        try
        {
            var plan = await _plans.GetAsync();

            // The choice may have changed while the server answered.
            if (!ReferenceEquals(SelectedAccount, item) || SelectedGame is not { } game)
            {
                return;
            }

            if (plan is not null
                && !_slots.TryUse(game.Scan.Definition.GameId, item.Id, plan.MaxGameAccounts))
            {
                _selection.Current = null;
                Message = string.Format(_localization.GetString("Picker.AccountLimit"), plan.MaxGameAccounts);
                return;
            }

            _selection.Current = new GameSelection(game.Scan.Definition, item.Account);
            Message = _localization.GetString("Picker.Selected");
        }
        catch (Exception ex)
        {
            // Only the type: messages may contain paths with account ids.
            _logger.LogError("Selecting an account failed: {Error}.", ex.GetType().Name);
            Message = _localization.GetString("Picker.Failed");
        }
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
            var results = await Task.Run(() => _definitions.All.Select(_scanner.Scan).ToList());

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
                item.Account.AccountId,
                _localization.GetString(item.HasSettings ? "Picker.HasSettings" : "Picker.NoSettings"),
                item.HasSettings));
        }

        Message = _localization.GetString(Accounts.Count == 0 ? "Picker.NoAccounts" : "Picker.ChooseAccount");
    }
}
