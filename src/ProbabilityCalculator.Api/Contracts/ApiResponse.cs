namespace ProbabilityCalculator.Api.Contracts;

/// <summary>
/// Uniform envelope wrapping every API response. Clients always parse the same shape:
/// <c>success</c> indicates the outcome, <c>data</c> carries the payload on success, and
/// <c>error</c> carries a structured error on failure (the other is null). HTTP status
/// codes are still set correctly alongside the envelope.
/// </summary>
public sealed record ApiResponse<T>
{
    public required bool Success { get; init; }
    public T? Data { get; init; }
    public ApiError? Error { get; init; }

    public static ApiResponse<T> Ok(T data) => new() { Success = true, Data = data };

    public static ApiResponse<T> Fail(ApiError error) => new() { Success = false, Error = error };

    public static ApiResponse<T> Fail(string message, IReadOnlyDictionary<string, string[]>? fields = null) =>
        Fail(new ApiError { Message = message, Fields = fields });
}

/// <summary>Structured error detail returned in the <c>error</c> slot of <see cref="ApiResponse{T}"/>.</summary>
public sealed record ApiError
{
    /// <summary>Human-readable summary of what went wrong.</summary>
    public required string Message { get; init; }

    /// <summary>Optional per-field validation messages, keyed by field name.</summary>
    public IReadOnlyDictionary<string, string[]>? Fields { get; init; }
}
