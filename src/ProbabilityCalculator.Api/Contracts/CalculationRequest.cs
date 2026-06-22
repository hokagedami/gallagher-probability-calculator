namespace ProbabilityCalculator.Api.Contracts;

/// <summary>
/// Incoming calculation request. <see cref="A"/> and <see cref="B"/> are nullable on
/// purpose: a missing or non-numeric value binds to null instead of silently defaulting
/// to 0, so the API can return a clear validation error naming the offending field.
/// </summary>
public sealed record CalculationRequest
{
    /// <summary>The operation key, e.g. "combinedWith" or "either".</summary>
    public string? Operation { get; init; }

    /// <summary>Probability A (expected 0–1).</summary>
    public decimal? A { get; init; }

    /// <summary>Probability B (expected 0–1).</summary>
    public decimal? B { get; init; }
}
