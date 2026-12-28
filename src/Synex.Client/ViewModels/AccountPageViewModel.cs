using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Core.Formatting;
using Synex.Core.Online;

namespace Synex.Client.ViewModels;

/// <summary>Sign-in with an emailed code or Google, and sign-out. Everything offline works without it.</summary>
public sealed class AccountPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly SynexApiClient _api;
    private readonly GoogleSignInFlow _google;
    private string _email = string.Empty;
    private string _code = string.Empty;
    private string _message = string.Empty;
    private bool _isSignedIn;
    private bool _codeSent;
    private bool _isBusy;
    private bool _isWaitingForBrowser;

    private readonly PlanService _plans;
    private readonly IJalaliDateService _dates;
    private string _planText = string.Empty;
    private bool _showUpgrade;

    public AccountPageViewModel(
        ILocalizationService localization, SynexApiClient api, GoogleSignInFlow google, PlanService plans,
        IJalaliDateService dates)
    {
        _plans = plans;
        _dates = dates;
        UpgradeCommand = new RelayCommand(OpenWebsite);
        _localization = localization;
        _api = api;
        _google = google;
        GoogleCommand = new AsyncRelayCommand(token => RunAsync(() => SignInWithGoogleAsync(token)));
        CancelGoogleCommand = new RelayCommand(GoogleCommand.Cancel);
        SendCodeCommand = new AsyncRelayCommand(() => RunAsync(SendCodeAsync));
        VerifyCommand = new AsyncRelayCommand(() => RunAsync(VerifyAsync));
        SignOutCommand = new AsyncRelayCommand(() => RunAsync(SignOutAsync));
        ChangeEmailCommand = new RelayCommand(() =>
        {
            CodeSent = false;
            Code = string.Empty;
            Message = string.Empty;
        });
    }

    public override string Title => _localization.GetString("Nav.Account");

    public string IntroText => _localization.GetString("Account.Intro");

    public string EmailLabel => _localization.GetString("Account.Email");

    public string CodeLabel => _localization.GetString("Account.Code");

    public string SendCodeText => _localization.GetString("Account.SendCode");

    public string ResendText => _localization.GetString("Account.Resend");

    public string VerifyText => _localization.GetString("Account.Verify");

    public string ChangeEmailText => _localization.GetString("Account.ChangeEmail");

    public string SignedInText => _localization.GetString("Account.SignedIn");

    public string SignOutText => _localization.GetString("Account.SignOut");

    public string GoogleText => _localization.GetString("Account.Google");

    public string CancelText => _localization.GetString("Account.Cancel");

    public IRelayCommand UpgradeCommand { get; }

    public string UpgradeText => _localization.GetString("Plan.Upgrade");

    public string UpgradeHint => _localization.GetString("Plan.UpgradeHint");

    /// <summary>Plan name, usage and limits; empty until the server answers.</summary>
    public string PlanText
    {
        get => _planText;
        private set => SetProperty(ref _planText, value);
    }

    public bool ShowUpgrade
    {
        get => _showUpgrade;
        private set => SetProperty(ref _showUpgrade, value);
    }

    public IAsyncRelayCommand GoogleCommand { get; }

    public IRelayCommand CancelGoogleCommand { get; }

    public IAsyncRelayCommand SendCodeCommand { get; }

    public IAsyncRelayCommand VerifyCommand { get; }

    public IAsyncRelayCommand SignOutCommand { get; }

    public IRelayCommand ChangeEmailCommand { get; }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Code
    {
        get => _code;
        set => SetProperty(ref _code, value);
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsSignedIn
    {
        get => _isSignedIn;
        private set
        {
            SetProperty(ref _isSignedIn, value);
            OnStepChanged();
            _ = LoadPlanAsync();
        }
    }

    public bool CodeSent
    {
        get => _codeSent;
        private set
        {
            SetProperty(ref _codeSent, value);
            OnStepChanged();
        }
    }

    public bool ShowEmailStep => !IsSignedIn && !CodeSent;

    public bool ShowCodeStep => !IsSignedIn && CodeSent;

    /// <summary>Hidden until the Google client is configured.</summary>
    public bool ShowGoogle => _google.IsConfigured && ShowEmailStep;

    public bool IsWaitingForBrowser
    {
        get => _isWaitingForBrowser;
        private set => SetProperty(ref _isWaitingForBrowser, value);
    }

    /// <summary>Disables the whole form, so two requests never overlap.</summary>
    public bool IsIdle => !_isBusy;

    public override void OnNavigatedTo() => _ = RefreshAsync();

    // The session may have expired since the page was last shown.
    private async Task RefreshAsync()
    {
        IsSignedIn = await _api.IsSignedInAsync();
        Message = string.Empty;
    }

    private async Task LoadPlanAsync()
    {
        PlanText = string.Empty;
        ShowUpgrade = false;
        if (!IsSignedIn)
        {
            return;
        }

        try
        {
            var plan = await _plans.GetAsync(refresh: true);
            if (!IsSignedIn)
            {
                return;
            }

            if (plan is null)
            {
                PlanText = _localization.GetString("Plan.Unavailable");
                return;
            }

            PlanText = string.Format(
                _localization.GetString("Plan.Summary"),
                plan.Plan, plan.ProfileCount, plan.MaxProfiles, plan.MaxGameAccounts);
            if (plan.ExpiresAtUtc is { } expires)
            {
                PlanText += "\n" + string.Format(
                    _localization.GetString("Plan.Expires"), _dates.FormatLongDate(expires));
            }

            // Only the free plan shows ads.
            ShowUpgrade = plan.ShowsAds;
        }
        catch (Exception)
        {
            PlanText = _localization.GetString("Plan.Unavailable");
        }
    }

    private void OpenWebsite()
    {
        try
        {
            OpenBrowser(ServerAddress.Resolve(Environment.GetEnvironmentVariable("SYNEX_SERVER_URL")));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Message = _localization.GetString("Plan.OpenFailed");
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        OnPropertyChanged(nameof(IsIdle));
        Message = string.Empty;
        try
        {
            await action();
        }
        finally
        {
            _isBusy = false;
            OnPropertyChanged(nameof(IsIdle));
        }
    }

    private async Task SendCodeAsync()
    {
        if (SignInInput.NormalizeEmail(Email) is not { } address)
        {
            Message = _localization.GetString("Account.BadEmail");
            return;
        }

        var result = await _api.RequestEmailCodeAsync(address);
        if (!result.IsSuccess)
        {
            Message = Describe(result.Error, "Account.BadEmail");
            return;
        }

        Email = address;
        CodeSent = true;
        Message = _localization.GetString("Account.CodeSent");
    }

    private async Task VerifyAsync()
    {
        if (SignInInput.NormalizeCode(Code) is not { } code)
        {
            Message = _localization.GetString("Account.BadCode");
            return;
        }

        var result = await _api.VerifyEmailCodeAsync(Email, code);
        if (!result.IsSuccess)
        {
            Message = Describe(result.Error, "Account.BadCode");
            return;
        }

        Code = string.Empty;
        CodeSent = false;
        IsSignedIn = true;
    }

    private async Task SignInWithGoogleAsync(CancellationToken cancellationToken)
    {
        GoogleSignInResult browser;
        IsWaitingForBrowser = true;
        Message = _localization.GetString("Account.GoogleWaiting");
        try
        {
            browser = await _google.RunAsync(OpenBrowser, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Message = string.Empty;
            return;
        }
        finally
        {
            IsWaitingForBrowser = false;
        }

        if (browser.IdToken is not { } idToken)
        {
            Message = _localization.GetString(
                browser.Error == GoogleSignInError.Offline ? "Account.Offline" : "Account.GoogleFailed");
            return;
        }

        var result = await _api.SignInWithGoogleAsync(idToken, CancellationToken.None);
        if (!result.IsSuccess)
        {
            Message = Describe(result.Error, "Account.GoogleFailed");
            return;
        }

        Message = string.Empty;
        IsSignedIn = true;
    }

    private static void OpenBrowser(Uri address) =>
        Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });

    private async Task SignOutAsync()
    {
        await _api.SignOutAsync();
        Code = string.Empty;
        CodeSent = false;
        IsSignedIn = false;
    }

    private string Describe(ApiError error, string rejectedKey) => _localization.GetString(error switch
    {
        ApiError.Unauthorized or ApiError.InvalidRequest => rejectedKey,
        ApiError.Offline => "Account.Offline",
        ApiError.TooManyRequests => "Account.TooMany",
        ApiError.UpdateRequired => "Update.Required",
        _ => "Account.ServerError",
    });

    private void OnStepChanged()
    {
        OnPropertyChanged(nameof(ShowEmailStep));
        OnPropertyChanged(nameof(ShowCodeStep));
        OnPropertyChanged(nameof(ShowGoogle));
    }
}
