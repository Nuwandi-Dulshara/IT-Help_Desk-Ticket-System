# IT Help Desk Ticket Management System

A full-stack, SaaS-grade **IT Help Desk Ticket Management System** organized into two independent applications:
- **`frontend/` (`ITHelpDesk.Frontend`)** — Standalone ASP.NET Core MVC & Razor UI client (`http://localhost:5140`) containing all Razor views, Identity UI pages, layouts, UI routing controllers, ViewModels, static assets, and typed HTTP API client services.
- **`backend/` (`ITHelpDesk.Backend`)** — Standalone ASP.NET Core Web API service (`http://localhost:5150`) containing all REST API controllers, Entity Framework Core SQLite database (`helpdesk.db`), migrations, ASP.NET Core Identity user/role management, token authentication, and transactional business services.

![Dashboard Illustration](frontend/wwwroot/images/hero-illustration.svg)

---

## 1. Main Features

- **Public Landing Website**: Modern responsive Home page, Capabilities showcase, How It Works workflow guide, About page, Login, Registration, and Access Denied pages.
- **Role-Based Workspaces**: Collapsible dark-navy (`#142236`) dashboard layouts and strict backend authorization for **Admin**, **Technician**, and **Employee** roles.
- **Ticket Category Management**: Admin CRUD with search, created-date filtering, pagination, duplicate prevention, SweetAlert2 confirmations, and protection against deleting categories linked to tickets. Seeds 7 default IT categories automatically.
- **Support Ticket Management**: Ticket submission, All Tickets (Admin) and My Tickets views, multi-criteria filtering, sorting, pagination, sequential numeric IDs (`001`, `002`, `003`), ownership enforcement, and Admin soft deletion.
- **Ticket Assignment Management**: Unassigned/Assigned KPI cards, active-technician validation, initial assignment (`Open -> Assigned`), technician reassignment preserving prior history, and Technician Assigned Queue.
- **Priority Management**: Enum-backed urgency governance (`Low`, `Medium`, `High`, `Critical`) with color-coded badges, summary cards, sorting, and history tracking.
- **Ticket Status Lifecycle**: Strict server-side state machine (`Open -> Assigned -> In Progress -> Resolved -> Closed` and `Resolved/Closed -> Reopened -> Assigned -> In Progress -> Resolved`).
- **Resolution History & Activity Timeline**: Mandatory resolution summary and technical notes on resolution, permanently preserved prior resolution records across reopen cycles, and immutable `TicketHistory` timelines.
- **Live Dashboard Analytics**: Real-time SQLite aggregations across 9 KPI summary cards and 5 interactive **Chart.js** charts (Status Distribution, Priority Distribution, Weekly Ticket Activity, Tickets by Category, and Admin Technician Workload).
- **User Management, Profile & Settings**: Admin user directory with sequential numeric IDs (`001`, `002`...), role switching, account activation/deactivation with immediate token/session invalidation, last-active-administrator protection, self-service profile updates, and password management.

---

## 2. Folder Structure

