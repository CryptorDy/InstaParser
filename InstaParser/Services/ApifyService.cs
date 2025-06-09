using System.Text;
using System.Text.Json;
using System.Net;
using InstaParser.Models;
using System.Threading.Tasks;

namespace InstaParser.Services;

/// <summary>
/// Сервис для работы с Apify Instagram Scraper API
/// </summary>
public class ApifyService
{
    // Статический семафор для контроля общего числа одновременных запросов ко всем экземплярам сервиса
    private static readonly SemaphoreSlim _semaphore = new(25, 25);

    private readonly HttpClient _httpClient;
    private readonly ApifyTokenService _tokenService;
    private readonly string _baseUrl = "https://api.apify.com/v2";
    private readonly TimeSpan _timeout = TimeSpan.FromMinutes(60);
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<ApifyService> _logger;
    private string? apiKey;

    /// <summary>
    /// Инициализирует новый экземпляр сервиса Apify
    /// </summary>
    /// <param name="httpClient">HTTP клиент</param>
    /// <param name="tokenService">Сервис для работы с токенами</param>
    /// <param name="logger">Логгер</param>
    public ApifyService(HttpClient httpClient, ApifyTokenService tokenService, ILogger<ApifyService> logger)
    {
        _logger = logger;
        _httpClient = httpClient;
        _httpClient.Timeout = _timeout;
        _tokenService = tokenService;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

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
        await _semaphore.WaitAsync();
        try
        {
            // Ленивая инициализация токена
            if (apiKey == null)
            {
                apiKey = await _tokenService.GetNextAvailableTokenAsync();
            }

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json");

            using var cts = new CancellationTokenSource(_timeout);
            
            // Создаем запрос с Bearer токеном в заголовке
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/acts/{actorId}/run-sync-get-dataset-items");
            requestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
            requestMessage.Content = content;

            var response = await _httpClient.SendAsync(requestMessage, cts.Token);

            if (response.IsSuccessStatusCode)
            {
                await _tokenService.UpdateTokenUsageAsync(apiKey);
                _logger.LogInformation("Успешно получены данные от Apify API");
                var jsonResponse = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<List<T>>(jsonResponse, _jsonOptions) ?? new List<T>();
                return data;
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                _logger.LogWarning("Токен Apify был отклонен (403 Forbidden). Попытка использовать следующий токен.");
                await _tokenService.UpdateTokenUsageAsync(apiKey);
                apiKey = await _tokenService.GetNextAvailableTokenAsync();
            }
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Токен Apify был отклонен (401 Unauthorized). Попытка использовать следующий токен.");
                await _tokenService.UpdateTokenUsageAsync(apiKey);
                apiKey = await _tokenService.GetNextAvailableTokenAsync();
            }

            var errorBody = await response.Content.ReadAsStringAsync();
            _logger.LogError("Ошибка HTTP {StatusCode} при запросе к Apify API: {Body}", response.StatusCode, errorBody);
            response.EnsureSuccessStatusCode();
            

            throw new Exception($"Не удалось выполнить запрос к Apify API.");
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
            _logger.LogError(ex, "Произошла ошибка при работе с Apify API: {ErrorMessage}", ex.Message);
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}