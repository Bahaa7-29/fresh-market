using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("REVOKED_TOKENS")]
    public class RevokedToken
    {
        [Key]
        [Column("TOKEN_ID")]
        public int TokenId { get; set; }

        [Column("JTI")]
        public string Jti { get; set; } = string.Empty;

        [Column("EXPIRES_AT")]
        public DateTime ExpiresAt { get; set; }

        [Column("REVOKED_AT")]
        public DateTime RevokedAt { get; set; } = DateTime.Now;
    }
}