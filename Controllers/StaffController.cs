using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin")]
    public class StaffController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public StaffController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index() =>
            View(await _db.StaffMembers.Include(s => s.Department).OrderBy(s => s.FullName).ToListAsync());

        public async Task<IActionResult> Create()
        {
            await LoadDepts();
            return View(new Staff { Status = "Active", JoiningDate = DateTime.Today });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Staff m)
        {
            if (!ModelState.IsValid) { await LoadDepts(); return View(m); }
            if (await _db.StaffMembers.AnyAsync(s => s.CNIC == m.CNIC))
            {
                ModelState.AddModelError("CNIC", "Staff with this CNIC already exists.");
                await LoadDepts(); return View(m);
            }
            _db.StaffMembers.Add(m); await _db.SaveChangesAsync();
            _audit.Log("Staff", $"Added: {m.FullName}");
            TempData["Success"] = "Staff member added.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.StaffMembers.FindAsync(id);
            if (s == null) return NotFound();
            await LoadDepts(); return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Staff m)
        {
            if (id != m.StaffID) return BadRequest();
            if (!ModelState.IsValid) { await LoadDepts(); return View(m); }
            _db.StaffMembers.Update(m); await _db.SaveChangesAsync();
            _audit.Log("Staff", $"Updated: {m.FullName}");
            TempData["Success"] = "Updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _db.StaffMembers.FindAsync(id);
            if (s == null) return NotFound();
            _db.StaffMembers.Remove(s); await _db.SaveChangesAsync();
            _audit.Log("Staff", $"Deleted: {s.FullName}");
            TempData["Success"] = "Deleted.";
            return RedirectToAction("Index");
        }

        private async Task LoadDepts()
        {
            ViewBag.Departments = await _db.Departments.OrderBy(d => d.DeptName)
                .Select(d => new SelectListItem { Value = d.DeptID.ToString(), Text = d.DeptName }).ToListAsync();
        }
    }
}
