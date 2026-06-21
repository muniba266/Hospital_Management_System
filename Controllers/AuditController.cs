using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin")]
    public class AuditController : Controller
    {
        private readonly HMSDbContext _db;
        public AuditController(HMSDbContext db) { _db = db; }

        public async Task<IActionResult> Index(string module, DateTime? from, DateTime? to, string user)
        {
            from ??= DateTime.Today.AddDays(-7);
            to   ??= DateTime.Today.AddDays(1);

            var q = _db.AuditLogs.AsQueryable();
            if (!string.IsNullOrEmpty(module)) q = q.Where(l => l.Module == module);
            if (!string.IsNullOrEmpty(user))   q = q.Where(l => l.Username == user);
            q = q.Where(l => l.LogTime >= from && l.LogTime <= to);

            var logs = await q.OrderByDescending(l => l.LogID).Take(500).ToListAsync();

            ViewBag.Modules = await _db.AuditLogs.Select(l => l.Module).Distinct().OrderBy(x => x).ToListAsync();
            ViewBag.Users   = await _db.AuditLogs.Select(l => l.Username).Distinct().OrderBy(x => x).ToListAsync();
            ViewBag.Module = module; ViewBag.User = user;
            ViewBag.From = from; ViewBag.To = to;
            return View(logs);
        }
    }
}
