using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Http;
using System.Net.Http.Headers;

namespace FinancialCrm.UI
{
    public static class ApiConfig
    {



        // SUNUCU ADRESİNİ SADECE BURADAN YÖNETECEĞİZ!
        // Evde yerel test yaparken: "https://localhost:7126"
        // Uzaktan sunucuya bağlanırken: Tünel veya Bulut Sunucu adresini buraya yapıştıracağız.
        public static string BaseUrl = "https://w605blgj-7126.euw.devtunnels.ms";

        // Oturum ve JWT Bilgileri (Uygulama açık kaldığı sürece RAM'de tutulur)
        public static string Token { get; set; }
        public static string Role { get; set; }
        public static string Username { get; set; }

        // Tüm formların kullanacağı yetkili HttpClient üretici
        public static HttpClient GetClient()
        {
            var client = new HttpClient();
            if (!string.IsNullOrEmpty(Token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            }
            return client;
        }


        public static string RefreshToken { get; set; }
        private static System.Windows.Forms.Timer _refreshTimer;
        private static bool _isRefreshing = false;

        public static void StartAutoRefresh(Form dashboardForm)
        {
            StopAutoRefresh();

            int refreshCount = 0;
            Label statusLabel = dashboardForm != null ? FindOrCreateTokenBadge(dashboardForm) : null;

            _refreshTimer = new System.Windows.Forms.Timer();
            _refreshTimer.Interval = 10000; // Test amaçlı 10 saniyede bir
            _refreshTimer.Tick += async (sender, e) =>
            {
                bool ok = await RefreshAccessTokenAsync();
                if (ok)
                {
                    refreshCount++;
                    string time = DateTime.Now.ToString("HH:mm:ss");
                    string shortRt = (!string.IsNullOrEmpty(RefreshToken) && RefreshToken.Length > 8)
                        ? RefreshToken.Substring(0, 8) + "..."
                        : RefreshToken;

                    Debug.WriteLine($"[AUTO REFRESH #{refreshCount}] {time} - Yeni JWT alındı. RT: {shortRt}");

                    if (dashboardForm != null && !dashboardForm.IsDisposed && statusLabel != null && !statusLabel.IsDisposed)
                    {
                        statusLabel.Text = $"Token Yenilendi #{refreshCount} ({time}) | RT: {shortRt}";
                        if (statusLabel.Parent != null)
                        {
                            statusLabel.Left = statusLabel.Parent.ClientSize.Width - statusLabel.Width - 18;
                        }
                    }
                }
            };
            _refreshTimer.Start();
        }

        private static Label FindOrCreateTokenBadge(Form form)
        {
            Control[] existing = form.Controls.Find("lblTokenStatus", true);
            if (existing.Length > 0 && existing[0] is Label)
                return (Label)existing[0];

            // Üstteki yeşil başlık panelini bul
            Control container = form;
            foreach (Control ctrl in form.Controls)
            {
                if (ctrl is Panel && ctrl.Top <= 5 && ctrl.Height > 20 && ctrl.Height <= 100 && ctrl.Width > form.ClientSize.Width / 2)
                {
                    container = ctrl;
                    break;
                }
            }

            string initialRt = (!string.IsNullOrEmpty(RefreshToken) && RefreshToken.Length > 8)
                ? RefreshToken.Substring(0, 8) + "..."
                : RefreshToken;

            Label badge = new Label
            {
                Name = "lblTokenStatus",
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold),
                ForeColor = System.Drawing.Color.White,
                BackColor = container == form
                    ? System.Drawing.Color.FromArgb(88, 175, 114)
                    : System.Drawing.Color.Transparent,
                Cursor = Cursors.Hand,
                Text = $"JWT Aktif | RT: {initialRt} (10 sn'de bir yenilenir)",
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            badge.Click += (s, e) =>
            {
                string jwtPreview = (!string.IsNullOrEmpty(Token) && Token.Length > 20)
                    ? Token.Substring(0, 20) + "..."
                    : Token;
                string rtPreview = (!string.IsNullOrEmpty(RefreshToken) && RefreshToken.Length > 20)
                    ? RefreshToken.Substring(0, 20) + "..."
                    : RefreshToken;

                MessageBox.Show(
                    $"Kullanıcı: {Username} ({Role})\n" +
                    $"Aktif JWT: {jwtPreview}\n" +
                    $"Aktif Refresh Token: {rtPreview}",
                    "Canlı Token Bilgisi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };

            container.Controls.Add(badge);
            int topY = container == form
                ? 18
                : Math.Max(8, (container.ClientSize.Height - badge.PreferredHeight) / 2);

            badge.Location = new System.Drawing.Point(
                container.ClientSize.Width - badge.PreferredWidth - 18,
                topY
            );
            badge.BringToFront();

            return badge;
        }

        public static void StopAutoRefresh()
        {
            if (_refreshTimer != null)
            {
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
                _refreshTimer = null;
            }
        }

        public static async Task<bool> RefreshAccessTokenAsync()
        {
            if (_isRefreshing || string.IsNullOrEmpty(RefreshToken))
                return false;

            _isRefreshing = true;
            try
            {
                var payload = JsonConvert.SerializeObject(new { RefreshToken = RefreshToken });
                var content = new StringContent(payload, Encoding.UTF8, "application/json");

                using (var client = new HttpClient())
                {
                    var response = await client.PostAsync($"{BaseUrl}/api/Auth/Refresh", content);
                    if (!response.IsSuccessStatusCode)
                        return false;

                    var body = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<LoginResponseDto>(body);

                    if (result == null || string.IsNullOrEmpty(result.token))
                        return false;

                    Token = result.token;
                    RefreshToken = result.refreshToken;
                    Role = result.role;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUTO REFRESH HATA] {ex.Message}");
                return false;
            }
            finally
            {
                _isRefreshing = false;
            }
        }
    }

}