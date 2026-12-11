using System;
using System.Reflection;
using Xunit;

namespace FireFly.Tests;

public class UtilsTests {
    [Fact]
    public void LowerBoundAndUpperBoundAreObsolete() {
        MethodInfo lower = typeof(Utils).GetMethod(nameof(Utils.LowerBound))!;
        ObsoleteAttribute? lowerAttr = lower.GetCustomAttribute<ObsoleteAttribute>();
        Assert.NotNull(lowerAttr);
        Assert.False(lowerAttr.IsError);
        Assert.Contains("AtCoder.Extension", lowerAttr.Message);

        MethodInfo upper = typeof(Utils).GetMethod(nameof(Utils.UpperBound))!;
        ObsoleteAttribute? upperAttr = upper.GetCustomAttribute<ObsoleteAttribute>();
        Assert.NotNull(upperAttr);
        Assert.False(upperAttr.IsError);
        Assert.Contains("AtCoder.Extension", upperAttr.Message);

        int[] a = [1, 2, 2, 2, 5];
#pragma warning disable CS0618
        Assert.Equal(0, Utils.LowerBound(a, 0));
        Assert.Equal(1, Utils.LowerBound(a, 2));
        Assert.Equal(4, Utils.LowerBound(a, 3));
        Assert.Equal(5, Utils.LowerBound(a, 6));

        Assert.Equal(0, Utils.UpperBound(a, 0));
        Assert.Equal(4, Utils.UpperBound(a, 2));
        Assert.Equal(4, Utils.UpperBound(a, 3));
        Assert.Equal(5, Utils.UpperBound(a, 6));
#pragma warning restore CS0618
    }

    [Fact]
    public void LongestIncreasingSequences() {
        Assert.Equal(0, Utils.LongestStrictIncreasingSequence(Array.Empty<int>()));
        Assert.Equal(0, Utils.LongestIncreasingSequence(Array.Empty<int>()));

        int[] a = [3, 1, 2, 2, 4, 2, 5];
        Assert.Equal(4, Utils.LongestStrictIncreasingSequence(a));
        Assert.Equal(5, Utils.LongestIncreasingSequence(a));

        int[] dec = [5, 4, 3, 2, 1];
        Assert.Equal(1, Utils.LongestStrictIncreasingSequence(dec));
        Assert.Equal(1, Utils.LongestIncreasingSequence(dec));

        int[] eq = [2, 2, 2, 2];
        Assert.Equal(1, Utils.LongestStrictIncreasingSequence(eq));
        Assert.Equal(4, Utils.LongestIncreasingSequence(eq));
    }
}
