using System.Globalization;
using Microsoft.Extensions.Options;

namespace ProbabilityCalculator.Api.Logging;

/// <summary>
/// Appends calculation records to a text file, one line per calculation. Writes are
/// serialised with an async lock so concurrent requests don't interleave or corrupt lines.
///
/// Logging is best-effort: any IO failure is caught and surfaced via <see cref="ILogger"/>
/// without propagating, so the calculation result is always returned to the caller.
///
/// At higher scale the synchronous file append would be replaced by an in-process queue
/// (e.g. System.Threading.Channels) draining to a background writer, or by a centralized
/// logging sink — see the README. The interface stays the same.
/// </summary>
public sealed class FileCalculationLogger : ICalculationLogger
{
    private readonly string _filePath;
    private readonly ILogger<FileCalculationLogger> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public FileCalculationLogger(
        IOptions<FileCalculationLoggerOptions> options,
        IHostEnvironment environment,
        ILogger<FileCalculationLogger> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var configuredPath = options.Value.FilePath;
        _filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);
    }

    public async Task LogAsync(CalculationLogEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            var line = Format(entry);

            await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.AppendAllTextAsync(_filePath, line + Environment.NewLine, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch (Exception ex)
        {
            // Best-effort: never let audit logging break a calculation.
            _logger.LogError(ex, "Failed to write calculation audit entry to {FilePath}.", _filePath);
        }
    }

    private static string Format(CalculationLogEntry e) => string.Create(
        CultureInfo.InvariantCulture,
        $"{e.TimestampUtc:O} | operation={e.Operation} | a={e.A} | b={e.B} | result={e.Result}");
}
