using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InstaParser.Data.Entities
{
    [Table("InstagramUsers")]
    public class InstagramUserEntity
    {
        [Key]
        public string Id { get; set; }
        
        public string InputUrl { get; set; }
        public string Username { get; set; }
        public string Url { get; set; }
        public string FullName { get; set; }
        public string Biography { get; set; }
        public string? ExternalUrl { get; set; }
        public string? ExternalUrlShimmed { get; set; }
        public long FollowersCount { get; set; }
        public long FollowsCount { get; set; }
        public bool HasChannel { get; set; }
        public int HighlightReelCount { get; set; }
        public bool IsBusinessAccount { get; set; }
        public bool JoinedRecently { get; set; }
        public string BusinessCategoryName { get; set; }
        public bool Private { get; set; }
        public bool Verified { get; set; }
        public string ProfilePicUrl { get; set; }
        public string ProfilePicUrlHD { get; set; }
        public int IgtvVideoCount { get; set; }
        public int PostsCount { get; set; }
        public string Fbid { get; set; }

        public virtual ICollection<InstagramPostEntity> Posts { get; set; } = new List<InstagramPostEntity>();
        public virtual ICollection<RelatedProfileEntity> RelatedProfiles { get; set; } = new List<RelatedProfileEntity>();
        public virtual ICollection<ExternalUrlEntity> ExternalUrls { get; set; } = new List<ExternalUrlEntity>();
        public virtual AccountAnalysisEntity AccountAnalysis { get; set; }
    }
} 