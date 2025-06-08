using System;
using System.ComponentModel.DataAnnotations;

namespace InstaParser.Data.Entities
{
    public class ApifyTokenEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Token { get; set; }

        public DateTime? LastUsedDate { get; set; }
    }
} 