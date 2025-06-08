using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InstaParser.Services
{
    public class AccountIndexerWorker : BackgroundService
    {
        private readonly ILogger<AccountIndexerWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private Timer? _timer;
        private bool _isRunning = false;

        public AccountIndexerWorker(
            ILogger<AccountIndexerWorker> logger,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public bool IsRunning => _isRunning;

        public void Start()
        {
            _isRunning = true;
            _logger.LogInformation("Запуск сервиса индексации аккаунтов");
            
            // Запускаем задачу немедленно
            Task.Run(() => {
                _logger.LogInformation("Запуск немедленного выполнения задачи после активации");
                DoWork(null!);
            });
        }

        public void Stop()
        {
            _isRunning = false;
            _logger.LogInformation("Остановка сервиса индексации аккаунтов");
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Сервис индексации аккаунтов запущен");
            _logger.LogInformation("Текущее состояние IsRunning: {0}", _isRunning);
            
            _timer = new Timer(DoWork, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));
            _logger.LogInformation("Таймер настроен на запуск каждые 2 минуты");
            
            return Task.CompletedTask;
        }

        private void DoWork(object state)
        {
            _logger.LogInformation("DoWork вызван в {0}, IsRunning: {1}", DateTimeOffset.Now, _isRunning);
            
            if (!_isRunning)
            {
                _logger.LogInformation("Задача индексации пропущена, так как сервис не активирован (IsRunning = false)");
                return;
            }

            _logger.LogInformation("Запуск задачи индексации аккаунтов: {time}", DateTimeOffset.Now);
            
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var indexerService = scope.ServiceProvider.GetRequiredService<IAccountIndexerService>();
                    var task = indexerService.ProcessBatchAsync();
                    task.Wait();
                    
                    bool result = task.Result;
                    if (result)
                    {
                        _logger.LogInformation("Задача индексации аккаунтов выполнена успешно");
                    }
                    else
                    {
                        _logger.LogWarning("Задача индексации аккаунтов выполнена с ошибками");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при выполнении задачи индексации аккаунтов");
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Остановка сервиса индексации аккаунтов");
            
            _timer?.Change(Timeout.Infinite, 0);
            
            return base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _timer?.Dispose();
            base.Dispose();
        }
    }
} 