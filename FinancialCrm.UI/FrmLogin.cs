using System;
using System.Net.Http;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace FinancialCrm.UI
{
    public partial class FrmLogin : Form
    {
        public FrmLogin()
        {
            InitializeComponent();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        // Kullanıcı adı ve şifre kontrolü
        private async void btnGiris_Click(object sender, EventArgs e)
        {
            var username = txtUsername.Text;
            var password = txtPassword.Text;

            // Verileri JSON formatına dönüştürüp paketliyoruz
            var json = JsonConvert.SerializeObject(new LoginDto { Username = username, Password = password });
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using (var client = ApiConfig.GetClient())
            {
                // AuthController içindeki Login metoduna POST isteği atıyoruz
                var response = await client.PostAsync($"{ApiConfig.BaseUrl}/api/Auth/Login", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    var loginResult = JsonConvert.DeserializeObject<LoginResponseDto>(responseBody);

                    if (loginResult == null || string.IsNullOrEmpty(loginResult.token))
                    {
                        MessageBox.Show($"Sunucudan boş yanıt geldi. Kod: {(int)response.StatusCode}");
                        return;
                    }

                    // Token, Refresh Token ve Rol bilgisini merkezi hafızaya alıyoruz
                    ApiConfig.Token = loginResult.token;
                    ApiConfig.RefreshToken = loginResult.refreshToken;
                    ApiConfig.Role = loginResult.role;
                    ApiConfig.Username = username;

                    // API'den 200 döndüyse Dashboard formunu aç ve 10 sn'lik otomatik yenilemeyi başlat
                    FrmDashboard frm = new FrmDashboard();
                    frm.Show();
                    ApiConfig.StartAutoRefresh(frm);
                    this.Hide();
                }
                else if ((int)response.StatusCode == 429) // Too Many Requests
                {
                    MessageBox.Show("Çok fazla giriş denemesi yaptınız! Lütfen 1 dakika bekleyin.",
                        "Güvenlik Engeli (429)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized) // 401
                {
                    MessageBox.Show("Kullanıcı adı veya şifre hatalı!",
                        "Giriş Başarısız (401)", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Beklenmeyen hata oluştu. Kod: {(int)response.StatusCode}",
                        "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void FrmLogin_Load(object sender, EventArgs e)
        {

        }
    }

    public class LoginDto
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponseDto
    {
        public string refreshToken { get; set; }
        public string message { get; set; }
        public string token { get; set; }
        public string role { get; set; }
    }
}