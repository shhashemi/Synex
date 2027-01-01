namespace Synex.Core.Scrolling;

/// <summary>The platform-free part of the app's smooth scrolling, so it can be unit tested.</summary>
public static class SmoothScrollMath
{
    /// <summary>One notch of a classic mouse wheel.</summary>
    public const int WheelNotch = 120;

    /// <summary>Pixels per "line" of the Windows wheel setting; 3 lines match WPF's native 48 px.</summary>
    public const double PixelsPerLine = 16;

    /// <summary>How long after a fine delta the input is still treated as a touchpad gesture.</summary>
    public const double PrecisionMemoryMs = 300;

    private const double TimeConstantMs = 70;
    private const double SnapDistance = 0.5;

    // VERIFY: precision touchpads report deltas that are not whole notches.
    public static bool IsPrecisionDelta(int delta, double msSinceLastPrecisionDelta) =>
        delta % WheelNotch != 0 || msSinceLastPrecisionDelta < PrecisionMemoryMs;

    /// <summary>Offset change for a wheel delta; positive scrolls down. A negative line count means "one page".</summary>
    public static double WheelPixels(int delta, int wheelLines, double viewport)
    {
        var perNotch = wheelLines < 0 ? viewport : wheelLines * PixelsPerLine;
        return -(double)delta / WheelNotch * perNotch;
    }

    /// <summary>
    /// The new destination after more input. Input in the same direction adds
    /// up; a reversal starts from where the view is now, so it turns at once.
    /// </summary>
    public static double Retarget(double current, double? target, double change, double scrollable)
    {
        var from = target is { } pending && Math.Sign(pending - current) == Math.Sign(change) ? pending : current;
        return Math.Clamp(from + change, 0, Math.Max(0, scrollable));
    }

    /// <summary>One frame of the ease-out towards the target; independent of the frame rate.</summary>
    public static double Step(double current, double target, double elapsedMs)
    {
        var next = current + ((target - current) * (1 - Math.Exp(-Math.Max(0, elapsedMs) / TimeConstantMs)));
        return Math.Abs(target - next) < SnapDistance ? target : next;
    }

    /// <summary>Whether a view can still move in the direction of <paramref name="change"/>.</summary>
    public static bool CanScroll(double offset, double scrollable, double change) =>
        change < 0 ? offset > SnapDistance : change > 0 && offset < scrollable - SnapDistance;
}
