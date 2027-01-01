using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Synex.Client.Localization;
using Synex.Core.Online;
using Synex.Shared.Ads;

namespace Synex.Client.ViewModels;

/// <summary>The ad slot in Synex's own side bar: rotates ads, counts views and opens clicks in the browser.</summary>
public sealed class AdSlotViewModel : ObservableObject
{
    private static readonly TimeSpan Rotation = TimeSpan.FromMinutes(1);
    private const int RotationsPerRefresh = 30;

    private readonly AdFeed _feed;
    private readonly ILogger<AdSlotViewModel> _logger;
    private readonly DispatcherTimer _timer = new() { Interval = Rotation };
    private IReadOnlyList<AdResponse> _ads = [];
    private AdResponse? _current;
    private ImageSource? _image;
    private Guid? _counted;
    private int _index;
    private int _ticks;
    private int _version;

    public AdSlotViewModel(ILocalizationService localization, AdFeed feed, SynexApiClient api, ILogger<AdSlotViewModel> logger)
    {
        _feed = feed;
        _logger = logger;
        Label = localization.GetString("Ad.Label");
        ClickCommand = new RelayCommand(Click);
        _timer.Tick += (_, _) => Tick();

        // Signing in or out may change whether ads are shown at all.
        api.SessionChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() => _ = RefreshAsync());
    }

    public string Label { get; }

    public IRelayCommand ClickCommand { get; }

    public bool IsVisible => _current is not null;

    public string Title => _current?.Title ?? string.Empty;

    /// <summary>Null while loading or if the image is unavailable; the title is shown then.</summary>
    public ImageSource? Image
    {
        get => _image;
        private set => SetProperty(ref _image, value);
    }

    public void Start()
    {
        _timer.Start();
        _ = RefreshAsync();
    }

    private void Tick()
    {
        // Nothing to show while minimized: no rotation, decoding or refresh.
        if (Application.Current.MainWindow is { WindowState: WindowState.Minimized })
        {
            return;
        }

        if (++_ticks >= RotationsPerRefresh)
        {
            _ = RefreshAsync();
        }
        else if (_ads.Count > 0)
        {
            _ = ShowAsync((_index + 1) % _ads.Count);
        }
    }

    private async Task RefreshAsync()
    {
        _ticks = 0;
        var version = ++_version;
        try
        {
            var ads = await _feed.LoadAsync();
            if (version == _version)
            {
                _ads = ads;
                await ShowAsync(0);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private async Task ShowAsync(int index)
    {
        try
        {
            var ad = index < _ads.Count ? _ads[index] : null;
            var bytes = ad is null ? null : await _feed.GetImageAsync(ad);

            // A refresh may have replaced the list while the image was loading.
            if (ad is not null && !_ads.Contains(ad))
            {
                return;
            }

            _index = index;
            _current = ad;
            Image = Decode(bytes);
            OnPropertyChanged(nameof(IsVisible));
            OnPropertyChanged(nameof(Title));

            // Counted once per appearance, and not while the window is minimized.
            if (ad is not null && ad.Id != _counted
                && Application.Current.MainWindow is { WindowState: not WindowState.Minimized })
            {
                _counted = ad.Id;
                await _feed.TrackImpressionAsync(ad.Id);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static ImageSource? Decode(byte[]? bytes)
    {
        if (bytes is null)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 400;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or IOException
            or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private void Click()
    {
        if (_current is not { } ad || !AdFeed.IsSafeUrl(ad.TargetUrl))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(new Uri(ad.TargetUrl).AbsoluteUri) { UseShellExecute = true });
            _ = _feed.TrackClickAsync(ad.Id);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    // Only the type: messages may contain local paths.
    private void Fail(Exception ex) => _logger.LogWarning("Ad slot failed: {Error}.", ex.GetType().Name);
}
