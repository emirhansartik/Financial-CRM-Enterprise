using FinancialCrm.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialCrm.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AuditLogsController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAuditLogs()
        {
            using (var db = new FinancialCrmDbEntities1())
            {
                var logs = db.AuditLogs
                    .OrderByDescending(x => x.LogDate)
                    .Take(50)
                    .Select(x => new
                    {
                        x.LogId,
                        x.Username,
                        x.Action,
                        x.Endpoint,
                        x.IpAddress,
                        x.LogDate
                    })
                    .ToList();

                return Ok(logs);
            }
        }
    }
}