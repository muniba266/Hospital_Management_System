using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin,Receptionist")]
    public class BillsController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public BillsController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index(string status)
        {
            var q = _db.Bills.Include(b => b.Patient).AsQueryable();
            if (!string.IsNullOrEmpty(status)) q = q.Where(b => b.PaidStatus == status);
            ViewBag.Status = status;
            return View(await q.OrderByDescending(b => b.BillID).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var b = await _db.Bills.Include(x => x.Patient).Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.BillID == id);
            if (b == null) return NotFound();
            return View(b);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.Status == "Active").OrderBy(p => p.FullName)
                .Select(p => new SelectListItem { Value = p.PatientID.ToString(), Text = $"{p.FullName} ({p.CNIC})" }).ToListAsync();
            return View(new Bill { BillDate = DateTime.Now, PaidStatus = "Unpaid" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Bill model,
            string[] descs, string[] cats, decimal[] amounts)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                model.GeneratedBy = HttpContext.Session.GetUsername();
                decimal total = 0;
                _db.Bills.Add(model);
                await _db.SaveChangesAsync();

                if (descs != null)
                {
                    for (int i = 0; i < descs.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(descs[i])) continue;
                        var amt = amounts != null && i < amounts.Length ? amounts[i] : 0m;
                        _db.BillItems.Add(new BillItem
                        {
                            BillID = model.BillID,
                            ItemDesc = descs[i],
                            Category = cats != null && i < cats.Length ? cats[i] : "Other",
                            Amount = amt
                        });
                        total += amt;
                    }
                }
                model.TotalAmount = total;
                if (model.PaidAmount >= total && total > 0) model.PaidStatus = "Paid";
                else if (model.PaidAmount > 0) model.PaidStatus = "Partial";
                else model.PaidStatus = "Unpaid";
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                _audit.Log("Bills", $"Created bill #{model.BillID} (PKR {total})");
                TempData["Success"] = "Bill created.";
                return RedirectToAction("Details", new { id = model.BillID });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Save failed: " + ex.Message;
                return RedirectToAction("Create");
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int id, decimal amount)
        {
            var b = await _db.Bills.FindAsync(id);
            if (b == null) return NotFound();
            b.PaidAmount += amount;
            if (b.PaidAmount >= b.TotalAmount) b.PaidStatus = "Paid";
            else if (b.PaidAmount > 0) b.PaidStatus = "Partial";
            await _db.SaveChangesAsync();
            _audit.Log("Bills", $"Recorded payment PKR {amount} on bill #{id}");
            TempData["Success"] = $"Payment of PKR {amount:N0} recorded.";
            return RedirectToAction("Details", new { id });
        }
    }
}
