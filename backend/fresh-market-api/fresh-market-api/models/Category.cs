using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("CATEGORIES")]
    public class Category
    {
        [Key]
        [Column("CATEGORY_ID")]
        public int CategoryId { get; set; }

        [Column("CATEGORY_NAME")]
        public string CategoryName { get; set; } = string.Empty;

        [Column("DESCRIPTION")]
        public string? Description { get; set; }

        [Column("IMAGE_URL")]
        public string? ImageUrl { get; set; }
    }
}