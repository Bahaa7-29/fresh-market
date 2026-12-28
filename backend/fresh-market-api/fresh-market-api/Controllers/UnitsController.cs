using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using fresh_market_api.data;
using fresh_market_api.models;

namespace fresh_market_api.Controllers
{
    [ApiController]
    [Route("api/units")]
    public class UnitsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UnitsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var units = await _context.Units.OrderBy(u => u.UnitId).ToListAsync();
            return Ok(units);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Unit unit)
        {
            if (string.IsNullOrWhiteSpace(unit.UnitName) || string.IsNullOrWhiteSpace(unit.UnitSymbol))
                return BadRequest(new { message = "Unit name and symbol are required." });

            _context.Units.Add(unit);
            await _context.SaveChangesAsync();
            return Ok(unit);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Unit updated)
        {
            var existing = await _context.Units.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Unit not found." });

            existing.UnitName = updated.UnitName;
            existing.UnitSymbol = updated.UnitSymbol;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _context.Units.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = "Unit not found." });

            _context.Units.Remove(existing);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Unit deleted successfully." });
        }
    }
}