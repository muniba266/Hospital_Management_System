using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMS.Models
{
    public class Patient : Person
    {
        [Key]
        public int PatientID { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required, StringLength(1)]
        [RegularExpression("^[MFO]$")]
        public string Gender { get; set; }   // M, F, O

        [StringLength(5)]
        public string BloodGroup { get; set; }

        [StringLength(255)]
        public string Address { get; set; }

        [StringLength(15)]
        public string EmergencyContact { get; set; }

        public string MedicalHistory { get; set; }

        public DateTime RegistrationDate { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string Status { get; set; } = "Active";

        // Profile photo (stored as path)
        [StringLength(255)]
        public string PhotoPath { get; set; }

        // Navigation properties
        public virtual ICollection<Appointment> Appointments { get; set; }
        public virtual ICollection<Admission> Admissions { get; set; }
        public virtual ICollection<Bill> Bills { get; set; }
        public virtual ICollection<Prescription> Prescriptions { get; set; }
        public virtual ICollection<LabTest> LabTests { get; set; }

        // Computed
        [NotMapped]
        public int Age => DateTime.Today.Year - DateOfBirth.Year -
                          (DateTime.Today.DayOfYear < DateOfBirth.DayOfYear ? 1 : 0);

        // POLYMORPHISM
        public override string GetDisplayInfo() => $"{FullName} ({CNIC}) - {Age} yrs, {Gender}";
        public override string GetRoleType() => "Patient";
    }
}
