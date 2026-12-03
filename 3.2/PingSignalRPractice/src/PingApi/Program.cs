using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// 3.2.1: Đăng ký SignalR vào container dịch vụ
builder.Services.AddSignalR();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "PingApi", status = "running" }));

// 3.2.1: Ánh xạ hub vào một tuyến
app.MapHub<PingHub>("/hubs/ping");

// ĐẶT app.Run() Ở CUỐI CÙNG (sau khi đã map hub và endpoint xong)
app.Run();

// 3.2.2: Lớp hub – điểm giao tiếp thời gian thực giữa máy chủ và máy khách
sealed class PingHub : Hub
{
    // Máy khách gọi Echo, máy chủ phản hồi riêng cho máy khách đó
    public async Task Echo(string message)
    {
        await Clients.Caller.SendAsync("EchoResponse", $"Echo: {message}");
    }

    // 3.2.4: Gửi thông điệp tới tất cả máy khách đang kết nối
    public async Task Broadcast(string message)
    {
        await Clients.All.SendAsync("BroadcastMessage", message);
    }

    // 3.2.4: Tham gia một nhóm
    public async Task JoinGroup(string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        await Clients.Group(groupName).SendAsync("GroupMessage", 
            $"{Context.ConnectionId[..8]} da tham gia nhom {groupName}");
    }

    // 3.2.4: Gửi thông điệp tới một nhóm cụ thể
    public async Task SendToGroup(string groupName, string message)
    {
        await Clients.Group(groupName).SendAsync("GroupMessage", message);
    }

    // 3.2.5: Vòng đời kết nối – được gọi khi máy khách kết nối
    public override async Task OnConnectedAsync()
    {
        await Clients.All.SendAsync("SystemMessage", 
            $"Client {Context.ConnectionId[..8]} da ket noi.");
        await base.OnConnectedAsync();
    }

    // 3.2.5: Vòng đời kết nối – được gọi khi máy khách ngắt kết nối
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await Clients.All.SendAsync("SystemMessage", 
            $"Client {Context.ConnectionId[..8]} da ngat ket noi.");
        await base.OnDisconnectedAsync(exception);
    }
}