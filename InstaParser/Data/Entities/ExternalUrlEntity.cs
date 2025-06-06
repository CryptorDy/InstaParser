using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InstaParser.Data.Entities
{
    [Table("ExternalUrls")]
    public class ExternalUrlEntity
    {
        [Key]
        public int Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public string LinkType { get; set; }
        
        public string InstagramUserId { get; set; }
        [ForeignKey("InstagramUserId")]
        public virtual InstagramUserEntity InstagramUser { get; set; }
    }
} 