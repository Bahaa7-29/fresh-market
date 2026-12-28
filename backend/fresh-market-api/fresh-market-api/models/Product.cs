using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("PRODUCTS")]
    public class Product
    {
        [Key]
        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("PRODUCT_NAME")]
        public string ProductName { get; set; } = string.Empty;

        [Column("DESCRIPTION")]
        public string? Description { get; set; }

        [Column("PRICE")]
        public decimal Price { get; set; }

        [Column("IMAGE_URL")]
        public string? ImageUrl { get; set; }

        [Column("CATEGORY_ID")]
        public int CategoryId { get; set; }

        [Column("UNIT_ID")]
        public int UnitId { get; set; }

        [Column("MIN_STOCK_LEVEL")]
        public int MinStockLevel { get; set; } = 10;

        // بأوراكل ما في Boolean فبنستخدم 0 و 1
        [Column("IS_FEATURED")]
        public int IsFeatured { get; set; } = 0;

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties عشان نقدر نجيب اسم الصنف والوحدة والدفعات بسهولة
        public Category? Category { get; set; }
        public Unit? Unit { get; set; }
        public List<ProductBatch> Batches { get; set; } = new();
    }
}