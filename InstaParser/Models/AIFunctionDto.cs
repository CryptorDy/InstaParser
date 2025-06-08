using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace InstaParser.Models;

/// <summary>
/// Модель, описывающая функцию для вызова в AI модели
/// </summary>
public class AIFunctionDto
{
    /// <summary>
    /// Название функции
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// Описание функции
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; }

    /// <summary>
    /// Параметры функции
    /// </summary>
    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
}