```text
IT-HELP-DESK/
├── backend/                                    # Standalone Backend Web API (http://localhost:5150)
│   ├── Authentication/                         # Bearer Token service, AuthHandler & SeedAccountOptions
│   ├── Authorization/                          # Centralized TicketPermissions & status transition rules
│   ├── Contracts/                              # API Request & Response DTOs
│   ├── Controllers/                            # REST API Controllers (/api/auth, /api/tickets, etc.)
│   ├── Data/                                   # ApplicationDbContext & DbInitializer
│   ├── Enums/                                  # TicketPriority, TicketStatus, AppRoles, ActionTypes
│   ├── Migrations/                             # EF Core SQLite schema migrations
│   ├── Models/                                 # ApplicationUser, TicketCategory, Ticket, History, Resolution
│   ├── Properties/launchSettings.json          # Backend launch profile (:5150)
│   ├── Services/                               # Transactional business logic services
│   ├── Tests/ITHelpDesk.Tests/                 # xUnit unit, API & Frontend<->Backend integration tests
│   ├── ViewModels/                             # Service query/result models
│   ├── appsettings.json                        # Backend DB & CORS configuration
│   ├── appsettings.Development.json            # Backend development settings
│   ├── ITHelpDesk.Backend.csproj               # Backend project & NuGet dependencies
│   └── Program.cs                              # Backend API host & middleware pipeline
├── frontend/                                   # Standalone Frontend MVC Client (http://localhost:5140)
│   ├── ApiServices/HelpDeskApiClient.cs        # Typed HttpClient communicating with Backend API
│   ├── Areas/Identity/Pages/                   # Login, Register, Logout & AccessDenied Razor Pages
│   ├── Controllers/                            # Frontend MVC UI routing controllers
│   ├── Models/                                 # Frontend UI ViewModels & enums
│   ├── Properties/launchSettings.json          # Frontend launch profile (:5140)
│   ├── Views/                                  # All Razor Views, Shared Layouts & Reusable Partials
│   ├── wwwroot/                                # CSS design system, Chart.js scripts & SVG illustrations
│   ├── appsettings.json                        # Frontend BackendApi:BaseUrl configuration
│   ├── appsettings.Development.json            # Frontend development settings
│   ├── ITHelpDesk.Frontend.csproj              # Frontend project (zero DB/EF dependencies)
│   └── Program.cs                              # Frontend MVC host & Cookie authentication
├── ITHelpDesk.sln                              # Root Solution File
└── README.md
```

---

## 3. Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Language & Runtime** | C# / .NET 10 (`net10.0`) |
| **Backend API** | ASP.NET Core Web API, Entity Framework Core 10, SQLite (`helpdesk.db`), ASP.NET Core Identity |
| **Frontend Client** | ASP.NET Core MVC, Razor Views, Cookie Session Auth, Typed `HttpClient` |
| **Styling & UI** | Bootstrap 5.3, Custom CSS Variables, Inter Font, Bootstrap Icons, Chart.js 4.4, SweetAlert2 11 |
| **Testing** | xUnit + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`) |

---

## 4. Prerequisites & Setup

- **.NET 10 SDK** (`dotnet --version`)
- **Git** (`git --version`)

```powershell
dotnet tool restore
dotnet restore ITHelpDesk.sln
```

### Database Migrations

`backend` automatically applies EF Core migrations and seeds the 3 roles (`Admin`, `Technician`, `Employee`) and 7 default categories on startup. To run migrations manually:

```powershell
dotnet tool run dotnet-ef database update --project backend/ITHelpDesk.Backend.csproj --startup-project backend/ITHelpDesk.Backend.csproj
```

### Secure Administrator Provisioning (No Hardcoded Credentials)

Provision local accounts outside source control via `dotnet user-secrets`:

```powershell
dotnet user-secrets set "SeedAccounts:Admin:Email" "admin@ithelpdesk.local" --project backend/ITHelpDesk.Backend.csproj
dotnet user-secrets set "SeedAccounts:Admin:Password" "<YOUR_STRONG_PASSWORD>" --project backend/ITHelpDesk.Backend.csproj
dotnet user-secrets set "SeedAccounts:Admin:FullName" "System Administrator" --project backend/ITHelpDesk.Backend.csproj
dotnet user-secrets set "SeedAccounts:Admin:Department" "IT Administration" --project backend/ITHelpDesk.Backend.csproj
```

---

## 5. Running Backend and Frontend Independently

### 1. Start the Backend API (`http://localhost:5150`)

```powershell
dotnet run --project backend/ITHelpDesk.Backend.csproj
```
- Health check: `http://localhost:5150/api/health`

### 2. Start the Frontend UI (`http://localhost:5140`)

In a second terminal:

```powershell
dotnet run --project frontend/ITHelpDesk.Frontend.csproj
```
- Web application: `http://localhost:5140`
- Health check: `http://localhost:5140/health`

---

## 6. Testing & Production Builds

```powershell
# Run all unit, API, and end-to-end Frontend<->Backend integration tests
dotnet test ITHelpDesk.sln

# Verify Release production builds for both applications
dotnet build backend/ITHelpDesk.Backend.csproj -c Release
dotnet build frontend/ITHelpDesk.Frontend.csproj -c Release
```
