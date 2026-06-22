using ProbabilityCalculator.Core.Calculations;

namespace ProbabilityCalculator.Tests.Core;

public class CalculationRegistryTests
{
    private static CalculationRegistry CreateRegistry() =>
        new([new CombinedWithCalculation(), new EitherCalculation()]);

    [Theory]
    [InlineData("combinedWith")]
    [InlineData("either")]
    [InlineData("EITHER")] // keys are case-insensitive
    public void TryGet_resolves_known_keys(string key)
    {
        var registry = CreateRegistry();

        Assert.True(registry.TryGet(key, out var calculation));
        Assert.NotNull(calculation);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("   ")]
    public void TryGet_rejects_unknown_or_blank_keys(string key)
    {
        var registry = CreateRegistry();

        Assert.False(registry.TryGet(key, out var calculation));
        Assert.Null(calculation);
    }

    [Fact]
    public void List_returns_all_registered_operations()
    {
        var registry = CreateRegistry();

        var keys = registry.List().Select(o => o.Key).ToArray();

        Assert.Equal(2, keys.Length);
        Assert.Contains("combinedWith", keys);
        Assert.Contains("either", keys);
    }

    [Fact]
    public void Constructor_rejects_duplicate_keys()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new CalculationRegistry([new CombinedWithCalculation(), new CombinedWithCalculation()]));
    }
}
