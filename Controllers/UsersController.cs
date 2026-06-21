using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    [AuthRequired(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;
        public UsersController(HMSDbContext db, AuditLogger audit) { _db = db; _audit = audit; }

        public async Task<IActionResult> Index() =>
            View(await _db.Users.OrderBy(u => u.Username).ToListAsync());

        public IActionResult Create() => View(new User { Role = "Receptionist", IsActive = true });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User m, string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                ModelState.AddModelError("", "Password must be at least 6 characters.");
                return View(m);
            }
            if (await _db.Users.AnyAsync(u => u.Username == m.Username))
            {
                ModelState.AddModelError("Username", "Username already exists.");
                return View(m);
            }
            if (!ModelState.IsValid) return View(m);

            m.PasswordHash = PasswordHasher.Hash(password);
            m.CreatedAt = DateTime.Now;
            _db.Users.Add(m);
            await _db.SaveChangesAsync();
            _audit.Log("Users", $"Created user: {m.Username} ({m.Role})");
            TempData["Success"] = "User created.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            return View(u);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, User m)
        {
            if (id != m.UserID) return BadRequest();
            var existing = await _db.Users.FindAsync(id);
            if (existing == null) return NotFound();
            existing.FullName = m.FullName;
            existing.Email = m.Email;
            existing.Role = m.Role;
            existing.IsActive = m.IsActive;
            await _db.SaveChangesAsync();
            _audit.Log("Users", $"Updated user: {existing.Username}");
            TempData["Success"] = "User updated.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                return RedirectToAction("Edit", new { id });
            }
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            u.PasswordHash = PasswordHasher.Hash(newPassword);
            await _db.SaveChangesAsync();
            _audit.Log("Users", $"Reset password for: {u.Username}");
            TempData["Success"] = $"Password reset for {u.Username}.";
            return RedirectToAction("Edit", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            // Prevent self-delete
            if (u.UserID == HttpContext.Session.GetUserId())
            {
                TempData["Error"] = "Cannot delete your own account.";
                return RedirectToAction("Index");
            }
            _db.Users.Remove(u);
            await _db.SaveChangesAsync();
            _audit.Log("Users", $"Deleted user: {u.Username}");
            TempData["Success"] = "User deleted.";
            return RedirectToAction("Index");
        }
    }
}
