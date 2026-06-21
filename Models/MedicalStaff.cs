using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMS.Models
{
    /// <summary>
    /// Abstract intermediate class — multi-level inheritance.
    /// Person -> MedicalStaff -> (Doctor | Staff)
    /// </summary>
    public abstract class MedicalStaff : Person
    {
        public int? UserID { get; set; }

        public int? DeptID { get; set; }

        [DataType(DataType.Date)]
        public DateTime JoiningDate { get; set; } = DateTime.Today;

        [StringLength(20)]
        public string Status { get; set; } = "Active";

        public virtual Department Department { get; set; }
        public virtual User User { get; set; }
    }

    public class Doctor : MedicalStaff
    {
        [Key]
        public int DoctorID { get; set; }

        [Required, StringLength(80)]
        public string Specialization { get; set; }

        [StringLength(100)]
        public string Qualification { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ConsultationFee { get; set; }

        public virtual ICollection<Appointment> Appointments { get; set; }
        public virtual ICollection<Prescription> Prescriptions { get; set; }
        public virtual ICollection<LabTest> LabTests { get; set; }

        public override string GetDisplayInfo() => $"Dr. {FullName} - {Specialization}";
        public override string GetRoleType() => "Doctor";
    }

    public class Staff : MedicalStaff
    {
        [Key]
        public int StaffID { get; set; }

        [Required, StringLength(80)]
        public string Designation { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Salary { get; set; }

        public override string GetDisplayInfo() => $"{FullName} - {Designation}";
        public override string GetRoleType() => "Staff";
    }
}
