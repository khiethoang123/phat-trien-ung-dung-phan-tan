using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = hostName,
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
    TaskMessage? task;

    try
    {
        task = JsonSerializer.Deserialize<TaskMessage>(json);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(
            eventArgs.DeliveryTag,
            multiple: false,
            requeue: false);
        return;
    }

    if (task is null)
    {
        await channel.BasicNackAsync(
            eventArgs.DeliveryTag,
            multiple: false,
            requeue: false);
        return;
    }

    Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss}] Dang xu ly {task.TaskId}: {task.TaskName} (Priority={task.Priority}) | raw={json}");

    // Gia lap loi an toan khi go ten task bat dau bang "fail:" (requeue: false)
    if (task.TaskName.StartsWith("fail:", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"[NACK] Tu choi {task.TaskId} do loi gia lap.");
        await channel.BasicNackAsync(
            eventArgs.DeliveryTag,
            multiple: false,
            requeue: false);
        return;
    }

    await Task.Delay(TimeSpan.FromSeconds(1));
    await channel.BasicAckAsync(
        eventArgs.DeliveryTag,
        multiple: false);
    Console.WriteLine($"[ACK] Hoan tat {task.TaskId}");
};

await channel.BasicConsumeAsync(
    queue: QueueNames.TaskQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"Dang lang nghe queue '{QueueNames.TaskQueue}'. Nhan Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);