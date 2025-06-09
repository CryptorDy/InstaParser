using System.Text;
using System.Text.RegularExpressions;
using InstaParser.Data;
using InstaParser.Models;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Npgsql;

namespace InstaParser.Services;

public interface IAccountAnalysisWorker
{
    Task AnalyzeAccountAsync(CancellationToken stoppingToken);
}

public class AccountAnalysisWorker : IAccountAnalysisWorker
{
    private readonly ILogger<AccountAnalysisWorker> _logger;
    private readonly ApplicationDbContext _dbContext;
    private readonly OpenRouterService _openRouterService;
    private static readonly Random _random = new();

    public AccountAnalysisWorker(
        ILogger<AccountAnalysisWorker> logger,
        ApplicationDbContext dbContext,
        OpenRouterService openRouterService)
    {
        _logger = logger;
        _dbContext = dbContext;
        _openRouterService = openRouterService;
    }

    private bool IsRussian(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return Regex.IsMatch(text, @"[а-яА-ЯёЁ]");
    }

    public async Task AnalyzeAccountAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AccountAnalysisWorker started for a continuous run.");

        const int delayBetweenAttemptsSec = 5; // Задержка между попытками обработки в секундах

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var userProcessed = await TryProcessNextUser(stoppingToken);
                
                // Всегда ждем перед следующей попыткой
                await Task.Delay(TimeSpan.FromSeconds(delayBetweenAttemptsSec), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("AccountAnalysisWorker was cancelled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "A critical error occurred in AccountAnalysisWorker. The loop has been terminated.");
        }
        
        _logger.LogInformation("AccountAnalysisWorker has stopped.");
    }

