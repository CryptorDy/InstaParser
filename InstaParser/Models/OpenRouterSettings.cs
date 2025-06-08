namespace InstaParser.Models;

/// <summary>
/// Настройки для сервиса OpenRouter
/// </summary>
public class OpenRouterSettings
{
    /// <summary>
    /// API ключ для доступа к OpenRouter
    /// </summary>
    public string ApiKey { get; set; }

    /// <summary>
    /// Базовый URL API OpenRouter
    /// </summary>
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";

    /// <summary>
    /// Таймаут запросов в секундах
    /// </summary>
    public int TimeoutSeconds { get; set; } = 180;

    /// <summary>
    /// Модель по умолчанию
    /// </summary>
    public string DefaultModel { get; set; } = "anthropic/claude-3-7-sonnet";

    /// <summary>
    /// Максимальное количество попыток при ошибках
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Задержка между повторными попытками (в секундах)
    /// </summary>
    public int RetryDelaySeconds { get; set; } = 2;

    /// <summary>
    /// HTTP заголовок для указания имени приложения
    /// </summary>
    public string HttpReferer { get; set; } = "AiDiscussion";

    /// <summary>
    /// HTTP заголовок для указания сайта
    /// </summary>
    public string HttpSite { get; set; } = "https://aidiscussion.com";

    /// <summary>
    /// HTTP заголовок для идентификации клиента
    /// </summary>
    public string HttpUserAgent { get; set; } = "AiDiscussion/1.0";
}