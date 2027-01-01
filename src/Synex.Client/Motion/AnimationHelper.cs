using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Synex.Client.Motion;

/// <summary>
/// Small Storyboard-based helpers so later screens (starting Phase E)
/// don't each hand-roll fade logic. Every method checks
/// <see cref="IMotionService"/> first and, when effects/animations are
/// off (Light appearance, or Windows "Show animations" is off), jumps
/// straight to the end state instead of animating.
/// </summary>
public static class AnimationHelper
{
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromMilliseconds(180);

    private static readonly DependencyProperty CurrentFadeProperty = DependencyProperty.RegisterAttached(
        "CurrentFade", typeof(AnimationTimeline), typeof(AnimationHelper));

    public static void FadeIn(this UIElement element, IMotionService motion, TimeSpan? duration = null, Action? onCompleted = null)
    {
        if (!motion.AnimationsEnabled)
        {
            element.Opacity = 1;
            onCompleted?.Invoke();
            return;
        }

        var animation = new DoubleAnimation(0, 1, duration ?? DefaultDuration) { FillBehavior = FillBehavior.HoldEnd };
        if (onCompleted is not null)
        {
            animation.Completed += (_, _) => onCompleted();
        }

        element.BeginAnimation(UIElement.OpacityProperty, animation);

        // Safety net: an entrance fade must never leave content invisible.
        element.EnsureOpaqueAfter(TimeSpan.FromSeconds(1), animation);
    }

    /// <summary>
    /// After <paramref name="delay"/>, drops any opacity animation and forces
    /// the element fully visible. When <paramref name="entrance"/> is given,
    /// does nothing if it completed or another fade replaced it.
    /// </summary>
    public static void EnsureOpaqueAfter(this UIElement element, TimeSpan delay, AnimationTimeline? entrance = null)
    {
        if (entrance is not null)
        {
            element.SetValue(CurrentFadeProperty, entrance);
        }

        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var replaced = entrance is not null && !ReferenceEquals(element.GetValue(CurrentFadeProperty), entrance);
            if (!replaced)
            {
                element.BeginAnimation(UIElement.OpacityProperty, null);
                element.Opacity = 1;
            }
        };
        timer.Start();
    }

    public static void FadeOut(this UIElement element, IMotionService motion, TimeSpan? duration = null, Action? onCompleted = null)
    {
        if (!motion.AnimationsEnabled)
        {
            element.Opacity = 0;
            onCompleted?.Invoke();
            return;
        }

        element.ClearValue(CurrentFadeProperty);
        var animation = new DoubleAnimation(element.Opacity, 0, duration ?? DefaultDuration) { FillBehavior = FillBehavior.HoldEnd };
        if (onCompleted is not null)
        {
            animation.Completed += (_, _) => onCompleted();
        }

        element.BeginAnimation(UIElement.OpacityProperty, animation);
    }
}
