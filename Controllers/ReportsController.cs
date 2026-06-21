using System.Text;
using ClosedXML.Excel;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Doctor")]
    public class ReportsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public ReportsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public IActionResult Index() => View();

        // ============ APPOINTMENTS REPORT ============
        public async Task<IActionResult> Appointments(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddDays(-30);
            to   ??= DateTime.Today;

            var data = await _db.Appointments
                .Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => a.AppointmentDate >= from && a.AppointmentDate <= to.Value.AddDays(1))
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            ViewBag.From = from; ViewBag.To = to;
            return View(data);
        }

        public async Task<IActionResult> ExportAppointmentsExcel(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddDays(-30);
            to   ??= DateTime.Today;
            var data = await _db.Appointments.Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => a.AppointmentDate >= from && a.AppointmentDate <= to.Value.AddDays(1))
                .OrderBy(a => a.AppointmentDate).ToListAsync();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Appointments");
            ws.Cell(1,1).Value = "Appointments Report";
            ws.Cell(1,1).Style.Font.Bold = true;
            ws.Cell(1,1).Style.Font.FontSize = 14;
            ws.Range(1,1,1,7).Merge();
            ws.Cell(2,1).Value = $"Period: {from:yyyy-MM-dd} to {to:yyyy-MM-dd}";
            ws.Range(2,1,2,7).Merge();

            var headers = new[] { "ID","Date","Patient","Doctor","Reason","Status","Notes" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cell(4, i+1).Value = headers[i];
                ws.Cell(4, i+1).Style.Font.Bold = true;
                ws.Cell(4, i+1).Style.Fill.BackgroundColor = XLColor.FromHtml("#C74634");
                ws.Cell(4, i+1).Style.Font.FontColor = XLColor.White;
            }

            int row = 5;
            foreach (var a in data)
            {
                ws.Cell(row,1).Value = a.AppointmentID;
                ws.Cell(row,2).Value = a.AppointmentDate;
                ws.Cell(row,2).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
                ws.Cell(row,3).Value = a.Patient?.FullName;
                ws.Cell(row,4).Value = "Dr. " + a.Doctor?.FullName;
                ws.Cell(row,5).Value = a.Reason;
                ws.Cell(row,6).Value = a.Status;
                ws.Cell(row,7).Value = a.Notes;
                row++;
            }
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            _audit.Log("Reports", "Exported Appointments to Excel");
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Appointments_{DateTime.Today:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportAppointmentsPdf(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddDays(-30);
            to   ??= DateTime.Today;
            var data = await _db.Appointments.Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => a.AppointmentDate >= from && a.AppointmentDate <= to.Value.AddDays(1))
                .OrderBy(a => a.AppointmentDate).ToListAsync();

            var bytes = BuildPdf("Appointments Report", $"From {from:yyyy-MM-dd} to {to:yyyy-MM-dd}",
                new[] {"ID","Date","Patient","Doctor","Status"},
                data.Select(a => new[] {
                    a.AppointmentID.ToString(),
                    a.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                    a.Patient?.FullName ?? "",
                    "Dr. " + (a.Doctor?.FullName ?? ""),
                    a.Status
                }).ToList());
            _audit.Log("Reports", "Exported Appointments to PDF");
            return File(bytes, "application/pdf", $"Appointments_{DateTime.Today:yyyyMMdd}.pdf");
        }

        // ============ REVENUE REPORT ============
        public async Task<IActionResult> Revenue(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddMonths(-3);
            to   ??= DateTime.Today;
            var data = await _db.Bills.Include(b => b.Patient)
                .Where(b => b.BillDate >= from && b.BillDate <= to.Value.AddDays(1))
                .OrderByDescending(b => b.BillDate).ToListAsync();
            ViewBag.From = from; ViewBag.To = to;
            ViewBag.TotalRevenue = data.Sum(b => b.TotalAmount);
            ViewBag.PaidRevenue  = data.Sum(b => b.PaidAmount);
            return View(data);
        }

        public async Task<IActionResult> ExportRevenueExcel(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddMonths(-3);
            to   ??= DateTime.Today;
            var data = await _db.Bills.Include(b => b.Patient)
                .Where(b => b.BillDate >= from && b.BillDate <= to.Value.AddDays(1))
                .OrderByDescending(b => b.BillDate).ToListAsync();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Revenue");
            ws.Cell(1,1).Value = "Revenue Report";
            ws.Cell(1,1).Style.Font.Bold = true; ws.Cell(1,1).Style.Font.FontSize = 14;
            ws.Range(1,1,1,7).Merge();
            ws.Cell(2,1).Value = $"Period: {from:yyyy-MM-dd} to {to:yyyy-MM-dd}";

            var headers = new[] { "Bill #","Date","Patient","Total","Paid","Balance","Status" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cell(4, i+1).Value = headers[i];
                ws.Cell(4, i+1).Style.Font.Bold = true;
                ws.Cell(4, i+1).Style.Fill.BackgroundColor = XLColor.FromHtml("#C74634");
                ws.Cell(4, i+1).Style.Font.FontColor = XLColor.White;
            }

            int row = 5;
            foreach (var b in data)
            {
                ws.Cell(row,1).Value = b.BillID;
                ws.Cell(row,2).Value = b.BillDate;
                ws.Cell(row,2).Style.DateFormat.Format = "yyyy-MM-dd";
                ws.Cell(row,3).Value = b.Patient?.FullName;
                ws.Cell(row,4).Value = b.TotalAmount;
                ws.Cell(row,5).Value = b.PaidAmount;
                ws.Cell(row,6).Value = b.Balance;
                ws.Cell(row,7).Value = b.PaidStatus;
                row++;
            }
            // Totals row
            ws.Cell(row,3).Value = "TOTAL"; ws.Cell(row,3).Style.Font.Bold = true;
            ws.Cell(row,4).FormulaA1 = $"=SUM(D5:D{row-1})";
            ws.Cell(row,5).FormulaA1 = $"=SUM(E5:E{row-1})";
            ws.Cell(row,6).FormulaA1 = $"=SUM(F5:F{row-1})";
            ws.Range(row,4,row,6).Style.Font.Bold = true;
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            _audit.Log("Reports", "Exported Revenue to Excel");
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Revenue_{DateTime.Today:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportRevenuePdf(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddMonths(-3);
            to   ??= DateTime.Today;
            var data = await _db.Bills.Include(b => b.Patient)
                .Where(b => b.BillDate >= from && b.BillDate <= to.Value.AddDays(1))
                .OrderByDescending(b => b.BillDate).ToListAsync();

            var bytes = BuildPdf("Revenue Report", $"From {from:yyyy-MM-dd} to {to:yyyy-MM-dd}",
                new[] {"Bill #","Date","Patient","Total","Paid","Balance","Status"},
                data.Select(b => new[] {
                    b.BillID.ToString(),
                    b.BillDate.ToString("yyyy-MM-dd"),
                    b.Patient?.FullName ?? "",
                    b.TotalAmount.ToString("N0"),
                    b.PaidAmount.ToString("N0"),
                    b.Balance.ToString("N0"),
                    b.PaidStatus
                }).ToList());
            _audit.Log("Reports", "Exported Revenue to PDF");
            return File(bytes, "application/pdf", $"Revenue_{DateTime.Today:yyyyMMdd}.pdf");
        }

        // ============ LOW STOCK REPORT ============
        public async Task<IActionResult> LowStock()
        {
            var data = await _db.Medicines
                .Where(m => m.Quantity <= m.ReorderLevel || m.ExpiryDate < DateTime.Today.AddDays(30))
                .OrderBy(m => m.MedName).ToListAsync();
            return View(data);
        }

        public async Task<IActionResult> ExportLowStockExcel()
        {
            var data = await _db.Medicines
                .Where(m => m.Quantity <= m.ReorderLevel || m.ExpiryDate < DateTime.Today.AddDays(30))
                .OrderBy(m => m.MedName).ToListAsync();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Pharmacy Alerts");
            ws.Cell(1,1).Value = "Low Stock & Expiring Medicines";
            ws.Cell(1,1).Style.Font.Bold = true; ws.Cell(1,1).Style.Font.FontSize = 14;
            ws.Range(1,1,1,6).Merge();

            var headers = new[] { "ID","Name","Category","Quantity","Reorder Level","Expiry","Alert" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cell(3, i+1).Value = headers[i];
                ws.Cell(3, i+1).Style.Font.Bold = true;
                ws.Cell(3, i+1).Style.Fill.BackgroundColor = XLColor.FromHtml("#C74634");
                ws.Cell(3, i+1).Style.Font.FontColor = XLColor.White;
            }
            int row = 4;
            foreach (var m in data)
            {
                ws.Cell(row,1).Value = m.MedicineID;
                ws.Cell(row,2).Value = m.MedName;
                ws.Cell(row,3).Value = m.Category;
                ws.Cell(row,4).Value = m.Quantity;
                ws.Cell(row,5).Value = m.ReorderLevel;
                ws.Cell(row,6).Value = m.ExpiryDate;
                ws.Cell(row,6).Style.DateFormat.Format = "yyyy-MM-dd";
                ws.Cell(row,7).Value = m.AlertStatus;
                if (m.AlertStatus == "Expired")
                    ws.Range(row,1,row,7).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFEBEE");
                else if (m.AlertStatus == "Low Stock" || m.AlertStatus == "Near Expiry")
                    ws.Range(row,1,row,7).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF3E0");
                row++;
            }
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            _audit.Log("Reports", "Exported Low Stock to Excel");
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"LowStock_{DateTime.Today:yyyyMMdd}.xlsx");
        }

        // ============ DOCTOR WORKLOAD ============
        public async Task<IActionResult> DoctorWorkload(DateTime? from, DateTime? to)
        {
            from ??= DateTime.Today.AddDays(-30);
            to   ??= DateTime.Today;
            var stats = await _db.Doctors
                .Select(d => new {
                    Doctor = d,
                    Appts = d.Appointments.Count(a => a.AppointmentDate >= from && a.AppointmentDate <= to.Value.AddDays(1)),
                    Prescs = d.Prescriptions.Count(p => p.PrescribedDate >= from && p.PrescribedDate <= to.Value.AddDays(1)),
                    Tests = d.LabTests.Count(l => l.TestDate >= from && l.TestDate <= to.Value.AddDays(1))
                })
                .OrderByDescending(x => x.Appts)
                .ToListAsync();

            ViewBag.From = from; ViewBag.To = to;
            ViewBag.Stats = stats;
            return View();
        }

        // ============ PATIENT DEMOGRAPHICS ============
        public async Task<IActionResult> Demographics()
        {
            var byGender = await _db.Patients
                .GroupBy(p => p.Gender)
                .Select(g => new { Gender = g.Key, Count = g.Count() }).ToListAsync();

            var byBlood = await _db.Patients
                .Where(p => !string.IsNullOrEmpty(p.BloodGroup))
                .GroupBy(p => p.BloodGroup)
                .Select(g => new { Blood = g.Key, Count = g.Count() }).ToListAsync();

            var allPatients = await _db.Patients.ToListAsync();
            var byAge = new[] {
                new { Range = "0-17",   Count = allPatients.Count(p => p.Age <= 17) },
                new { Range = "18-30",  Count = allPatients.Count(p => p.Age >= 18 && p.Age <= 30) },
                new { Range = "31-45",  Count = allPatients.Count(p => p.Age >= 31 && p.Age <= 45) },
                new { Range = "46-60",  Count = allPatients.Count(p => p.Age >= 46 && p.Age <= 60) },
                new { Range = "60+",    Count = allPatients.Count(p => p.Age > 60) }
            };

            ViewBag.ByGender = byGender;
            ViewBag.ByBlood  = byBlood;
            ViewBag.ByAge    = byAge;
            ViewBag.Total    = allPatients.Count;
            return View();
        }

        // ============ HELPER: Build PDF ============
        private byte[] BuildPdf(string title, string subtitle, string[] headers, List<string[]> rows)
        {
            using var ms = new MemoryStream();
            var doc = new Document(PageSize.A4.Rotate(), 30, 30, 30, 30);
            var writer = PdfWriter.GetInstance(doc, ms);
            doc.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, new BaseColor(199, 70, 52));
            var subFont   = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(120, 120, 120));
            var hdrFont   = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, new BaseColor(255, 255, 255));
            var bodyFont  = FontFactory.GetFont(FontFactory.HELVETICA, 9, new BaseColor(0, 0, 0));

            doc.Add(new Paragraph("HMS HOSPITAL", titleFont));
            doc.Add(new Paragraph("Rawalpindi, Pakistan · +92-51-1234567", subFont));
            doc.Add(new Paragraph(" "));
            doc.Add(new Paragraph(title, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14)));
            doc.Add(new Paragraph(subtitle, subFont));
            doc.Add(new Paragraph($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}", subFont));
            doc.Add(new Paragraph(" "));

            var table = new PdfPTable(headers.Length) { WidthPercentage = 100 };
            foreach (var h in headers)
            {
                var c = new PdfPCell(new Phrase(h, hdrFont))
                {
                    BackgroundColor = new BaseColor(199, 70, 52),
                    Padding = 6,
                    HorizontalAlignment = Element.ALIGN_LEFT
                };
                table.AddCell(c);
            }
            foreach (var r in rows)
            {
                foreach (var cell in r)
                {
                    var c = new PdfPCell(new Phrase(cell ?? "", bodyFont)) { Padding = 5 };
                    table.AddCell(c);
                }
            }
            doc.Add(table);
            doc.Add(new Paragraph(" "));
            doc.Add(new Paragraph($"Total records: {rows.Count}", subFont));
            doc.Close();
            writer.Close();
            return ms.ToArray();
        }
    }
}
