using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("ADMINS")]
    public class Admin
    {
        [Key]
        [Column("ADMIN_ID")]
        public int AdminId { get; set; }

        [Column("USERNAME")]
        public string Username { get; set; } = string.Empty;

        [Column("PASSWORD_HASH")]
        public string PasswordHash { get; set; } = string.Empty;

        [Column("FULL_NAME")]
        public string FullName { get; set; } = string.Empty;

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}