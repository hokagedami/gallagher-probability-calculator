namespace ProbabilityCalculator.Api.Contracts;

/// <summary>
/// Successful calculation result. Echoes the validated inputs so a caller (or another
/// internal tool integrating with this API) has a self-describing record of the request.
/// </summary>
public sealed record CalculationResponse(string Operation, decimal A, decimal B, decimal Result);
