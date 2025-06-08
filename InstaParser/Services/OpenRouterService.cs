using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using System.Text.Json;
using InstaParser.Models;
using Newtonsoft.Json;
using Polly;
using Polly.Retry;

namespace InstaParser.Services;

/// <summary>
/// Сервис для работы с OpenRouter API (https://openrouter.ai/docs)
/// </summary>
public class OpenRouterService
{
    private readonly HttpClient _httpClient;
    private readonly OpenRouterSettings _settings;
    private readonly ILogger<OpenRouterService> _logger;
    private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly Dictionary<string, Func<Dictionary<string, object>, Task<object>>> _functionHandlers;
    
    /// <summary>
    /// Конструктор сервиса
    /// </summary>
    public OpenRouterService(
        HttpClient httpClient,
        IOptions<OpenRouterSettings> settings,
        ILogger<OpenRouterService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _functionHandlers = new Dictionary<string, Func<Dictionary<string, object>, Task<object>>>();
        
        // Проверяем и корректируем URL API
        if (string.IsNullOrEmpty(_settings.BaseUrl))
        {
            _settings.BaseUrl = "https://openrouter.ai/api/v1/";
            _logger.LogWarning("BaseUrl не указан. Установлено значение по умолчанию: {BaseUrl}", _settings.BaseUrl);
        }
        else if (!_settings.BaseUrl.Contains("/api/v1"))
        {
            _logger.LogWarning("BaseUrl не содержит /api/v1: {CurrentBaseUrl}", _settings.BaseUrl);
            
            // Извлекаем домен из URL
            var uri = new Uri(_settings.BaseUrl);
            string domain = $"{uri.Scheme}://{uri.Host}";
            
            // Формируем правильный URL
            _settings.BaseUrl = $"{domain}/api/v1/";
            _logger.LogWarning("BaseUrl скорректирован: {CorrectedBaseUrl}", _settings.BaseUrl);
        }
        
        // Убеждаемся, что URL заканчивается на "/"
        if (!_settings.BaseUrl.EndsWith("/"))
        {
            _settings.BaseUrl += "/";
        }
        
        // Настройка HTTP клиента
        _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(600);
        
        // Настройка сериализации JSON
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        
        // Настройка политики повторных попыток
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => 
                r.StatusCode == System.Net.HttpStatusCode.TooManyRequests ||
                r.StatusCode == System.Net.HttpStatusCode.RequestTimeout ||
                (int)r.StatusCode >= 500)
            .WaitAndRetryAsync(
                _settings.MaxRetries,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt) * _settings.RetryDelaySeconds),
                (result, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Попытка {RetryCount} из {MaxRetries} для запроса к OpenRouter API. " +
                        "Ожидание {TimeSpan} секунд. Статус: {StatusCode}",
                        retryCount, _settings.MaxRetries, timeSpan.TotalSeconds, 
                        result.Result.StatusCode);
                }
            );
    }
    
    /// <inheritdoc/>
    public async Task<string> GenerateResponseAsync(AIRequestDto request, string model = null, CancellationToken cancellationToken = default)
    {
        try
        {
            // Формируем запрос в формате OpenRouter API
            var openRouterRequest = new OpenRouterRequest
            {
                Model = model ?? _settings.DefaultModel,
                Plugins = request.IsSearch ? new List<Dictionary<string, string>> { new Dictionary<string, string> { { "id", "web" } } } : null,
                Temperature = (float)request.Temperature,
                MaxTokens = request.MaxTokens,
                Stream = false
            };
            
            // Добавляем форматирование ответа, если указано
            if (!string.IsNullOrEmpty(request.ResponseFormat))
            {
                openRouterRequest.ResponseFormat = new OpenRouterResponseFormat
                {
                    Type = request.ResponseFormat
                };
            }
            
            // Добавляем системный промпт, если он указан
            if (!string.IsNullOrEmpty(request.SystemPrompt))
            {
                openRouterRequest.Messages.Add(new OpenRouterMessage
                {
                    Role = "system",
                    Content = request.SystemPrompt
                });
            }
            
            // Добавляем историю сообщений
            foreach (var message in request.ChatHistory)
            {
                openRouterRequest.Messages.Add(new OpenRouterMessage
                {
                    Role = message.Role.ToLowerInvariant(),
                    Content = message.Content
                });
            }
            
            // Добавляем инструменты (функции) если они есть в запросе
            if (request.Functions != null && request.Functions.Count > 0)
            {
                openRouterRequest.Tools = new List<OpenRouterTool>();
                
                foreach (var function in request.Functions)
                {
                    openRouterRequest.Tools.Add(new OpenRouterTool
                    {
                        Type = "function",
                        Function = new OpenRouterFunction
                        {
                            Name = function.Name,
                            Description = function.Description,
                            Parameters = function.Parameters
                        }
                    });
                }
                
                _logger.LogInformation("Добавлены инструменты (functions) в запрос: {Count}", request.Functions.Count);
            }
            
            // Отправляем запрос и получаем ответ
            var response = await SendRequestAsync(openRouterRequest, cancellationToken);
            
            // Проверяем на наличие ошибки
            if (response.Error != null)
            {
                throw new Exception($"Ошибка OpenRouter: {response.Error.Message}");
            }
            
            // Проверяем, есть ли вызовы инструментов в ответе
            var firstChoice = response.Choices.FirstOrDefault();
            if (firstChoice?.FinishReason == "tool_calls" && firstChoice.Message.ToolCalls != null && firstChoice.Message.ToolCalls.Any())
            {
                _logger.LogInformation("Обнаружены вызовы инструментов в ответе от OpenRouter: {Count}", firstChoice.Message.ToolCalls.Count);
                
                // Обрабатываем каждый вызов инструмента
                foreach (var toolCall in firstChoice.Message.ToolCalls)
                {
                    if (toolCall.Type == "function" && toolCall.Function != null)
                    {
                        string functionName = toolCall.Function.Name;
                        
                        // Проверяем, зарегистрирован ли обработчик для этой функции
                        if (_functionHandlers.TryGetValue(functionName, out var handler))
                        {
                            try
                            {
                                _logger.LogInformation("Вызов функции: {FunctionName}", functionName);
                                
                                // Десериализуем аргументы функции
                                var arguments = JsonConvert.DeserializeObject<Dictionary<string, object>>(toolCall.Function.Arguments ?? "{}");
                                
                                // Вызываем обработчик функции
                                var result = await handler(arguments);
                                
                                // Добавляем результат вызова функции в историю сообщений
                                // Преобразуем OpenRouterChoiceMessage в OpenRouterMessage
                                openRouterRequest.Messages.Add(new OpenRouterMessage
                                {
                                    Role = firstChoice.Message.Role,
                                    Content = firstChoice.Message.Content
                                });
                                openRouterRequest.Messages.Add(new OpenRouterMessage
                                {
                                    Role = "tool",
                                    Content = JsonConvert.SerializeObject(result),
                                    ToolCallId = toolCall.Id,
                                    Name = functionName
                                });
                                
                                _logger.LogInformation("Функция {FunctionName} успешно выполнена", functionName);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Ошибка при выполнении функции {FunctionName}: {Message}", functionName, ex.Message);
                                
                                // Добавляем сообщение об ошибке
                                // Преобразуем OpenRouterChoiceMessage в OpenRouterMessage
                                openRouterRequest.Messages.Add(new OpenRouterMessage
                                {
                                    Role = firstChoice.Message.Role,
                                    Content = firstChoice.Message.Content
                                });
                                openRouterRequest.Messages.Add(new OpenRouterMessage
                                {
                                    Role = "tool",
                                    Content = JsonConvert.SerializeObject(new { error = ex.Message }),
                                    ToolCallId = toolCall.Id,
                                    Name = functionName
                                });
                            }
                            
                            // Отправляем обновленный запрос с результатами вызова функции
                            response = await SendRequestAsync(openRouterRequest, cancellationToken);
                            
                            // Проверяем на наличие ошибки в новом ответе
                            if (response.Error != null)
                            {
                                throw new Exception($"Ошибка OpenRouter после вызова функции: {response.Error.Message}");
                            }
                        }
                        else
                        {
                            _logger.LogWarning("Не найден обработчик для функции: {FunctionName}", functionName);
                        }
                    }
                }
            }
            
            // Возвращаем текст ответа
            return response.Choices.FirstOrDefault()?.Message.Content ?? string.Empty;
        }
        catch (Exception ex) when (!(ex is OperationCanceledException))
        {
            _logger.LogError(ex, "Ошибка при генерации ответа через OpenRouter: {Message}", ex.Message);
            throw;
        }
    }
    
    /// <inheritdoc/>
    public async Task<OpenRouterResponse> SendRequestAsync(OpenRouterRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем, что имя модели не пустое
            if (string.IsNullOrEmpty(request.Model))
            {
                request.Model = _settings.DefaultModel;
                _logger.LogWarning("Обнаружено пустое имя модели. Заменено на модель по умолчанию: {Model}", request.Model);
            }
            
            // Настраиваем заголовки
            ConfigureHeaders();
            
            // Проверяем, что базовый адрес установлен
            if (_httpClient.BaseAddress == null)
            {
                _logger.LogError("BaseAddress HTTP клиента не установлен. Используем значение из настроек.");
                _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
            }
            
            // Сериализуем запрос в JSON
            var requestJson = System.Text.Json.JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
            
            // Явно задаем заголовки для Content-Type
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            
            // Строим относительный путь
            string endpoint = "chat/completions";
            
            // Логируем информацию о запросе
            _logger.LogDebug("Отправка запроса к базовому URL: {BaseUrl}, эндпоинт: {Endpoint}", 
                _httpClient.BaseAddress, endpoint);
            
            // Отправляем запрос с политикой повторов, используя относительный путь
            var response = await _retryPolicy.ExecuteAsync(async () => 
                await _httpClient.PostAsync(endpoint, content, cancellationToken));
            
            // Читаем содержимое ответа
            var responseContent = await response.Content.ReadAsStringAsync();
            
            // Проверка на HTML-содержимое (признак ошибки, когда вместо JSON возвращается HTML)
            if (responseContent.StartsWith("<") || responseContent.StartsWith("<!DOCTYPE"))
            {
                _logger.LogError("OpenRouter API вернул HTML вместо JSON: {Content}", responseContent);
                return new OpenRouterResponse
                {
                    Error = new OpenRouterError
                    {
                        Message = $"Ошибка API: Получен HTML вместо JSON. Проверьте настройки API и соединение.",
                        Type = "invalid_response_format"
                    }
                };
            }
            
            // Если статус неуспешный, логируем ошибку и тело ответа
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Ошибка запроса к OpenRouter API. Статус: {StatusCode}, Тело: {Body}",
                    response.StatusCode, responseContent);
                
                // Пытаемся десериализовать ответ с ошибкой
                try
                {
                    var errorResponse = System.Text.Json.JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, _jsonOptions);
                    return errorResponse;
                }
                catch
                {
                    // Если не удалось десериализовать, создаем объект с информацией об ошибке
                    return new OpenRouterResponse
                    {
                        Error = new OpenRouterError
                        {
                            Message = $"Ошибка HTTP: {response.StatusCode}. Тело: {responseContent}",
                            Type = "http_error",
                            Code = (int)response.StatusCode
                        }
                    };
                }
            }
            
            // Десериализуем успешный ответ
            var result = System.Text.Json.JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, _jsonOptions);
            
            // Логируем статистику использования токенов
            if (result.Usage != null)
            {
                _logger.LogInformation(
                    "Использование токенов: Промпт: {PromptTokens}, Ответ: {CompletionTokens}, Всего: {TotalTokens}",
                    result.Usage.PromptTokens, result.Usage.CompletionTokens, result.Usage.TotalTokens);
            }
            
            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Запрос к OpenRouter API был отменен");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отправке запроса к OpenRouter API: {Message}", ex.Message);
            
            // Очищаем неиспользуемые ресурсы для освобождения возможных висящих соединений
            GC.Collect();
            GC.WaitForPendingFinalizers();
            
            // Возвращаем объект с информацией об ошибке
            return new OpenRouterResponse
            {
                Error = new OpenRouterError
                {
                    Message = $"Внутренняя ошибка: {ex.Message}",
                    Type = "internal_error",
                    Code = 500
                }
            };
        }
    }
    
    /// <inheritdoc/>
    public async Task<List<OpenRouterModel>> GetAvailableModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Настраиваем заголовки
            ConfigureHeaders();
            
            // Проверяем, что базовый адрес установлен
            if (_httpClient.BaseAddress == null)
            {
                _logger.LogError("BaseAddress HTTP клиента не установлен. Используем значение из настроек.");
                _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
            }
            
            // Строим относительный путь
            string endpoint = "models";
            
            // Отправляем запрос с политикой повторов, используя относительный путь
            var response = await _retryPolicy.ExecuteAsync(async () => 
                await _httpClient.GetAsync(endpoint, cancellationToken));
            
            // Проверяем статус ответа
            response.EnsureSuccessStatusCode();
            
            // Получаем содержимое ответа
            var responseContent = await response.Content.ReadAsStringAsync();
            
            // Десериализуем и возвращаем список моделей
            var result = System.Text.Json.JsonSerializer.Deserialize<OpenRouterModelsResponse>(responseContent, _jsonOptions);
            
            if (result?.Data != null)
            {
                return result.Data;
            }
            
            _logger.LogWarning("Получен пустой список моделей от OpenRouter API");
            return new List<OpenRouterModel>();
        }
        catch (Exception ex) when (!(ex is OperationCanceledException))
        {
            _logger.LogError(ex, "Ошибка при получении списка моделей от OpenRouter API: {Message}", ex.Message);
            
            // Очищаем неиспользуемые ресурсы для освобождения возможных висящих соединений
            GC.Collect();
            GC.WaitForPendingFinalizers();
            
            throw;
        }
    }
    
    /// <summary>
    /// Настраивает HTTP заголовки для запроса к OpenRouter API
    /// </summary>
    private void ConfigureHeaders()
    {
        _httpClient.DefaultRequestHeaders.Clear();
        
        // Добавляем заголовок авторизации
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        
        // Добавляем заголовки, требуемые OpenRouter
        _httpClient.DefaultRequestHeaders.Referrer = new Uri(_settings.HttpSite);
        _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", _settings.HttpReferer);
        
        // Устанавливаем тип содержимого и принимаемый формат ответа
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        
        // Устанавливаем User-Agent
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(_settings.HttpUserAgent);
        
    }

    /// <inheritdoc/>
    public void RegisterFunctionHandler(string functionName, Func<Dictionary<string, object>, Task<object>> handler)
    {
        if (string.IsNullOrEmpty(functionName))
        {
            throw new ArgumentNullException(nameof(functionName));
        }

        if (handler == null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        _functionHandlers[functionName] = handler;
        _logger.LogInformation("Зарегистрирован обработчик для функции {FunctionName}", functionName);
    }

    /// <inheritdoc/>
    public void UnregisterFunctionHandler(string functionName)
    {
        if (string.IsNullOrEmpty(functionName))
        {
            throw new ArgumentNullException(nameof(functionName));
        }

        if (_functionHandlers.Remove(functionName))
        {
            _logger.LogInformation("Отменена регистрация обработчика для функции {FunctionName}", functionName);
        }
        else
        {
            _logger.LogWarning("Попытка отменить регистрацию несуществующего обработчика для функции {FunctionName}", functionName);
        }
    }
}
