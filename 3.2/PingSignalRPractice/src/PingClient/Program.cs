using Microsoft.AspNetCore.SignalR.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 3.2.3: Xây dựng kết nối SignalR
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{serverUrl}/hubs/ping")
    .WithAutomaticReconnect() // 3.2.5: Tự động kết nối lại
    .Build();

// 3.2.3: Đăng ký các hàm xử lý thông điệp từ máy chủ
connection.On<string>("EchoResponse", msg =>
    Console.WriteLine($"[Echo] {msg}"));

connection.On<string>("BroadcastMessage", msg =>
    Console.WriteLine($"[Broadcast] {msg}"));

connection.On<string>("GroupMessage", msg =>
    Console.WriteLine($"[Group] {msg}"));

connection.On<string>("SystemMessage", msg =>
    Console.WriteLine($"[System] {msg}"));

// 3.2.5: Đăng ký sự kiện vòng đời phía máy khách
connection.Reconnecting += _ =>
{
    Console.WriteLine("[Lifecycle] Dang ket noi lai...");
    return Task.CompletedTask;
};

connection.Closed += _ =>
{
    Console.WriteLine("[Lifecycle] Ket noi da dong.");
    return Task.CompletedTask;
};

try
{
    // 3.2.3: Mở kết nối
    await connection.StartAsync();
    Console.WriteLine("Da ket noi den PingApi.\n");

    // 3.2.2: Gọi phương thức Echo trên hub
    await connection.InvokeAsync("Echo", "Xin chao SignalR");
    await Task.Delay(500);

    // 3.2.4: Tham gia nhóm
    await connection.InvokeAsync("JoinGroup", "lop-hoc-01");
    await Task.Delay(500);

    // 3.2.4: Gửi thông điệp tới nhóm
    await connection.InvokeAsync("SendToGroup", "lop-hoc-01", "Thong bao tu thanh vien");
    await Task.Delay(500);

    // 3.2.4: Gửi broadcast tới tất cả máy khách
    await connection.InvokeAsync("Broadcast", "Xin chao tat ca moi nguoi");
}
catch (Exception ex)
{
    Console.WriteLine($"[Error] Loi ket noi: {ex.Message}");
}

Console.WriteLine("\nDang cho thong diep... Nhan phim bat ky de thoat.");
Console.ReadKey();