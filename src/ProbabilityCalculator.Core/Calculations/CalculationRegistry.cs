using System.Diagnostics.CodeAnalysis;
using ProbabilityCalculator.Core.Interfaces;

namespace ProbabilityCalculator.Core.Calculations;

/// <summary>
/// Default registry backed by the set of <see cref="IProbabilityCalculation"/>
/// instances supplied by DI. Keys are matched case-insensitively for client
/// convenience; duplicate keys are rejected eagerly so misconfiguration fails fast.
/// </summary>
public sealed class CalculationRegistry : ICalculationRegistry
{
    private readonly IReadOnlyDictionary<string, IProbabilityCalculation> _byKey;

    public CalculationRegistry(IEnumerable<IProbabilityCalculation> calculations)
    {
        ArgumentNullException.ThrowIfNull(calculations);

        var map = new Dictionary<string, IProbabilityCalculation>(StringComparer.OrdinalIgnoreCase);
        foreach (var calculation in calculations)
        {
            if (!map.TryAdd(calculation.Key, calculation))
            {
                throw new InvalidOperationException(
                    $"Duplicate calculation key '{calculation.Key}' registered.");
            }
        }

        _byKey = map;
    }

    public IReadOnlyList<OperationDescriptor> List() =>
        _byKey.Values
            .Select(c => new OperationDescriptor(c.Key, c.DisplayName))
            .OrderBy(o => o.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public bool TryGet(string key, [NotNullWhen(true)] out IProbabilityCalculation? calculation)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            calculation = null;
            return false;
        }

        return _byKey.TryGetValue(key, out calculation);
    }
}
