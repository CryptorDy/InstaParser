using System.Text.Json.Serialization;

namespace InstaParser.Models;

public class InstagramPost
{
    [JsonPropertyName("id")]
    public string Id { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; }

    [JsonPropertyName("shortCode")]
    public string ShortCode { get; set; }
    
    [JsonPropertyName("title")]
    public string Title { get; set; }

    [JsonPropertyName("caption")]
    public string Caption { get; set; }

    [JsonPropertyName("commentsCount")]
    public int CommentsCount { get; set; }

    [JsonPropertyName("commentsDisabled")]
    public bool? CommentsDisabled { get; set; }

    [JsonPropertyName("dimensionsHeight")]
    public int DimensionsHeight { get; set; }

    [JsonPropertyName("dimensionsWidth")]
    public int DimensionsWidth { get; set; }

    [JsonPropertyName("displayUrl")]
    public string DisplayUrl { get; set; }

    [JsonPropertyName("likesCount")]
    public int LikesCount { get; set; }

    [JsonPropertyName("videoDuration")]
    public double? VideoDuration { get; set; }

    [JsonPropertyName("videoViewCount")]
    public long? VideoViewCount { get; set; }

    [JsonPropertyName("hashtags")]
    public List<string> Hashtags { get; set; }

    [JsonPropertyName("mentions")]
    public List<string> Mentions { get; set; }

    [JsonPropertyName("url")]
    public string Url { get; set; }

    [JsonPropertyName("firstComment")]
    public string FirstComment { get; set; }

    [JsonPropertyName("latestComments")]
    public List<object> LatestComments { get; set; }

    [JsonPropertyName("images")]
    public List<string> Images { get; set; }

    [JsonPropertyName("videoUrl")]
    public string VideoUrl { get; set; }

    [JsonPropertyName("alt")]
    public string Alt { get; set; }

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("childPosts")]
    public List<object> ChildPosts { get; set; }

    [JsonPropertyName("locationName")]
    public string LocationName { get; set; }

    [JsonPropertyName("locationId")]
    public string LocationId { get; set; }

    [JsonPropertyName("ownerUsername")]
    public string OwnerUsername { get; set; }

    [JsonPropertyName("ownerId")]
    public string OwnerId { get; set; }

    [JsonPropertyName("productType")]
    public string ProductType { get; set; }

    [JsonPropertyName("isCommentsDisabled")]
    public bool? IsCommentsDisabled { get; set; }

    [JsonPropertyName("isPinned")]
    public bool? IsPinned { get; set; }
} 