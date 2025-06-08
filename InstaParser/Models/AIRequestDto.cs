

namespace InstaParser.Models;

public class AIRequestDto
{
    public string SystemPrompt { get; set; }
    public List<HistoryMessage> ChatHistory { get; set; } = new();
    public double Temperature { get; set; } = 1.3;
    public int MaxTokens { get; set; } = 8000;
    public string ResponseFormat { get; set; }

    public bool IsSearch {  get; set; }

    public List<AIFunctionDto> Functions { get; set; } = new();
}