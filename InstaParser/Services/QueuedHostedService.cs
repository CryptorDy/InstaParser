namespace InstaParser.Services;

public class QueuedHostedService : BackgroundService
{
    private readonly ILogger<QueuedHostedService> _logger;
    private readonly IBackgroundTaskQueue _taskQueue;
    private readonly IServiceProvider _serviceProvider;

    public QueuedHostedService(IBackgroundTaskQueue taskQueue, ILogger<QueuedHostedService> logger, IServiceProvider serviceProvider)
    {
        _taskQueue = taskQueue;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Сервис обработки очереди запущен.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var workItem = await _taskQueue.DequeueBackgroundWorkItemAsync(stoppingToken);
                
                _logger.LogInformation("New background task dequeued.");

                _ = Task.Run(async () =>
                {
                    try
                    {
                        // workItem is now a delegate that encapsulates the work
                        await workItem(_serviceProvider, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error occurred executing a background task.");
                    }
                }, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Исключение при штатной остановке сервиса
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении задания из очереди.");
            }
        }
        
        _logger.LogInformation("Сервис обработки очереди остановлен.");
    }
} 