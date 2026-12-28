using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using fresh_market_api.data;

namespace fresh_market_api.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/dashboard")]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var today = DateTime.Today;
            var expiryThreshold = today.AddDays(7);

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Batches)
                .ToListAsync();

            var totalCategories = await _context.Categories.CountAsync();

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .ThenInclude(p => p!.Category)
                .ToListAsync();

            var activeOrders = orders.Where(o => o.Status != "Cancelled").ToList();

            var lowStockProducts = products
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.MinStockLevel,
                    CurrentStock = p.Batches
                        .Where(b => b.Quantity > 0 && (b.ExpirationDate == null || b.ExpirationDate.Value.Date > today))
                        .Sum(b => b.Quantity)
                })
                .Where(x => x.CurrentStock <= x.MinStockLevel)
                .ToList();

            var expiringSoonProducts = products
                .SelectMany(p => p.Batches.Select(b => new { Product = p, Batch = b }))
                .Where(x => x.Batch.Quantity > 0 && x.Batch.ExpirationDate != null && x.Batch.ExpirationDate.Value.Date <= expiryThreshold)
                .OrderBy(x => x.Batch.ExpirationDate)
                .Select(x => new
                {
                    x.Batch.BatchId,
                    x.Product.ProductId,
                    x.Product.ProductName,
                    x.Batch.Quantity,
                    x.Batch.ExpirationDate,
                    IsExpired = x.Batch.ExpirationDate!.Value.Date <= today
                })
                .ToList();

            var revenueByCategory = activeOrders
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.Product?.Category?.CategoryName ?? "Uncategorized")
                .Select(g => new
                {
                    CategoryName = g.Key,
                    Revenue = g.Sum(i => i.Quantity * i.UnitPrice)
                })
                .OrderByDescending(x => x.Revenue)
                .ToList();

            return Ok(new
            {
                TotalProducts = products.Count,
                TotalCategories = totalCategories,
                TotalOrders = orders.Count,
                PendingOrders = orders.Count(o => o.Status == "Pending"),
                TotalSales = activeOrders.Sum(o => o.TotalAmount),
                LowStockProducts = lowStockProducts,
                ExpiringSoonProducts = expiringSoonProducts,
                RevenueByCategory = revenueByCategory
            });
        }
    }
}