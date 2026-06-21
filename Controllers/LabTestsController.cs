using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Doctor")]
    public class LabTestsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public LabTestsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index(string status)
        {
            var q = _db.LabTests.Include(l => l.Patient).Include(l => l.Doctor).AsQueryable();
            if (!string.IsNullOrEmpty(status)) q = q.Where(l => l.Status == status);
            ViewBag.Status = status;
            return View(await q.OrderByDescending(l => l.TestDate).ToListAsync());
        }

        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View(new LabTest { TestDate = DateTime.Now, Status = "Pending" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LabTest m)
        {
            if (!ModelState.IsValid) { await LoadDropdowns(); return View(m); }
            _db.LabTests.Add(m); await _db.SaveChangesAsync();
            _audit.Log("LabTests", $"Ordered: {m.TestName} for patient #{m.PatientID}");
            TempData["Success"] = "Lab test ordered.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var l = await _db.LabTests.FindAsync(id);
            if (l == null) return NotFound();
            await LoadDropdowns();
            return View(l);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LabTest m)
        {
            if (id != m.TestID) return BadRequest();
            if (!ModelState.IsValid) { await LoadDropdowns(); return View(m); }
            _db.LabTests.Update(m); await _db.SaveChangesAsync();
            _audit.Log("LabTests", $"Updated test #{id}");
            TempData["Success"] = "Lab test updated.";
            return RedirectToAction("Index");
        }

        private async Task LoadDropdowns()
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = $"{p.FullName} ({p.CNIC})" }).ToListAsync();
            ViewBag.Doctors = await _db.Doctors.Where(d => d.Status == "Active").OrderBy(d => d.FullName)
                .Select(d => new SelectListItem { Value = d.DoctorID.ToString(), Text = $"Dr. {d.FullName}" }).ToListAsync();
        }
    }
}
