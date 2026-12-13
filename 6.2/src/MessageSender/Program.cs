using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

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

Console.WriteLine($"San sang gui toi queue '{QueueNames.TaskQueue}'. Nhap ten task (go 'exit' de thoat):");

var seq = 1;
while (true)
{
    Console.Write("> ");
    var taskName = Console.ReadLine();
    if (taskName is null || taskName.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (string.IsNullOrWhiteSpace(taskName))
    {
        continue;
    }

    var message = new TaskMessage(
        TaskId: $"TASK-{seq:0000}",
        TaskName: taskName.Trim(),
        Priority: 1,
        CreatedAt: DateTimeOffset.UtcNow);
    seq++;

    var json = JsonSerializer.Serialize(message);
    var body = Encoding.UTF8.GetBytes(json);

    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = message.TaskId,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: properties,
        body: body);

    Console.WriteLine($"[SENT] queue={QueueNames.TaskQueue} | body={json}");
}