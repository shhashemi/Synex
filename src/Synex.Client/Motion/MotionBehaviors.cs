using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Synex.Client.Motion;

/// <summary>
/// Attached behaviors for page transitions, staggered list entrance, press
/// feedback, hover lift, panel entrance and the busy pulse. All of them do nothing when <see cref="IMotionService"/>
/// disallows animations (Light appearance, Windows "Show animations" off)
/// or when the element's window is inactive or minimized. Only Opacity and
/// RenderTransform are animated.
///
/// Coordinates are already mirrored inside a right-to-left tree, so a
/// positive X offset always means "towards the end side".
/// </summary>
public static class MotionBehaviors
{
    private const int MaxStaggeredItems = 8;
    private const double PressedScale = 0.97;
    private const double HoverRise = 2;

    private static IMotionService? _motion;

    /// <summary>Connects the behaviors to the app's motion service; until then nothing animates.</summary>
    public static void Use(IMotionService motion) => _motion = motion;

    internal static IMotionService? Motion => _motion;

    private static bool CanAnimate(DependencyObject element) =>
        _motion is { AnimationsEnabled: true }
        && Window.GetWindow(element) is { IsActive: true, WindowState: not WindowState.Minimized };

    // ---- Page transition ---------------------------------------------------

    /// <summary>Bind to the shown page; the element plays its entrance each time the value changes.</summary>
    public static readonly DependencyProperty PageKeyProperty = DependencyProperty.RegisterAttached(
        "PageKey", typeof(object), typeof(MotionBehaviors), new PropertyMetadata(null, OnPageKeyChanged));

    public static object? GetPageKey(DependencyObject element) => element.GetValue(PageKeyProperty);

    public static void SetPageKey(DependencyObject element, object? value) => element.SetValue(PageKeyProperty, value);

