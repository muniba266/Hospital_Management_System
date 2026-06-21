# Hospital Management System (HMS) — Web Edition

**ASP.NET Core 8.0 MVC** + Entity Framework Core + SQL Server
**BS Data Science — Programming Fundamentals (OOP) Semester Project**

**Authors:**
- Isma Shahzad — 2025-DS-29
- Eshal Imran — 2025-DS-309
- Muneeba Shahid — 2025-DS-266

---

## ✨ Features (Web App with Modern UI)

### Core Modules (15)
1. **Login & Authentication** — Role-based (Admin, Doctor, Receptionist, Pharmacist)
2. **Dashboard** — KPIs, charts, real-time notifications
3. **Patients** — Registration, profile, full medical history timeline
4. **Doctors** — Department-wise listing, qualifications
5. **Departments** — Hospital wards/departments
6. **Appointments** — Scheduling with double-booking prevention
7. **Wards & Beds** — Visual occupancy tracking
8. **Admissions & Discharges** — Auto bed allocation/release
9. **Pharmacy** — Inventory with low-stock & expiry alerts
10. **Prescriptions** — Multi-medicine with auto stock deduction
11. **Lab Tests** — Order tracking with result entry
12. **Billing** — Master-detail invoices with print
13. **Reports** — 5 reports with PDF/Excel export
14. **Audit Logs** — Full activity trail
15. **Users Management** — Admin can create/edit/reset passwords

