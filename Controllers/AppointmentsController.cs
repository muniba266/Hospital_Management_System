using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Doctor,Receptionist")]
    public class AppointmentsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public AppointmentsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index(string status, DateTime? date)
        {
            var q = _db.Appointments.Include(a => a.Patient).Include(a => a.Doctor).AsQueryable();
            if (!string.IsNullOrEmpty(status)) q = q.Where(a => a.Status == status);
            if (date.HasValue) q = q.Where(a => a.AppointmentDate.Date == date.Value.Date);

            // Doctor only sees their own appointments
            var role = HttpContext.Session.GetRole();
            if (role == "Doctor")
            {
                var uid = HttpContext.Session.GetUserId();
                var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserID == uid);
                if (doctor != null) q = q.Where(a => a.DoctorID == doctor.DoctorID);
            }

            var list = await q.OrderByDescending(a => a.AppointmentDate).ToListAsync();
            ViewBag.Status = status;
            ViewBag.Date = date;
            return View(list);
        }

        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View(new Appointment { AppointmentDate = DateTime.Now.AddHours(1), Status = "Scheduled" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment m)
        {
            if (!ModelState.IsValid) { await LoadDropdowns(); return View(m); }

            // Double-booking check: same doctor + within 30 mins
            var slotStart = m.AppointmentDate.AddMinutes(-29);
            var slotEnd   = m.AppointmentDate.AddMinutes(29);
            bool clash = await _db.Appointments.AnyAsync(a =>
                a.DoctorID == m.DoctorID && a.Status == "Scheduled" &&
                a.AppointmentDate >= slotStart && a.AppointmentDate <= slotEnd);
            if (clash)
            {
                ModelState.AddModelError("", "Doctor already has an appointment within ±30 minutes of this slot.");
                await LoadDropdowns(); return View(m);
            }

            _db.Appointments.Add(m);
            await _db.SaveChangesAsync();
            _audit.Log("Appointments", $"Created appt #{m.AppointmentID}");
            TempData["Success"] = "Appointment scheduled.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var a = await _db.Appointments.FindAsync(id);
            if (a == null) return NotFound();
            await LoadDropdowns();
            return View(a);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Appointment m)
        {
            if (id != m.AppointmentID) return BadRequest();
            if (!ModelState.IsValid) { await LoadDropdowns(); return View(m); }
            _db.Appointments.Update(m);
            await _db.SaveChangesAsync();
            _audit.Log("Appointments", $"Updated appt #{id} to status {m.Status}");
            TempData["Success"] = "Appointment updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, string status)
        {
            var a = await _db.Appointments.FindAsync(id);
            if (a == null) return NotFound();
            a.Status = status;
            await _db.SaveChangesAsync();
            _audit.Log("Appointments", $"Set #{id} to {status}");
            TempData["Success"] = $"Appointment marked as {status}.";
            return RedirectToAction("Index");
        }

        private async Task LoadDropdowns()
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = $"{p.FullName} ({p.CNIC})" }).ToListAsync();
            ViewBag.Doctors = await _db.Doctors.Where(d => d.Status == "Active").OrderBy(d => d.FullName)
                .Select(d => new SelectListItem { Value = d.DoctorID.ToString(), Text = $"Dr. {d.FullName} ({d.Specialization})" }).ToListAsync();
        }
    }
}
