using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Synex.Core.Scrolling;

namespace Synex.Client.Motion;

/// <summary>
/// Eased, interruptible vertical scrolling for a <see cref="ScrollViewer"/>:
/// wheel, keyboard and scrollbar track or arrow clicks. Touchpad input is
/// applied as it arrives and thumb dragging is left to WPF. When animations
/// are not allowed (Light appearance, Windows setting) scrolling stays
/// native and stepped; the choice is read on every input, so it applies
/// without a restart. A frame handler exists only while a scroll is running.
/// </summary>
public static class SmoothScroll
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(SmoothScroll), new PropertyMetadata(false, OnIsEnabledChanged));

    private static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State", typeof(State), typeof(SmoothScroll));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollViewer viewer)
        {
            return;
        }

        viewer.PreviewMouseWheel -= OnWheel;
        viewer.PreviewKeyDown -= OnKeyDown;
        viewer.PreviewMouseDown -= OnMouseDown;
        viewer.Unloaded -= OnUnloaded;
        CommandManager.RemovePreviewExecutedHandler(viewer, OnScrollCommand);
        Stop(viewer);

        if ((bool)e.NewValue)
        {
            viewer.PreviewMouseWheel += OnWheel;
            viewer.PreviewKeyDown += OnKeyDown;
            viewer.PreviewMouseDown += OnMouseDown;
            viewer.Unloaded += OnUnloaded;
            CommandManager.AddPreviewExecutedHandler(viewer, OnScrollCommand);
        }
    }

    private static bool Animate => MotionBehaviors.Motion is { AnimationsEnabled: true };

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var viewer = (ScrollViewer)sender;
        if (e.Handled || e.Delta == 0 || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        var change = SmoothScrollMath.WheelPixels(e.Delta, SystemParameters.WheelScrollLines, viewer.ViewportHeight);

        // Only the innermost view that can still move takes the wheel, which
        // hands it to the parent at either end of a nested list.
        ScrollViewer? nearest = null;
        ScrollViewer? taker = null;
        var node = e.OriginalSource as DependencyObject;
        var reachedViewer = false;
        for (; node is not null; node = Parent(node))
        {
            if (node is ScrollViewer candidate)
            {
                nearest ??= candidate;
                if (taker is null && SmoothScrollMath.CanScroll(candidate.VerticalOffset, candidate.ScrollableHeight, change))
                {
                    taker = candidate;
                }
            }

            if (ReferenceEquals(node, viewer))
            {
                reachedViewer = true;
                break;
            }
        }

        // Not reached: the event came from a popup, which scrolls on its own.
        if (!reachedViewer || !ReferenceEquals(taker, viewer))
        {
            return;
        }

        if (UsesItemUnits(viewer) || !Animate)
        {
            Stop(viewer);
            if (ReferenceEquals(nearest, viewer))
            {
                return; // Native stepped scrolling.
            }

            // An inner view at its end would swallow the event.
            if (UsesItemUnits(viewer))
            {
                if (change < 0) viewer.LineUp(); else viewer.LineDown();
            }
            else
            {
                viewer.ScrollToVerticalOffset(viewer.VerticalOffset + change);
            }

            e.Handled = true;
            return;
        }

        var state = StateOf(viewer);
        var now = Stopwatch.GetTimestamp();
        var sincePrecision = state.LastPrecision == 0
            ? double.MaxValue
            : Stopwatch.GetElapsedTime(state.LastPrecision, now).TotalMilliseconds;
        if (SmoothScrollMath.IsPrecisionDelta(e.Delta, sincePrecision))
        {
            state.LastPrecision = now;
            Stop(viewer);
            viewer.ScrollToVerticalOffset(viewer.VerticalOffset + change);
        }
        else
        {
            ScrollBy(viewer, change);
        }

        e.Handled = true;
    }

    private static void OnScrollCommand(object sender, ExecutedRoutedEventArgs e)
    {
        var viewer = (ScrollViewer)sender;
        double change;
        if (e.Command == ScrollBar.LineUpCommand) change = -3 * SmoothScrollMath.PixelsPerLine;
        else if (e.Command == ScrollBar.LineDownCommand) change = 3 * SmoothScrollMath.PixelsPerLine;
        else if (e.Command == ScrollBar.PageUpCommand) change = -viewer.ViewportHeight;
        else if (e.Command == ScrollBar.PageDownCommand) change = viewer.ViewportHeight;
        else return;

        if (Animate && !UsesItemUnits(viewer) && ReferenceEquals(NearestViewer(e.OriginalSource), viewer))
        {
            ScrollBy(viewer, change);
            e.Handled = true;
        }
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        var viewer = (ScrollViewer)sender;
        double change;
        switch (e.Key)
        {
            case Key.Up: change = -3 * SmoothScrollMath.PixelsPerLine; break;
            case Key.Down: change = 3 * SmoothScrollMath.PixelsPerLine; break;
            case Key.PageUp: change = -viewer.ViewportHeight; break;
            case Key.PageDown: change = viewer.ViewportHeight; break;
            default:
                Stop(viewer);
                return;
        }

        // Lists, text boxes and sliders keep their own meaning for these keys.
        for (var node = e.OriginalSource as DependencyObject; node is not null && !ReferenceEquals(node, viewer); node = Parent(node))
        {
            if (node is ScrollViewer or Selector or ListBoxItem or TreeViewItem or TextBoxBase or RangeBase)
            {
                return;
            }
        }

        if (!e.Handled && Keyboard.Modifiers == ModifierKeys.None && Animate && !UsesItemUnits(viewer)
            && SmoothScrollMath.CanScroll(viewer.VerticalOffset, viewer.ScrollableHeight, change))
        {
            ScrollBy(viewer, change);
            e.Handled = true;
        }
    }

    // Grabbing the thumb or clicking the content takes over from the animation.
    private static void OnMouseDown(object sender, MouseButtonEventArgs e) => Stop((ScrollViewer)sender);

    private static void OnUnloaded(object sender, RoutedEventArgs e) => Stop((ScrollViewer)sender);

    private static void ScrollBy(ScrollViewer viewer, double change)
    {
        var state = StateOf(viewer);
        if (state.Frame is null)
        {
            state.Position = viewer.VerticalOffset;
            state.Target = null;
        }

        state.Target = SmoothScrollMath.Retarget(state.Position, state.Target, change, viewer.ScrollableHeight);
        if (state.Frame is not null)
        {
            return;
        }

        var last = Stopwatch.GetTimestamp();
        state.Frame = (_, _) =>
        {
            var now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
            last = now;

            // Something else moved the view (BringIntoView, new content), or animations were turned off.
            if (state.Target is not { } target || !Animate
                || Math.Abs(viewer.VerticalOffset - state.Position) > viewer.ViewportHeight / 2)
            {
                Stop(viewer);
                return;
            }

            target = Math.Min(target, viewer.ScrollableHeight);
            state.Position = SmoothScrollMath.Step(state.Position, target, elapsed);
            viewer.ScrollToVerticalOffset(state.Position);
            if (state.Position == target)
            {
                Stop(viewer);
            }
        };
        CompositionTarget.Rendering += state.Frame;
    }

    private static void Stop(ScrollViewer viewer)
    {
        if (viewer.GetValue(StateProperty) is State { Frame: not null } state)
        {
            CompositionTarget.Rendering -= state.Frame;
            state.Frame = null;
            state.Target = null;
        }
    }

    private static State StateOf(ScrollViewer viewer)
    {
        if (viewer.GetValue(StateProperty) is not State state)
        {
            viewer.SetValue(StateProperty, state = new State());
        }

        return state;
    }

    /// <summary>Offsets count items rather than pixels unless a list opted into pixel scrolling.</summary>
    private static bool UsesItemUnits(ScrollViewer viewer) =>
        viewer.CanContentScroll
        && !(viewer.TemplatedParent is ItemsControl list && VirtualizingPanel.GetScrollUnit(list) == ScrollUnit.Pixel);

    private static ScrollViewer? NearestViewer(object source)
    {
        for (var node = source as DependencyObject; node is not null; node = Parent(node))
        {
            if (node is ScrollViewer viewer)
            {
                return viewer;
            }
        }

        return null;
    }

    private static DependencyObject? Parent(DependencyObject node) =>
        node is Visual or Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    private sealed class State
    {
        public double Position;
        public double? Target;
        public long LastPrecision;
        public EventHandler? Frame;
    }
}
