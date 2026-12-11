using CryptoMonitor.Analysis;
using CryptoMonitor.Functions.Configuration;
using CryptoMonitor.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddApplicationInsightsTelemetryWorkerService().ConfigureFunctionsApplicationInsights();

builder.Services.AddAnalysis();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services
    .AddOptions<MarketMonitorOptions>()
    .Bind(builder.Configuration.GetSection(MarketMonitorOptions.SectionName))
    .Validate(options => options.HasValidBaseAssets, "At least one valid base asset must be configured.")
    .ValidateOnStart();

builder.Build().Run();
