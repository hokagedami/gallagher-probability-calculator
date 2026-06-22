using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProbabilityCalculator.Api;

namespace ProbabilityCalculator.Tests.Api;

public class GlobalExceptionHandlerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static DefaultHttpContext CreateContext() => new()
    {
        Response = { Body = new MemoryStream() },
        RequestServices = new ServiceCollection().BuildServiceProvider(),
    };

    [Fact]
    public async Task Bad_request_becomes_a_400_envelope()
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
        var context = CreateContext();

        var handled = await handler.TryHandleAsync(
            context, new BadHttpRequestException("malformed"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        var body = await ReadEnvelope(context);
        Assert.False(body.Success);
        Assert.NotNull(body.Error);
        Assert.NotNull(body.Error!.Fields);
        Assert.True(body.Error.Fields!.ContainsKey("request"));
    }

    [Fact]
    public async Task Unexpected_exception_becomes_a_500_envelope()
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
        var context = CreateContext();

        var handled = await handler.TryHandleAsync(
            context, new InvalidOperationException("boom"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        var body = await ReadEnvelope(context);
        Assert.False(body.Success);
        Assert.NotNull(body.Error);
        Assert.False(string.IsNullOrWhiteSpace(body.Error!.Message));
    }

    private static async Task<EnvelopeDto> ReadEnvelope(HttpContext context)
    {
        context.Response.Body.Position = 0;
        var dto = await JsonSerializer.DeserializeAsync<EnvelopeDto>(context.Response.Body, JsonOptions);
        Assert.NotNull(dto);
        return dto!;
    }

    private sealed record EnvelopeDto(bool Success, object? Data, ErrorDto? Error);

    private sealed record ErrorDto(string Message, Dictionary<string, string[]>? Fields);
}
