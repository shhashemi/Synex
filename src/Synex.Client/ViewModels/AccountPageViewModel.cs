using CommunityToolkit.Mvvm.Input;
using Synex.Client.Localization;
using Synex.Client.Navigation;
using Synex.Core.Online;

namespace Synex.Client.ViewModels;

/// <summary>Sign-in with an emailed code, and sign-out. Everything offline works without it.</summary>
public sealed class AccountPageViewModel : PageViewModel
{
    private readonly ILocalizationService _localization;
    private readonly SynexApiClient _api;
    private string _email = string.Empty;
    private string _code = string.Empty;
    private string _message = string.Empty;
    private bool _isSignedIn;
    private bool _codeSent;
    private bool _isBusy;

    public AccountPageViewModel(ILocalizationService localization, SynexApiClient api)
    {
        _localization = localization;
        _api = api;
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

    /// <summary>Disables the whole form, so two requests never overlap.</summary>
    public bool IsIdle => !_isBusy;

    public override void OnNavigatedTo() => _ = RefreshAsync();

    // The session may have expired since the page was last shown.
    private async Task RefreshAsync()
    {
        IsSignedIn = await _api.IsSignedInAsync();
        Message = string.Empty;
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
        _ => "Account.ServerError",
    });

    private void OnStepChanged()
    {
        OnPropertyChanged(nameof(ShowEmailStep));
        OnPropertyChanged(nameof(ShowCodeStep));
    }
}
