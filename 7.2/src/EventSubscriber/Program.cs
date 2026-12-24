using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var rawPattern = args.Length > 0 ? args[0] : "order.*";
var rabbitPattern = rawPattern == "##" ? "#" : rawPattern;

var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false
);

var safeTag = rawPattern
    .Replace("*", "star")
    .Replace("#", "hash")
    .Replace(".", "_");

var queueDeclare = await channel.QueueDeclareAsync(
    queue: $"sub.{safeTag}.{Guid.NewGuid():N}",
    durable: false,
    exclusive: true,
    autoDelete: true
);

await channel.QueueBindAsync(
    queue: queueDeclare.QueueName,
    exchange: EventNames.Exchange,
    routingKey: rabbitPattern
);

var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.Span);
        var evt = JsonSerializer.Deserialize<DemoEvent>(json);

        if (evt is null || string.IsNullOrWhiteSpace(evt.EventId))
        {
            Console.WriteLine($"[INVALID] Bỏ qua payload rỗng/thiếu EventId | DeliveryTag={ea.DeliveryTag}");
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        if (!processedIds.TryAdd(evt.EventId, 1))
        {
            Console.WriteLine($"[DUPLICATE-SKIP] Pattern='{rawPattern}' bỏ qua EventId={evt.EventId}");
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            return;
        }

        Console.WriteLine($"[RECEIVED] Pattern='{rawPattern}' | RoutingKey='{ea.RoutingKey}' | EventId={evt.EventId} | Ver={evt.Version} | Msg={evt.Message}");
        await Task.Delay(300);
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[JSON-ERROR] {ex.Message} | DeliveryTag={ea.DeliveryTag}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
    }
};

await channel.BasicConsumeAsync(
    queue: queueDeclare.QueueName,
    autoAck: false,
    consumer: consumer
);

Console.WriteLine($"Subscriber đang chạy với pattern '{rawPattern}' (AMQP binding '{rabbitPattern}'), Queue='{queueDeclare.QueueName}'. Nhấn Ctrl+C để dừng.");
await Task.Delay(Timeout.Infinite);