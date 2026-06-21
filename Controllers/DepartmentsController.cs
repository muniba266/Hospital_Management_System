using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin")]
    public class DepartmentsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public DepartmentsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index() =>
            View(await _db.Departments.OrderBy(d => d.DeptName).ToListAsync());

        public IActionResult Create() => View(new Department());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.Departments.Add(m); await _db.SaveChangesAsync();
            _audit.Log("Departments", $"Added: {m.DeptName}");
            TempData["Success"] = "Department added.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var d = await _db.Departments.FindAsync(id);
            if (d == null) return NotFound();
            return View(d);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Department m)
        {
            if (id != m.DeptID) return BadRequest();
            if (!ModelState.IsValid) return View(m);
            _db.Departments.Update(m); await _db.SaveChangesAsync();
            _audit.Log("Departments", $"Updated #{id}: {m.DeptName}");
            TempData["Success"] = "Updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var d = await _db.Departments.FindAsync(id);
            if (d == null) return NotFound();
            try
            {
                _db.Departments.Remove(d); await _db.SaveChangesAsync();
                _audit.Log("Departments", $"Deleted: {d.DeptName}");
                TempData["Success"] = "Deleted.";
            }
            catch { TempData["Error"] = "Cannot delete: department has linked doctors/staff."; }
            return RedirectToAction("Index");
        }
    }
}
