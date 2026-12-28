using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using fresh_market_api.data;
using fresh_market_api.models;

namespace fresh_market_api.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search,
            [FromQuery] int? categoryId,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] bool? availableOnly,
            [FromQuery] bool? featuredOnly,
            [FromQuery] string? sortBy)
        {
            var today = DateTime.Today;

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Unit)
                .Include(p => p.Batches)
                .ToListAsync();

            var result = products.Select(p =>
            {
                // بنحسب بس الدفعات اللي لسا صالحة ومش منتهية
                var validBatches = p.Batches
                    .Where(b => b.Quantity > 0 && (b.ExpirationDate == null || b.ExpirationDate.Value.Date > today))
                    .ToList();

                var availableQuantity = validBatches.Sum(b => b.Quantity);
                var nearestExpiration = validBatches
                    .Where(b => b.ExpirationDate != null)
                    .OrderBy(b => b.ExpirationDate)
                    .Select(b => b.ExpirationDate)
                    .FirstOrDefault();

                return new
                {
                    p.ProductId,
                    p.ProductName,
                    p.Description,
                    p.Price,
                    p.ImageUrl,
                    p.CategoryId,
                    CategoryName = p.Category?.CategoryName ?? "",
                    p.UnitId,
                    UnitName = p.Unit?.UnitName ?? "",
                    UnitSymbol = p.Unit?.UnitSymbol ?? "",
                    p.MinStockLevel,
                    IsFeatured = p.IsFeatured == 1,
                    AvailableQuantity = availableQuantity,
                    IsAvailable = availableQuantity > 0,
                    NearestExpirationDate = nearestExpiration
                };
            }).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                result = result.Where(p => p.ProductName.Contains(search, StringComparison.OrdinalIgnoreCase));

            if (categoryId.HasValue)
                result = result.Where(p => p.CategoryId == categoryId.Value);

            if (minPrice.HasValue)
                result = result.Where(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                result = result.Where(p => p.Price <= maxPrice.Value);

            if (availableOnly == true)
                result = result.Where(p => p.IsAvailable);

            if (featuredOnly == true)
                result = result.Where(p => p.IsFeatured);

            result = sortBy switch
            {
                "price_asc" => result.OrderBy(p => p.Price),
                "price_desc" => result.OrderByDescending(p => p.Price),
                "name_desc" => result.OrderByDescending(p => p.ProductName),
                _ => result.OrderBy(p => p.ProductName)
            };

            return Ok(result.ToList());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var today = DateTime.Today;
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Unit)
                .Include(p => p.Batches)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                return NotFound(new { message = "Product not found." });

            var validBatches = product.Batches
                .Where(b => b.Quantity > 0 && (b.ExpirationDate == null || b.ExpirationDate.Value.Date > today))
                .ToList();

            var availableQuantity = validBatches.Sum(b => b.Quantity);
            var nearestExpiration = validBatches
                .Where(b => b.ExpirationDate != null)
                .OrderBy(b => b.ExpirationDate)
                .Select(b => b.ExpirationDate)
                .FirstOrDefault();

            return Ok(new
            {
                product.ProductId,
                product.ProductName,
                product.Description,
                product.Price,
                product.ImageUrl,
                product.CategoryId,
                CategoryName = product.Category?.CategoryName ?? "",
                product.UnitId,
                UnitName = product.Unit?.UnitName ?? "",
                UnitSymbol = product.Unit?.UnitSymbol ?? "",
                product.MinStockLevel,
                IsFeatured = product.IsFeatured == 1,
                AvailableQuantity = availableQuantity,
                IsAvailable = availableQuantity > 0,
                NearestExpirationDate = nearestExpiration
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Product product)
        {
            if (string.IsNullOrWhiteSpace(product.ProductName) || product.Price < 0)
                return BadRequest(new { message = "Valid product name and price are required." });

            product.CreatedAt = DateTime.Now;
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return Ok(product);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Product updated)
        {
            var existing = await _context.Products.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Product not found." });

            existing.ProductName = updated.ProductName;
            existing.Description = updated.Description;
            existing.Price = updated.Price;
            existing.ImageUrl = updated.ImageUrl;
            existing.CategoryId = updated.CategoryId;
            existing.UnitId = updated.UnitId;
            existing.MinStockLevel = updated.MinStockLevel;
            existing.IsFeatured = updated.IsFeatured;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _context.Products.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Product not found." });

            _context.Products.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Product deleted successfully." });
        }
    }
}