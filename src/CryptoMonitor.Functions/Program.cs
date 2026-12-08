using CryptoMonitor.Analysis;
using CryptoMonitor.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddApplicationInsightsTelemetryWorkerService().ConfigureFunctionsApplicationInsights();

builder.Services.AddAnalysis();
builder.Services.AddInfrastructure(builder.Configuration);


builder.Build().Run();
