using ProbabilityCalculator.Api;
using ProbabilityCalculator.Api.Endpoints;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog becomes the backend for Microsoft.Extensions.Logging: every ILogger<T> call
// (including the global exception handler and the audit logger) flows through these sinks.
// Console + File come from the "Serilog" config section; the Seq sink is added when
// "Seq:ServerUrl" is configured (docker-compose / production), so local runs work with or
// without Seq present.
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services);

    var seqUrl = context.Configuration["Seq:ServerUrl"];
    if (!string.IsNullOrWhiteSpace(seqUrl))
    {
        configuration.WriteTo.Seq(seqUrl);
    }
});

builder.Services.AddCalculatorServices(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddOpenApi();

// Envelope all errors in the uniform ApiResponse shape (see GlobalExceptionHandler).
// AddProblemDetails only satisfies the exception-handler middleware's required fallback;
// the handler handles every exception, so the ProblemDetails fallback never fires.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

// Structured request logging (method, path, status, elapsed) through Serilog.
app.UseSerilogRequestLogging();

// OpenAPI document + Swagger UI for interactive docs and integration by other tools.
app.MapOpenApi(); // serves the OpenAPI document at /openapi/v1.json
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Probability Calculator v1");
    options.RoutePrefix = "swagger"; // UI available at /swagger
});

app.UseCors(DependencyInjection.CorsPolicyName);

// Liveness/readiness probe for load balancers and uptime monitoring. The service has no
// external dependencies, so a single liveness check is sufficient.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");

app.MapCalculatorEndpoints();

app.Run();

// Exposed so the integration test project can drive the API via WebApplicationFactory.
public partial class Program;
