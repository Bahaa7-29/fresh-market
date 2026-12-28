using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("PRODUCT_BATCHES")]
    public class ProductBatch
    {
        [Key]
        [Column("BATCH_ID")]
        public int BatchId { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; }

        [Column("EXPIRATION_DATE")]
        public DateTime? ExpirationDate { get; set; }

        [Column("RECEIVED_DATE")]
        public DateTime ReceivedDate { get; set; } = DateTime.Now;

        public Product? Product { get; set; }
    }
}