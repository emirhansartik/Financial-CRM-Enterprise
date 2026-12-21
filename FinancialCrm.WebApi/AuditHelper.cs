using FinancialCrm.DataAccess;
using Microsoft.AspNetCore.Http;

namespace FinancialCrm.WebApi
{
    public static class AuditHelper
    {
        private static IHttpContextAccessor? _httpContextAccessor;

        public static void Configure(IHttpContextAccessor accessor)
        {
            _httpContextAccessor = accessor;
        }

        public static void Log(string? username, string action, string endpoint)
        {
            var context = _httpContextAccessor?.HttpContext;
            var forwardedFor = context?.Request.Headers["X-Forwarded-For"].FirstOrDefault();

            string ipAddress;
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                ipAddress = forwardedFor.Split(',')[0].Trim();
            }
            else
            {
                ipAddress = context?.Connection.RemoteIpAddress?.ToString() ?? "Bilinmiyor";
            }

            if (ipAddress == "::1")
            {
                ipAddress = "127.0.0.1 (Localhost)";
            }

            using (var db = new FinancialCrmDbEntities1())
            {
                db.AuditLogs.Add(new AuditLogs
                {
                    Username = string.IsNullOrWhiteSpace(username) ? "Bilinmiyor" : username,
                    Action = action,
                    Endpoint = endpoint,
                    IpAddress = ipAddress,
                    LogDate = DateTime.Now
                });
                db.SaveChanges();
            }
        }
    }
}