using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Synex.Client.Themes;

/// <summary>
/// The name of the game named by <see cref="GameId"/> as its wordmark image
/// (<c>Assets/Names/{id}.png</c>, the website's files). Games without one show
/// <see cref="Text"/> instead. The art is light, so place it on a dark surface.
/// </summary>
public sealed class GameWordmark : Decorator
{
    private const double MaxImageHeight = 40;

    public static readonly DependencyProperty GameIdProperty = DependencyProperty.Register(
        nameof(GameId),
        typeof(string),
        typeof(GameWordmark),
        new PropertyMetadata(null, (element, _) => ((GameWordmark)element).Update()));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(GameWordmark),
        new PropertyMetadata(string.Empty, (element, _) => ((GameWordmark)element).Update()));

    public string? GameId
    {
        get => (string?)GetValue(GameIdProperty);
        set => SetValue(GameIdProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    private void Update() =>
        Child = string.IsNullOrEmpty(Text) ? null : LoadImage(GameId, Text) ?? Fallback(Text);

    private static UIElement? LoadImage(string? gameId, string name)
    {
        if (string.IsNullOrEmpty(gameId))
        {
            return null;
        }

        try
        {
            var source = new BitmapImage(new Uri($"pack://application:,,,/Assets/Names/{gameId}.png"));
            var image = new Image
            {
                Source = source,
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                MaxHeight = MaxImageHeight,
                // Start of the parent's reading direction; the art itself must not mirror.
                HorizontalAlignment = HorizontalAlignment.Left,
                FlowDirection = FlowDirection.LeftToRight,
            };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            AutomationProperties.SetName(image, name);
            return image;
        }
        catch (System.IO.IOException)
        {
            // No resource for this game.
            return null;
        }
    }

    private static UIElement Fallback(string name)
    {
        var text = new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis };
        text.SetResourceReference(StyleProperty, "Text.Heading1");
        return text;
    }
}
