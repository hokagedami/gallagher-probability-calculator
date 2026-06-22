namespace ProbabilityCalculator.Core.Interfaces;

/// <summary>
/// A single probability operation. Each operation is a self-contained strategy:
/// adding a new calculation means adding one implementation of this interface and
/// registering it with the DI container — no existing code needs to change.
/// </summary>
public interface IProbabilityCalculation
{
    /// <summary>Stable machine key used by the API/clients (e.g. "combinedWith").</summary>
    string Key { get; }

    /// <summary>Human-friendly name for display in a UI (e.g. "Combined with").</summary>
    string DisplayName { get; }

    /// <summary>
    /// Computes the operation over two probabilities. Inputs are assumed to be
    /// already validated (each in the range [0, 1]); see <c>ProbabilityValidator</c>.
    /// </summary>
    decimal Calculate(decimal a, decimal b);
}
