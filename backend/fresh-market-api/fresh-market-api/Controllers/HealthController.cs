using Microsoft.AspNetCore.Mvc;
using fresh_market_api.data;

namespace fresh_market_api.Controllers
{
    [ApiController]
    [Route("api/health")]
    public class HealthController : ControllerBase
    {
        private readonly AppDbContext _context;

        public HealthController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("test-db")]
        public async Task<IActionResult> TestDatabase()
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync();
                if (canConnect)
                    return Ok(new { message = "الربط مع أوراكل شغال 100%" });

                return StatusCode(500, new { message = "فشل الاتصال بأوراكل" });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "فشل الاتصال بأوراكل" });
            }
        }
    }
}