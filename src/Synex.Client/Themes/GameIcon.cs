using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Synex.Client.Themes;

/// <summary>
/// The icon of the game named by <see cref="GameId"/>, taken from
/// <c>Assets/Games/{id}-icon-64.png</c>. Games without one get the bundled
/// vector glyph. The name is always shown next to it, so it has no text of its own.
/// </summary>
public sealed class GameIcon : Decorator
{
    public static readonly DependencyProperty GameIdProperty = DependencyProperty.Register(
        nameof(GameId),
        typeof(string),
        typeof(GameIcon),
        new PropertyMetadata(null, (element, _) => ((GameIcon)element).Update()));

    public GameIcon()
    {
        Width = 32;
        Height = 32;
        Update();
    }

    public string? GameId
    {
        get => (string?)GetValue(GameIdProperty);
        set => SetValue(GameIdProperty, value);
    }

    private void Update() => Child = LoadImage(GameId) ?? Fallback();

    private static UIElement? LoadImage(string? gameId)
    {
        if (string.IsNullOrEmpty(gameId))
        {
            return null;
        }

        try
        {
            var source = new BitmapImage(new Uri($"pack://application:,,,/Assets/Games/{gameId}-icon-64.png"));
            var image = new Image { Source = source, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            return image;
        }
        catch (IOException)
        {
            // No resource for this game.
            return null;
        }
    }

    private static UIElement Fallback()
    {
        var glyph = new Path
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        glyph.SetResourceReference(StyleProperty, "Style.Icon");
        glyph.SetResourceReference(Path.DataProperty, "Icon.Games");
        glyph.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Brush.PrimaryLight");
        return glyph;
    }
}
