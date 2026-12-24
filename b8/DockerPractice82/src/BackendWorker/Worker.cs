namespace BackendWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private int _taskCount = 0;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pid = Environment.ProcessId;
        _logger.LogInformation("Worker bắt đầu chạy với PID={PID}", pid);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _taskCount++;
                _logger.LogInformation(
                    "Đang xử lý tác vụ | PID: {PID} | TaskCount: {TaskCount} | Time: {Time}",
                    pid, _taskCount, DateTimeOffset.Now);

                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Bỏ qua ngoại lệ khi token hủy được kích hoạt bình thường
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker đang dừng an toàn. Tổng số tác vụ đã xử lý: {TaskCount}", _taskCount);
        return base.StopAsync(cancellationToken);
    }
}