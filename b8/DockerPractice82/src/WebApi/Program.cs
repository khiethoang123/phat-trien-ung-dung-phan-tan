using Microsoft.Extensions.Http.Resilience;

var builder = WebApplication.CreateBuilder(args);

// Bổ sung đọc biến môi trường có tiền tố DEMO_
builder.Configuration.AddEnvironmentVariables(prefix: "DEMO_");

// Đăng ký Health Check nội bộ
builder.Services.AddHealthChecks();

// Đọc địa chỉ Backend từ cấu hình
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";

// Đăng ký Named HttpClient "Backend" kèm Resilience (Timeout & Retry)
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

// 1. Endpoint kiểm tra sức khỏe của chính WebApi
app.MapHealthChecks("/health");

// 2. Endpoint trả về cấu hình đang áp dụng (BackendUrl và Environment)
app.MapGet("/api/config", (IConfiguration config, IHostEnvironment env) =>
{
    return Results.Ok(new
    {
        BackendUrl = config["BackendUrl"],
        Environment = env.EnvironmentName
    });
});

// 3. Endpoint gọi sang /health của Backend để kiểm tra kết nối
app.MapGet("/api/status", async (IHttpClientFactory httpClientFactory, ILogger<Program> logger) =>
{
    var client = httpClientFactory.CreateClient("Backend");
    var startTime = DateTime.UtcNow;

    try
    {
        var response = await client.GetAsync("/health");
        var elapsedMs = (DateTime.UtcNow - startTime).TotalMilliseconds;

        return Results.Ok(new
        {
            Frontend = "running",
            BackendStatus = response.IsSuccessStatusCode ? "healthy" : "unhealthy",
            StatusCode = (int)response.StatusCode,
            ElapsedMs = Math.Round(elapsedMs, 2)
        });
    }
    catch (Exception ex)
    {
        var elapsedMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
        logger.LogWarning(ex, "Không thể kết nối tới Backend sau {ElapsedMs} ms", elapsedMs);

        return Results.Ok(new
        {
            Frontend = "running",
            BackendStatus = "unreachable",
            Error = ex.Message,
            ElapsedMs = Math.Round(elapsedMs, 2)
        });
    }
});

app.Run();