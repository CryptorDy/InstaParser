using System.Text.Json.Serialization;

namespace InstaParser.Models;

public class ExternalUrl
{
    [JsonPropertyName("title")]
    public string Title { get; set; }

    [JsonPropertyName("lynx_url")]
    public string LynxUrl { get; set; }

    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("link_type")]
    public string LinkType { get; set; }
} 