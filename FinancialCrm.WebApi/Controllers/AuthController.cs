using System.Security.Cryptography;
using Microsoft.AspNetCore.RateLimiting;
using FinancialCrm.DataAccess;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;

namespace FinancialCrm.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        [EnableRateLimiting("login")]
        [HttpPost("Login")]
        public IActionResult Login(Users user)
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                var loginUser = db.Users.FirstOrDefault(x => x.Username == user.Username);

                if (loginUser == null)
                    return Unauthorized("Kullanıcı adı veya şifre hatalı");

                bool isPasswordValid = false;

                if (!string.IsNullOrEmpty(loginUser.Password) && loginUser.Password.StartsWith("$2"))
                {
                    // Şifre BCrypt ile hash'lenmişse doğrula
                    isPasswordValid = BCrypt.Net.BCrypt.Verify(user.Password, loginUser.Password);
                }
                else if (loginUser.Password == user.Password)
                {
                    // Eski plain-text şifreyle ilk girişte doğrula ve DB'de otomatik BCrypt'e çevir
                    isPasswordValid = true;
                    loginUser.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
                    db.SaveChanges();
                }

                if (isPasswordValid)
                {
                    var userRole = string.IsNullOrEmpty(loginUser.Role) ? "User" : loginUser.Role;
                    var token = GenerateJwtToken(loginUser.Username, userRole);
                    var refreshToken = GenerateRefreshToken();

                    loginUser.RefreshToken = refreshToken;
                    loginUser.RefreshTokenExpiry = DateTime.Now.AddDays(7);
                    db.SaveChanges();

                    AuditHelper.Log(loginUser.Username, "LOGIN", $"{Request.Method} {Request.Path}");
                    return Ok(new
                    {
                        message = "Giriş Başarılı",
                        token = token,
                        refreshToken = refreshToken,
                        role = userRole
                    });
                }

                return Unauthorized("Kullanıcı adı veya şifre hatalı");
            }
        }

        [HttpPost("Refresh")]
        public IActionResult Refresh([FromBody] RefreshTokenRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest(new { message = "Refresh token boş olamaz." });

            using (var db = new FinancialCrmDbEntities1())
            {
                var user = db.Users.FirstOrDefault(x => x.RefreshToken == request.RefreshToken);

                if (user == null || user.RefreshTokenExpiry == null || user.RefreshTokenExpiry < DateTime.Now)
                    return Unauthorized(new { message = "Geçersiz veya süresi dolmuş refresh token." });

                var userRole = string.IsNullOrEmpty(user.Role) ? "User" : user.Role;
                var newToken = GenerateJwtToken(user.Username, userRole);
                var newRefreshToken = GenerateRefreshToken();

                // Token Rotation: eski refresh token geçersiz olur, yenisi DB'ye yazılır
                user.RefreshToken = newRefreshToken;
                user.RefreshTokenExpiry = DateTime.Now.AddDays(7);
                db.SaveChanges();

                return Ok(new
                {
                    message = "Token yenilendi",
                    token = newToken,
                    refreshToken = newRefreshToken,
                    role = userRole
                });
            }
        }

        private string GenerateJwtToken(string username, string role)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("FinancialCrmEnterprise_2026_SuperSecret_JwtKey!"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: "FinancialCrmApi",
                audience: "FinancialCrmClient",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(2), // Sunum sonrası AddHours(2) yapabilirsin
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
                return Convert.ToBase64String(randomBytes);
            }
        }
    }

    public class RefreshTokenRequestDto
    {
        public string? RefreshToken { get; set; }
    }
}