    private static void OnPageKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.OldValue is null || e.NewValue is null)
        {
            return;
        }

        var offset = TransformOf<TranslateTransform>(element);
        offset?.BeginAnimation(TranslateTransform.XProperty, null);

        if (!CanAnimate(element))
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = 1;
            return;
        }

        var duration = Token("Motion.Duration.Slow", new Duration(TimeSpan.FromMilliseconds(360))).TimeSpan;
        element.FadeIn(_motion!, duration);
        offset?.BeginAnimation(
            TranslateTransform.XProperty,
            Enter(Token("Motion.TravelLarge", 24d), 0, TimeSpan.Zero, duration));
    }

    // ---- Staggered list entrance ------------------------------------------

    /// <summary>Set on an ItemsControl: its first items enter one after another when it first shows content.</summary>
    public static readonly DependencyProperty StaggerProperty = DependencyProperty.RegisterAttached(
        "Stagger", typeof(bool), typeof(MotionBehaviors), new PropertyMetadata(false, OnStaggerChanged));

    private static readonly DependencyProperty PendingHandlerProperty = DependencyProperty.RegisterAttached(
        "PendingHandler", typeof(NotifyCollectionChangedEventHandler), typeof(MotionBehaviors));

    public static bool GetStagger(DependencyObject element) => (bool)element.GetValue(StaggerProperty);

    public static void SetStagger(DependencyObject element, bool value) => element.SetValue(StaggerProperty, value);

    private static void OnStaggerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl list)
        {
            return;
        }

        list.Loaded -= OnListLoaded;
        list.Unloaded -= OnListUnloaded;
        if ((bool)e.NewValue)
        {
            list.Loaded += OnListLoaded;
            list.Unloaded += OnListUnloaded;
        }
    }

    private static void OnListLoaded(object sender, RoutedEventArgs e)
    {
        var list = (ItemsControl)sender;
        StopWaiting(list);
        if (list.HasItems)
        {
            QueueStagger(list);
            return;
        }

        // Content often arrives after the view: play on the first items only.
        NotifyCollectionChangedEventHandler handler = (_, _) =>
        {
            if (list.HasItems)
            {
                StopWaiting(list);
                QueueStagger(list);
            }
        };
        list.SetValue(PendingHandlerProperty, handler);
        ((INotifyCollectionChanged)list.Items).CollectionChanged += handler;
    }

    private static void OnListUnloaded(object sender, RoutedEventArgs e) => StopWaiting((ItemsControl)sender);

    private static void StopWaiting(ItemsControl list)
    {
        if (list.GetValue(PendingHandlerProperty) is NotifyCollectionChangedEventHandler handler)
        {
            ((INotifyCollectionChanged)list.Items).CollectionChanged -= handler;
            list.ClearValue(PendingHandlerProperty);
        }
    }

    // Containers exist only after layout, which runs before Loaded priority.
    private static void QueueStagger(ItemsControl list) =>
        list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => PlayStagger(list)));

    private static void PlayStagger(ItemsControl list)
    {
        if (!CanAnimate(list))
        {
            return;
        }

        var step = Token("Motion.Stagger", TimeSpan.FromMilliseconds(40));
        var duration = Token("Motion.Duration.Slow", new Duration(TimeSpan.FromMilliseconds(360))).TimeSpan;
        var travel = Token("Motion.TravelSmall", 8d);

        for (var i = 0; i < Math.Min(list.Items.Count, MaxStaggeredItems); i++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement item)
            {
                continue;
            }

            // FillBehavior.Stop returns to the normal values, so an item can
            // never be left invisible.
            var delay = step * i;
            item.BeginAnimation(UIElement.OpacityProperty, Enter(0, 1, delay, duration));
            TransformOf<TranslateTransform>(item)?.BeginAnimation(
                TranslateTransform.YProperty, Enter(travel, 0, delay, duration));
        }
    }

    // ---- Press feedback ----------------------------------------------------

    /// <summary>Set on a button: it shrinks slightly while pressed with the mouse.</summary>
    public static readonly DependencyProperty PressFeedbackProperty = DependencyProperty.RegisterAttached(
        "PressFeedback", typeof(bool), typeof(MotionBehaviors), new PropertyMetadata(false, OnPressFeedbackChanged));

    public static bool GetPressFeedback(DependencyObject element) => (bool)element.GetValue(PressFeedbackProperty);

    public static void SetPressFeedback(DependencyObject element, bool value) =>
        element.SetValue(PressFeedbackProperty, value);

    private static void OnPressFeedbackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ButtonBase button)
        {
            return;
        }

        button.PreviewMouseLeftButtonDown -= OnPressed;
        button.PreviewMouseLeftButtonUp -= OnReleased;
        button.MouseLeave -= OnReleased;
        button.LostMouseCapture -= OnReleased;
        if ((bool)e.NewValue)
        {
            button.PreviewMouseLeftButtonDown += OnPressed;
            button.PreviewMouseLeftButtonUp += OnReleased;
            button.MouseLeave += OnReleased;
            button.LostMouseCapture += OnReleased;
        }
    }

    private static void OnPressed(object sender, MouseButtonEventArgs e)
    {
        var button = (ButtonBase)sender;
        if (!CanAnimate(button) || TransformOf<ScaleTransform>(button) is not { } scale)
        {
            return;
        }

        button.RenderTransformOrigin = new Point(0.5, 0.5);
        var animation = new DoubleAnimation(PressedScale, Token("Motion.Duration.Instant", new Duration(TimeSpan.FromMilliseconds(80))));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private static void OnReleased(object sender, MouseEventArgs e)
    {
        if (((ButtonBase)sender).RenderTransform is not ScaleTransform { IsFrozen: false, HasAnimatedProperties: true } scale)
        {
            return;
        }

        var animation = new DoubleAnimation(1, Token("Motion.Duration.Fast", new Duration(TimeSpan.FromMilliseconds(140))))
        {
            FillBehavior = FillBehavior.Stop,
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    // ---- Hover lift ---------------------------------------------------------

    /// <summary>Set on a clickable card: it rises slightly under the mouse.</summary>
    public static readonly DependencyProperty HoverLiftProperty = DependencyProperty.RegisterAttached(
        "HoverLift", typeof(bool), typeof(MotionBehaviors), new PropertyMetadata(false, OnHoverLiftChanged));

    public static bool GetHoverLift(DependencyObject element) => (bool)element.GetValue(HoverLiftProperty);

    public static void SetHoverLift(DependencyObject element, bool value) => element.SetValue(HoverLiftProperty, value);

    private static void OnHoverLiftChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.MouseEnter -= OnLift;
        element.MouseLeave -= OnSettle;
        if ((bool)e.NewValue)
        {
            element.MouseEnter += OnLift;
            element.MouseLeave += OnSettle;
        }
    }

    private static void OnLift(object sender, MouseEventArgs e)
    {
        var element = (FrameworkElement)sender;
        if (!CanAnimate(element) || TransformOf<TranslateTransform>(element) is not { } offset)
        {
            return;
        }

        var duration = Token("Motion.Duration.Fast", new Duration(TimeSpan.FromMilliseconds(140)));
        offset.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-HoverRise, duration));
    }

    private static void OnSettle(object sender, MouseEventArgs e)
    {
        var element = (FrameworkElement)sender;
        if (element.RenderTransform is not TranslateTransform { IsFrozen: false, HasAnimatedProperties: true } offset)
        {
            return;
        }

        var duration = Token("Motion.Duration.Fast", new Duration(TimeSpan.FromMilliseconds(140)));
        offset.BeginAnimation(
            TranslateTransform.YProperty,
            CanAnimate(element) ? new DoubleAnimation(0, duration) { FillBehavior = FillBehavior.Stop } : null);
    }

    // ---- Panel entrance -----------------------------------------------------

    /// <summary>Set on a dialog panel or toast: it fades and rises in each time it becomes visible.</summary>
    public static readonly DependencyProperty AppearProperty = DependencyProperty.RegisterAttached(
        "Appear", typeof(bool), typeof(MotionBehaviors), new PropertyMetadata(false, OnAppearChanged));

    public static bool GetAppear(DependencyObject element) => (bool)element.GetValue(AppearProperty);

    public static void SetAppear(DependencyObject element, bool value) => element.SetValue(AppearProperty, value);

    private static void OnAppearChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.IsVisibleChanged -= OnAppearVisibleChanged;
        if ((bool)e.NewValue)
        {
            element.IsVisibleChanged += OnAppearVisibleChanged;
        }
    }

    // Deferred so the window exists and is active before the check.
    private static void OnAppearVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        if ((bool)e.NewValue)
        {
            element.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => PlayAppear(element)));
        }
    }

    private static void PlayAppear(FrameworkElement element)
    {
        if (!CanAnimate(element))
        {
            return;
        }

        var duration = Token("Motion.Duration.Base", new Duration(TimeSpan.FromMilliseconds(220))).TimeSpan;
        element.BeginAnimation(UIElement.OpacityProperty, Enter(0, 1, TimeSpan.Zero, duration));
        TransformOf<TranslateTransform>(element)?.BeginAnimation(
            TranslateTransform.YProperty, Enter(Token("Motion.TravelSmall", 8d), 0, TimeSpan.Zero, duration));
    }

    // ---- Busy pulse --------------------------------------------------------

    /// <summary>
    /// Set on a busy indicator: its opacity pulses only while it is visible,
    /// and stops when the window is inactive or minimized.
    /// </summary>
    public static readonly DependencyProperty BusyPulseProperty = DependencyProperty.RegisterAttached(
        "BusyPulse", typeof(bool), typeof(MotionBehaviors), new PropertyMetadata(false, OnBusyPulseChanged));

    private static readonly DependencyProperty PulseUnhookProperty = DependencyProperty.RegisterAttached(
        "PulseUnhook", typeof(Action), typeof(MotionBehaviors));

    public static bool GetBusyPulse(DependencyObject element) => (bool)element.GetValue(BusyPulseProperty);

    public static void SetBusyPulse(DependencyObject element, bool value) => element.SetValue(BusyPulseProperty, value);

    private static void OnBusyPulseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.IsVisibleChanged -= OnPulseVisibleChanged;
        element.Unloaded -= OnPulseUnloaded;
        StopPulse(element);
        if ((bool)e.NewValue)
        {
            element.IsVisibleChanged += OnPulseVisibleChanged;
            element.Unloaded += OnPulseUnloaded;
        }
    }

    private static void OnPulseVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        StopPulse(element);
        if ((bool)e.NewValue && Window.GetWindow(element) is { } window)
        {
            // Window and motion events are held only while the indicator is shown.
            EventHandler update = (_, _) => UpdatePulse(element);
            window.Activated += update;
            window.Deactivated += update;
            window.StateChanged += update;
            var motion = _motion;
            PropertyChangedEventHandler changed = (_, _) => UpdatePulse(element);
            if (motion is not null)
            {
                motion.PropertyChanged += changed;
            }

            element.SetValue(PulseUnhookProperty, new Action(() =>
            {
                window.Activated -= update;
                window.Deactivated -= update;
                window.StateChanged -= update;
                if (motion is not null)
                {
                    motion.PropertyChanged -= changed;
                }
            }));
            UpdatePulse(element);
        }
    }

    private static void OnPulseUnloaded(object sender, RoutedEventArgs e) => StopPulse((FrameworkElement)sender);

    private static void StopPulse(FrameworkElement element)
    {
        (element.GetValue(PulseUnhookProperty) as Action)?.Invoke();
        element.ClearValue(PulseUnhookProperty);
        element.BeginAnimation(UIElement.OpacityProperty, null);
    }

    private static void UpdatePulse(FrameworkElement element)
    {
        if (!CanAnimate(element))
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            return;
        }

        var half = Token("Motion.Duration.Slower", new Duration(TimeSpan.FromMilliseconds(600)));
        element.BeginAnimation(
            UIElement.OpacityProperty,
            new DoubleAnimation(0.3, 1, half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
    }

    // ---- Helpers ------------------------------------------------------------

    /// <summary>The element's own transform of type T, adding one if it has none; null if it uses another transform.</summary>
    private static T? TransformOf<T>(UIElement element)
        where T : Transform, new()
    {
        if (element.RenderTransform is T { IsFrozen: false } existing)
        {
            return existing;
        }

        if (element.RenderTransform is { } other && !other.Value.IsIdentity)
        {
            return null;
        }

        var created = new T();
        element.RenderTransform = created;
        return created;
    }

    private static DoubleAnimationUsingKeyFrames Enter(double from, double to, TimeSpan delay, TimeSpan duration)
    {
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(delay)));
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(
            to,
            KeyTime.FromTimeSpan(delay + duration),
            Token("Motion.Spline.Decelerate", new KeySpline(0.05, 0.7, 0.1, 1))));
        return animation;
    }

    private static T Token<T>(string key, T fallback) =>
        Application.Current?.TryFindResource(key) is T value ? value : fallback;
}
