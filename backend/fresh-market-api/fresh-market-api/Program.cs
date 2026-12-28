using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using fresh_market_api.data;
using fresh_market_api.helpers;
using fresh_market_api.models;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// ربط أوراكل باستخدام Connection String
var connectionString = builder.Configuration.GetConnectionString("OracleConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseOracle(connectionString));

// تفعيل الـ CORS عشان Angular يقدر يبعت طلبات للـ API
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("allow-angular", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
// حد لعدد المحاولات من نفس العنوان، عشان ما حدا يحزر كلمات السر أو أرقام الطلبات
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("strict", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});
// إعداد التحقق من التوكن (JWT) لحماية مسارات الأدمن
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Jwt:Key is missing. Set it with: dotnet user-secrets set \"Jwt:Key\" \"<random value, 32+ characters>\"");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            if (!string.IsNullOrEmpty(jti))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var revoked = await db.RevokedTokens.FirstOrDefaultAsync(t => t.Jti == jti);
                if (revoked != null)
                {
                    context.Fail("Token has been revoked.");
                }
            }
        }
    };
    });
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
// إنشاء حساب أدمن افتراضي مشفر إذا ما كان موجود بجدول USERS
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var adminExists = db.Users.FirstOrDefault(u => u.Username == "admin");
    // كلمة سر الأدمن بتيجي من الإعدادات، وإذا مش موجودة ما بننشئ الحساب
    var adminPassword = app.Configuration["Seed:AdminPassword"];
    if (adminExists == null && !string.IsNullOrWhiteSpace(adminPassword))
    {
        db.Users.Add(new User
        {
            FullName = "System Admin",
            Username = "admin",
            Email = "admin@freshmarket.com",
            PasswordHash = PasswordHelper.HashPassword(adminPassword),
            Role = "Admin",
            CreatedAt = DateTime.Now
        });
        db.SaveChanges();
    }

    // حساب تجريبي بصلاحية زبون، بينعمل بس على جهاز المطوّر
    if (app.Environment.IsDevelopment() && db.Users.FirstOrDefault(u => u.Username == "demo") == null)
    {
        db.Users.Add(new User
        {
            FullName = "Demo Customer",
            Username = "demo",
            Email = "demo@example.com",
            PasswordHash = PasswordHelper.HashPassword("Demo@1234"),
            Role = "Customer",
            CreatedAt = DateTime.Now
        });
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("allow-angular");

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
