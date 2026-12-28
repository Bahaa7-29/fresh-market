using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using fresh_market_api.data;
using fresh_market_api.helpers;
using fresh_market_api.models;

namespace fresh_market_api.Controllers
{
    public class CheckoutItemRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class CheckoutRequest
    {
        public string CustomerName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string DeliveryAddress { get; set; } = string.Empty;
        public List<CheckoutItemRequest> Items { get; set; } = new();
    }

    public class UpdateOrderStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
        {
            if (!InputValidator.IsSafeText(request.CustomerName) ||
                !InputValidator.IsValidPhone(request.PhoneNumber) ||
                !InputValidator.IsSafeText(request.DeliveryAddress) ||
                request.Items == null || !request.Items.Any())
            {
                return BadRequest(new { message = "Please enter valid customer details (no special script characters) and at least one item." });
            }

            var today = DateTime.Today;
            decimal totalAmount = 0;
            var orderItems = new List<OrderItem>();

            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                    return BadRequest(new { message = "Item quantity must be greater than zero." });

                var product = await _context.Products
                    .Include(p => p.Batches)
                    .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                if (product == null)
                    return NotFound(new { message = $"Product ID {item.ProductId} not found." });

                var validBatches = product.Batches
                    .Where(b => b.Quantity > 0 && (b.ExpirationDate == null || b.ExpirationDate.Value.Date > today))
                    .OrderBy(b => b.ExpirationDate ?? DateTime.MaxValue)
                    .ToList();

                var availableStock = validBatches.Sum(b => b.Quantity);
                if (availableStock < item.Quantity)
                {
                    return BadRequest(new
                    {
                        message = $"Insufficient non-expired stock for '{product.ProductName}'. Available: {availableStock}."
                    });
                }

                var remainingToDeduct = item.Quantity;
                foreach (var batch in validBatches)
                {
                    if (remainingToDeduct == 0) break;

                    if (batch.Quantity >= remainingToDeduct)
                    {
                        batch.Quantity -= remainingToDeduct;
                        remainingToDeduct = 0;
                    }
                    else
                    {
                        remainingToDeduct -= batch.Quantity;
                        batch.Quantity = 0;
                    }
                }

                totalAmount += product.Price * item.Quantity;
                orderItems.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                });
            }

            int? currentUserId = null;
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out var parsedId))
                currentUserId = parsedId;

            var order = new Order
            {
                UserId = currentUserId,
                OrderNumber = $"ORD-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
                CustomerName = request.CustomerName.Trim(),
                PhoneNumber = request.PhoneNumber.Trim(),
                DeliveryAddress = request.DeliveryAddress.Trim(),
                TotalAmount = totalAmount,
                PaymentMethod = "Cash on Delivery",
                Status = "Pending",
                OrderDate = DateTime.Now,
                OrderItems = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                order.OrderId,
                order.OrderNumber,
                order.OrderDate,
                order.CustomerName,
                order.TotalAmount,
                order.Status,
                order.PaymentMethod
            });
        }

        [Authorize]
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var result = orders.Select(o => new
            {
                o.OrderId,
                o.OrderNumber,
                o.TotalAmount,
                o.PaymentMethod,
                o.Status,
                o.OrderDate,
                o.DeliveryAddress,
                Items = o.OrderItems.Select(i => new
                {
                    ProductName = i.Product?.ProductName ?? "",
                    i.Quantity,
                    i.UnitPrice,
                    Subtotal = i.Quantity * i.UnitPrice
                })
            });

            return Ok(result);
        }

        [Authorize]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);

            if (order == null)
                return NotFound(new { message = "Order not found." });

            if (order.Status != "Pending")
                return BadRequest(new { message = "Only pending orders can be cancelled." });

            await RestoreOrderStockAsync(order);
            order.Status = "Cancelled";
            await _context.SaveChangesAsync();

            return Ok(new { message = "Order cancelled and stock restored successfully.", order.Status });
        }

        // التتبع مفتوح بدون تسجيل دخول، فما بنرجّع اسم الزبون ولا عنوانه
        [EnableRateLimiting("strict")]
        [HttpGet("track/{orderNumber}")]
        public async Task<IActionResult> TrackOrderByNumber(string orderNumber)
        {
            if (string.IsNullOrWhiteSpace(orderNumber))
                return BadRequest(new { message = "Order number is required." });

            var cleanNumber = orderNumber.Trim().ToUpper();
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderNumber.ToUpper() == cleanNumber);

            if (order == null)
                return NotFound(new { message = "No order found with this order number." });

            return Ok(new
            {
                order.OrderId,
                order.OrderNumber,
                order.TotalAmount,
                order.PaymentMethod,
                order.Status,
                order.OrderDate,
                Items = order.OrderItems.Select(i => new
                {
                    ProductName = i.Product?.ProductName ?? "",
                    i.Quantity,
                    i.UnitPrice,
                    Subtotal = i.Quantity * i.UnitPrice
                })
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var result = orders.Select(o => new
            {
                o.OrderId,
                o.OrderNumber,
                o.CustomerName,
                o.PhoneNumber,
                o.DeliveryAddress,
                o.TotalAmount,
                o.PaymentMethod,
                o.Status,
                o.OrderDate,
                ItemCount = o.OrderItems.Sum(i => i.Quantity)
            });

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
        {
            var allowedStatuses = new[] { "Pending", "Confirmed", "Delivered", "Cancelled" };
            if (!allowedStatuses.Contains(request.Status))
                return BadRequest(new { message = "Invalid order status." });

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                return NotFound(new { message = "Order not found." });

            if (request.Status == "Cancelled" && order.Status != "Cancelled")
            {
                await RestoreOrderStockAsync(order);
            }

            order.Status = request.Status;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Order status updated successfully.", order.Status });
        }

        private async Task RestoreOrderStockAsync(Order order)
        {
            foreach (var item in order.OrderItems)
            {
                var targetBatch = await _context.ProductBatches
                    .Where(b => b.ProductId == item.ProductId && (b.ExpirationDate == null || b.ExpirationDate >= DateTime.Today))
                    .OrderByDescending(b => b.ExpirationDate ?? DateTime.MaxValue)
                    .FirstOrDefaultAsync();

                if (targetBatch != null)
                {
                    targetBatch.Quantity += item.Quantity;
                }
                else
                {
                    _context.ProductBatches.Add(new ProductBatch
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        ReceivedDate = DateTime.Now,
                        ExpirationDate = DateTime.Today.AddDays(7)
                    });
                }
            }
        }
    }
}