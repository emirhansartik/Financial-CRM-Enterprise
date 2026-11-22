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
                // Veritabanındaki Users tablosundan eşleşme arıyoruz
                var loginUser = db.Users.FirstOrDefault(x => x.Username == user.Username && x.Password == user.Password);

                if (loginUser != null)
                {
                    var token = GenerateJwtToken(loginUser.Username);
                    return Ok(new { message = "Giriş Başarılı", token = token });
                }

                // Eşleşme yoksa 401 Unauthorized (Yetkisiz) kodu döner
                return Unauthorized("Kullanıcı adı veya şifre hatalı");
            }
        }

        private string GenerateJwtToken(string username)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("FinancialCrmEnterprise_2026_SuperSecret_JwtKey!"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username),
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