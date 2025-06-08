using Newtonsoft.Json;

namespace InstaParser.Models;

public class AccountAnalysis
{
    [JsonProperty("is_expert")]
    public bool IsExpert { get; set; }

    [JsonProperty("category")]
    public string Category { get; set; }

    [JsonProperty("description")]
    public string Description { get; set; }

    [JsonProperty("danger")]
    public bool Danger { get; set; }
} 