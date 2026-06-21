using System;
using System.ComponentModel.DataAnnotations;

namespace HMS.Models
{
    public class Appointment
    {
        [Key]
        public int AppointmentID { get; set; }

        public int PatientID { get; set; }
        public int DoctorID { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [StringLength(255)]
        public string Reason { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Scheduled";   // Scheduled, Completed, Cancelled, No-Show

        [StringLength(500)]
        public string Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual Patient Patient { get; set; }
        public virtual Doctor Doctor { get; set; }
    }
}
