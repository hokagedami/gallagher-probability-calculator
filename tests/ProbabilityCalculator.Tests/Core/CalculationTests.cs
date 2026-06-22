using ProbabilityCalculator.Core.Calculations;

namespace ProbabilityCalculator.Tests.Core;

public class CalculationTests
{
    [Theory]
    [InlineData(0.5, 0.5, 0.25)]   // brief's worked example
    [InlineData(0, 0.5, 0)]        // boundary
    [InlineData(1, 1, 1)]          // boundary
    [InlineData(0.2, 0.3, 0.06)]
    public void CombinedWith_returns_product(decimal a, decimal b, decimal expected)
    {
        var calc = new CombinedWithCalculation();
        Assert.Equal(expected, calc.Calculate(a, b));
    }

    [Theory]
    [InlineData(0.5, 0.5, 0.75)]   // brief's worked example
    [InlineData(0, 0, 0)]          // boundary
    [InlineData(1, 0, 1)]          // boundary
    [InlineData(0.2, 0.3, 0.44)]
    public void Either_returns_inclusive_or(decimal a, decimal b, decimal expected)
    {
        var calc = new EitherCalculation();
        Assert.Equal(expected, calc.Calculate(a, b));
    }

    [Fact]
    public void Operations_expose_stable_keys()
    {
        Assert.Equal("combinedWith", new CombinedWithCalculation().Key);
        Assert.Equal("either", new EitherCalculation().Key);
    }

    [Fact]
    public void CombinedWith_uses_decimal_so_results_are_exact()
    {
        // 0.1 * 0.2 is 0.020000000000000004 in binary double; decimal gives exactly 0.02.
        Assert.Equal(0.02m, new CombinedWithCalculation().Calculate(0.1m, 0.2m));
    }

    [Theory]
    [InlineData(0.2, 0.7)]
    [InlineData(0.1, 0.9)]
    [InlineData(0, 1)]
    public void Operations_are_commutative(decimal a, decimal b)
    {
        var combined = new CombinedWithCalculation();
        var either = new EitherCalculation();

        Assert.Equal(combined.Calculate(a, b), combined.Calculate(b, a));
        Assert.Equal(either.Calculate(a, b), either.Calculate(b, a));
    }

    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(0.2, 0.8)]
    [InlineData(1, 1)]
    public void Results_stay_within_the_unit_interval(decimal a, decimal b)
    {
        foreach (var result in new[]
                 {
                     new CombinedWithCalculation().Calculate(a, b),
                     new EitherCalculation().Calculate(a, b),
                 })
        {
            Assert.InRange(result, 0m, 1m);
        }
    }
}
