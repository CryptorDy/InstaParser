using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InstaParser.Data.Entities
{
    [Table("RelatedProfiles")]
    public class RelatedProfileEntity
    {
        [Key]
        public int Id { get; set; }
        public string Username { get; set; }
        
        public string InstagramUserId { get; set; }
        [ForeignKey("InstagramUserId")]
        public virtual InstagramUserEntity InstagramUser { get; set; }
    }
} 