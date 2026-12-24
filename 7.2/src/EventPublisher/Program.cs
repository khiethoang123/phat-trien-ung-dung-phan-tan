using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var hostName = args.Length > 0 ? args[0] : "localhost";
var factory = new ConnectionFactory { HostName = hostName };

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false
);

var menu = new Dictionary<string, (string RoutingKey, string DefaultMessage)>
{
    ["1"] = (RoutingKeys.OrderCreated, "Đơn hàng mới được tạo"),
    ["2"] = (RoutingKeys.OrderPaid, "Đơn hàng đã thanh toán"),
    ["3"] = (RoutingKeys.OrderItemShipped, "Một mặt hàng trong đơn đã giao (3 phân đoạn)"),
    ["4"] = (RoutingKeys.UserRegistered, "Người dùng mới đăng ký tài khoản"),
    ["5"] = (RoutingKeys.UserUpdated, "Thông tin người dùng được cập nhật")
};

var counter = 0;

while (true)
{
    Console.WriteLine("\n=== EVENT PUBLISHER ===");
    Console.WriteLine("1. order.created");
    Console.WriteLine("2. order.paid");
    Console.WriteLine("3. order.item.shipped (multi-segment)");
    Console.WriteLine("4. user.registered");
    Console.WriteLine("5. user.updated");
    Console.WriteLine("Hoac nhap truc tiep routing key (vd: order.created), hoac 'exit' de thoat:");
    Console.Write("> ");

    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

    string routingKey;
    string message;

    if (menu.TryGetValue(input, out var item))
    {
        routingKey = item.RoutingKey;
        message = item.DefaultMessage;
    }
    else
    {
        routingKey = input;
        message = $"Sự kiện tùy chỉnh cho {routingKey}";
    }

    counter++;
    var eventId = $"EVT-{counter:D4}";
    var evt = new DemoEvent(
        EventId: eventId,
        EventType: routingKey,
        Message: message,
        Version: "1.0",
        Timestamp: DateTimeOffset.UtcNow
    );

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
    var props = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = evt.EventId,
        Type = evt.EventType,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: routingKey,
        mandatory: false,
        basicProperties: props,
        body: body
    );

    Console.WriteLine($"[PUBLISHED] EventId={evt.EventId} | RoutingKey={routingKey} | Message={evt.Message}");
}