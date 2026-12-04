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
                    var userRole = string.IsNullOrEmpty(loginUser.Role) ? "User" : loginUser.Role   ;
                    var token = GenerateJwtToken(loginUser.Username, userRole);

                    return Ok(new
                    {
                        message = "Giriş Başarılı",
                        token = token,
                        role = userRole
                    });
                }

                return Unauthorized("Kullanıcı adı veya şifre hatalı");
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
                expires: DateTime.Now.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}