
using System.Text;
using System.Text.Json;
using System.Net;
using Polly;
using Polly.Retry;
using InstaParser.Models;

namespace InstaParser;

/// <summary>
/// Сервис для работы с Apify Instagram Scraper API
/// </summary>
public class ApifyService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _baseUrl = "https://api.apify.com/v2";
    private readonly TimeSpan _timeout = TimeSpan.FromMinutes(60);
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<ApifyService> _logger;
    private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;

    /// <summary>
    /// Инициализирует новый экземпляр сервиса Apify
    /// </summary>
    /// <param name="httpClient">HTTP клиент</param>
    /// <param name="configuration">Конфигурация приложения</param>
    /// <param name="logger">Логгер</param>
    public ApifyService(HttpClient httpClient, IConfiguration configuration, ILogger<ApifyService> logger)
    {
        _logger = logger;
        _httpClient = httpClient;
        _httpClient.Timeout = _timeout;
        _apiKey = "apify_api_26isaULBvYLcvffc5n67mqUIXXDgxV0GW7LJ";
        
        if (string.IsNullOrEmpty(_apiKey))
            throw new ArgumentNullException(nameof(_apiKey), "Apify API key is not configured");

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => 
                r.StatusCode == HttpStatusCode.RequestTimeout || 
                (int)r.StatusCode >= 500)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryAttempt, context) =>
                {
                    _logger.LogWarning(
                        "Попытка {RetryAttempt} запроса к Apify не удалась со статусом {StatusCode}. Повторный запрос через {RetryTimespan} секунд.",
                        retryAttempt,
                        outcome.Result.StatusCode,
                        timespan.TotalSeconds);
                });
    }

    public async Task<List<InstagramUser>> GetInstagramUsersDataAsync(ApifyRequest request)
    {
        return await GetApifyDataAsync<InstagramUser>(request, "apify~instagram-scraper");
    }

    /// <summary>
    /// Получает данные из Instagram через Apify API
    /// </summary>
    /// <param name="request">Параметры запроса</param>
    /// <returns>Список постов из Instagram</returns>
    private async Task<List<T>> GetApifyDataAsync<T>(ApifyRequest request, string actorId)
    {
        try
        {
            _logger.LogInformation("Отправка запроса к Apify API для актора {ActorId}...", actorId);
            
            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json");

            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(60));
            
            var response = await _retryPolicy.ExecuteAsync(async () => 
            {
                var result = await _httpClient.PostAsync(
                    $"{_baseUrl}/acts/{actorId}/run-sync-get-dataset-items?token={_apiKey}",
                    content,
                    cts.Token);
                
                _logger.LogInformation("Получен ответ от Apify API: {StatusCode}", result.StatusCode);
                return result;
            });
            
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogError("Ошибка HTTP {StatusCode} при запросе к Apify API: {Body}", statusCode, body);
                
                throw new HttpRequestException(
                    $"Ошибка HTTP {statusCode} при запросе к Apify API: {body}", 
                    null, 
                    response.StatusCode);
            }

            _logger.LogInformation("Успешно получены данные от Apify API");
            var jsonResponse = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<List<T>>(jsonResponse, _jsonOptions) 
                    ?? new List<T>();
            
            _logger.LogInformation("Десериализовано {Count} элементов типа {TypeName}", (data as ICollection<T>)?.Count ?? 0, typeof(T).Name);
            return data;
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError(ex, "Таймаут при запросе к Apify API (превышено время ожидания {Timeout} минут)", _timeout.TotalMinutes);
            throw new TimeoutException($"Превышено время ожидания ответа от Apify API ({_timeout.TotalMinutes} минут)", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Ошибка HTTP при запросе к Apify API: {ErrorMessage}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Неожиданная ошибка при запросе к Apify API: {ErrorMessage}", ex.Message);
            throw;
        }
    }
}
