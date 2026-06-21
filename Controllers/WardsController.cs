using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Receptionist")]
    public class WardsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public WardsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index() =>
            View(await _db.Wards.OrderBy(w => w.WardName).ToListAsync());

        [AuthRequired(Roles = "Admin")]
        public IActionResult Create() => View(new Ward());

        [HttpPost, ValidateAntiForgeryToken, AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Create(Ward m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.Wards.Add(m); await _db.SaveChangesAsync();
            _audit.Log("Wards", $"Added ward: {m.WardName}");
            TempData["Success"] = "Ward added.";
            return RedirectToAction("Index");
        }

        [AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var w = await _db.Wards.FindAsync(id);
            if (w == null) return NotFound();
            return View(w);
        }

        [HttpPost, ValidateAntiForgeryToken, AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Ward m)
        {
            if (id != m.WardID) return BadRequest();
            if (!ModelState.IsValid) return View(m);
            _db.Wards.Update(m); await _db.SaveChangesAsync();
            _audit.Log("Wards", $"Updated ward: {m.WardName}");
            TempData["Success"] = "Updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken, AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var w = await _db.Wards.FindAsync(id);
            if (w == null) return NotFound();
            try
            {
                _db.Wards.Remove(w); await _db.SaveChangesAsync();
                _audit.Log("Wards", $"Deleted: {w.WardName}");
                TempData["Success"] = "Deleted.";
            }
            catch { TempData["Error"] = "Cannot delete: ward has linked admissions."; }
            return RedirectToAction("Index");
        }
    }
}
