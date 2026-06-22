using Microsoft.AspNetCore.Http.HttpResults;
using ProbabilityCalculator.Api.Contracts;
using ProbabilityCalculator.Api.Logging;
using ProbabilityCalculator.Core.Calculations;
using ProbabilityCalculator.Core.Interfaces;
using ProbabilityCalculator.Core.Validation;

namespace ProbabilityCalculator.Api.Endpoints;

/// <summary>
/// Maps the calculator HTTP surface. Kept out of Program.cs so the bootstrap stays thin
/// and the routes are versioned (<c>/api/v1</c>) for stable integration by other tools.
/// Every response is wrapped in the uniform <see cref="ApiResponse{T}"/> envelope.
/// </summary>
public static class CalculatorEndpoints
{
    public static IEndpointRouteBuilder MapCalculatorEndpoints(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1").WithTags("Calculator");

        v1.MapGet("/operations", (ICalculationRegistry registry) =>
                TypedResults.Ok(ApiResponse<IReadOnlyList<OperationDescriptor>>.Ok(registry.List())))
            .WithName("GetOperations")
            .WithSummary("Lists the available probability operations.");

        v1.MapPost("/calculations", CalculateAsync)
            .WithName("Calculate")
            .WithSummary("Runs a probability operation over two inputs.");

        return app;
    }

    private static async Task<Results<
        Ok<ApiResponse<CalculationResponse>>,
        BadRequest<ApiResponse<CalculationResponse>>>> CalculateAsync(
        CalculationRequest request,
        ICalculationRegistry registry,
        ICalculationLogger calculationLogger,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        // Resolve the operation first so an unknown key is reported alongside any input errors.
        if (string.IsNullOrWhiteSpace(request.Operation))
        {
            errors[nameof(request.Operation)] = ["'operation' is required."];
        }
        else if (!registry.TryGet(request.Operation, out _))
        {
            errors[nameof(request.Operation)] = [$"Unknown operation '{request.Operation}'."];
        }

        AddIfInvalid(errors, ProbabilityValidator.Validate(request.A, nameof(request.A)));
        AddIfInvalid(errors, ProbabilityValidator.Validate(request.B, nameof(request.B)));

        if (errors.Count > 0)
        {
            return TypedResults.BadRequest(
                ApiResponse<CalculationResponse>.Fail("One or more validation errors occurred.", errors));
        }

        // Safe: validated above.
        registry.TryGet(request.Operation!, out var calculation);
        var a = request.A!.Value;
        var b = request.B!.Value;
        var result = calculation!.Calculate(a, b);

        await calculationLogger.LogAsync(
            new CalculationLogEntry(timeProvider.GetUtcNow(), calculation.Key, a, b, result),
            cancellationToken);

        return TypedResults.Ok(
            ApiResponse<CalculationResponse>.Ok(new CalculationResponse(calculation.Key, a, b, result)));
    }

    private static void AddIfInvalid(IDictionary<string, string[]> errors, ProbabilityValidationResult result)
    {
        if (!result.IsValid)
        {
            errors[result.FieldName!] = [result.ErrorMessage!];
        }
    }
}
