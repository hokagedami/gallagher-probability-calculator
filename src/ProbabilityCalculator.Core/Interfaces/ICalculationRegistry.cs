using System.Diagnostics.CodeAnalysis;
using ProbabilityCalculator.Core.Calculations;

namespace ProbabilityCalculator.Core.Interfaces;

/// <summary>
/// Resolves operations by key and lists the operations available to clients.
/// This keyed lookup is what lets the engine dispatch without a growing
/// switch/if-else as more calculations are added.
/// </summary>
public interface ICalculationRegistry
{
    /// <summary>All available operations, as lightweight descriptors for clients.</summary>
    IReadOnlyList<OperationDescriptor> List();

    /// <summary>
    /// Attempts to resolve a calculation by its key. Returns false (rather than
    /// throwing) for unknown keys, so callers can map this to a clean 400.
    /// </summary>
    bool TryGet(string key, [NotNullWhen(true)] out IProbabilityCalculation? calculation);
}
