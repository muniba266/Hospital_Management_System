using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HMS.Data;
using HMS.Helpers;
using HMS.Models;

namespace HMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly HMSDbContext _db;
        private readonly AuditLogger _audit;

        public AccountController(HMSDbContext db, AuditLogger audit)
        {
            _db = db;
            _audit = audit;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // If already logged in, go to dashboard
            if (HttpContext.Session.GetUserId() != null)
                return RedirectToAction("Index", "Dashboard");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Please enter username and password.";
                return View();
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null || !user.IsActive)
            {
                TempData["Error"] = "Invalid username or password.";
                return View();
            }

            if (!PasswordHasher.Verify(password, user.PasswordHash))
            {
                TempData["Error"] = "Invalid username or password.";
                return View();
            }

            HttpContext.Session.SetUser(user);
            user.LastLogin = DateTime.Now;
            await _db.SaveChangesAsync();

            _audit.Log("Auth", $"User '{user.Username}' logged in.");

            TempData["Success"] = $"Welcome back, {user.FullName}!";
            return RedirectToAction("Index", "Dashboard");
        }

        public IActionResult Logout()
        {
            var name = HttpContext.Session.GetUsername();
            if (!string.IsNullOrEmpty(name))
                _audit.Log("Auth", $"User '{name}' logged out.");
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied() => View();

        [AuthRequired]
        public async Task<IActionResult> Profile()
        {
            var uid = HttpContext.Session.GetUserId();
            var user = await _db.Users.FindAsync(uid);
            return View(user);
        }

        [HttpPost]
        [AuthRequired]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                TempData["Error"] = "New password must be at least 6 characters.";
                return RedirectToAction("Profile");
            }
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                return RedirectToAction("Profile");
            }

            var uid = HttpContext.Session.GetUserId();
            var user = await _db.Users.FindAsync(uid);
            if (user == null) return RedirectToAction("Login");

            if (!PasswordHasher.Verify(currentPassword, user.PasswordHash))
            {
                TempData["Error"] = "Current password is incorrect.";
                return RedirectToAction("Profile");
            }

            user.PasswordHash = PasswordHasher.Hash(newPassword);
            await _db.SaveChangesAsync();
            _audit.Log("Account", "Changed own password");

            TempData["Success"] = "Password changed successfully.";
            return RedirectToAction("Profile");
        }
    }
}
