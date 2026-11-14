var builder = WebApplication.CreateBuilder(args);

// Đăng ký GreetingService vào DI container
builder.Services.AddSingleton<GreetingService>();

var app = builder.Build();

// 1. Endpoint kiểm tra thông tin ứng dụng
app.MapGet("/", () => Results.Ok(new {
    application = "BasicWebApi",
    message = "ASP.NET Core Web API is running."
}));

// 2. Endpoint nhận tham số từ Route (name) và Query string (language)
app.MapGet("/api/hello/{name}", (string name, string? language) => {
    var message = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase)
        ? $"Hello, {name}!"
        : $"Xin chào, {name}!";

    return Results.Ok(new GreetingResponse(message));
});

// 3. Endpoint POST nhận dữ liệu JSON (Model binding với CreateGreetingRequest) và DI service
app.MapPost("/api/greetings", (CreateGreetingRequest request, GreetingService service) => {
    if (string.IsNullOrWhiteSpace(request.Name)) {
        return Results.BadRequest(new ApiError("Name must not be empty."));
    }

    var storedGreeting = service.Create(request.Name.Trim());
    return Results.Created($"/api/greetings/{storedGreeting.Id}", storedGreeting);
});

app.Run();

// --- Định nghĩa các record và lớp dịch vụ theo Mã nguồn 1.4 ---

public sealed record ApiError(string Message);

public sealed record StoredGreeting(int Id, string Name, DateTimeOffset CreatedAt);

public sealed record GreetingResponse(string Message);

public sealed record CreateGreetingRequest(string Name);

public sealed class GreetingService 
{
    private int _lastId;

    public StoredGreeting Create(string name) =>
        new(Interlocked.Increment(ref _lastId), name, DateTimeOffset.UtcNow);
}