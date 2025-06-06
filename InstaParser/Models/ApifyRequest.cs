using System.Text.Json.Serialization;

namespace InstaParser.Models;

public class ApifyRequest
{
    [JsonPropertyName("addParentData")]
    public bool AddParentData { get; set; }

    [JsonPropertyName("directUrls")]
    public List<string> DirectUrls { get; set; }

    [JsonPropertyName("enhanceUserSearchWithFacebookPage")]
    public bool EnhanceUserSearchWithFacebookPage { get; set; }

    [JsonPropertyName("isUserReelFeedURL")]
    public bool IsUserReelFeedURL { get; set; }

    [JsonPropertyName("isUserTaggedFeedURL")]
    public bool IsUserTaggedFeedURL { get; set; }

    [JsonPropertyName("onlyPostsNewerThan")]
    public string OnlyPostsNewerThan { get; set; }

    [JsonPropertyName("resultsLimit")]
    public int? ResultsLimit { get; set; } = null;

    [JsonPropertyName("resultsType")]
    public string ResultsType { get; set; }

    [JsonPropertyName("searchLimit")]
    public int SearchLimit { get; set; }

    [JsonPropertyName("searchType")]
    public string SearchType { get; set; }

    [JsonPropertyName("shouldCollectComments")]
    public bool ShouldCollectComments { get; set; } = true;
}