    private async Task<bool> TryProcessNextUser(CancellationToken stoppingToken)
    {
        try
        {
            // Simple user selection with random offset
            var availableUsersQuery = _dbContext.InstagramUsers
                .Where(u => u.AccountAnalysis == null &&
                            u.FollowersCount >= 5000 &&
                            u.FollowersCount <= 200000 &&
                            !string.IsNullOrEmpty(u.Biography));

            var totalCount = await availableUsersQuery.CountAsync(stoppingToken);
            
            if (totalCount == 0)
            {
                _logger.LogDebug("No users available for analysis.");
                return false;
            }

            var randomOffset = _random.Next(0, totalCount);
            var userToAnalyze = await availableUsersQuery
                .Include(u => u.Posts)
                .Skip(randomOffset)
                .FirstOrDefaultAsync(stoppingToken);

            if (userToAnalyze == null)
            {
                _logger.LogDebug("No user found after random selection.");
                return false;
            }

            // Try to claim the user by creating analysis record
            var analysisEntity = new Data.Entities.AccountAnalysisEntity
            {
                InstagramUserId = userToAnalyze.Id,
                IsExpert = false,
                Category = "In-Progress",
                Description = "Analysis started.",
                IsDanger = false,
                AnalysisDate = DateTime.UtcNow
            };

            _dbContext.AccountAnalyses.Add(analysisEntity);

            try
            {
                await _dbContext.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("Successfully claimed user {Username} for analysis.", userToAnalyze.Username);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                // Another worker was faster - try again
                _logger.LogDebug("User {Username} was already claimed by another worker. Will try another user.", userToAnalyze.Username);
                return false;
            }

            // Now we have exclusive access to this user - proceed with analysis
            await PerformAnalysis(userToAnalyze, analysisEntity, stoppingToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while trying to process next user. Will continue with other users.");
            return false;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        var innerEx = ex.InnerException;
        while (innerEx != null)
        {
            if (innerEx is Npgsql.PostgresException pgEx && pgEx.SqlState == "23505")
            {
                return true;
            }
            innerEx = innerEx.InnerException;
        }
        return false;
    }

    private async Task PerformAnalysis(Data.Entities.InstagramUserEntity user, Data.Entities.AccountAnalysisEntity analysisEntity, CancellationToken stoppingToken)
    {
        try
        {
            if (!IsRussian(user.Biography))
            {
                _logger.LogInformation("User {Username} biography is not in Russian. Marking as N/A.", user.Username);
                analysisEntity.Category = "N/A";
                analysisEntity.Description = "Biography not in Russian.";
                await _dbContext.SaveChangesAsync(stoppingToken);
                return;
            }

            var prompt = BuildPrompt(user);
            var messages = new List<HistoryMessage>
            {
                new() { Role = "user", Content = prompt }
            };

            var aiRequest = new AIRequestDto
            {
                SystemPrompt = GetSystemPrompt(),
                ChatHistory = messages,
                Temperature = 0.7f,
                MaxTokens = 4000
            };

            string response;
            try
            {
                response = await _openRouterService.GenerateResponseAsync(aiRequest, "google/gemini-2.5-flash-preview-05-20", stoppingToken);
                response = response.Trim();
                _logger.LogInformation("AI analysis completed for user {Username}.", user.Username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling AI service for user {Username}.", user.Username);
                analysisEntity.Category = "AI-Error";
                analysisEntity.Description = $"AI service error: {ex.Message}";
                await _dbContext.SaveChangesAsync(stoppingToken);
                return;
            }

            try
            {
                response = response.ClearJsonString();
                var analysisResult = JsonConvert.DeserializeObject<AccountAnalysis>(response);
                
                analysisEntity.IsExpert = analysisResult.IsExpert;
                analysisEntity.Category = analysisResult.Category;
                analysisEntity.Description = analysisResult.Description;
                analysisEntity.IsDanger = analysisResult.Danger;
                analysisEntity.AnalysisDate = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("Successfully completed analysis for user {Username}. Expert: {IsExpert}, Category: {Category}", 
                    user.Username, analysisResult.IsExpert, analysisResult.Category);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to deserialize AI response for user {Username}. Response: {Response}", user.Username, response);
                
                analysisEntity.Category = "Parse-Error";
                analysisEntity.Description = $"Failed to parse AI response: {response}";
                analysisEntity.AnalysisDate = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during analysis of user {Username}.", user.Username);
            
            try
            {
                analysisEntity.Category = "Error";
                analysisEntity.Description = $"Analysis error: {ex.Message}";
                analysisEntity.AnalysisDate = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception saveEx)
            {
                _logger.LogError(saveEx, "Failed to save error state for user {Username}.", user.Username);
            }
        }
    }

    private string GetSystemPrompt()
    {
        return @"Ты — ассистент по анализу данных социальных сетей. Твоя задача — проанализировать описание профиля (био) из Instagram 
                а также его постов и определить, является ли аккаунт экспертным, его категория из списка и краткое описание.
                Не пиши, что это не аккаунт эксперта или краткасрочную информацию или комментарии разного рода.
                Данное описание предназначено для эмбендинга и последующего поиска похожих аккаунтов, 
                поэтому пиши так чтобы была только важная информация по которой можно найти этот аккаунт при поиске.

                Эксперт — это специалист, который через личный аккаунт демонстрирует свою компетенцию,
                чтобы продавать услуги, обучение или консультации. В отличие от магазина, его главный «товар» — это он сам, 
                его знания и опыт. Вы легко определите эксперта по контенту: он делится советами и кейсами, 
                а в центре страницы находится его личность, а не каталог физических товаров.

                Если это аккаунт связан с гадалками, магией, или откровенно эротические, то обозначь как danger.

                Категории:
                Маркетинг и SMM
                Продюсирование экспертов
                Психология и Коучинг
                Сексология и Отношения
                Финансы и Инвестиции
                Карьера и HR
                IT и Технологии
                Бизнес и Предпринимательство
                Маркетплейсы
                Материнство и Семья
                Минимализм и Осознанность
                Ремонт и Декор
                Лайфстайл
                Макияж и Бьюти
                Уход за кожей
                Мода и Стиль
                Фитнес и Спорт
                Правильное питание и Нутрициология
                Wellness и Ментальное здоровье
                Искусство и Рисование
                Рукоделие и DIY
                Фотография и Видео
                Книги (Букстаграм)
                Растениеводство
                Музыка
                Еда и Рецепты
                Обзоры заведений
                Юмор и Развлечения
                Животные
                Гик-культура (Кино, Игры)
                Путешествия (Travel)
                Автомобили
                Строительство
                Юриспруденция
                Медицина и Врачи
                Новости

                Формат ответа: Верни ответ строго в формате JSON с полями ""is_expert"" (boolean), ""category"" (string), ""description"" (string), ""danger"" (boolean).";
    }

    private string BuildPrompt(Data.Entities.InstagramUserEntity user)
    {
        var promptBuilder = new StringBuilder();
        promptBuilder.AppendLine("Данные для анализа:");
        promptBuilder.AppendLine($"FullName: {user.FullName}");
        promptBuilder.AppendLine($"Biography: {user.Biography}");
        promptBuilder.AppendLine($"BusinessCategoryName: {user.BusinessCategoryName}");
        promptBuilder.AppendLine($"FollowersCount: {user.FollowersCount}");
        
        var posts = user.Posts
            .Where(p => !string.IsNullOrEmpty(p.Caption))
            .OrderByDescending(p => p.Caption.Length)
            .Take(3)
            .ToList();

        if (posts.Any())
        {
            promptBuilder.AppendLine("\nПоследние посты:");
            foreach (var post in posts)
            {
                promptBuilder.AppendLine("---");
                promptBuilder.AppendLine(post.Caption);
            }
        }

        return promptBuilder.ToString();
    }
} 