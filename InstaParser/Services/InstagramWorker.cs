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

                    if (existingUser != null)
                    {
                        _logger.LogInformation("Пользователь {Username} уже существует в БД. Выбираем следующего из его связей.", currentUsername);
                        if (existingUser.RelatedProfiles != null && existingUser.RelatedProfiles.Any())
                        {
                            var relatedProfilesList = existingUser.RelatedProfiles.ToList();
                            var nextProfile = relatedProfilesList[_random.Next(relatedProfilesList.Count)];
                            currentUsername = nextProfile.Username;
                            _logger.LogInformation("Выбран следующий профиль из существующих связей: {NextUsername}", currentUsername);
                        }
                        else
                        {
                            currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
                            if (currentUsername == null)
                            {
                                _logger.LogWarning("Не удалось найти новых пользователей для обработки. Воркер завершает работу.");
                                break; 
                            }
                        }
                        continue; 
                    }
                }

                // 2. Если не в БД, идем в Apify
                _logger.LogInformation("Пользователь {Username} не найден в БД. Начинаю парсинг через API.", currentUsername);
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
                var userFromApi = (await _apifyService.GetInstagramUsersDataAsync(apifyRequest)).FirstOrDefault();

                if (userFromApi == null)
                {
                    _logger.LogWarning("Не удалось получить данные для {Username} через API. Завершаем работу.", currentUsername);
                    break;
                }

                await _persistenceService.SaveUserDataAsync(userFromApi);
                _logger.LogInformation("Данные для {Username} сохранены в БД.", currentUsername);

                // 3. Решаем, куда двигаться дальше, на основе биографии
                if (!IsRussian(userFromApi.Biography))
                {
                    _logger.LogInformation("Биография пользователя {Username} не на русском. Ищем случайный необработанный профиль.", currentUsername);
                    currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
                    if (currentUsername == null)
                    {
                        _logger.LogWarning("Не удалось найти новых пользователей для обработки. Воркер завершает работу.");
                        break;
                    }
                }
                else
                {
                    _logger.LogInformation("Биография пользователя {Username} на русском. Используем связанные профили.", currentUsername);
                    if (userFromApi.RelatedProfiles != null && userFromApi.RelatedProfiles.Any())
                    {
                        var nextProfile = userFromApi.RelatedProfiles[_random.Next(userFromApi.RelatedProfiles.Count)];
                        currentUsername = nextProfile.Username;
                        _logger.LogInformation("Выбран следующий профиль из связей: {NextUsername}", currentUsername);
                    }
                    else
                    {
                        _logger.LogInformation("У пользователя {Username} нет связанных профилей. Ищем случайный необработанный профиль.", currentUsername);
                        currentUsername = await GetNextUnprocessedUsernameAsync(cancellationToken);
                        if (currentUsername == null)
                        {
                            _logger.LogWarning("Не удалось найти новых пользователей для обработки. Воркер завершает работу.");
                            break;
                        }
                    }
                }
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
    
    private bool IsRussian(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        return Regex.IsMatch(text, @"[а-яА-ЯёЁ]");
    }

    private async Task<string> GetNextUnprocessedUsernameAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Ищем случайный, еще не обработанный профиль в базе данных.");
        
        try 
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Устанавливаем максимальное время выполнения запроса
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(dbContext.Database.GetConnectionString(), 
                    npgsqlOptionsAction: sqlOptions => sqlOptions.CommandTimeout(120)) // 2 минуты на запрос
                .Options;

            using var contextWithTimeout = new ApplicationDbContext(options);
            
            // Выполняем запрос с новыми настройками таймаута
            var processedUsernames = contextWithTimeout.InstagramUsers
                .AsNoTracking()
                .Select(u => u.Username)
                .ToList(); // Материализуем список сразу

            var randomProfile = await contextWithTimeout.RelatedProfiles
                .AsNoTracking()
                .Where(rp => !processedUsernames.Contains(rp.Username))
                .OrderBy(r => Guid.NewGuid())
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