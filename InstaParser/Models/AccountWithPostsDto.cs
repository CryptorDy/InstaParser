using System.Text.Json.Serialization;
using InstaParser.Data.Entities;

namespace InstaParser.Models;

public class AccountWithPostsDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; }
    
    [JsonPropertyName("username")]
    public string Username { get; set; }
    
    [JsonPropertyName("fullName")]
    public string FullName { get; set; }
    
    [JsonPropertyName("biography")]
    public string Biography { get; set; }
    
    [JsonPropertyName("externalUrl")]
    public string ExternalUrl { get; set; }
    
    [JsonPropertyName("followersCount")]
    public long FollowersCount { get; set; }
    
    [JsonPropertyName("followsCount")]
    public long FollowsCount { get; set; }
    
    [JsonPropertyName("postsCount")]
    public int PostsCount { get; set; }
    
    [JsonPropertyName("isBusinessAccount")]
    public bool IsBusinessAccount { get; set; }
    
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
    
    [JsonPropertyName("posts")]
    public List<PostDto> Posts { get; set; } = new List<PostDto>();
    
    [JsonPropertyName("relatedProfiles")]
    public List<RelatedProfileDto> RelatedProfiles { get; set; } = new List<RelatedProfileDto>();
    
    [JsonPropertyName("externalUrls")]
    public List<ExternalUrlDto> ExternalUrls { get; set; } = new List<ExternalUrlDto>();
    
    public static AccountWithPostsDto FromEntity(InstagramUserEntity entity)
    {
        var dto = new AccountWithPostsDto
        {
            Id = entity.Id,
            Username = entity.Username,
            FullName = entity.FullName,
            Biography = entity.Biography,
            ExternalUrl = entity.ExternalUrl,
            FollowersCount = entity.FollowersCount,
            FollowsCount = entity.FollowsCount,
            PostsCount = entity.PostsCount,
            IsBusinessAccount = entity.IsBusinessAccount,
            BusinessCategoryName = entity.BusinessCategoryName,
            Private = entity.Private,
            Verified = entity.Verified,
            ProfilePicUrl = entity.ProfilePicUrl,
            ProfilePicUrlHD = entity.ProfilePicUrlHD
        };
        
        if (entity.Posts != null)
        {
            dto.Posts = entity.Posts.Select(PostDto.FromEntity).ToList();
        }
        
        if (entity.RelatedProfiles != null)
        {
            dto.RelatedProfiles = entity.RelatedProfiles.Select(RelatedProfileDto.FromEntity).ToList();
        }
        
        if (entity.ExternalUrls != null)
        {
            dto.ExternalUrls = entity.ExternalUrls.Select(ExternalUrlDto.FromEntity).ToList();
        }
        
        return dto;
    }
}

public class PostDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; }
    
    [JsonPropertyName("shortCode")]
    public string ShortCode { get; set; }
    
    [JsonPropertyName("caption")]
    public string Caption { get; set; }
    
    [JsonPropertyName("type")]
    public string Type { get; set; }
    
    [JsonPropertyName("url")]
    public string Url { get; set; }
    
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
    
    [JsonPropertyName("likesCount")]
    public int LikesCount { get; set; }
    
    [JsonPropertyName("commentsCount")]
    public int CommentsCount { get; set; }
    
    [JsonPropertyName("displayUrl")]
    public string DisplayUrl { get; set; }
    
    [JsonPropertyName("videoUrl")]
    public string VideoUrl { get; set; }
    
    [JsonPropertyName("videoViewCount")]
    public long? VideoViewCount { get; set; }
    
    [JsonPropertyName("locationName")]
    public string LocationName { get; set; }
    
    [JsonPropertyName("hashtags")]
    public List<string> Hashtags { get; set; } = new List<string>();
    
    [JsonPropertyName("mentions")]
    public List<string> Mentions { get; set; } = new List<string>();
    
    public static PostDto FromEntity(InstagramPostEntity entity)
    {
        var dto = new PostDto
        {
            Id = entity.Id,
            ShortCode = entity.ShortCode,
            Caption = entity.Caption,
            Type = entity.Type,
            Url = entity.Url,
            Timestamp = entity.Timestamp,
            LikesCount = entity.LikesCount,
            CommentsCount = entity.CommentsCount,
            DisplayUrl = entity.DisplayUrl,
            VideoUrl = entity.VideoUrl,
            VideoViewCount = entity.VideoViewCount,
            LocationName = entity.LocationName
        };
        
        // Десериализация строк JSON в списки
        if (!string.IsNullOrEmpty(entity.Hashtags))
        {
            try
            {
                dto.Hashtags = System.Text.Json.JsonSerializer.Deserialize<List<string>>(entity.Hashtags) ?? new List<string>();
            }
            catch
            {
                dto.Hashtags = new List<string>();
            }
        }
        
        if (!string.IsNullOrEmpty(entity.Mentions))
        {
            try
            {
                dto.Mentions = System.Text.Json.JsonSerializer.Deserialize<List<string>>(entity.Mentions) ?? new List<string>();
            }
            catch
            {
                dto.Mentions = new List<string>();
            }
        }
        
        return dto;
    }
}

public class RelatedProfileDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    
    [JsonPropertyName("username")]
    public string Username { get; set; }
    
    public static RelatedProfileDto FromEntity(RelatedProfileEntity entity)
    {
        return new RelatedProfileDto
        {
            Id = entity.Id,
            Username = entity.Username
        };
    }
}

public class ExternalUrlDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    
    [JsonPropertyName("url")]
    public string Url { get; set; }
    
    [JsonPropertyName("title")]
    public string Title { get; set; }
    
    public static ExternalUrlDto FromEntity(ExternalUrlEntity entity)
    {
        return new ExternalUrlDto
        {
            Id = entity.Id,
            Url = entity.Url,
            Title = entity.Title
        };
    }
} 