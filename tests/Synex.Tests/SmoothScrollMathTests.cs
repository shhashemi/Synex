using Synex.Core.Scrolling;
using Xunit;

namespace Synex.Tests;

public class SmoothScrollMathTests
{
    [Theory]
    [InlineData(120, double.MaxValue, false)]
    [InlineData(-240, double.MaxValue, false)]
    [InlineData(17, double.MaxValue, true)]
    [InlineData(120, 50, true)] // a whole notch in the middle of a touchpad gesture
    public void Detects_touchpad_input(int delta, double sinceLast, bool expected) =>
        Assert.Equal(expected, SmoothScrollMath.IsPrecisionDelta(delta, sinceLast));

    [Fact]
    public void Wheel_pixels_follow_the_windows_setting()
    {
        Assert.Equal(48, SmoothScrollMath.WheelPixels(-120, 3, 500));
        Assert.Equal(-48, SmoothScrollMath.WheelPixels(120, 3, 500));
        Assert.Equal(500, SmoothScrollMath.WheelPixels(-120, -1, 500));
    }

    [Fact]
    public void Same_direction_adds_up_and_reversal_turns_at_once()
    {
        Assert.Equal(196, SmoothScrollMath.Retarget(120, 148, 48, 1000));
        Assert.Equal(72, SmoothScrollMath.Retarget(120, 148, -48, 1000));
        Assert.Equal(100, SmoothScrollMath.Retarget(90, null, 48, 100));
        Assert.Equal(0, SmoothScrollMath.Retarget(10, null, -48, 100));
    }

    [Fact]
    public void Steps_approach_the_target_and_end_exactly_on_it()
    {
        var position = 0.0;
        var previous = -1.0;
        for (var frame = 0; frame < 120 && position < 100; frame++)
        {
            position = SmoothScrollMath.Step(position, 100, 16);
            Assert.InRange(position, previous, 100);
            previous = position;
        }

        Assert.Equal(100, position);
    }

    [Theory]
    [InlineData(0, 100, -1, false)]
    [InlineData(0, 100, 1, true)]
    [InlineData(100, 100, 1, false)]
    [InlineData(100, 100, -1, true)]
    [InlineData(0, 0, 1, false)]
    public void Knows_when_an_end_is_reached(double offset, double scrollable, double change, bool expected) =>
        Assert.Equal(expected, SmoothScrollMath.CanScroll(offset, scrollable, change));
}
