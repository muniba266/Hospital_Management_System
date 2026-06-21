using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMS.Models
{
    public class Medicine
    {
        [Key]
        public int MedicineID { get; set; }

        [Required, StringLength(100)]
        public string MedName { get; set; }

        [StringLength(50)]
        public string Category { get; set; }

        [StringLength(100)]
        public string Manufacturer { get; set; }

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }

        public DateTime ExpiryDate { get; set; }

        public int ReorderLevel { get; set; } = 10;

        // Computed alert level
        [NotMapped]
        public string AlertStatus
        {
            get
            {
                if (ExpiryDate < DateTime.Today) return "Expired";
                if (ExpiryDate < DateTime.Today.AddDays(30)) return "Near Expiry";
                if (Quantity <= ReorderLevel) return "Low Stock";
                return "OK";
            }
        }
    }

    public class Prescription
    {
        [Key]
        public int PrescriptionID { get; set; }

        public int PatientID { get; set; }
        public int DoctorID { get; set; }

        public DateTime PrescribedDate { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string Diagnosis { get; set; }

        public string Notes { get; set; }

        public virtual Patient Patient { get; set; }
        public virtual Doctor Doctor { get; set; }
        public virtual ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
    }

    public class PrescriptionItem
    {
        [Key]
        public int ItemID { get; set; }

        public int PrescriptionID { get; set; }
        public int? MedicineID { get; set; }

        [StringLength(100)]
        public string Dosage { get; set; }

        [StringLength(50)]
        public string Duration { get; set; }

        public int Quantity { get; set; } = 1;

        public virtual Prescription Prescription { get; set; }
        public virtual Medicine Medicine { get; set; }
    }

    public class LabTest
    {
        [Key]
        public int TestID { get; set; }

        public int PatientID { get; set; }
        public int? DoctorID { get; set; }

        [Required, StringLength(100)]
        public string TestName { get; set; }

        public DateTime TestDate { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(10,2)")]
        public decimal Cost { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Pending";   // Pending, In Progress, Completed, Cancelled

        public string Result { get; set; }

        public virtual Patient Patient { get; set; }
        public virtual Doctor Doctor { get; set; }
    }
}
