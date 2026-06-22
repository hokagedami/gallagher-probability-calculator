namespace ProbabilityCalculator.Core.Validation;

/// <summary>
/// Validates that a value is a usable probability: a real number in [0, 1].
/// Returns a structured result rather than throwing, because an out-of-range
/// input is an expected client error, not an exceptional condition.
/// </summary>
public static class ProbabilityValidator
{
    public const decimal Minimum = 0m;
    public const decimal Maximum = 1m;

    /// <summary>
    /// Validates a probability. <paramref name="value"/> is nullable so a missing
    /// or unparseable input (which model binding surfaces as null) is reported with
    /// a clear message rather than silently treated as zero.
    /// </summary>
    public static ProbabilityValidationResult Validate(decimal? value, string fieldName)
    {
        if (value is null)
        {
            return ProbabilityValidationResult.Invalid(
                fieldName, $"'{fieldName}' is required and must be a number.");
        }

        if (value < Minimum || value > Maximum)
        {
            return ProbabilityValidationResult.Invalid(
                fieldName, $"'{fieldName}' must be a probability between {Minimum} and {Maximum} inclusive.");
        }

        return ProbabilityValidationResult.Valid(value.Value);
    }
}

/// <summary>Outcome of validating a single probability input.</summary>
public sealed record ProbabilityValidationResult
{
    private ProbabilityValidationResult(bool isValid, decimal value, string? fieldName, string? errorMessage)
    {
        IsValid = isValid;
        Value = value;
        FieldName = fieldName;
        ErrorMessage = errorMessage;
    }

    public bool IsValid { get; }

    /// <summary>The validated value; only meaningful when <see cref="IsValid"/> is true.</summary>
    public decimal Value { get; }

    /// <summary>The offending field name; only set when invalid.</summary>
    public string? FieldName { get; }

    /// <summary>Human-readable error; only set when invalid.</summary>
    public string? ErrorMessage { get; }

    public static ProbabilityValidationResult Valid(decimal value) =>
        new(true, value, null, null);

    public static ProbabilityValidationResult Invalid(string fieldName, string errorMessage) =>
        new(false, default, fieldName, errorMessage);
}
