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

    /// <summary>
    /// Concentric with the frame around the icon: the frame's radius minus its border and the
    /// gap to the icon. The default suits the 40 and 52 unit frames used by the lists.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(double),
        typeof(GameIcon),
        new PropertyMetadata(6.0, (element, _) => ((GameIcon)element).UpdateClip()));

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

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateClip();
    }

    // A geometry clip is cheap, unlike an opacity mask with a visual brush.
    private void UpdateClip() =>
        Clip = new RectangleGeometry(new Rect(RenderSize), CornerRadius, CornerRadius);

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
        catch (System.IO.IOException)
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
