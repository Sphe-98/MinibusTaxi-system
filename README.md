# Minibus Taxi System

An **ASP.NET MVC 5** (.NET Framework 4.7.2) web application for managing group minibus taxi bookings, fleet vehicles, drivers, owners, trip pricing approvals, and trip execution.

---

## Features & User Roles

The application uses **ASP.NET Identity** with four role-based portals seeded automatically on startup (`Global.asax.cs`):

| Role | Capabilities |
| :--- | :--- |
| **Customer** | Register an account, request group minibus trips (minimum 10 passengers), choose a preferred available taxi or allow auto-assignment, review/accept/reject trip charges, and view trip history and details. |
| **Owner** | View owned taxis and assigned drivers, track pending and completed earnings, view trip requests assigned to their taxis, and submit itemized trip charges (`CreateCharge`) for admin approval. |
| **Admin** | View system-wide metrics and revenue, register drivers and owners, manage the taxi fleet (`Taxis`), review owner-submitted trip charges (`ApproveCharge` / `RejectChargeByAdmin`), and assign paid trips to drivers (`AssignDriver`). |
| **Driver** | View assigned trips and earnings, accept or reject trip assignments (`AcceptTrip` / `RejectTrip`), start trips (`StartTrip`), and mark trips as completed (`CompleteTrip`) to make the taxi and driver available again. |

---

## Trip & Charge Workflow

1. **Trip Request (`Pending`)**: A logged-in Customer submits a trip request via `TripRequests/Create` (minimum 10 passengers).
2. **Owner Pricing (`ChargedByOwner` / `AdminPending`)**: The Taxi Owner creates a `TripCharge` with an amount and optional breakdown.
3. **Admin Review (`CustomerPending`)**: An Admin reviews the charge (`TripCharges/ReviewCharges`) and either approves it (forwarding to the customer) or rejects it (returning the trip to `Pending`).
4. **Customer Approval (`ReadyForDriver`)**: The Customer reviews and accepts (`AcceptCharge`) or rejects (`RejectCharge`) the charge.
5. **Driver Assignment (`AssignedToDriver`)**: An Admin assigns an active `Driver` and available `Taxi` (`TripRequests/ReadyForDriver` -> `AssignDriver`).
6. **Trip Execution (`AcceptedByDriver` -> `InProgress` -> `Completed`)**: The Driver accepts, starts, and completes the trip. Upon completion (or rejection), the taxi is marked available again.

---

## Technology Stack

- **Framework**: ASP.NET MVC 5.2.9 on .NET Framework 4.7.2
- **ORM**: Entity Framework 6.4.4 (Code-First with Migrations)
- **Authentication**: ASP.NET Identity 2.2.4 & OWIN Cookie Authentication
- **Database**: SQL Server LocalDB (`(LocalDb)\MSSQLLocalDB`)
- **Frontend**: Razor Views, Bootstrap, jQuery, jQuery Validation, Font Awesome

---

## Project Structure

```text
MinibusTaxiSystem/
├── MinibusTaxiSystem.sln
└── MinibusTaxiSystem/
    ├── App_Data/                # LocalDB .mdf/.ldf database files
    ├── App_Start/               # Bundle, Filter, Identity, Route, and Auth configuration
    ├── Content/                 # CSS styles and uploaded taxi/driver images
    ├── Controllers/             # Account, Admin, Customer, Driver, Drivers, Home, Manage, Owner, Taxis, TripCharges, TripRequests
    ├── Migrations/              # Entity Framework 6 Code-First migrations
    ├── Models/                  # Domain entities, IdentityModels, and Dashboard/Account ViewModels
    ├── Scripts/                 # Bootstrap, jQuery, and validation scripts
    ├── Views/                   # Razor views organized by controller
    ├── Global.asax.cs           # App startup & role/admin seeding
    ├── Startup.cs               # OWIN startup entry point
    └── Web.config               # Connection strings, app settings, and assembly bindings
```

---

## Getting Started

### Prerequisites

- **Windows** with **Visual Studio 2022** (or Build Tools for Visual Studio) with the **ASP.NET and web development** workload
- **.NET Framework 4.7.2** Developer Pack
- **SQL Server Express LocalDB** (`(LocalDb)\MSSQLLocalDB`)

### Database & Configuration

The default connection string in `MinibusTaxiSystem/Web.config` targets LocalDB:

```xml
<add name="DefaultConnection"
     connectionString="Data Source=(LocalDb)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\aspnet-MinibusTaxiSystem-20251101085357.mdf;Initial Catalog=aspnet-MinibusTaxiSystem-20251101085357;Integrated Security=True"
     providerName="System.Data.SqlClient" />
```

If you need to apply Entity Framework migrations manually from the Visual Studio **Package Manager Console**:

```powershell
Update-Database
```

### Build & Run

1. Open `MinibusTaxiSystem.sln` in Visual Studio 2022.
2. Restore NuGet packages if prompted.
3. Press **F5** (or **Ctrl+F5**) to launch the site under IIS Express (`https://localhost:44378/`).

To build and verify Razor views from the command line using MSBuild:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" MinibusTaxiSystem.sln /t:Rebuild /p:Configuration=Debug /p:MvcBuildViews=true
```

---

## Default Seeded Admin Account

On application startup, `MvcApplication.SeedRolesAndAdmin()` in `Global.asax.cs` creates the `Admin`, `Driver`, `Owner`, and `Customer` roles along with a default administrator account:

- **Email**: `admin@taxi.com`
- **Password**: `Admin@123`

> **Security Note**: Change the default administrator credentials before deploying to any shared or production environment.
