using FinancialCrm.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace FinancialCrm.WebApi.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        // 1. TÜM KULLANICILARI LİSTELE (GET) - Şifreler gizli, Roller görünür
        [HttpGet]
        public IActionResult GetUserList()
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                var values = db.Users
                    .Select(x => new
                    {
                        x.UserId,
                        x.Username,
                        Password = "********", // Ağ üzerinden şifre/hash sızıntısını önler
                        x.Role
                    })
                    .ToList();

                return Ok(values);
            }
        }

        // 2. YENİ KULLANICI EKLE (POST) - Şifre BCrypt ile hash'lenir
        [HttpPost]
        public IActionResult CreateUser(Users user)
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
                if (string.IsNullOrEmpty(user.Role))
                {
                    user.Role = "User";
                }

                db.Users.Add(user);
                db.SaveChanges();
                AuditHelper.Log(User.Identity?.Name, "CREATE", $"{Request.Method} {Request.Path}");
                return Ok("Kullanıcı başarıyla eklendi.");
            }
        }

        // 3. KULLANICI BİLGİLERİNİ / ŞİFRESİNİ GÜNCELLE (PUT)
        [HttpPut]
        public IActionResult UpdateUser(Users user)
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                var existingUser = db.Users.Find(user.UserId);
                if (existingUser == null)
                {
                    return NotFound("Güncellenecek kullanıcı bulunamadı.");
                }

                existingUser.Username = user.Username;

                // Şifre maskeli ("********") veya boş gelmediyse yeni şifreyi hash'le
                if (!string.IsNullOrEmpty(user.Password) && user.Password != "********")
                {
                    existingUser.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
                }

                if (!string.IsNullOrEmpty(user.Role))
                {
                    existingUser.Role = user.Role;
                }

                db.SaveChanges();
                AuditHelper.Log(User.Identity?.Name, "UPDATE", $"{Request.Method} {Request.Path}");
                return Ok("Kullanıcı bilgileri başarıyla güncellendi.");
            }
        }

        // 4. KULLANICI SİL (DELETE)
        [HttpDelete("{id}")]
        public IActionResult DeleteUser(int id)
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                var value = db.Users.Find(id);
                if (value == null)
                {
                    return NotFound("Silinecek kullanıcı bulunamadı.");
                }

                db.Users.Remove(value);
                db.SaveChanges();
                AuditHelper.Log(User.Identity?.Name, "DELETE", $"{Request.Method} {Request.Path}");
                return Ok("Kullanıcı başarıyla silindi.");
            }
        }
    }
}