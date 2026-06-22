namespace ProbabilityCalculator.Api.Logging;

/// <summary>A single audit record describing one completed calculation.</summary>
public sealed record CalculationLogEntry(
    DateTimeOffset TimestampUtc,
    string Operation,
    decimal A,
    decimal B,
    decimal Result);
