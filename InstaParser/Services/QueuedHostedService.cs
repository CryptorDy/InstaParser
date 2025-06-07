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
                
                _logger.LogInformation("Задание для {WorkItem} получено. Запуск воркера...", workItem);

                // Запускаем воркер в отдельном потоке, чтобы не блокировать обработку очереди
                 _ = Task.Run(async () =>
                 {
                     try
                     {
                         // Создаем новый scope для каждого воркера
                         using var scope = _serviceProvider.CreateScope();
                         var worker = scope.ServiceProvider.GetRequiredService<IInstagramWorker>();
                         await worker.StartParsingLoopAsync(workItem, stoppingToken);
                     }
                     catch (Exception ex)
                     {
                         _logger.LogError(ex, "Ошибка при выполнении воркера для {WorkItem}.", workItem);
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