namespace ProbabilityCalculator.Core.Calculations;

/// <summary>
/// Lightweight description of an available operation, used to drive the
/// frontend's operation selector without leaking the calculation implementations.
/// </summary>
public sealed record OperationDescriptor(string Key, string DisplayName);
