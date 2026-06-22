using ProbabilityCalculator.Core.Interfaces;

namespace ProbabilityCalculator.Core.Calculations;

/// <summary>
/// Probability that both independent events occur: P(A) · P(B).
/// </summary>
public sealed class CombinedWithCalculation : IProbabilityCalculation
{
    public string Key => "combinedWith";

    public string DisplayName => "Combined with";

    public decimal Calculate(decimal a, decimal b) => a * b;
}
