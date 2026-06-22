using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ProbabilityCalculator.Tests.Api;

public class CalculatorApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public CalculatorApiTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("combinedWith", 0.5, 0.5, 0.25)]
    [InlineData("either", 0.5, 0.5, 0.75)]
    public async Task Post_valid_request_returns_enveloped_result(string operation, decimal a, decimal b, decimal expected)
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation, a, b });

        response.EnsureSuccessStatusCode();
        var body = await ReadEnvelope<CalculationResponseDto>(response);

        Assert.True(body.Success);
        Assert.Null(body.Error);
        Assert.NotNull(body.Data);
        Assert.Equal(operation, body.Data!.Operation);
        Assert.Equal(expected, body.Data.Result);
    }

    [Fact]
    public async Task Post_out_of_range_probability_returns_400_envelope_naming_field()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "either", a = 1.1m, b = 0.5m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadEnvelope<CalculationResponseDto>(response);

        Assert.False(body.Success);
        Assert.Null(body.Data);
        Assert.NotNull(body.Error);
        Assert.True(body.Error!.Fields!.ContainsKey("A"));
    }

    [Fact]
    public async Task Post_missing_field_returns_400_envelope_naming_field()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "either", a = 0.5m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadEnvelope<CalculationResponseDto>(response);

        Assert.False(body.Success);
        Assert.True(body.Error!.Fields!.ContainsKey("B"));
    }

    [Fact]
    public async Task Post_non_numeric_field_returns_400_envelope()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            "/api/v1/calculations",
            new StringContent("""{"operation":"either","a":"abc","b":0.5}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadEnvelope<CalculationResponseDto>(response);
        Assert.False(body.Success);
        Assert.NotNull(body.Error);
    }

    [Fact]
    public async Task Post_unknown_operation_returns_400_envelope()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "nope", a = 0.5m, b = 0.5m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadEnvelope<CalculationResponseDto>(response);

        Assert.False(body.Success);
        Assert.True(body.Error!.Fields!.ContainsKey("Operation"));
    }

    [Fact]
    public async Task Get_operations_returns_enveloped_contract()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/operations");
        response.EnsureSuccessStatusCode();
        var body = await ReadEnvelope<List<OperationDto>>(response);

        Assert.True(body.Success);
        Assert.NotNull(body.Data);
        var keys = body.Data!.Select(o => o.Key).ToArray();
        Assert.Contains("combinedWith", keys);
        Assert.Contains("either", keys);
        Assert.All(body.Data, o => Assert.False(string.IsNullOrWhiteSpace(o.DisplayName)));
    }

    [Fact]
    public async Task Get_health_returns_200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Success_response_echoes_the_inputs()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "combinedWith", a = 0.2m, b = 0.3m });

        var body = await ReadEnvelope<CalculationResponseDto>(response);
        Assert.Equal("combinedWith", body.Data!.Operation);
        Assert.Equal(0.2m, body.Data.A);
        Assert.Equal(0.3m, body.Data.B);
        Assert.Equal(0.06m, body.Data.Result);
    }

    [Fact]
    public async Task Operation_key_is_case_insensitive()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "EITHER", a = 0.5m, b = 0.5m });

        response.EnsureSuccessStatusCode();
        var body = await ReadEnvelope<CalculationResponseDto>(response);
        Assert.True(body.Success);
        Assert.Equal(0.75m, body.Data!.Result);
    }

    [Fact]
    public async Task Both_invalid_fields_are_reported_together()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "either", a = 2m, b = -1m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadEnvelope<CalculationResponseDto>(response);
        Assert.True(body.Error!.Fields!.ContainsKey("A"));
        Assert.True(body.Error.Fields.ContainsKey("B"));
    }

    [Fact]
    public async Task Responses_are_json()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "either", a = 0.5m, b = 0.5m });

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Wrong_method_on_calculations_returns_405()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/calculations");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_route_returns_404()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ApiResponseDto<T>> ReadEnvelope<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponseDto<T>>(JsonOptions);
        Assert.NotNull(body);
        return body!;
    }

    private sealed record ApiResponseDto<T>(bool Success, T? Data, ApiErrorDto? Error);

    private sealed record ApiErrorDto(string Message, Dictionary<string, string[]>? Fields);

    private sealed record CalculationResponseDto(string Operation, decimal A, decimal B, decimal Result);

    private sealed record OperationDto(string Key, string DisplayName);
}
