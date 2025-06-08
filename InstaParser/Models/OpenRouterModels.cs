using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace InstaParser.Models;

/// <summary>
/// Запрос к OpenRouter API
/// </summary>
public class OpenRouterRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; }

    [JsonPropertyName("plugins")]
    public List<Dictionary<string, string>> Plugins { get; set; }

    [JsonPropertyName("messages")]
    public List<OpenRouterMessage> Messages { get; set; } = new List<OpenRouterMessage>();

    [JsonPropertyName("temperature")]
    public float Temperature { get; set; } = 0.7f;

    [JsonPropertyName("max_tokens")]
    public int? MaxTokens { get; set; }

    [JsonPropertyName("top_p")]
    public float? TopP { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;
    
    [JsonPropertyName("response_format")]
    public OpenRouterResponseFormat ResponseFormat { get; set; }
    
    [JsonPropertyName("tools")]
    public List<OpenRouterTool> Tools { get; set; }
}

/// <summary>
/// Формат ответа от OpenRouter
/// </summary>
public class OpenRouterResponseFormat
{
    [JsonPropertyName("type")]
    public string Type { get; set; }
    
    [JsonPropertyName("schema")]
    public object Schema { get; set; }
}

/// <summary>
/// Инструмент (tool) для OpenRouter API
/// </summary>
public class OpenRouterTool
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";
    
    [JsonPropertyName("function")]
    public OpenRouterFunction Function { get; set; }
}

/// <summary>
/// Функция для инструмента OpenRouter
/// </summary>
public class OpenRouterFunction
{
    [JsonPropertyName("name")]
    public string Name { get; set; }
    
    [JsonPropertyName("description")]
    public string Description { get; set; }
    
    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; }
}

/// <summary>
/// Сообщение для OpenRouter API
/// </summary>
public class OpenRouterMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; }
    
    [JsonPropertyName("tool_call_id")]
    public string ToolCallId { get; set; }
    
    [JsonPropertyName("name")]
    public string Name { get; set; }
}

/// <summary>
/// Ответ от OpenRouter API
/// </summary>
public class OpenRouterResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; }

    [JsonPropertyName("object")]
    public string Object { get; set; }

    [JsonPropertyName("created")]
    public long Created { get; set; }

    [JsonPropertyName("model")]
    public string Model { get; set; }

    [JsonPropertyName("choices")]
    public List<OpenRouterChoice> Choices { get; set; }

    [JsonPropertyName("usage")]
    public OpenRouterUsage Usage { get; set; }
    
    [JsonPropertyName("error")]
    public OpenRouterError Error { get; set; }
}

/// <summary>
/// Информация об ошибке
/// </summary>
public class OpenRouterError
{
    [JsonPropertyName("message")]
    public string Message { get; set; }
    
    [JsonPropertyName("type")]
    public string Type { get; set; }
    
    [JsonPropertyName("param")]
    public string Param { get; set; }
    
    [JsonPropertyName("code")]
    public int Code { get; set; }
}

/// <summary>
/// Выбор в ответе OpenRouter API
/// </summary>
public class OpenRouterChoice
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("message")]
    public OpenRouterChoiceMessage Message { get; set; }

    [JsonPropertyName("finish_reason")]
    public string FinishReason { get; set; }
    
    [JsonPropertyName("native_finish_reason")]
    public string NativeFinishReason { get; set; }
}

/// <summary>
/// Сообщение в выборе ответа OpenRouter API
/// </summary>
public class OpenRouterChoiceMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; }
    
    [JsonPropertyName("tool_calls")]
    public List<OpenRouterToolCall> ToolCalls { get; set; } = new List<OpenRouterToolCall>();
}

/// <summary>
/// Вызов инструмента в ответе от OpenRouter
/// </summary>
public class OpenRouterToolCall
{
    [JsonPropertyName("id")]
    public string Id { get; set; }
    
    [JsonPropertyName("type")]
    public string Type { get; set; }
    
    [JsonPropertyName("function")]
    public OpenRouterToolCallFunction Function { get; set; }
}

/// <summary>
/// Функция в вызове инструмента
/// </summary>
public class OpenRouterToolCallFunction
{
    [JsonPropertyName("name")]
    public string Name { get; set; }
    
    [JsonPropertyName("arguments")]
    public string Arguments { get; set; }
}

/// <summary>
/// Информация об использовании токенов
/// </summary>
public class OpenRouterUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}

/// <summary>
/// Информация о модели
/// </summary>
public class OpenRouterModel
{
    [JsonPropertyName("id")]
    public string Id { get; set; }
    
    [JsonPropertyName("name")]
    public string Name { get; set; }
    
    [JsonPropertyName("description")]
    public string Description { get; set; }
    
    [JsonPropertyName("context_length")]
    public int ContextLength { get; set; }
    
    [JsonPropertyName("pricing")]
    public OpenRouterModelPricing Pricing { get; set; }
}

/// <summary>
/// Информация о ценах модели
/// </summary>
public class OpenRouterModelPricing
{
    [JsonPropertyName("prompt")]
    public decimal Prompt { get; set; }
    
    [JsonPropertyName("completion")]
    public decimal Completion { get; set; }
}

/// <summary>
/// Ответ API с доступными моделями
/// </summary>
public class OpenRouterModelsResponse
{
    [JsonPropertyName("data")]
    public List<OpenRouterModel> Data { get; set; }
}
