namespace ProbabilityCalculator.Api.Logging;

/// <summary>Configuration for <see cref="FileCalculationLogger"/>, bound from the "CalculationLog" section.</summary>
public sealed class FileCalculationLoggerOptions
{
    public const string SectionName = "CalculationLog";

    /// <summary>Path to the audit log file. Relative paths resolve against the content root.</summary>
    public string FilePath { get; set; } = "logs/calculations.log";
}
