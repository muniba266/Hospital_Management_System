using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Pharmacist")]
    public class MedicinesController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public MedicinesController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index(string filter)
        {
            var q = _db.Medicines.AsQueryable();
            if (filter == "low") q = q.Where(m => m.Quantity <= m.ReorderLevel);
            else if (filter == "expired") q = q.Where(m => m.ExpiryDate < DateTime.Today);
            else if (filter == "expiring") q = q.Where(m => m.ExpiryDate >= DateTime.Today && m.ExpiryDate < DateTime.Today.AddDays(30));
            var list = await q.OrderBy(m => m.MedName).ToListAsync();
            ViewBag.Filter = filter;
            return View(list);
        }

        public IActionResult Create() => View(new Medicine { ReorderLevel = 10, ExpiryDate = DateTime.Today.AddYears(1) });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Medicine m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.Medicines.Add(m); await _db.SaveChangesAsync();
            _audit.Log("Pharmacy", $"Added medicine: {m.MedName}");
            TempData["Success"] = "Medicine added.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var m = await _db.Medicines.FindAsync(id);
            if (m == null) return NotFound();
            return View(m);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Medicine m)
        {
            if (id != m.MedicineID) return BadRequest();
            if (!ModelState.IsValid) return View(m);
            _db.Medicines.Update(m); await _db.SaveChangesAsync();
            _audit.Log("Pharmacy", $"Updated #{id}: {m.MedName}");
            TempData["Success"] = "Medicine updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.Medicines.FindAsync(id);
            if (m == null) return NotFound();
            try
            {
                _db.Medicines.Remove(m); await _db.SaveChangesAsync();
                _audit.Log("Pharmacy", $"Deleted: {m.MedName}");
                TempData["Success"] = "Deleted.";
            }
            catch { TempData["Error"] = "Cannot delete: medicine has been prescribed."; }
            return RedirectToAction("Index");
        }
    }
}
