using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("ORDER_ITEMS")]
    public class OrderItem
    {
        [Key]
        [Column("ORDER_ITEM_ID")]
        public int OrderItemId { get; set; }

        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; }

        [Column("UNIT_PRICE")]
        public decimal UnitPrice { get; set; }

        public Order? Order { get; set; }
        public Product? Product { get; set; }
    }
}