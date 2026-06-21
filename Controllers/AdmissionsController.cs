using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Receptionist")]
    public class AdmissionsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public AdmissionsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index(string status)
        {
            var query = _db.Admissions.Include(a => a.Patient).Include(a => a.Ward).AsQueryable();
            if (!string.IsNullOrEmpty(status)) query = query.Where(a => a.Status == status);
            var list = await query.OrderByDescending(a => a.AdmissionID).ToListAsync();
            ViewBag.Status = status;
            return View(list);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = $"{p.FullName} ({p.CNIC})" }).ToListAsync();
            ViewBag.Wards = await _db.Wards.Where(w => w.OccupiedBeds < w.Capacity).OrderBy(w => w.WardName)
                .Select(w => new SelectListItem { Value = w.WardID.ToString(), Text = $"{w.WardName} ({w.Capacity - w.OccupiedBeds} beds free)" }).ToListAsync();
            return View(new Admission { AdmissionDate = DateTime.Now, Status = "Admitted" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Admission m)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                    .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = p.FullName }).ToListAsync();
                ViewBag.Wards = await _db.Wards.Select(w => new SelectListItem { Value = w.WardID.ToString(), Text = w.WardName }).ToListAsync();
                return View(m);
            }

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var ward = await _db.Wards.FindAsync(m.WardID);
                if (ward == null || ward.OccupiedBeds >= ward.Capacity)
                {
                    TempData["Error"] = "Selected ward has no available beds.";
                    return RedirectToAction("Create");
                }
                m.Status = "Admitted";
                _db.Admissions.Add(m);
                ward.OccupiedBeds++;
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                _audit.Log("Admissions", $"Admitted patient #{m.PatientID} to ward {ward.WardName}");
                TempData["Success"] = "Patient admitted.";
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Admission failed: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Discharge(int id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var adm = await _db.Admissions.Include(a => a.Ward).FirstOrDefaultAsync(a => a.AdmissionID == id);
                if (adm == null) return NotFound();
                if (adm.Status == "Discharged") { TempData["Info"] = "Already discharged."; return RedirectToAction("Index"); }

                adm.Status = "Discharged";
                adm.DischargeDate = DateTime.Now;
                if (adm.Ward != null && adm.Ward.OccupiedBeds > 0) adm.Ward.OccupiedBeds--;
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                _audit.Log("Admissions", $"Discharged admission #{id}");
                TempData["Success"] = "Patient discharged.";
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Discharge failed: " + ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
