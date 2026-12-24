namespace BackendWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private int _taskCount = 0;

    public Worker(ILogger<Worker> logger) => _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pid = Environment.ProcessId;
        while (!stoppingToken.IsCancellationRequested)
        {
            _taskCount++;
            _logger.LogInformation("PID={PID} | TaskCount={TaskCount} | Time={Time}",
                pid, _taskCount, DateTimeOffset.Now);
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker dung an toan. Tong TaskCount={TaskCount}", _taskCount);
        return base.StopAsync(cancellationToken);
    }
}