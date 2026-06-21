using Microsoft.EntityFrameworkCore;
using HMS.Models;
using HMS.Helpers;

namespace HMS.Data
{
    public class HMSDbContext : DbContext
    {
        public HMSDbContext(DbContextOptions<HMSDbContext> options) : base(options) { }

        public DbSet<User>             Users             { get; set; }
        public DbSet<Patient>          Patients          { get; set; }
        public DbSet<Doctor>           Doctors           { get; set; }
        public DbSet<Staff>            StaffMembers      { get; set; }
        public DbSet<Department>       Departments       { get; set; }
        public DbSet<Appointment>      Appointments      { get; set; }
        public DbSet<Ward>             Wards             { get; set; }
        public DbSet<Admission>        Admissions        { get; set; }
        public DbSet<Bill>             Bills             { get; set; }
        public DbSet<BillItem>         BillItems         { get; set; }
        public DbSet<Medicine>         Medicines         { get; set; }
        public DbSet<Prescription>     Prescriptions     { get; set; }
        public DbSet<PrescriptionItem> PrescriptionItems { get; set; }
        public DbSet<LabTest>          LabTests          { get; set; }
        public DbSet<AuditLog>         AuditLogs         { get; set; }
        public DbSet<HospitalSettings> HospitalSettings  { get; set; }
        public DbSet<NotificationRead> NotificationReads { get; set; }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // Unique indexes
            mb.Entity<User>().HasIndex(u => u.Username).IsUnique();
            mb.Entity<Patient>().HasIndex(p => p.CNIC).IsUnique();
            mb.Entity<Doctor>().HasIndex(d => d.CNIC).IsUnique();
            mb.Entity<Staff>().HasIndex(s => s.CNIC).IsUnique();
            mb.Entity<NotificationRead>().HasIndex(n => new { n.UserID, n.NotificationKey }).IsUnique();

            // Cascade rules
            mb.Entity<BillItem>().HasOne(bi => bi.Bill).WithMany(b => b.Items).OnDelete(DeleteBehavior.Cascade);
            mb.Entity<PrescriptionItem>().HasOne(pi => pi.Prescription).WithMany(p => p.Items).OnDelete(DeleteBehavior.Cascade);

            // Doctor cascade prevent (so deleting a doctor doesn't orphan history)
            mb.Entity<Appointment>().HasOne(a => a.Doctor).WithMany(d => d.Appointments).OnDelete(DeleteBehavior.Restrict);
            mb.Entity<Prescription>().HasOne(p => p.Doctor).WithMany(d => d.Prescriptions).OnDelete(DeleteBehavior.Restrict);
            mb.Entity<LabTest>().HasOne(l => l.Doctor).WithMany(d => d.LabTests).OnDelete(DeleteBehavior.Restrict);

            SeedData(mb);
        }

