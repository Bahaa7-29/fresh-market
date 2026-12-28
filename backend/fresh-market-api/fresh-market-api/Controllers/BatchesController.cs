using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using fresh_market_api.data;
using fresh_market_api.models;

namespace fresh_market_api.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/batches")]
    public class BatchesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BatchesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var batches = await _context.ProductBatches
                .Include(b => b.Product)
                .OrderBy(b => b.ExpirationDate)
                .Select(b => new
                {
                    b.BatchId,
                    b.ProductId,
                    ProductName = b.Product != null ? b.Product.ProductName : "",
                    b.Quantity,
                    b.ExpirationDate,
                    b.ReceivedDate
                })
                .ToListAsync();

            return Ok(batches);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductBatch batch)
        {
            if (batch.ProductId <= 0 || batch.Quantity < 0)
                return BadRequest(new { message = "Valid product and quantity are required." });

            batch.ReceivedDate = DateTime.Now;
            _context.ProductBatches.Add(batch);
            await _context.SaveChangesAsync();
            return Ok(batch);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductBatch updated)
        {
            var existing = await _context.ProductBatches.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Batch not found." });

            existing.Quantity = updated.Quantity;
            existing.ExpirationDate = updated.ExpirationDate;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _context.ProductBatches.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Batch not found." });

            _context.ProductBatches.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Batch deleted successfully." });
        }
    }
}