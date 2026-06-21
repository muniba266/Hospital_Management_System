using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Receptionist")]
    public class DoctorsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public DoctorsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index()
        {
            var list = await _db.Doctors.Include(d => d.Department).OrderBy(d => d.FullName).ToListAsync();
            return View(list);
        }

        [AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Departments = await DeptList();
            return View(new Doctor { Status = "Active", JoiningDate = DateTime.Today });
        }

        [HttpPost]
        [AuthRequired(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Doctor model)
        {
            if (!ModelState.IsValid) { ViewBag.Departments = await DeptList(); return View(model); }
            if (await _db.Doctors.AnyAsync(d => d.CNIC == model.CNIC))
            {
                ModelState.AddModelError("CNIC", "Doctor with this CNIC already exists.");
                ViewBag.Departments = await DeptList();
                return View(model);
            }
            _db.Doctors.Add(model);
            await _db.SaveChangesAsync();
            _audit.Log("Doctors", $"Added Dr. {model.FullName}");
            TempData["Success"] = $"Dr. {model.FullName} added successfully.";
            return RedirectToAction("Index");
        }

        [AuthRequired(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var d = await _db.Doctors.FindAsync(id);
            if (d == null) return NotFound();
            ViewBag.Departments = await DeptList();
            return View(d);
        }

        [HttpPost]
        [AuthRequired(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Doctor model)
        {
            if (id != model.DoctorID) return BadRequest();
            if (!ModelState.IsValid) { ViewBag.Departments = await DeptList(); return View(model); }
            _db.Doctors.Update(model);
            await _db.SaveChangesAsync();
            _audit.Log("Doctors", $"Updated Dr. {model.FullName}");
            TempData["Success"] = "Doctor updated.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [AuthRequired(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var d = await _db.Doctors.FindAsync(id);
            if (d == null) return NotFound();
            try
            {
                _db.Doctors.Remove(d);
                await _db.SaveChangesAsync();
                _audit.Log("Doctors", $"Deleted Dr. {d.FullName}");
                TempData["Success"] = "Doctor deleted.";
            }
            catch
            {
                TempData["Error"] = "Cannot delete: doctor has linked appointments/prescriptions. Mark as inactive instead.";
            }
            return RedirectToAction("Index");
        }

        private async Task<List<SelectListItem>> DeptList() =>
            await _db.Departments.OrderBy(x => x.DeptName)
                .Select(x => new SelectListItem { Value = x.DeptID.ToString(), Text = x.DeptName }).ToListAsync();
    }
}
