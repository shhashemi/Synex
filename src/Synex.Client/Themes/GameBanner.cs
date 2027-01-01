using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Synex.Client.Themes;

/// <summary>
/// Background art of the game named by <see cref="GameId"/>, taken from
/// <c>Assets/Banners/{id}.jpg</c> and cropped to fill. Games without art stay empty.
/// </summary>
public sealed class GameBanner : Border
{
    public static readonly DependencyProperty GameIdProperty = DependencyProperty.Register(
        nameof(GameId),
        typeof(string),
        typeof(GameBanner),
        new PropertyMetadata(null, (element, _) => ((GameBanner)element).Update()));

    public GameBanner()
    {
        // The art must not mirror with the RTL layout.
        FlowDirection = FlowDirection.LeftToRight;
    }

    public string? GameId
    {
        get => (string?)GetValue(GameIdProperty);
        set => SetValue(GameIdProperty, value);
    }

    private void Update() => Background = Load(GameId);

    private static ImageBrush? Load(string? gameId)
    {
        if (string.IsNullOrEmpty(gameId))
        {
            return null;
        }

        try
        {
            var source = new BitmapImage(new Uri($"pack://application:,,,/Assets/Banners/{gameId}.jpg"));
            var brush = new ImageBrush(source) { Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.HighQuality);
            return brush;
        }
        catch (System.IO.IOException)
        {
            // No resource for this game.
            return null;
        }
    }
}
