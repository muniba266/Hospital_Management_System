using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired]
    public class DashboardController : Controller
    {
        private readonly HMSDbContext _db;
        public DashboardController(HMSDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            var role = HttpContext.Session.GetRole() ?? "";
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            ViewBag.Role = role;

            // Load doctor record once if role is Doctor
            int? myDoctorId = null;
            if (role == "Doctor")
            {
                var uid = HttpContext.Session.GetUserId();
                myDoctorId = await _db.Doctors.Where(d => d.UserID == uid).Select(d => (int?)d.DoctorID).FirstOrDefaultAsync();
            }
            ViewBag.MyDoctorId = myDoctorId;

            // ===== Common KPIs =====
            ViewBag.PatientCount    = await _db.Patients.CountAsync(p => p.Status == "Active");
            ViewBag.DoctorCount     = await _db.Doctors.CountAsync(d => d.Status == "Active");
            ViewBag.TodayAppts      = role == "Doctor" && myDoctorId != null
                ? await _db.Appointments.CountAsync(a => a.AppointmentDate.Date == today && a.DoctorID == myDoctorId)
                : await _db.Appointments.CountAsync(a => a.AppointmentDate.Date == today);
            ViewBag.BedsAvailable   = await _db.Wards.SumAsync(w => w.Capacity - w.OccupiedBeds);
            ViewBag.TotalBeds       = await _db.Wards.SumAsync(w => w.Capacity);
            ViewBag.LowStockCount   = await _db.Medicines.CountAsync(m => m.Quantity <= m.ReorderLevel);
            ViewBag.RevenueMTD      = await _db.Bills.Where(b => b.BillDate >= monthStart)
                                                       .SumAsync(b => (decimal?)b.PaidAmount) ?? 0m;
            ViewBag.AdmittedCount   = await _db.Admissions.CountAsync(a => a.Status == "Admitted");
            ViewBag.PendingTests    = await _db.LabTests.CountAsync(l => l.Status == "Pending");

            // ===== Role-specific KPIs =====
            if (role == "Doctor" && myDoctorId != null)
            {
                ViewBag.MyPatientsCount = await _db.Appointments
                    .Where(a => a.DoctorID == myDoctorId)
                    .Select(a => a.PatientID).Distinct().CountAsync();
                ViewBag.MyAppointmentsTotal = await _db.Appointments.CountAsync(a => a.DoctorID == myDoctorId);
                ViewBag.MyPrescriptions = await _db.Prescriptions.CountAsync(p => p.DoctorID == myDoctorId);
                ViewBag.MyLabTests = await _db.LabTests.CountAsync(l => l.DoctorID == myDoctorId);
                ViewBag.MyPendingAppts = await _db.Appointments.CountAsync(a => a.DoctorID == myDoctorId && a.Status == "Scheduled");
            }
            else if (role == "Pharmacist")
            {
                ViewBag.TotalMeds = await _db.Medicines.CountAsync();
                ViewBag.ExpiredCount = await _db.Medicines.CountAsync(m => m.ExpiryDate < today);
                ViewBag.NearExpiryCount = await _db.Medicines.CountAsync(m => m.ExpiryDate >= today && m.ExpiryDate < today.AddDays(30));
                ViewBag.InventoryValue = await _db.Medicines.SumAsync(m => (decimal?)(m.UnitPrice * m.Quantity)) ?? 0m;
                ViewBag.PrescriptionsToday = await _db.Prescriptions.CountAsync(p => p.PrescribedDate.Date == today);
            }
            else if (role == "Receptionist")
            {
                ViewBag.UnpaidBills = await _db.Bills.CountAsync(b => b.PaidStatus == "Unpaid");
                ViewBag.OutstandingAmount = await _db.Bills.Where(b => b.PaidStatus != "Paid")
                    .SumAsync(b => (decimal?)(b.TotalAmount - b.PaidAmount)) ?? 0m;
            }

            return View();
        }

        // ============= CHART DATA =============

        public async Task<IActionResult> AppointmentsByDay()
        {
            var role = HttpContext.Session.GetRole() ?? "";
            var start = DateTime.Today.AddDays(-6);

            var query = _db.Appointments.Where(a => a.AppointmentDate.Date >= start);
            if (role == "Doctor")
            {
                var uid = HttpContext.Session.GetUserId();
                var did = await _db.Doctors.Where(d => d.UserID == uid).Select(d => (int?)d.DoctorID).FirstOrDefaultAsync();
                if (did != null) query = query.Where(a => a.DoctorID == did);
            }

            var data = await query
                .GroupBy(a => a.AppointmentDate.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .ToListAsync();

            var labels = new List<string>();
            var values = new List<int>();
            for (int i = 0; i < 7; i++)
            {
                var d = start.AddDays(i);
                labels.Add(d.ToString("ddd dd"));
                values.Add(data.FirstOrDefault(x => x.Date == d)?.Count ?? 0);
            }
            return Json(new { labels, values });
        }

        public async Task<IActionResult> RevenueByMonth()
        {
            var labels = new List<string>();
            var values = new List<decimal>();
            for (int i = 5; i >= 0; i--)
            {
                var m = DateTime.Today.AddMonths(-i);
                var ms = new DateTime(m.Year, m.Month, 1);
                var me = ms.AddMonths(1);
                var sum = await _db.Bills.Where(b => b.BillDate >= ms && b.BillDate < me)
                                          .SumAsync(b => (decimal?)b.PaidAmount) ?? 0m;
                labels.Add(ms.ToString("MMM yy"));
                values.Add(sum);
            }
            return Json(new { labels, values });
        }

        public async Task<IActionResult> PatientsByGender()
        {
            var data = await _db.Patients
                .GroupBy(p => p.Gender)
                .Select(g => new { Gender = g.Key, Count = g.Count() })
                .ToListAsync();
            var labels = data.Select(d =>
                d.Gender == "M" ? "Male" : (d.Gender == "F" ? "Female" : "Other")).ToList();
            var values = data.Select(d => d.Count).ToList();
            return Json(new { labels, values });
        }

        public async Task<IActionResult> WardOccupancy()
        {
            var wards = await _db.Wards.OrderBy(w => w.WardName).ToListAsync();
            return Json(new
            {
                labels    = wards.Select(w => w.WardName).ToList(),
                occupied  = wards.Select(w => w.OccupiedBeds).ToList(),
                available = wards.Select(w => w.Capacity - w.OccupiedBeds).ToList()
            });
        }

        public async Task<IActionResult> TopDiagnoses()
        {
            var data = await _db.Prescriptions
                .Where(p => !string.IsNullOrEmpty(p.Diagnosis))
                .GroupBy(p => p.Diagnosis)
                .Select(g => new { Diagnosis = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToListAsync();
            return Json(new
            {
                labels = data.Select(d => d.Diagnosis).ToList(),
                values = data.Select(d => d.Count).ToList()
            });
        }

        // ============= NOTIFICATIONS (role-aware + read tracking) =============

        public async Task<IActionResult> NotificationCount()
        {
            var items = await BuildNotifications();
            return Json(new { count = items.Count });
        }

        public async Task<IActionResult> Notifications()
        {
            var items = await BuildNotifications();
            return Json(new { items });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var uid = HttpContext.Session.GetUserId();
            if (uid == null) return Unauthorized();

            var items = await BuildNotifications();
            foreach (var n in items)
            {
                bool already = await _db.NotificationReads
                    .AnyAsync(r => r.UserID == uid && r.NotificationKey == n.key);
                if (!already)
                {
                    _db.NotificationReads.Add(new NotificationRead
                    {
                        UserID = uid.Value,
                        NotificationKey = n.key,
                        ReadAt = DateTime.Now
                    });
                }
            }
            await _db.SaveChangesAsync();
            return Json(new { success = true });
        }

        // Builds notifications appropriate for the current role,
        // filtering out ones already marked as read by this user.
        private async Task<List<NotifItem>> BuildNotifications()
        {
            var role = HttpContext.Session.GetRole() ?? "";
            var uid = HttpContext.Session.GetUserId();
            var today = DateTime.Today;

            var read = uid == null ? new HashSet<string>() :
                (await _db.NotificationReads.Where(r => r.UserID == uid).Select(r => r.NotificationKey).ToListAsync())
                .ToHashSet();

            var items = new List<NotifItem>();

            // ============ Pharmacist + Admin: pharmacy alerts ============
            if (role == "Admin" || role == "Pharmacist")
            {
                var lowStock = await _db.Medicines.Where(m => m.Quantity <= m.ReorderLevel).Take(5).ToListAsync();
                foreach (var m in lowStock)
                {
                    var key = $"lowstock_{m.MedicineID}";
                    if (read.Contains(key)) continue;
                    items.Add(new NotifItem {
                        key = key, severity = "warning", icon = "fa-triangle-exclamation",
                        title = $"Low stock: {m.MedName}",
                        text  = $"Only {m.Quantity} units left (reorder at {m.ReorderLevel})"
                    });
                }

                var expiring = await _db.Medicines
                    .Where(m => m.ExpiryDate < today.AddDays(30) && m.ExpiryDate >= today)
                    .Take(5).ToListAsync();
                foreach (var m in expiring)
                {
                    var key = $"expiring_{m.MedicineID}";
                    if (read.Contains(key)) continue;
                    items.Add(new NotifItem {
                        key = key, severity = "warning", icon = "fa-calendar-xmark",
                        title = $"Expiring soon: {m.MedName}",
                        text  = $"Expires on {m.ExpiryDate:yyyy-MM-dd}"
                    });
                }

                var expired = await _db.Medicines
                    .Where(m => m.ExpiryDate < today)
                    .Take(3).ToListAsync();
                foreach (var m in expired)
                {
                    var key = $"expired_{m.MedicineID}";
                    if (read.Contains(key)) continue;
                    items.Add(new NotifItem {
                        key = key, severity = "danger", icon = "fa-circle-xmark",
                        title = $"EXPIRED: {m.MedName}",
                        text  = $"Expired on {m.ExpiryDate:yyyy-MM-dd} — remove from stock"
                    });
                }
            }

            // ============ Doctor: today's appointments + pending lab tests ============
            if (role == "Admin" || role == "Doctor" || role == "Receptionist")
            {
                var apptQuery = _db.Appointments
                    .Include(a => a.Patient).Include(a => a.Doctor)
                    .Where(a => a.AppointmentDate.Date == today && a.Status == "Scheduled");

                if (role == "Doctor")
                {
                    var did = await _db.Doctors.Where(d => d.UserID == uid).Select(d => (int?)d.DoctorID).FirstOrDefaultAsync();
                    if (did != null) apptQuery = apptQuery.Where(a => a.DoctorID == did);
                }

                var todayAppts = await apptQuery.Take(5).ToListAsync();
                foreach (var a in todayAppts)
                {
                    var key = $"appt_today_{a.AppointmentID}";
                    if (read.Contains(key)) continue;
                    items.Add(new NotifItem {
                        key = key, severity = "info", icon = "fa-calendar-check",
                        title = $"Appointment today: {a.Patient?.FullName}",
                        text  = role == "Doctor"
                                ? $"At {a.AppointmentDate:HH:mm} — {a.Reason}"
                                : $"With Dr. {a.Doctor?.FullName} at {a.AppointmentDate:HH:mm}"
                    });
                }
            }

            // Doctor: pending lab tests they ordered
            if (role == "Doctor")
            {
                var did = await _db.Doctors.Where(d => d.UserID == uid).Select(d => (int?)d.DoctorID).FirstOrDefaultAsync();
                if (did != null)
                {
                    var pendingTests = await _db.LabTests
                        .Include(l => l.Patient)
                        .Where(l => l.DoctorID == did && l.Status == "Pending")
                        .Take(5).ToListAsync();
                    foreach (var t in pendingTests)
                    {
                        var key = $"pendingtest_{t.TestID}";
                        if (read.Contains(key)) continue;
                        items.Add(new NotifItem {
                            key = key, severity = "info", icon = "fa-flask-vial",
                            title = $"Pending lab test: {t.TestName}",
                            text  = $"For {t.Patient?.FullName} — ordered {t.TestDate:yyyy-MM-dd}"
                        });
                    }
                }
            }

            // ============ Receptionist + Admin: unpaid bills ============
            if (role == "Admin" || role == "Receptionist")
            {
                var oldUnpaid = await _db.Bills
                    .Include(b => b.Patient)
                    .Where(b => b.PaidStatus == "Unpaid" && b.BillDate < today.AddDays(-7))
                    .Take(5).ToListAsync();
                foreach (var b in oldUnpaid)
                {
                    var key = $"unpaid_{b.BillID}";
                    if (read.Contains(key)) continue;
                    items.Add(new NotifItem {
                        key = key, severity = "warning", icon = "fa-file-invoice-dollar",
                        title = $"Unpaid bill #{b.BillID}",
                        text  = $"{b.Patient?.FullName} — PKR {b.TotalAmount:N0} (since {b.BillDate:yyyy-MM-dd})"
                    });
                }
            }

            return items;
        }

        public class NotifItem
        {
            public string key { get; set; }
            public string severity { get; set; }
            public string icon { get; set; }
            public string title { get; set; }
            public string text { get; set; }
        }
    }
}