### Advanced Features ✅
- 📊 **Interactive Charts** (Chart.js — line, bar, doughnut, stacked)
- 🎯 **Clickable KPI Cards** with hover effects
- 🔔 **Real-time Notifications** (low stock, expiring meds, today's appts, unpaid bills)
- 🔍 **Real-time Search** across all tables (no page reload)
- 🌙 **Dark Mode Toggle** (persisted in localStorage)
- 📄 **PDF/Excel Export** for all reports (iTextSharp + ClosedXML)
- 🖨️ **Print-friendly** invoices and prescriptions
- 👤 **Patient Profile** with medical timeline
- ✨ **SweetAlert2** modals/toasts for confirmations
- 🎨 **Oracle Redwood** professional theme

### OOP Concepts Demonstrated
- **Inheritance:** `Person` → `MedicalStaff` → `Doctor`/`Staff`; `Person` → `Patient`
- **Abstraction:** `abstract class Person`, `abstract MedicalStaff`
- **Polymorphism:** `virtual GetRoleType()`, `abstract GetDisplayInfo()` overridden in subclasses
- **Encapsulation:** Private fields, public getters/setters, validation attributes
- **Interfaces:** `IBillable` for polymorphic billing
- **Generic Collections:** `ICollection<T>`, `List<T>`, `IEnumerable<T>`
- **LINQ:** Used throughout queries
- **Async/Await:** All DB operations are async
- **Dependency Injection:** Built-in DI for DbContext, AuditLogger, IHttpContextAccessor

---

## 🚀 Setup (Quick Start)

### Prerequisites
- **Visual Studio 2022** (Community edition is free) — with ASP.NET workload
- **.NET 8 SDK** (https://dotnet.microsoft.com/download)
- **SQL Server Express** (free, https://www.microsoft.com/en-us/sql-server/sql-server-downloads)

### Steps

1. **Extract** the zip file.
2. Open `HMS.sln` in Visual Studio 2022.
3. **Build** — VS will automatically restore NuGet packages (EF Core, ClosedXML, iTextSharp).
4. **Press F5** (or click ▶️ Run).
5. Database `HospitalDB_Web` will be created automatically with seed data on first run.
6. Browser kholega `https://localhost:5001/` (or jo bhi port assign ho).

### Demo Login

| Role         | Username      | Password    |
|--------------|---------------|-------------|
| Admin        | `admin`       | `Admin@123` |
| Doctor       | `dr.ahmed`    | `Admin@123` |
| Doctor       | `dr.fatima`   | `Admin@123` |
| Receptionist | `reception1`  | `Admin@123` |
| Pharmacist   | `pharmacy1`   | `Admin@123` |

### Connection String
File: `appsettings.json`

```
Server=.\SQLEXPRESS;Database=HospitalDB_Web;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Agar tumhara SQL Server instance different hai (e.g., LocalDB), update kar lo:
- LocalDB: `Server=(localdb)\\MSSQLLocalDB;...`
- Default instance: `Server=.;...`

### CLI Run (without Visual Studio)
```bash
cd HMS-Web
dotnet restore
dotnet run
```
Open https://localhost:5001 in browser.

---

## 📁 Project Structure

```
HMS-Web/
├── Controllers/         (16 controllers)
├── Models/              (Person, Patient, Doctor, Staff, Department, Ward,
│                         Admission, Appointment, Medicine, Prescription,
│                         LabTest, Bill, BillItem, User, AuditLog, IBillable)
├── Views/               (53 .cshtml views — Razor)
│   ├── Shared/_Layout.cshtml   (sidebar + header + dark mode)
│   ├── Account/                (Login, Profile, AccessDenied)
│   ├── Dashboard/              (KPI cards + 4 charts)
│   ├── Patients/               (Index, Create, Edit, Details with timeline)
│   ├── Doctors, Departments, Staff, Wards/  (CRUD)
│   ├── Appointments, Admissions, Bills/     (operational)
│   ├── Medicines, Prescriptions, LabTests/  (clinical)
│   ├── Reports/                (5 report types with export)
│   └── Audit, Users/           (admin)
├── Data/HMSDbContext.cs        (EF Core context + seed data)
├── Helpers/
│   ├── PasswordHasher.cs       (SHA-256 + Session helpers + AuditLogger)
│   └── AuthRequiredAttribute.cs (role-based authorization filter)
├── wwwroot/
│   ├── css/site.css            (~700 lines, Redwood theme + dark mode)
│   └── js/site.js              (theme toggle, notifications, search, modals)
├── Program.cs                  (DI + EF + Sessions + auto-DB-create)
├── appsettings.json
└── HMS.csproj
```

---

## 🎯 How to Test Each Feature

**Charts & KPIs:** Login → Dashboard
**Notifications:** Click bell icon top-right
**Dark Mode:** Click moon icon → switches to dark theme, charts auto-recolor
**Search:** Type in any list page (Patients, Medicines, etc.) — table filters instantly
**PDF/Excel Export:** Reports → Choose any → Apply date filter → Click Excel/PDF button
**Print Bill:** Bills → Click any → Print button
**Patient Timeline:** Patients → Click "View" on any patient → See full activity history
**Stock Deduction:** Prescriptions → New → Add medicine — quantity auto-deducts from inventory
**Bed Allocation:** Admissions → New — selected ward's `OccupiedBeds++` automatically; Discharge → auto `OccupiedBeds--`
**Audit:** Users module → Audit Logs — all changes tracked

---

## 🐛 Troubleshooting

**Q: SQL Server connection error?**
A: `appsettings.json` mein connection string update karo. Apne SQL instance ke according.

**Q: Port already in use?**
A: `Properties/launchSettings.json` mein different port use karo.

**Q: First run pe slow?**
A: Pehli baar DB create hota hai + seed data insert hota hai. Subsequent runs fast hongi.

**Q: Dark mode chart text dikhayee nahi?**
A: Page refresh karo. Theme switch ke baad charts auto re-render hoty hain.

**Q: PDF Export Pakistan ka rupee symbol nahi dikhata?**
A: PKR text use kiya hai (not ₨ symbol) — to avoid font issues with iTextSharp.

---

## 📝 Tech Stack

| Layer | Technology |
|-------|-----------|
| Framework | ASP.NET Core 8.0 MVC |
| Database | SQL Server Express |
| ORM | Entity Framework Core 8.0 |
| Frontend | Razor + Bootstrap 5 (custom CSS) |
| Charts | Chart.js 4.4.0 |
| Modals/Toasts | SweetAlert2 |
| Icons | Font Awesome 6.4 |
| PDF Export | iTextSharp.LGPLv2.Core |
| Excel Export | ClosedXML |
| Auth | Session-based with SHA-256 password hashing |

---

## 📄 License
Educational use — BS Data Science semester project, 2025.
