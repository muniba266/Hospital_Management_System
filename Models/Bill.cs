using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMS.Models
{
    /// <summary>
    /// INTERFACE — demonstrates polymorphism by contract.
    /// Anything billable (consultations, lab tests, ward charges) implements this.
    /// </summary>
    public interface IBillable
    {
        decimal CalculateAmount();
        string GetBillCategory();
    }

    public class Bill
    {
        [Key]
        public int BillID { get; set; }

        public int PatientID { get; set; }

        public DateTime BillDate { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal PaidAmount { get; set; }

        [StringLength(20)]
        public string PaidStatus { get; set; } = "Unpaid";   // Unpaid, Partial, Paid

        [StringLength(100)]
        public string GeneratedBy { get; set; }

        [NotMapped]
        public decimal Balance => TotalAmount - PaidAmount;

        public virtual Patient Patient { get; set; }
        public virtual ICollection<BillItem> Items { get; set; } = new List<BillItem>();
    }

    public class BillItem : IBillable
    {
        [Key]
        public int ItemID { get; set; }

        public int BillID { get; set; }

        [Required, StringLength(255)]
        public string ItemDesc { get; set; }

        [StringLength(50)]
        public string Category { get; set; }   // Consultation, Lab, Ward, Pharmacy, Other

        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        public virtual Bill Bill { get; set; }

        // IBillable
        public decimal CalculateAmount() => Amount;
        public string GetBillCategory() => Category ?? "Other";
    }

    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required, StringLength(50)]
        public string Username { get; set; }

        [Required, StringLength(255)]
        public string PasswordHash { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; }

        [Required, StringLength(20)]
        public string Role { get; set; }   // Admin, Doctor, Receptionist, Pharmacist

        [StringLength(100)]
        public string Email { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastLogin { get; set; }
    }

    public class AuditLog
    {
        [Key]
        public int LogID { get; set; }

        public int? UserID { get; set; }

        [StringLength(50)]
        public string Username { get; set; }

        [Required, StringLength(50)]
        public string Module { get; set; }

        [Required, StringLength(500)]
        public string Action { get; set; }

        public DateTime LogTime { get; set; } = DateTime.Now;

        [StringLength(45)]
        public string IPAddress { get; set; }
    }

    public class HospitalSettings
    {
        [Key]
        public int SettingID { get; set; }

        [StringLength(100)]
        public string HospitalName { get; set; }

        [StringLength(255)]
        public string Address { get; set; }

        [StringLength(20)]
        public string Phone { get; set; }

        [StringLength(100)]
        public string Email { get; set; }

        [StringLength(10)]
        public string Currency { get; set; } = "PKR";
    }

    /// <summary>
    /// Tracks which notifications a user has dismissed/read.
    /// We use a unique "key" (e.g. "lowstock_42", "appt_today_15") so we don't
    /// need a separate notifications table — alerts are computed live.
    /// </summary>
    public class NotificationRead
    {
        [Key]
        public int Id { get; set; }

        public int UserID { get; set; }

        [Required, StringLength(100)]
        public string NotificationKey { get; set; }

        public DateTime ReadAt { get; set; } = DateTime.Now;
    }
}
