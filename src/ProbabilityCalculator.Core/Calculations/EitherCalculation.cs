using ProbabilityCalculator.Core.Interfaces;

namespace ProbabilityCalculator.Core.Calculations;

/// <summary>
/// Probability that at least one of two independent events occurs:
/// P(A) + P(B) − P(A) · P(B).
/// </summary>
public sealed class EitherCalculation : IProbabilityCalculation
{
    public string Key => "either";

    public string DisplayName => "Either";

    public decimal Calculate(decimal a, decimal b) => a + b - a * b;
}
