using InstaParser.Data;
using InstaParser.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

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
        _logger.LogInformation("Ищем случайный, еще не обработанный профиль в базе данных.");
        
        try 
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Ищем профиль в RelatedProfiles, который связан с русскоязычным пользователем,
            // и которого еще нет в таблице InstagramUsers.
            var query = dbContext.RelatedProfiles
                .AsNoTracking()
                .Where(rp =>
                    dbContext.InstagramUsers.Any(parent =>
                        parent.Id == rp.InstagramUser.Id &&
                        parent.Biography != null &&
                        Regex.IsMatch(parent.Biography, "[а-яА-ЯёЁ]")) &&
                    !dbContext.InstagramUsers.Any(u => u.Username == rp.Username));

            // Получаем общее количество подходящих записей
            var totalCount = 100000;
            
            if (totalCount == 0)
            {
                _logger.LogWarning("Не удалось найти необработанные профили в базе данных.");
                return null;
            }

            // Выбираем случайную запись, используя Skip
            var randomIndex = _random.Next(0, totalCount);
            var randomProfile = await query
                .Skip(randomIndex)
                .FirstOrDefaultAsync(cancellationToken);

            if (randomProfile == null)
            {
                _logger.LogWarning("Не удалось найти необработанные профили в базе данных.");
                return null;
            }

            _logger.LogInformation("Найден случайный необработанный профиль: {NextUsername}", randomProfile.Username);
            return randomProfile.Username;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении следующего необработанного профиля из базы данных.");
            // Возвращаем резервное имя пользователя в случае ошибки
            return "instagram"; // Официальный аккаунт Instagram как резервный вариант
        }
    }
} 