using InstaParser.Data;
using InstaParser.Data.Entities;
using InstaParser.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace InstaParser.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly ILogger<AccountsController> _logger;
    private readonly ApplicationDbContext _context;

    public AccountsController(ILogger<AccountsController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    [HttpPost("by-usernames")]
    public async Task<IActionResult> GetAccountsByUsernames([FromBody] List<string> usernames)
    {
        if (usernames == null || !usernames.Any())
        {
            return BadRequest("Список имен пользователей не может быть пустым.");
        }

        try
        {
            var normalizedUsernames = usernames
                .Select(u => u.Trim().TrimStart('@').ToLower())
                .Distinct()
                .ToList();

            var accounts = await _context.InstagramUsers
                .AsNoTracking()
                .Include(u => u.Posts)
                .Where(u => normalizedUsernames.Contains(u.Username.ToLower()))
                .ToListAsync();

            if (!accounts.Any())
            {
                return NotFound("Ни один из указанных аккаунтов не найден в базе данных.");
            }

            _logger.LogInformation("Найдено {Count} аккаунтов из {RequestedCount} запрошенных", 
                accounts.Count, normalizedUsernames.Count);

            var notFoundUsernames = normalizedUsernames
                .Where(u => !accounts.Any(a => a.Username.ToLower() == u))
                .ToList();

            if (notFoundUsernames.Any())
            {
                _logger.LogWarning("Не найдены аккаунты для следующих имен пользователей: {Usernames}", 
                    string.Join(", ", notFoundUsernames));
            }
            
            var result = accounts.Select(AccountWithPostsDto.FromEntity).ToList();
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении данных аккаунтов по списку имен пользователей");
            return StatusCode(500, "Произошла ошибка при обработке запроса. Пожалуйста, попробуйте позже.");
        }
    }

    [HttpGet("{username}")]
    public async Task<IActionResult> GetAccountByUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return BadRequest("Имя пользователя не может быть пустым.");
        }

        try
        {
            var normalizedUsername = username.Trim().TrimStart('@').ToLower();

            var account = await _context.InstagramUsers
                .AsNoTracking()
                .Include(u => u.Posts)
                .Include(u => u.RelatedProfiles)
                .Include(u => u.ExternalUrls)
                .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername);

            if (account == null)
            {
                return NotFound($"Аккаунт с именем пользователя '{username}' не найден в базе данных.");
            }

            _logger.LogInformation("Запрошен аккаунт {Username}", username);
            
            var result = AccountWithPostsDto.FromEntity(account);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении данных аккаунта по имени пользователя {Username}", username);
            return StatusCode(500, "Произошла ошибка при обработке запроса. Пожалуйста, попробуйте позже.");
        }
    }
} 