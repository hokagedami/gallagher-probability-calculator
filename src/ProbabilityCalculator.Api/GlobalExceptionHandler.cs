using Microsoft.AspNetCore.Diagnostics;
using ProbabilityCalculator.Api.Contracts;

namespace ProbabilityCalculator.Api;

/// <summary>
/// Translates exceptions into the uniform <see cref="ApiResponse{T}"/> envelope so error
/// responses match the same shape as successful ones. Malformed request bodies (e.g. a
/// non-numeric value model binding cannot deserialize) become a 400; anything else is a 500.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ApiResponse<object> body;

        if (exception is BadHttpRequestException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            body = ApiResponse<object>.Fail(
                "The request body is missing or contains invalid values.",
                new Dictionary<string, string[]>
                {
                    ["request"] = ["Probabilities must be numbers between 0 and 1."],
                });
        }
        else
        {
            logger.LogError(exception, "Unhandled exception processing {Path}.", httpContext.Request.Path);
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            body = ApiResponse<object>.Fail("An unexpected error occurred.");
        }

        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }
}
