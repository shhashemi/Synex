using System.Windows;
using Synex.Client.Motion;

namespace Synex.Client.Themes;

/// <summary>
/// Layers Glass.Flat.xaml over the theme while animations are off (Light
/// appearance or the Windows reduced-motion setting), and removes it again.
/// Only DynamicResource consumers follow the change.
/// </summary>
public static class AppearanceResources
{
    private static readonly Uri FlatSource = new("pack://application:,,,/Themes/Glass.Flat.xaml");

    /// <summary>Applies the current choice and follows later changes. Call once, on the UI thread.</summary>
    public static void Attach(Application application, IMotionService motion)
    {
        var flat = new ResourceDictionary { Source = FlatSource };

        void Apply()
        {
            var merged = application.Resources.MergedDictionaries;
            if (motion.AnimationsEnabled)
            {
                merged.Remove(flat);
            }
            else if (!merged.Contains(flat))
            {
                // Added last, so its keys win over Theme.xaml.
                merged.Add(flat);
            }
        }

        motion.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IMotionService.AnimationsEnabled))
            {
                application.Dispatcher.Invoke(Apply);
            }
        };
        Apply();
    }
}
