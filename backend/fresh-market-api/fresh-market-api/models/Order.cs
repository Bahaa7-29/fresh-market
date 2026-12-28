using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fresh_market_api.models
{
    [Table("ORDERS")]
    public class Order
    {
        [Column("USER_ID")]
        public int? UserId { get; set; }

        [Key]
        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("ORDER_NUMBER")]
        public string OrderNumber { get; set; } = string.Empty;

        [Column("CUSTOMER_NAME")]
        public string CustomerName { get; set; } = string.Empty;

        [Column("PHONE_NUMBER")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Column("DELIVERY_ADDRESS")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [Column("TOTAL_AMOUNT")]
        public decimal TotalAmount { get; set; }

        [Column("PAYMENT_METHOD")]
        public string PaymentMethod { get; set; } = "Cash on Delivery";

        [Column("STATUS")]
        public string Status { get; set; } = "Pending";

        [Column("ORDER_DATE")]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        public List<OrderItem> OrderItems { get; set; } = new();
    }
}