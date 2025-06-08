using InstaParser.Services;
using Microsoft.AspNetCore.Mvc;

namespace InstaParser.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountAnalysisController : ControllerBase
    {
        private readonly ILogger<AccountAnalysisController> _logger;
        private readonly IBackgroundTaskQueue _taskQueue;
        private readonly IServiceProvider _serviceProvider;

        public AccountAnalysisController(
            ILogger<AccountAnalysisController> logger,
            IBackgroundTaskQueue taskQueue,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _taskQueue = taskQueue;
            _serviceProvider = serviceProvider;
        }

        [HttpPost("start")]
        public IActionResult StartAnalysisWorkers([FromQuery] int count = 1)
        {
            if (count <= 0)
            {
                return BadRequest("Count must be a positive integer.");
            }

            _logger.LogInformation("Queuing {Count} account analysis workers.", count);

            for (int i = 0; i < count; i++)
            {
                _ = _taskQueue.QueueBackgroundWorkItemAsync(async (serviceProvider, cancellationToken) =>
                {
                    await using var scope = serviceProvider.CreateAsyncScope();
                    var worker = scope.ServiceProvider.GetRequiredService<IAccountAnalysisWorker>();
                    var workerIndex = i + 1;
                    _logger.LogInformation("Starting analysis worker task {Index}.", workerIndex);
                    await worker.AnalyzeAccountAsync(cancellationToken);
                    _logger.LogInformation("Analysis worker task {Index} finished.", workerIndex);
                });
            }

            return Ok(new { Message = $"Successfully queued {count} analysis workers." });
        }
    }
} 