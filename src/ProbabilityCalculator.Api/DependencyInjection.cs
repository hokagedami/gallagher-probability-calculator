using ProbabilityCalculator.Api.Logging;
using ProbabilityCalculator.Core.Calculations;
using ProbabilityCalculator.Core.Interfaces;

namespace ProbabilityCalculator.Api;

/// <summary>
/// Composition root helpers. Each probability operation is registered as an
/// <see cref="IProbabilityCalculation"/>; adding a new one is a single line here.
/// </summary>
public static class DependencyInjection
{
    public const string CorsPolicyName = "FrontendCors";

    extension(IServiceCollection services)
    {
        public void AddCalculatorServices(IConfiguration configuration)
        {
            // Calculation strategies — register additional operations here.
            services.AddSingleton<IProbabilityCalculation, CombinedWithCalculation>();
            services.AddSingleton<IProbabilityCalculation, EitherCalculation>();
            services.AddSingleton<ICalculationRegistry, CalculationRegistry>();

            // Best-effort audit logging to a text file.
            services.Configure<FileCalculationLoggerOptions>(
                configuration.GetSection(FileCalculationLoggerOptions.SectionName));
            services.AddSingleton<ICalculationLogger, FileCalculationLogger>();

            // Testable clock.
            services.AddSingleton(TimeProvider.System);
        }

        /// <summary>
        /// CORS for the SPA. Allowed origins come from the "Cors:AllowedOrigins" config array so
        /// dev and production (CDN/front-door) origins are configured, never hardcoded.
        /// </summary>
        public void AddFrontendCors(IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            services.AddCors(options =>
            {
                options.AddPolicy(CorsPolicyName, policy =>
                {
                    if (allowedOrigins.Length > 0)
                    {
                        policy.WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    }
                });
            });
        }
    }
}
