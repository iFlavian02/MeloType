using ByzWrite.Playback.Contracts;
using Xunit;

namespace ByzWrite.UnitTests.Playback;

public sealed class RationalBeatTests
{
    [Fact]
    public void Constructor_normalizes_fractions_and_zero()
    {
        var half = new RationalBeat(2, 4);
        Assert.Equal(1, half.Numerator);
        Assert.Equal(2, half.Denominator);
        Assert.Equal(new RationalBeat(1, 2), half);
        Assert.Equal("1/2", half.ToString());

        var zero = new RationalBeat(0, 9);
        Assert.Equal(RationalBeat.Zero, zero);
        Assert.Equal(0, zero.Numerator);
        Assert.Equal(1, zero.Denominator);
        Assert.Equal("0", zero.ToString());

        var negative = new RationalBeat(-6, 9);
        Assert.Equal(-2, negative.Numerator);
        Assert.Equal(3, negative.Denominator);
        Assert.Equal("-2/3", negative.ToString());

        var whole = new RationalBeat(6, 3);
        Assert.Equal(2, whole.Numerator);
        Assert.Equal(1, whole.Denominator);
        Assert.Equal("2", whole.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-42)]
    public void Constructor_rejects_non_positive_denominator(long denominator)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RationalBeat(1, denominator));
    }

    [Fact]
    public void Arithmetic_operations_and_named_alternates_are_exact_without_drift()
    {
        var third = new RationalBeat(1, 3);
        var sum = RationalBeat.Zero;
        for (var i = 0; i < 30; i++)
        {
            sum += third;
        }

        Assert.Equal(new RationalBeat(10, 1), sum);
        Assert.Equal(10.0, sum.ToDouble());

        Assert.Equal(new RationalBeat(5, 6), RationalBeat.Add(new RationalBeat(1, 2), new RationalBeat(1, 3)));
        Assert.Equal(new RationalBeat(1, 6), new RationalBeat(1, 2) - new RationalBeat(1, 3));
        Assert.Equal(new RationalBeat(1, 6), RationalBeat.Subtract(new RationalBeat(1, 2), new RationalBeat(1, 3)));
        Assert.Equal(new RationalBeat(3, 10), new RationalBeat(3, 4) * new RationalBeat(2, 5));
        Assert.Equal(new RationalBeat(3, 10), RationalBeat.Multiply(new RationalBeat(3, 4), new RationalBeat(2, 5)));
        Assert.Equal(new RationalBeat(3, 8), new RationalBeat(3, 4) / 2);
        Assert.Equal(new RationalBeat(3, 8), RationalBeat.Divide(new RationalBeat(3, 4), 2));
        Assert.Equal(new RationalBeat(9, 4), new RationalBeat(3, 4) / new RationalBeat(1, 3));
        Assert.Equal(new RationalBeat(-9, 4), RationalBeat.Divide(new RationalBeat(3, 4), new RationalBeat(-1, 3)));

        Assert.Throws<DivideByZeroException>(() => new RationalBeat(1, 2) / RationalBeat.Zero);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RationalBeat(1, 2) / 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RationalBeat(1, 2) / -2);
    }

    [Fact]
    public void Comparison_operators_handle_large_values_without_overflow()
    {
        var left = new RationalBeat(long.MaxValue - 1, long.MaxValue);
        var right = new RationalBeat(long.MaxValue - 2, long.MaxValue - 1);

        Assert.True(left > right);
        Assert.True(left >= right);
        Assert.False(left < right);
        Assert.False(left <= right);
        Assert.True(new RationalBeat(2, 4) <= new RationalBeat(1, 2));
        Assert.True(new RationalBeat(2, 4) >= new RationalBeat(1, 2));
    }
}
