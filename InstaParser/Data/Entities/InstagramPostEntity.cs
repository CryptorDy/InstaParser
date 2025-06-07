using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InstaParser.Data.Entities
{
    [Table("InstagramPosts")]
    public class InstagramPostEntity
    {
        [Key]
        public string Id { get; set; }
        public string Type { get; set; }
        public string ShortCode { get; set; }
        public string? Title { get; set; }
        public string Caption { get; set; }
        public int CommentsCount { get; set; }
        public bool? CommentsDisabled { get; set; }
        public int DimensionsHeight { get; set; }
        public int DimensionsWidth { get; set; }
        public string DisplayUrl { get; set; }
        public int LikesCount { get; set; }
        public double? VideoDuration { get; set; }
        public long? VideoViewCount { get; set; }
        public string? Hashtags { get; set; } // Stored as JSON string
        public string? Mentions { get; set; } // Stored as JSON string
        public string Url { get; set; }
        public string? FirstComment { get; set; }
        public string? LatestComments { get; set; } // Stored as JSON string
        public string? Images { get; set; } // Stored as JSON string
        public string? VideoUrl { get; set; }
        public string? Alt { get; set; }
        public DateTime Timestamp { get; set; }
        public string? ChildPosts { get; set; } // Stored as JSON string
        public string? LocationName { get; set; }
        public string? LocationId { get; set; }
        public string OwnerUsername { get; set; }
        public string OwnerId { get; set; }
        public string? ProductType { get; set; }
        public bool? IsCommentsDisabled { get; set; }
        public bool? IsPinned { get; set; }
        
        public string InstagramUserId { get; set; }
        [ForeignKey("InstagramUserId")]
        public virtual InstagramUserEntity InstagramUser { get; set; }
    }
} 