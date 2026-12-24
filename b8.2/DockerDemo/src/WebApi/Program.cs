using Microsoft.Extensions.Http.Resilience;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables(prefix: "DEMO_");
builder.Services.AddHealthChecks();

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";

builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
})
.AddStandardResilienceHandler(options =>
{
    options.Retry.MaxRetryAttempts = 3;
    options.Retry.Delay = TimeSpan.FromSeconds(1);
    options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
});

var app = builder.Build();

app.MapHealthChecks("/health");

app.MapGet("/api/config", (IConfiguration config, IHostEnvironment env) =>
    Results.Ok(new { BackendUrl = config["BackendUrl"], Environment = env.EnvironmentName }));

app.MapGet("/api/status", async (IHttpClientFactory httpClientFactory) =>
{
    var client = httpClientFactory.CreateClient("Backend");
    try
    {
        var response = await client.GetAsync("/health");
        return Results.Ok(new
        {
            Frontend = "running",
            BackendStatus = response.IsSuccessStatusCode ? "healthy" : "unhealthy",
            StatusCode = (int)response.StatusCode
        });
    }
    catch (Exception ex)
    {
        return Results.Ok(new
        {
            Frontend = "running",
            BackendStatus = "unreachable",
            Error = ex.Message
        });
    }
});

app.Run();