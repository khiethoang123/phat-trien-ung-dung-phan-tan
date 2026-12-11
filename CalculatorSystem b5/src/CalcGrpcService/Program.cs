using CalcGrpcService.Services;

var builder = WebApplication.CreateBuilder(args);

// 5.2.3: Đăng ký dịch vụ gRPC vào container DI
builder.Services.AddGrpc();

var app = builder.Build();

// 5.2.3: Ánh xạ dịch vụ gRPC vào tuyến HTTP/2
app.MapGrpcService<CalculatorService>();

app.MapGet("/", () =>
    "CalcGrpcService dang chay. Dung CalcGrpcClient de goi cac phuong thuc.");

app.Run();