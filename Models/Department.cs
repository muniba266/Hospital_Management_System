using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMS.Models
{
    public class Department
    {
        [Key]
        public int DeptID { get; set; }

        [Required, StringLength(80)]
        public string DeptName { get; set; }

        [StringLength(255)]
        public string Description { get; set; }

        [StringLength(100)]
        public string HeadOfDept { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual ICollection<Doctor> Doctors { get; set; }
        public virtual ICollection<Staff> StaffMembers { get; set; }
    }

    public class Ward
    {
        [Key]
        public int WardID { get; set; }

        [Required, StringLength(50)]
        public string WardName { get; set; }

        [Required, StringLength(30)]
        public string WardType { get; set; }   // General, Private, ICU, Pediatric, Emergency

        public int Capacity { get; set; }

        public int OccupiedBeds { get; set; } = 0;

        [Column(TypeName = "decimal(10,2)")]
        public decimal DailyCharges { get; set; }

        [NotMapped]
        public int AvailableBeds => Capacity - OccupiedBeds;

        public virtual ICollection<Admission> Admissions { get; set; }
    }

    public class Admission
    {
        [Key]
        public int AdmissionID { get; set; }

        public int PatientID { get; set; }
        public int WardID { get; set; }

        public int? BedNumber { get; set; }

        public DateTime AdmissionDate { get; set; } = DateTime.Now;

        public DateTime? DischargeDate { get; set; }

        [StringLength(255)]
        public string ReasonForAdmission { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Admitted";   // Admitted, Discharged, Transferred

        public virtual Patient Patient { get; set; }
        public virtual Ward Ward { get; set; }
    }
}
