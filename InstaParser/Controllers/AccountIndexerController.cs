using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using InstaParser.Services;
using Microsoft.EntityFrameworkCore;
using InstaParser.Data;

namespace InstaParser.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountIndexerController : ControllerBase
    {
        private readonly ILogger<AccountIndexerController> _logger;
        private readonly AccountIndexerWorker _worker;
        private readonly IAccountIndexerService _indexerService;

        public AccountIndexerController(
            ILogger<AccountIndexerController> logger,
            AccountIndexerWorker worker,
            IAccountIndexerService indexerService)
        {
            _logger = logger;
            _worker = worker;
            _indexerService = indexerService;
        }

        [HttpPost("start")]
        public IActionResult Start()
        {
            _logger.LogInformation("Запуск сервиса индексации через API");
            _worker.Start();
            return Ok(new { status = "started", isRunning = _worker.IsRunning });
        }

        [HttpPost("stop")]
        public IActionResult Stop()
        {
            _logger.LogInformation("Остановка сервиса индексации через API");
            _worker.Stop();
            return Ok(new { status = "stopped", isRunning = _worker.IsRunning });
        }

        [HttpGet("status")]
        public IActionResult Status()
        {
            return Ok(new { isRunning = _worker.IsRunning });
        }

        [HttpGet("check-data")]
        public async Task<IActionResult> CheckData()
        {
            _logger.LogInformation("Проверка наличия данных для индексации");
            
            using (var scope = HttpContext.RequestServices.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                
                var totalAccounts = await dbContext.AccountAnalyses.CountAsync();
                var accountsToIndex = await dbContext.AccountAnalyses
                    .Where(a => !a.Indexed && !a.IsDanger)
                    .CountAsync();
                var expertAccounts = await dbContext.AccountAnalyses
                    .Where(a => a.IsExpert)
                    .CountAsync();
                
                return Ok(new { 
                    totalAccounts, 
                    accountsToIndex,
                    expertAccounts
                });
            }
        }

        [HttpPost("run-once")]
        public async Task<IActionResult> RunOnce()
        {
            _logger.LogInformation("Запуск однократной индексации через API");
            bool result = await _indexerService.ProcessBatchAsync();
            return Ok(new { success = result });
        }
    }
} 