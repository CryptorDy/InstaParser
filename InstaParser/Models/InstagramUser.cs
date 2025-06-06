using System.Text.Json.Serialization;
using System.Collections.Generic;

namespace InstaParser.Models;

public class InstagramUser
{
    [JsonPropertyName("inputUrl")]
    public string InputUrl { get; set; }
    
    [JsonPropertyName("id")]
    public string Id { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; }
    
    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("fullName")]
    public string FullName { get; set; }

    [JsonPropertyName("biography")]
    public string Biography { get; set; }
    
    [JsonPropertyName("externalUrls")]
    public List<ExternalUrl> ExternalUrls { get; set; }
    
    [JsonPropertyName("externalUrl")]
    public string ExternalUrl { get; set; }

    [JsonPropertyName("externalUrlShimmed")]
    public string ExternalUrlShimmed { get; set; }

    [JsonPropertyName("followersCount")]
    public long FollowersCount { get; set; }

    [JsonPropertyName("followsCount")]
    public long FollowsCount { get; set; }

    [JsonPropertyName("hasChannel")]
    public bool HasChannel { get; set; }

    [JsonPropertyName("highlightReelCount")]
    public int HighlightReelCount { get; set; }

    [JsonPropertyName("isBusinessAccount")]
    public bool IsBusinessAccount { get; set; }

    [JsonPropertyName("joinedRecently")]
    public bool JoinedRecently { get; set; }

    [JsonPropertyName("businessCategoryName")]
    public string BusinessCategoryName { get; set; }

    [JsonPropertyName("private")]
    public bool Private { get; set; }

    [JsonPropertyName("verified")]
    public bool Verified { get; set; }

    [JsonPropertyName("profilePicUrl")]
    public string ProfilePicUrl { get; set; }
    
    [JsonPropertyName("profilePicUrlHD")]
    public string ProfilePicUrlHD { get; set; }
    
    [JsonPropertyName("igtvVideoCount")]
    public int IgtvVideoCount { get; set; }

    [JsonPropertyName("relatedProfiles")]
    public List<RelatedProfile> RelatedProfiles { get; set; }

    [JsonPropertyName("latestIgtvVideos")]
    public List<InstagramPost> LatestIgtvVideos { get; set; }

    [JsonPropertyName("postsCount")]
    public int PostsCount { get; set; }

    [JsonPropertyName("latestPosts")]
    public List<InstagramPost> LatestPosts { get; set; }

    [JsonPropertyName("fbid")]
    public string Fbid { get; set; }
}
