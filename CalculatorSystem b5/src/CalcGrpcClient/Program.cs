using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 5.2.4: Tạo kênh gRPC
using var channel = GrpcChannel.ForAddress(serverUrl);

// Tạo client từ kênh
var client = new Calculator.CalculatorClient(channel);

Console.WriteLine($"Da ket noi den CalcGrpcService tai {serverUrl}.\n");

// Gọi Add
var addReply = await client.AddAsync(
    new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Add(10, 20) = {addReply.Result}");

// Gọi Multiply
var mulReply = await client.MultiplyAsync(
    new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {mulReply.Result}");

// Gọi Divide thành công
var divReply = await client.DivideAsync(
    new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {divReply.Result}");

// Gọi Divide chia cho 0
try
{
    await client.DivideAsync(
        new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine(
        $"Divide(10, 0) -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
}

// Deadline đã hết hạn
try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (
    ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine(
        $"Add voi deadline qua khu -> Loi RPC: {ex.StatusCode}");
}

// Hủy yêu cầu bằng CancellationToken
using var cts = new CancellationTokenSource();
cts.Cancel();

try
{
    await client.AddAsync(
        new CalcRequest { A = 3, B = 4 },
        cancellationToken: cts.Token);
}
catch (RpcException ex) when (
    ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine(
        $"Add bi huy -> Loi RPC: {ex.StatusCode}");
}

Console.WriteLine("\nHoan tat.");