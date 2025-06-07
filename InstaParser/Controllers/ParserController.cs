using InstaParser.Data;
using InstaParser.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstaParser.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParserController : ControllerBase
{
    private readonly ILogger<ParserController> _logger;
    private readonly IBackgroundTaskQueue _queue;
    private readonly ApplicationDbContext _context;

    public ParserController(ILogger<ParserController> logger, IBackgroundTaskQueue queue, ApplicationDbContext context)
    {
        _logger = logger;
        _queue = queue;
        _context = context;
    }

    [HttpPost("start")]
    public IActionResult StartParsing([FromBody] List<string> usernames)
    {
        if (usernames == null || !usernames.Any())
        {
            return BadRequest("Список имен пользователей не может быть пустым.");
        }

        foreach (var username in usernames)
        {
            _queue.QueueBackgroundWorkItemAsync(username);
            _logger.LogInformation("Пользователь {Username} добавлен в очередь на парсинг.", username);
        }

        return Ok(new { Message = $"Задачи для {usernames.Count} пользователей добавлены в очередь." });
    }

    [HttpGet("start-random")]
    public async Task<IActionResult> StartRandomParsing()
    {
        var randomUsernames = await _context.RelatedProfiles
            .AsNoTracking()
            .OrderBy(r => Guid.NewGuid())
            .Take(17)
            .Select(p => p.Username)
            .ToListAsync();
            
        if (randomUsernames == null || !randomUsernames.Any())
        {
            return NotFound("В базе данных нет связанных профилей для запуска.");
        }
        
        foreach (var username in randomUsernames)
        {
            _queue.QueueBackgroundWorkItemAsync(username);
            _logger.LogInformation("Случайный пользователь {Username} добавлен в очередь на парсинг.", username);
        }

        return Ok(new { Message = $"Задачи для {randomUsernames.Count} случайных пользователей добавлены в очередь." });
    }
} 