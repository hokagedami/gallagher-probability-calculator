using System.Globalization;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProbabilityCalculator.Api.Logging;

namespace ProbabilityCalculator.Tests.Api;

public sealed class FileCalculationLoggerTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "calc-log-tests", Guid.NewGuid().ToString("N"));

    private FileCalculationLogger CreateLogger(string filePath, ILogger<FileCalculationLogger>? logger = null)
    {
        var options = Options.Create(new FileCalculationLoggerOptions { FilePath = filePath });
        var environment = new StubHostEnvironment { ContentRootPath = _root };
        return new FileCalculationLogger(options, environment, logger ?? NullLogger<FileCalculationLogger>.Instance);
    }

    [Fact]
    public async Task Writes_a_line_with_date_operation_inputs_and_result()
    {
        var path = Path.Combine(_root, "calc.log");
        var logger = CreateLogger(path);
        var timestamp = new DateTimeOffset(2026, 6, 17, 9, 30, 0, TimeSpan.Zero);

        await logger.LogAsync(new CalculationLogEntry(timestamp, "either", 0.5m, 0.5m, 0.75m));

        var line = Assert.Single(await File.ReadAllLinesAsync(path));
        var fields = line.Split(" | ");
        // date | operation | a | b | result — every field the brief asks for.
        Assert.Equal(timestamp, DateTimeOffset.Parse(fields[0], CultureInfo.InvariantCulture));
        Assert.Contains("operation=either", line);
        Assert.Contains("a=0.5", line);
        Assert.Contains("b=0.5", line);
        Assert.Contains("result=0.75", line);
    }

    [Fact]
    public async Task Appends_each_entry_on_its_own_line()
    {
        var path = Path.Combine(_root, "calc.log");
        var logger = CreateLogger(path);

        await logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "either", 0.1m, 0.2m, 0.28m));
        await logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "combinedWith", 0.1m, 0.2m, 0.02m));

        var lines = await File.ReadAllLinesAsync(path);
        Assert.Equal(2, lines.Length);
        Assert.Contains("operation=either", lines[0]);
        Assert.Contains("operation=combinedWith", lines[1]);
    }

    [Fact]
    public async Task Creates_missing_directories()
    {
        var path = Path.Combine(_root, "nested", "deeper", "calc.log");
        var logger = CreateLogger(path);

        await logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "either", 0m, 0m, 0m));

        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task Resolves_a_relative_path_against_the_content_root()
    {
        var logger = CreateLogger("logs/calc.log");

        await logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "either", 0m, 0m, 0m));

        Assert.True(File.Exists(Path.Combine(_root, "logs", "calc.log")));
    }

    [Fact]
    public async Task Logging_is_best_effort_when_the_write_fails()
    {
        // Point the log "directory" at an existing file so Directory.CreateDirectory throws.
        Directory.CreateDirectory(_root);
        var blocker = Path.Combine(_root, "blocker");
        await File.WriteAllTextAsync(blocker, "x");
        var capturing = new CapturingLogger<FileCalculationLogger>();
        var logger = CreateLogger(Path.Combine(blocker, "calc.log"), capturing);

        // Must not throw, and must surface the failure via ILogger.
        await logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "either", 0.5m, 0.5m, 0.75m));

        Assert.NotEmpty(capturing.Errors);
    }

    [Fact]
    public async Task Concurrent_writes_produce_intact_lines()
    {
        var path = Path.Combine(_root, "calc.log");
        var logger = CreateLogger(path);
        const int count = 50;

        await Task.WhenAll(Enumerable.Range(0, count).Select(i =>
            logger.LogAsync(new CalculationLogEntry(DateTimeOffset.UtcNow, "either", 0.5m, 0.5m, 0.75m))));

        var lines = await File.ReadAllLinesAsync(path);
        Assert.Equal(count, lines.Length);
        Assert.All(lines, line => Assert.Contains("result=0.75", line));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Errors { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
            {
                Errors.Add(formatter(state, exception));
            }
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }
}
