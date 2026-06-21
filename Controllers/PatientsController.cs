using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Doctor,Receptionist")]
    public class PatientsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;

        public PatientsController(HMSDbContext db, AuditLogger audit)
        {
            _db = db;
            _audit = audit;
        }

        public async Task<IActionResult> Index(string q)
        {
            var query = _db.Patients.AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(p =>
                    p.FullName.Contains(q) || p.CNIC.Contains(q) ||
                    p.ContactNumber.Contains(q) || p.BloodGroup.Contains(q));
            }
            var list = await query.OrderByDescending(p => p.PatientID).ToListAsync();
            ViewBag.Search = q;
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Patients
                .Include(x => x.Appointments).ThenInclude(a => a.Doctor)
                .Include(x => x.Admissions).ThenInclude(a => a.Ward)
                .Include(x => x.Bills)
                .Include(x => x.Prescriptions).ThenInclude(pr => pr.Doctor)
                .Include(x => x.LabTests)
                .FirstOrDefaultAsync(x => x.PatientID == id);
            if (p == null) return NotFound();
            return View(p);
        }

        [AuthRequired(Roles = "Admin,Receptionist")]
        public IActionResult Create() => View(new Patient { Status = "Active" });

        [HttpPost]
        [AuthRequired(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Patient model)
        {
            if (!ModelState.IsValid) return View(model);

            if (await _db.Patients.AnyAsync(p => p.CNIC == model.CNIC))
            {
                ModelState.AddModelError("CNIC", "A patient with this CNIC already exists.");
                return View(model);
            }

            model.RegistrationDate = DateTime.Now;
            _db.Patients.Add(model);
            await _db.SaveChangesAsync();
            _audit.Log("Patients", $"Created patient: {model.FullName} (#{model.PatientID})");

            TempData["Success"] = $"Patient {model.FullName} registered successfully.";
            return RedirectToAction("Index");
        }

        [AuthRequired(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _db.Patients.FindAsync(id);
            if (p == null) return NotFound();
            return View(p);
        }

        [HttpPost]
        [AuthRequired(Roles = "Admin,Receptionist")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Patient model)
        {
            if (id != model.PatientID) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            if (await _db.Patients.AnyAsync(p => p.CNIC == model.CNIC && p.PatientID != id))
            {
                ModelState.AddModelError("CNIC", "Another patient already uses this CNIC.");
                return View(model);
            }

            _db.Patients.Update(model);
            await _db.SaveChangesAsync();
            _audit.Log("Patients", $"Updated patient #{id}: {model.FullName}");

            TempData["Success"] = "Patient updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [AuthRequired(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Patients.FindAsync(id);
            if (p == null) return NotFound();
            try
            {
                _db.Patients.Remove(p);
                await _db.SaveChangesAsync();
                _audit.Log("Patients", $"Deleted patient #{id}: {p.FullName}");
                TempData["Success"] = "Patient deleted.";
            }
            catch
            {
                TempData["Error"] = "Cannot delete: this patient has linked records (bills, admissions, etc.). Mark as inactive instead.";
            }
            return RedirectToAction("Index");
        }
    }
}
