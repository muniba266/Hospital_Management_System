using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using HMS.Data;
using HMS.Models;

namespace HMS.Helpers
{
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""));
            var sb = new StringBuilder();
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        public static bool Verify(string password, string hash) =>
            string.Equals(Hash(password), hash, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Helper extensions for accessing the logged-in user via Session.
    /// </summary>
    public static class SessionExtensions
    {
        public const string KeyUserId   = "UserID";
        public const string KeyUsername = "Username";
        public const string KeyFullName = "FullName";
        public const string KeyRole     = "Role";

        public static int? GetUserId(this ISession s)
        {
            var v = s.GetString(KeyUserId);
            return int.TryParse(v, out var n) ? n : (int?)null;
        }

        public static string GetUsername(this ISession s) => s.GetString(KeyUsername);
        public static string GetFullName(this ISession s) => s.GetString(KeyFullName);
        public static string GetRole(this ISession s)     => s.GetString(KeyRole);

        public static void SetUser(this ISession s, User u)
        {
            s.SetString(KeyUserId,   u.UserID.ToString());
            s.SetString(KeyUsername, u.Username);
            s.SetString(KeyFullName, u.FullName ?? "");
            s.SetString(KeyRole,     u.Role);
        }
    }

    public class AuditLogger
    {
        private readonly HMSDbContext _db;
        private readonly IHttpContextAccessor _http;

        public AuditLogger(HMSDbContext db, IHttpContextAccessor http)
        {
            _db = db;
            _http = http;
        }

        public void Log(string module, string action)
        {
            try
            {
                var session = _http.HttpContext?.Session;
                _db.AuditLogs.Add(new AuditLog
                {
                    UserID    = session?.GetUserId(),
                    Username  = session?.GetUsername() ?? "(anonymous)",
                    Module    = module,
                    Action    = action,
                    LogTime   = DateTime.Now,
                    IPAddress = _http.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? ""
                });
                _db.SaveChanges();
            }
            catch { /* never let logging crash the request */ }
        }
    }
}
