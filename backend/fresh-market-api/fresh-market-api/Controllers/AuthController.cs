using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using fresh_market_api.data;
using fresh_market_api.helpers;
using fresh_market_api.models;

namespace fresh_market_api.Controllers
{
    public class RegisterRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [EnableRateLimiting("strict")]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!InputValidator.IsSafeText(request.FullName) || request.FullName.Trim().Length < 3)
                return BadRequest(new { message = "Full name must be at least 3 valid characters without special symbols." });

            if (!InputValidator.IsValidUsername(request.Username))
                return BadRequest(new { message = "Username must be 3-30 characters (letters, numbers, ., _, - only)." });

            if (!InputValidator.IsValidEmail(request.Email))
                return BadRequest(new { message = "Please enter a valid email address." });

            if (!InputValidator.IsValidPassword(request.Password))
                return BadRequest(new { message = "Password must be at least 8 characters and include uppercase, lowercase, number, and a special character (@$!%*?&#._-)." });

            var cleanUsername = request.Username.Trim().ToLower();
            var cleanEmail = request.Email.Trim().ToLower();

            // استخدام FirstOrDefaultAsync بدل AnyAsync لتفادي أي مشاكل ترجمة بوليان في أوراكل
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == cleanUsername || u.Email.ToLower() == cleanEmail);

            if (existingUser != null)
                return BadRequest(new { message = "Username or email is already taken." });

            var user = new User
            {
                FullName = request.FullName.Trim(),
                Username = cleanUsername,
                Email = cleanEmail,
                PasswordHash = PasswordHelper.HashPassword(request.Password),
                Role = "Customer",
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(user);
            return Ok(new
            {
                token,
                user.UserId,
                user.FullName,
                user.Username,
                user.Email,
                user.Role
            });
        }

        [EnableRateLimiting("strict")]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // رفض أي محاولة إدخال رموز غريبة أو كود اختراق باليوزرنيم من البداية
            if (!InputValidator.IsValidUsername(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Invalid username format or empty password." });

            var cleanUsername = request.Username.Trim().ToLower();
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == cleanUsername);

            if (user == null || !PasswordHelper.VerifyPassword(request.Password, user.PasswordHash))
                return Unauthorized(new { message = "Invalid username or password." });

            var token = GenerateJwtToken(user);
            return Ok(new
            {
                token,
                user.UserId,
                user.FullName,
                user.Username,
                user.Email,
                user.Role
            });
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            if (string.IsNullOrEmpty(jti))
                return Ok(new { message = "Logged out." });

            var alreadyRevoked = await _context.RevokedTokens.FirstOrDefaultAsync(t => t.Jti == jti);
            if (alreadyRevoked == null)
            {
                var expClaim = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
                var expiresAt = long.TryParse(expClaim, out var expSeconds)
                    ? DateTimeOffset.FromUnixTimeSeconds(expSeconds).LocalDateTime
                    : DateTime.Now.AddHours(8);

                _context.RevokedTokens.Add(new RevokedToken
                {
                    Jti = jti,
                    ExpiresAt = expiresAt,
                    RevokedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return Ok(new { message = "Logged out and token revoked successfully." });
        }

        private string GenerateJwtToken(User user)
        {
            var jwtKey = _config["Jwt:Key"]!;
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // إضافة Jti فريد لكل توكن عشان نقدر نلغيه لحاله بجدول REVOKED_TOKENS
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(8),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}