        private void SeedData(ModelBuilder mb)
        {
            string demoHash = PasswordHasher.Hash("Admin@123");

            mb.Entity<User>().HasData(
                new User { UserID = 1, Username = "admin",       PasswordHash = demoHash, FullName = "System Administrator", Role = "Admin",        Email = "admin@hms.local",     IsActive = true, CreatedAt = new DateTime(2025,1,1) },
                new User { UserID = 2, Username = "dr.ahmed",    PasswordHash = demoHash, FullName = "Dr. Ahmed Khan",        Role = "Doctor",       Email = "ahmed@hms.local",     IsActive = true, CreatedAt = new DateTime(2025,1,1) },
                new User { UserID = 3, Username = "dr.fatima",   PasswordHash = demoHash, FullName = "Dr. Fatima Sheikh",     Role = "Doctor",       Email = "fatima@hms.local",    IsActive = true, CreatedAt = new DateTime(2025,1,1) },
                new User { UserID = 4, Username = "reception1",  PasswordHash = demoHash, FullName = "Sara Ali",              Role = "Receptionist", Email = "sara@hms.local",      IsActive = true, CreatedAt = new DateTime(2025,1,1) },
                new User { UserID = 5, Username = "pharmacy1",   PasswordHash = demoHash, FullName = "Bilal Hassan",          Role = "Pharmacist",   Email = "bilal@hms.local",     IsActive = true, CreatedAt = new DateTime(2025,1,1) }
            );

            mb.Entity<Department>().HasData(
                new Department { DeptID = 1, DeptName = "Cardiology",  Description = "Heart and cardiovascular care",   HeadOfDept = "Dr. Ahmed Khan",     CreatedAt = new DateTime(2025,1,1) },
                new Department { DeptID = 2, DeptName = "Pediatrics",  Description = "Childcare and pediatric services", HeadOfDept = "Dr. Fatima Sheikh",  CreatedAt = new DateTime(2025,1,1) },
                new Department { DeptID = 3, DeptName = "Orthopedics", Description = "Bone, joint, and muscle care",     HeadOfDept = "Dr. Ali Raza",       CreatedAt = new DateTime(2025,1,1) },
                new Department { DeptID = 4, DeptName = "Neurology",   Description = "Brain and nervous system",         HeadOfDept = "Dr. Hina Malik",     CreatedAt = new DateTime(2025,1,1) },
                new Department { DeptID = 5, DeptName = "Emergency",   Description = "24/7 emergency response",          HeadOfDept = "Dr. Imran Saeed",    CreatedAt = new DateTime(2025,1,1) }
            );

            mb.Entity<Doctor>().HasData(
                new Doctor { DoctorID = 1, FullName = "Dr. Ahmed Khan",     CNIC = "37405-1234567-1", ContactNumber = "0301-1111111", Email = "ahmed@hms.local",  Specialization = "Cardiology",  Qualification = "MBBS, FCPS", ConsultationFee = 2500, DeptID = 1, UserID = 2, JoiningDate = new DateTime(2022,3,15), Status = "Active" },
                new Doctor { DoctorID = 2, FullName = "Dr. Fatima Sheikh",  CNIC = "37405-2345678-2", ContactNumber = "0301-2222222", Email = "fatima@hms.local", Specialization = "Pediatrics",  Qualification = "MBBS, MD",   ConsultationFee = 2000, DeptID = 2, UserID = 3, JoiningDate = new DateTime(2021,7,1),  Status = "Active" },
                new Doctor { DoctorID = 3, FullName = "Dr. Ali Raza",       CNIC = "37405-3456789-3", ContactNumber = "0301-3333333", Email = "ali@hms.local",    Specialization = "Orthopedics", Qualification = "MBBS, FCPS", ConsultationFee = 3000, DeptID = 3, JoiningDate = new DateTime(2020,10,5), Status = "Active" },
                new Doctor { DoctorID = 4, FullName = "Dr. Hina Malik",     CNIC = "37405-4567890-4", ContactNumber = "0301-4444444", Email = "hina@hms.local",   Specialization = "Neurology",   Qualification = "MBBS, MS",   ConsultationFee = 3500, DeptID = 4, JoiningDate = new DateTime(2023,1,20), Status = "Active" }
            );

            mb.Entity<Ward>().HasData(
                new Ward { WardID = 1, WardName = "General Ward A", WardType = "General",   Capacity = 20, OccupiedBeds = 8,  DailyCharges = 1500 },
                new Ward { WardID = 2, WardName = "Private Room",   WardType = "Private",   Capacity = 10, OccupiedBeds = 3,  DailyCharges = 5000 },
                new Ward { WardID = 3, WardName = "ICU",            WardType = "ICU",       Capacity = 8,  OccupiedBeds = 4,  DailyCharges = 12000 },
                new Ward { WardID = 4, WardName = "Pediatric Ward", WardType = "Pediatric", Capacity = 15, OccupiedBeds = 5,  DailyCharges = 2000 },
                new Ward { WardID = 5, WardName = "Emergency",      WardType = "Emergency", Capacity = 12, OccupiedBeds = 2,  DailyCharges = 3000 }
            );

            mb.Entity<Medicine>().HasData(
                new Medicine { MedicineID = 1, MedName = "Paracetamol 500mg",  Category = "Painkiller",   Manufacturer = "GSK",        Quantity = 500, UnitPrice = 5,    ExpiryDate = new DateTime(2027,6,1),  ReorderLevel = 100 },
                new Medicine { MedicineID = 2, MedName = "Amoxicillin 250mg",  Category = "Antibiotic",   Manufacturer = "Pfizer",     Quantity = 200, UnitPrice = 25,   ExpiryDate = new DateTime(2026,12,15), ReorderLevel = 50 },
                new Medicine { MedicineID = 3, MedName = "Insulin",            Category = "Hormonal",     Manufacturer = "Novo",       Quantity = 30,  UnitPrice = 1200, ExpiryDate = new DateTime(2026,8,30),  ReorderLevel = 10 },
                new Medicine { MedicineID = 4, MedName = "Aspirin 75mg",       Category = "Cardiac",      Manufacturer = "Bayer",      Quantity = 8,   UnitPrice = 3,    ExpiryDate = new DateTime(2027,3,1),   ReorderLevel = 50 },
                new Medicine { MedicineID = 5, MedName = "Cough Syrup 120ml",  Category = "OTC",          Manufacturer = "Hilton",     Quantity = 80,  UnitPrice = 180,  ExpiryDate = new DateTime(2026,5,20),  ReorderLevel = 20 },
                new Medicine { MedicineID = 6, MedName = "Metformin 500mg",   Category = "Diabetes",      Manufacturer = "Merck",      Quantity = 150, UnitPrice = 8,    ExpiryDate = new DateTime(2026,11,10), ReorderLevel = 40 },
                new Medicine { MedicineID = 7, MedName = "Vitamin D3",        Category = "Supplement",    Manufacturer = "Abbott",     Quantity = 5,   UnitPrice = 350,  ExpiryDate = new DateTime(2028,1,1),   ReorderLevel = 20 }
            );

            mb.Entity<Patient>().HasData(
                new Patient { PatientID = 1, FullName = "Asad Ali",       CNIC = "37405-1111111-1", ContactNumber = "0321-1111111", Email = "asad@example.com",  DateOfBirth = new DateTime(1990,5,15), Gender = "M", BloodGroup = "B+",  Address = "Saddar, Rawalpindi",    EmergencyContact = "0321-1111112", MedicalHistory = "Hypertension",         RegistrationDate = new DateTime(2024,1,10), Status = "Active" },
                new Patient { PatientID = 2, FullName = "Ayesha Khan",    CNIC = "37405-2222222-2", ContactNumber = "0321-2222222", Email = "ayesha@example.com", DateOfBirth = new DateTime(1985,8,22), Gender = "F", BloodGroup = "O+",  Address = "F-10, Islamabad",       EmergencyContact = "0321-2222223", MedicalHistory = "Diabetes Type 2",      RegistrationDate = new DateTime(2024,2,5),  Status = "Active" },
                new Patient { PatientID = 3, FullName = "Hassan Sheikh",  CNIC = "37405-3333333-3", ContactNumber = "0321-3333333", Email = "hassan@example.com", DateOfBirth = new DateTime(2010,3,8),  Gender = "M", BloodGroup = "A+",  Address = "Bahria Town, Rawalpindi", EmergencyContact = "0321-3333334", MedicalHistory = "Asthma",                RegistrationDate = new DateTime(2024,3,15), Status = "Active" },
                new Patient { PatientID = 4, FullName = "Sana Iqbal",     CNIC = "37405-4444444-4", ContactNumber = "0321-4444444", Email = "sana@example.com",   DateOfBirth = new DateTime(1995,11,30),Gender = "F", BloodGroup = "AB+", Address = "G-9, Islamabad",        EmergencyContact = "0321-4444445", MedicalHistory = "None",                  RegistrationDate = new DateTime(2024,4,20), Status = "Active" }
            );

            mb.Entity<HospitalSettings>().HasData(
                new HospitalSettings { SettingID = 1, HospitalName = "HMS Hospital", Address = "Rawalpindi, Pakistan", Phone = "+92-51-1234567", Email = "info@hms.local", Currency = "PKR" }
            );
        }
    }
}
