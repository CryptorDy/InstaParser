
namespace InstaParser.Models;

public static class StringExtentions
{
    public static string ClearJsonString(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        const string startMarker = "```json";
        const string endMarker = "```";

        int startIndex = value.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        
        // Если не найден начальный маркер, возвращаем исходную строку как есть
        if (startIndex == -1)
        {
            return value.Trim();
        }

        // Найден начальный маркер, ищем JSON между маркерами
        startIndex += startMarker.Length;

        // Опционально пропустить \n или \r\n после маркера
        while (startIndex < value.Length && char.IsWhiteSpace(value[startIndex]))
            startIndex++;

        int endIndex = value.IndexOf(endMarker, startIndex, StringComparison.OrdinalIgnoreCase);
        
        // Если не найден конечный маркер, берем до конца строки
        if (endIndex == -1)
            endIndex = value.Length;

        return value.Substring(startIndex, endIndex - startIndex).Trim();
    }
}
