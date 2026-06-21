using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Doctor,Pharmacist")]
    public class PrescriptionsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public PrescriptionsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index()
        {
            var role = HttpContext.Session.GetRole();
            var q = _db.Prescriptions.Include(p => p.Patient).Include(p => p.Doctor)
                .Include(p => p.Items).AsQueryable();
            if (role == "Doctor")
            {
                var uid = HttpContext.Session.GetUserId();
                var doc = await _db.Doctors.FirstOrDefaultAsync(d => d.UserID == uid);
                if (doc != null) q = q.Where(p => p.DoctorID == doc.DoctorID);
            }
            return View(await q.OrderByDescending(p => p.PrescribedDate).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Prescriptions
                .Include(x => x.Patient).Include(x => x.Doctor)
                .Include(x => x.Items).ThenInclude(i => i.Medicine)
                .FirstOrDefaultAsync(x => x.PrescriptionID == id);
            if (p == null) return NotFound();
            return View(p);
        }

        [AuthRequired(Roles = "Admin,Doctor")]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View(new Prescription { PrescribedDate = DateTime.Now });
        }

        [HttpPost, ValidateAntiForgeryToken, AuthRequired(Roles = "Admin,Doctor")]
        public async Task<IActionResult> Create(Prescription model,
            int[] medIds, string[] dosages, string[] durations, int[] qtys)
        {
            if (!ModelState.IsValid) { await LoadDropdowns(); return View(model); }

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                _db.Prescriptions.Add(model);
                await _db.SaveChangesAsync();

                if (medIds != null)
                {
                    for (int i = 0; i < medIds.Length; i++)
                    {
                        if (medIds[i] == 0) continue;
                        int qty = qtys != null && i < qtys.Length ? qtys[i] : 1;
                        if (qty <= 0) qty = 1;
                        var med = await _db.Medicines.FindAsync(medIds[i]);
                        if (med == null) continue;
                        if (med.Quantity < qty)
                        {
                            await tx.RollbackAsync();
                            ModelState.AddModelError("", $"Insufficient stock for {med.MedName} (have {med.Quantity}, need {qty}).");
                            await LoadDropdowns();
                            return View(model);
                        }
                        med.Quantity -= qty;
                        _db.PrescriptionItems.Add(new PrescriptionItem
                        {
                            PrescriptionID = model.PrescriptionID,
                            MedicineID = medIds[i],
                            Dosage = dosages != null && i < dosages.Length ? dosages[i] : "",
                            Duration = durations != null && i < durations.Length ? durations[i] : "",
                            Quantity = qty
                        });
                    }
                    await _db.SaveChangesAsync();
                }
                await tx.CommitAsync();
                _audit.Log("Prescriptions", $"Created prescription #{model.PrescriptionID}");
                TempData["Success"] = "Prescription created successfully.";
                return RedirectToAction("Details", new { id = model.PrescriptionID });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError("", "Save failed: " + ex.Message);
                await LoadDropdowns();
                return View(model);
            }
        }

        private async Task LoadDropdowns()
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = $"{p.FullName} ({p.CNIC})" }).ToListAsync();
            ViewBag.Doctors = await _db.Doctors.Where(d => d.Status == "Active").OrderBy(d => d.FullName)
                .Select(d => new SelectListItem { Value = d.DoctorID.ToString(), Text = $"Dr. {d.FullName}" }).ToListAsync();
            ViewBag.Medicines = await _db.Medicines.Where(m => m.Quantity > 0).OrderBy(m => m.MedName)
                .Select(m => new { id = m.MedicineID, name = m.MedName, qty = m.Quantity }).ToListAsync();
        }
    }
}
