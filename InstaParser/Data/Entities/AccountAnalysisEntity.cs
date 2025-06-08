using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InstaParser.Data.Entities
{
    public class AccountAnalysisEntity
    {
        [Key]
        public Guid Id { get; set; }

        public string InstagramUserId { get; set; }
        [ForeignKey("InstagramUserId")]
        public virtual InstagramUserEntity InstagramUser { get; set; }

        public bool IsExpert { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public bool IsDanger { get; set; }
        public bool Indexed { get; set; } = false;

        public DateTime AnalysisDate { get; set; }
    }
} 