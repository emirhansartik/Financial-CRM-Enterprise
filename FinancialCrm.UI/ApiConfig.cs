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
    }
}