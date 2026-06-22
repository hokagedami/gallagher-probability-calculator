namespace ProbabilityCalculator.Api.Logging;

/// <summary>
/// Records completed calculations to an audit log. Implementations must be best-effort:
/// a logging failure must never fail or block the calculation from the caller's point of view.
/// </summary>
public interface ICalculationLogger
{
    /// <summary>Appends an entry to the audit log. Never throws.</summary>
    Task LogAsync(CalculationLogEntry entry, CancellationToken cancellationToken = default);
}
