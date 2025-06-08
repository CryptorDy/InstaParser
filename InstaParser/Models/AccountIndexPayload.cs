using Newtonsoft.Json;

namespace InstaParser.Models
{
    public class AccountIndexPayload
    {
        [JsonProperty("description")]
        public string Description { get; set; }
        
        [JsonProperty("category")]
        public string Category { get; set; }
        
        [JsonProperty("instagram")]
        public string Instagram { get; set; }
        
        [JsonProperty("is_expert")]
        public bool IsExpert { get; set; }
    }
} 