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

                    // Token ve Rol bilgisini merkezi hafızaya alıyoruz
                    ApiConfig.Token = loginResult.token;
                    ApiConfig.Role = loginResult.role;
                    ApiConfig.Username = username;

                    // API'dan 200 döndüyse Dashboard formunu aç
                    FrmDashboard frm = new FrmDashboard();
                    frm.Show();
                    this.Hide(); // Login formunu gizle
                }
                else
                {
                    // API'den 401 döndüyse hata mesajı verdiriyoruz
                    MessageBox.Show("Kullanıcı adı veya şifre hatalı!", "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        public string message { get; set; }
        public string token { get; set; }
        public string role { get; set; }
    }
}