using InstaParser.Data;
using InstaParser.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Threading;

namespace InstaParser.Services;

public interface IInstagramWorker
{
    Task StartParsingLoopAsync(string initialUsername, CancellationToken cancellationToken);
}

public class InstagramWorker : IInstagramWorker
{
    private readonly ILogger<InstagramWorker> _logger;
    private readonly ApifyService _apifyService;
    private readonly IInstagramPersistenceService _persistenceService;
    private readonly IServiceScopeFactory _scopeFactory;
    private static readonly Random _random = new();
    private static readonly ConcurrentBag<string> _usernameCache = new();
    private static readonly SemaphoreSlim _cacheUpdateLock = new(1, 1);

    public InstagramWorker(ILogger<InstagramWorker> logger,
        ApifyService apifyService,
        IInstagramPersistenceService persistenceService,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _apifyService = apifyService;
        _persistenceService = persistenceService;
        _scopeFactory = scopeFactory;
    }

    public async Task StartParsingLoopAsync(string initialUsername, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Запущен воркер для пользователя: {Username}", initialUsername);
        var currentUsername = initialUsername;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // 1. Проверяем, есть ли пользователь в нашей БД
                using (var scope = _scopeFactory.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var existingUser = await dbContext.InstagramUsers
                        .AsNoTracking()
                        .Include(u => u.RelatedProfiles)
                        .FirstOrDefaultAsync(u => u.Username == currentUsername, cancellationToken);

                    currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
                }

                // 2. Если не в БД, идем в Apify
                var apifyRequest = new ApifyRequest
                {
                    AddParentData = false,
                    DirectUrls = new List<string> { $"https://www.instagram.com/{currentUsername.Trim().TrimStart('@')}" },
                    EnhanceUserSearchWithFacebookPage = false,
                    IsUserReelFeedURL = false,
                    IsUserTaggedFeedURL = false,
                    OnlyPostsNewerThan = "10 days",
                    ResultsLimit = 7,
                    ResultsType = "details",
                    SearchLimit = 1,
                    SearchType = "user"
                };

                _logger.LogInformation($"Получаем данные для пользователя {currentUsername}");
                var userFromApi = (await _apifyService.GetInstagramUsersDataAsync(apifyRequest)).FirstOrDefault();

                if (userFromApi == null)
                {
                    _logger.LogWarning("Не удалось получить данные для {Username} через API. Завершаем работу.", currentUsername);
                    break;
                }

                await _persistenceService.SaveUserDataAsync(userFromApi);

                currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Воркер для {Username} был остановлен.", initialUsername);
                break;
            }
            catch (TimeoutException ex)
            {
                _logger.LogWarning(ex, "Таймаут при обработке пользователя {Username}. Переход к следующему.", currentUsername);
                currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
                if (currentUsername == null) break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Произошла ошибка в цикле парсинга для {Username}. Повторная попытка через 30 секунд.", currentUsername);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
        
        _logger.LogInformation("Воркер для {Username} завершил свою работу.", initialUsername);
    }
    
    private async Task<string> GetNextUnprocessedUsernameAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Ищем случайный, еще не обработанный профиль.");

            if (_usernameCache.TryTake(out var username))
            {
                _logger.LogInformation("Найден профиль из кэша: {NextUsername}", username);
                return username;
            }

            await _cacheUpdateLock.WaitAsync(cancellationToken);
            try
            {
                if (_usernameCache.IsEmpty)
                {
                    _logger.LogInformation("Кэш пуст. Заполняем кэш из базы данных.");
                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    var newProfiles = await dbContext.RelatedProfiles
                        .AsNoTracking()
                        .Where(rp =>
                            dbContext.InstagramUsers.Any(parent =>
                                parent.Id == rp.InstagramUser.Id &&
                                parent.Biography != null &&
                                Regex.IsMatch(parent.Biography, "[а-яА-ЯёЁ]")) &&
                            !dbContext.InstagramUsers.Any(u => u.Username == rp.Username))
                        .Select(rp => rp.Username)
                        .Take(10000)
                        .ToListAsync(cancellationToken);

                    if (newProfiles.Any())
                    {
                        _logger.LogInformation("Загружено {Count} новых профилей в кэш.", newProfiles.Count);
                        foreach (var profile in newProfiles)
                        {
                            _usernameCache.Add(profile);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Не удалось найти необработанные профили в базе данных для пополнения кэша.");
                        return null;
                    }
                }
            }
            finally
            {
                _cacheUpdateLock.Release();
            }

            if (_usernameCache.TryTake(out username))
            {
                _logger.LogInformation("Найден профиль из свежезаполненного кэша: {NextUsername}", username);
                return username;
            }

            _logger.LogWarning("Не удалось получить профиль из кэша после пополнения.");
            return null;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Отмена операции при получении нового профиля.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении следующего необработанного профиля.");
            return "instagram"; 
        }
    }
} 