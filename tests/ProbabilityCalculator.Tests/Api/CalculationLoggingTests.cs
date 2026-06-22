using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ProbabilityCalculator.Tests.Api;

/// <summary>
/// End-to-end check that a successful calculation is written to the audit log through the
/// real DI-wired <c>FileCalculationLogger</c>, with the log path overridden to a temp file.
/// </summary>
public sealed class CalculationLoggingTests : IDisposable
{
    private readonly string _logPath =
        Path.Combine(Path.GetTempPath(), "calc-api-log", Guid.NewGuid().ToString("N") + ".log");

    [Fact]
    public async Task Successful_calculation_is_appended_to_the_audit_log()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["CalculationLog:FilePath"] = _logPath,
                })));

        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/calculations", new { operation = "either", a = 0.5m, b = 0.5m });
        response.EnsureSuccessStatusCode();

        // The endpoint awaits the log write before responding, so the line is present now.
        var line = Assert.Single(await File.ReadAllLinesAsync(_logPath));
        Assert.Contains("operation=either", line);
        Assert.Contains("result=0.75", line);
    }

    public void Dispose()
    {
        if (File.Exists(_logPath))
        {
            File.Delete(_logPath);
        }
    }
}
