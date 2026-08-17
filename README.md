# S.M.A.R.T. (Simplified Monitoring And Resource Tracking)

## Project Overview

S.M.A.R.T. is an institutional inventory management system designed to track, manage, and facilitate the borrowing of computer equipment and peripherals. The system serves two main user groups:

- **Administrators**: Manage equipment inventory, handle borrow requests, control access
- **Students**: Request equipment, check availability, manage their profile

The application supports complex equipment catalogs where individual items can be organized into:
- **Units** (PC-Sets): Composite groupings that combine multiple equipment types (system unit, monitor, keyboard, mouse, etc.)
- **Individual equipment categories**: Monitors, keyboards, mice, system units, AVRs, HDMI cables, LAN cables, power cords, and others

Equipment tracking includes location (building/room), status, origin/source, and serial number information. The system maintains a complete audit trail of all changes and provides real-time synchronization of available equipment quantities for borrowing.

---

## Features

### Inventory Management
- **Equipment tracking**: Manage multiple equipment categories (monitors, keyboards, mice, system units, peripherals, etc.)
- **Unit composition**: Create PC-Sets that logically group equipment
- **Dynamic categories**: Add new equipment types without code changes (via database configuration)
- **Status tracking**: Track equipment condition (available, in-use, broken, etc.)
- **Location management**: Organize equipment by building and room
- **Source tracking**: Record the origin/source of equipment (donation, purchase, etc.)

### Borrowing System
- **Equipment requests**: Students can request equipment with due dates
- **Request processing**: Admin review and accept/deny borrow requests
- **Item assignment**: Assign specific items to borrow requests
- **Automatic expiration**: Borrow reservations expire after 7 days of inactivity
- **Return tracking**: Record equipment returns with timestamps
- **Availability sync**: Real-time synchronization of available quantities based on equipment status

### Administrative Control
- **Admin authentication**: Password-protected single admin account
- **Password recovery**: Email-based password reset for students (via OTP)
- **Session management**: Multi-tab session tracking
- **Activity logging**: Complete audit trail of all system actions
- **Import/Export**: Bulk CSV import of equipment data
- **Statistics**: Real-time inventory statistics by status and source

### Student Portal
- **Account management**: Self-registration with student ID, email, phone, year/section
- **Profile management**: Update personal information
- **Borrowing history**: View current and past borrow requests
- **Equipment discovery**: Browse available equipment and make requests

---

## Technology Stack

### Backend
- **Language**: C# (.NET 10.0)
- **Framework**: ASP.NET Core (MVC)
- **Authentication**: Session-based (admin), BCrypt password hashing (students)
- **ORM**: Entity Framework Core 8.0.2
- **Database**: MySQL 8.4
- **Email**: MailKit 4.16.0 + MimeKit for SMTP

### Frontend
- **Views**: ASP.NET Core Razor (`.cshtml`)
- **Styling**: CSS (in `wwwroot/css`)
- **Client logic**: JavaScript (in `wwwroot/js`)
- **Libraries**: Available in `wwwroot/lib`

### Database
- **Engine**: MySQL 8.4
- **Character Set**: UTF-8 MB4
- **Collation**: utf8mb4_0900_ai_ci
- **Tables**: 25+ entity tables + dynamic category tables

### DevOps & Deployment
- **Containerization**: Docker & Docker Compose
- **Build**: Multi-stage Docker build (SDK 10.0 → ASP.NET 10.0)
- **Database container**: MySQL 8.4 official image
- **Port**: 8084 (internal)
- **Runtime config**: Persistent runtime directory for authentication settings

### Dependencies
- BCrypt.Net-Next 4.1.0 (password hashing)
- MySqlConnector 2.5.0 (MySQL connectivity)
- Pomelo.EntityFrameworkCore.MySql 8.0.0 (EF Core MySQL support)
- MailKit 4.16.0 + MimeKit 4.16.0 (email)

---

## Architecture

### High-Level System Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        Client Browsers                           │
│              (Admin Dashboard / Student Portal)                  │
└────────────────────────┬────────────────────────────────────────┘
                         │ HTTP/HTTPS (MVC + API)
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│              ASP.NET Core Application (Port 8084)               │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Controllers (API Endpoints + MVC Views)                │  │
│  │  - LoginController (Session Auth)                       │  │
│  │  - HomeController (Admin Dashboard)                     │  │
│  │  - UnitController (PC-Set Management)                   │  │
│  │  - InventoryController (Equipment Management)           │  │
│  │  - BorrowController + BorrowActionController            │  │
│  │  - ImportController, EditDeleteController               │  │
│  │  - AuthController, RecordController                     │  │
│  │  - StatisticsController, ActionController               │  │
│  │  - DashboardController, NotifController                 │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Services                                               │  │
│  │  - EmailService (SMTP for password resets)             │  │
│  │  - ReservationChecker (Background task)                │  │
│  │  - AuthGuard (Action Filter for session protection)    │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Data Layer                                             │  │
│  │  - AppDbContext (Entity Framework)                      │  │
│  │  - Raw SQL queries for dynamic type operations         │  │
│  └──────────────────────────────────────────────────────────┘  │
└────────────────────────────┬────────────────────────────────────┘
                         │ MySQL Protocol (Port 3306)
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│           MySQL Database (inventorywebdb)                        │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Reference/Config Tables                                │  │
│  │  - type_peri (Equipment categories)                     │  │
│  │  - status (Equipment conditions)                        │  │
│  │  - bstatus (Borrow request statuses)                   │  │
│  │  - from (Equipment sources)                             │  │
│  │  - building, room, loc (Locations)                     │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Inventory Tables                                       │  │
│  │  - avr, hdmi, keyboard, monitor, mouse                  │  │
│  │  - sysunit, lan, powercord, powercordcpu                │  │
│  │  - units (PC-Sets)                                      │  │
│  │  - u{type} (Mapping tables for unit slots)             │  │
│  └──────────────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────────────┐  │
│  │  Borrowing & User Tables                                │  │
│  │  - borrow (Borrow requests)                             │  │
│  │  - borrowlist (Available equipment inventory)           │  │
│  │  - record, recorditem (Audit trail)                     │  │
│  │  - studentinfo, accounts (User accounts)                │  │
│  │  - notifications, activity_log                          │  │
│  └──────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

### Key Architectural Decisions

1. **Dynamic Equipment Categories**: Instead of hardcoding equipment types, the system uses `type_peri` table to define categories. This allows new equipment types to be added via database without code changes (though mapping tables must be created separately).

2. **Core vs Dynamic Types**: Equipment types are marked as "core" (fixed, cannot be deleted) or "dynamic" (deletable). The "units" category is always core. This protects the system's fundamental data structure.

3. **Mapping Tables Convention**: Each equipment type has a corresponding mapping table (`u{type}`). For example:
   - `monitor` → `umonitor` mapping table
   - `keyboard` → `ukeyboard` mapping table
   
   These connect items to the `units` table via slots. Raw SQL is used because mapping table names are dynamic.

4. **Hybrid Query Approach**: 
   - Entity Framework Core is used for well-defined entity relationships
   - Raw SQL is used for dynamic table queries and complex cross-type operations
   - This provides flexibility while maintaining type safety where possible

5. **Session-Based Admin Auth**: A single administrator password stored in configuration (with runtime persistence) protects all admin functions. This simplifies deployment while securing sensitive operations.

6. **Background Task for Reservation Expiry**: The `ReservationChecker` service runs hourly to automatically cancel borrow reservations older than 7 days, freeing up equipment quantities.

---

## Repository Structure

```
inventoryweb/
├── Controllers/                    # MVC Controllers & API Endpoints
│   ├── LoginController.cs         # Admin auth, password recovery, tab tracking
│   ├── HomeController.cs          # Admin dashboard views
│   ├── AuthController.cs          # Student signup/login API
│   ├── InventoryController.cs     # Equipment list & management API
│   ├── UnitController.cs          # PC-Set (units) management
│   ├── BorrowController.cs        # Borrow list sync
│   ├── BorrowActionController.cs  # Accept/deny borrow requests
│   ├── RecordController.cs        # Borrow history & records
│   ├── ImportController.cs        # CSV bulk import
│   ├── ItemController.cs          # Item details & operations
│   ├── EditDeleteController.cs    # Edit/delete items
│   ├── ActionController.cs        # Equipment operations (delete, edit)
│   ├── DashboardController.cs     # Admin dashboard data (activity, stats)
│   ├── StatisticController.cs     # Inventory statistics
│   ├── UnitSearchController.cs    # Unit search functionality
│   ├── PasswordControllers.cs     # Student password reset (OTP)
│   ├── NotifController.cs         # Notifications
│   └── YandController.cs          # Year/Section management
│
├── Models/                         # Entity Models & DTOs
│   ├── Account.cs                 # Student account (password hash)
│   ├── Studentinfo.cs             # Student profile
│   ├── Unit.cs                    # PC-Set definition
│   ├── Borrow.cs                  # Borrow request
│   ├── Borrowlist.cs              # Available equipment (quantity sync)
│   ├── Record.cs, RecordItem.cs   # Audit trail
│   ├── [Equipment].cs             # Individual equipment types
│   │   (Avr, Hdmi, Keyboard, Monitor, Mouse, Sysunit, Lan, Powercord, PowercordCpu)
│   ├── Status.cs, Bstatus.cs      # Status enumerations
│   ├── Building.cs, Room.cs, Loc.cs # Location hierarchy
│   ├── Yand.cs                    # Year & Section
│   ├── From.cs                    # Equipment source
│   ├── TypePeri.cs                # Equipment type definition
│   ├── Notification.cs            # User notifications
│   ├── ErrorViewModel.cs          # Error display
│   └── VeiwModels/                # View-specific models
│       ├── CreateUnitViewModel.cs
│       ├── EditunitViewModel.cs
│       ├── StatisticsViewModel.cs
│       └── UnitViewModel.cs
│
├── Views/                          # Razor Templates (MVC)
│   ├── Home/
│   │   ├── dashboard.cshtml       # Main admin dashboard
│   │   ├── fulllist.cshtml        # Complete equipment inventory
│   │   ├── unit.cshtml            # Unit/PC-Set management
│   │   ├── borrow.cshtml          # Borrow request management
│   │   ├── import.cshtml          # CSV import interface
│   │   ├── statistics.cshtml      # Inventory statistics
│   │   └── Index.cshtml
│   ├── Login/                      # Student auth views
│   ├── Shared/                     # Common layout
│   ├── _ViewStart.cshtml          # View initialization
│   └── _ViewImports.cshtml        # Shared imports
│
├── Services/
│   ├── EmailService.cs            # SMTP client for password reset
│   └── ReservationChecker.cs      # Background task for reservation expiry
│
├── Filters/
│   └── Authgaurd.cs               # Action filter for session auth
│
├── Data/
│   └── AppDbContext.cs            # Entity Framework DbContext
│
├── dbqueryfiles/                   # Database schema references
│   ├── schema.sql                 # Legacy schema reference
│   ├── Dumpupdatedinventory.sql
│   ├── fix.sql
│   ├── fix2.sql
│   ├── sphinx0945_inventory.sql
│   └── unitfixupdate.sql
│
├── nginx/
│   └── nginx.conf                 # Reverse proxy configuration
│
├── wwwroot/                        # Static assets
│   ├── css/                       # Stylesheets
│   ├── js/                        # Client-side JavaScript
│   ├── img/                       # Images
│   └── lib/                       # Third-party libraries
│
├── Properties/
│   └── launchSettings.json        # Debug launch configuration
│
├── obj/, bin/                      # Build artifacts (generated)
│
├── Program.cs                      # ASP.NET Core startup & DI configuration
├── inventoryweb.csproj            # Project file (dependencies, settings)
├── inventoryweb.sln               # Solution file
├── appsettings.json               # Configuration (development fallback)
├── appsettings.Development.json   # Development overrides
│
├── docker-compose.yml             # Docker container orchestration
├── Dockerfile                     # Application container build
│
├── database-setup.sql             # Fresh MySQL database initialization
├── deploy.sh                      # Deployment script
├── rollback.sh                    # Rollback script
├── backup-db.sh                   # Database backup script
│
└── reservation_error.txt          # Error log for ReservationChecker
```

### Where to Find Important Functionality

| Feature | Primary Files |
|---------|---------------|
| Admin authentication & session management | [LoginController.cs](Controllers/LoginController.cs), [Program.cs](Program.cs) |
| Student registration & authentication | [AuthController.cs](Controllers/AuthController.cs) |
| Equipment management & CRUD | [InventoryController.cs](Controllers/InventoryController.cs), [ActionController.cs](Controllers/ActionController.cs), [EditDeleteController.cs](Controllers/EditDeleteController.cs) |
| PC-Set (Unit) management | [UnitController.cs](Controllers/UnitController.cs) |
| Borrow request workflow | [BorrowController.cs](Controllers/BorrowController.cs), [BorrowActionController.cs](Controllers/BorrowActionController.cs) |
| Audit trail & records | [RecordController.cs](Controllers/RecordController.cs) |
| Activity logging | [DashboardController.cs](Controllers/DashboardController.cs), [InventoryController.cs](Controllers/InventoryController.cs) |
| CSV import | [ImportController.cs](Controllers/ImportController.cs) |
| Inventory statistics | [StatisticsController.cs](Controllers/StatisticsController.cs) |
| Database schema | [AppDbContext.cs](Data/AppDbContext.cs), [database-setup.sql](database-setup.sql) |
| Automatic reservation expiry | [ReservationChecker.cs](Services/ReservationChecker.cs) |
| Session/Auth filter | [Authgaurd.cs](Filters/Authgaurd.cs) |

---

## Setup and Prerequisites

### System Requirements
- **OS**: Linux, Windows, or macOS
- **.NET Runtime**: .NET 10.0 Runtime (for running published application)
- **Database**: MySQL 8.4 (or compatible)
- **Docker** (optional, for containerized deployment)
- **SMTP Server**: For password reset email functionality

### Local Development Setup

#### Prerequisites
1. **.NET 10.0 SDK** - Download from https://dotnet.microsoft.com/download
2. **MySQL 8.4** - Download from https://dev.mysql.com/downloads/mysql/
3. **Git** - For cloning the repository

#### Step 1: Clone Repository
```bash
git clone <repository-url>
cd inventoryweb
```

#### Step 2: Initialize Database
```bash
# Create database and schema
mysql -u root -p < database-setup.sql

# Or if using Docker:
docker-compose up inventoryweb-mysql
```

#### Step 3: Configure Application Settings

Edit `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1;Port=3306;Database=inventorywebdb;User=inventoryweb;Password=YOUR_DB_PASSWORD;SslMode=None;"
  },
  "Auth": {
    "SystemPassword": "your-admin-password",
    "PasswordVersion": "1"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "EnableSsl": true
  },
  "Email": {
    "From": "your-email@gmail.com",
    "DisplayName": "Simplified Monitoring And Resource Tracking (S.M.A.R.T.)"
  }
}
```

#### Step 4: Restore Dependencies & Run
```bash
# Restore NuGet packages
dotnet restore

# Run development server
dotnet run

# Application will be available at: http://localhost:5000
```

---

## Environment Variables and Configuration

### Configuration Sources (Priority Order)
1. Environment variables (highest priority)
2. Runtime configuration file (`runtime/authsettings.json`)
3. `appsettings.json` (lowest priority)

### Required Configuration Variables

#### Database Connection
| Variable | Purpose | Example | Default |
|----------|---------|---------|---------|
| `DB_HOST` | MySQL server hostname | `localhost` | `127.0.0.1` (if env not set) |
| `DB_PORT` | MySQL server port | `3306` | `3306` |
| `DB_NAME` | Database name | `inventorywebdb` | `inventorywebdb` |
| `DB_USER` | MySQL username | `inventoryweb` | `root` |
| `DB_PASSWORD` | MySQL password | `secret123` | (empty string) |
| `ConnectionStrings:DefaultConnection` | Full connection string | See format below | Constructed from individual vars |

**Connection String Format (if not using environment variables):**
```
Server=HOST;Port=PORT;Database=DB_NAME;User=DB_USER;Password=DB_PASSWORD;SslMode=None;
```

#### Authentication
| Variable | Purpose | Example | Storage |
|----------|---------|---------|---------|
| `SystemPassword` | Admin password (plaintext) | `MyAdminPass123` | `runtime/authsettings.json` or `appsettings.json` |
| `PASSWORD_VERSION` | Version number for session invalidation on password change | `1` | `runtime/authsettings.json` or `appsettings.json` |
| `RUNTIME_CONFIG_DIR` | Directory for persistent runtime config | `/app/runtime` | Defaults to `{ContentRoot}/runtime` |

#### SMTP Email
| Variable | Purpose | Example |
|----------|---------|---------|
| `SMTP_HOST` | SMTP server hostname | `smtp.gmail.com` |
| `SMTP_PORT` | SMTP server port | `587` |
| `SMTP_SSL` | Enable SSL/TLS | `true` |
| `SMTP_USERNAME` | SMTP authentication username | `your-email@gmail.com` |
| `SMTP_PASSWORD` | SMTP authentication password | `app-specific-password` |

#### Application
| Variable | Purpose | Example |
|----------|---------|---------|
| `ASPNETCORE_ENVIRONMENT` | Deployment environment | `Development` or `Production` |
| `ASPNETCORE_URLS` | Listening URLs (in container) | `http://+:8084` |
| `APP_PORT` | Application port | `8084` |

### Configuration Examples

#### Development (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=inventorywebdb;User=inventoryweb;Password=localpass;SslMode=None;"
  },
  "Auth": {
    "SystemPassword": "admin123",
    "PasswordVersion": "1"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "myemail@gmail.com",
    "Password": "app-password",
    "EnableSsl": true
  },
  "Email": {
    "From": "myemail@gmail.com",
    "DisplayName": "S.M.A.R.T."
  }
}
```

#### Production (Environment Variables)
```bash
DB_HOST=mysql.example.com
DB_USER=produser
DB_PASSWORD=securepassword123
DB_NAME=smart_prod

SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_SSL=true
SMTP_USERNAME=notification@example.com
SMTP_PASSWORD=app-specific-password

ASPNETCORE_ENVIRONMENT=Production
RUNTIME_CONFIG_DIR=/var/lib/smart/runtime
```

---

## Database

### Database Technology
- **Engine**: MySQL 8.4
- **Character Set**: UTF-8 MB4 (supports emojis and international characters)
- **Default Collation**: utf8mb4_0900_ai_ci (accent-insensitive)

### Database Initialization

The application requires a fresh MySQL database. Two setup options:

#### Option 1: Use database-setup.sql (Recommended)
```bash
mysql -u root -p < database-setup.sql
```

This script creates:
- Database `inventorywebdb` with proper charset/collation
- All required tables with proper indexes and constraints
- Referential integrity with cascading updates where appropriate

#### Option 2: Let Entity Framework Create Schema
Set `ASPNETCORE_ENVIRONMENT=Development`, then the application will attempt to auto-create schema on startup (if using EF migrations).

### Database Schema Overview

#### Reference/Configuration Tables

| Table | Purpose | Key Fields |
|-------|---------|-----------|
| `type_peri` | Equipment category definitions | `type` (name), `display_name`, `iscoretype` (0=dynamic, 1=core) |
| `status` | Equipment condition states | `status` (e.g., "Available", "In Use", "Broken") |
| `bstatus` | Borrow request states | `sts` (e.g., "Reserved", "Approved", "Returned") |
| `from` | Equipment source/origin | `source` (e.g., "Donation", "Purchase") |
| `building` | Building locations | `name`, `building_name` (virtual alias) |
| `room` | Room locations | `name`, `room_name` (virtual alias) |
| `loc` | Building + Room combinations | `buildingid`, `roomid` (composite key) |
| `yands` | Student year/section | `yearandsection` (e.g., "2024-Spring") |

#### Core Inventory Tables (Base Equipment)

Each follows the same schema:
```
id (int, PK)
tag (varchar, UNIQUE) - Asset ID/tag
serialno (varchar) - Serial number
serial_number (varchar, GENERATED) - Alias for compatibility
status_id (int, FK → status.id) - Equipment condition
locid (int, FK → loc.id) - Physical location
from (int, FK → from.id) - Equipment source
```

**Core equipment tables:**
- `avrs` - Audio/Video receivers
- `hdmi` - HDMI cables
- `keyboard` - Keyboards
- `lan` - Ethernet cables
- `monitor` - Monitors
- `mouse` - Mice
- `powercord` - Power cords
- `powercordcpu` - CPU-specific power cords
- `sysunit` - System units (computers)

Dynamic tables can be added by inserting into `type_peri` and creating corresponding table + mapping table.

#### Composite Unit Table

| Field | Purpose |
|-------|---------|
| `id` | Unit identifier |
| `tag` | Unit asset tag |
| `status_id` | Unit status |
| `locid` | Unit location |
| `from` | Unit source |
| `sysunit_id` | Slot: which sysunit is assigned |
| `monitor_id` | Slot: which monitor is assigned |
| `keyboard_id` | Slot: which keyboard is assigned |
| `mouse_id` | Slot: which mouse is assigned |
| `avr_id` | Slot: which AVR is assigned |
| `lan_id` | Slot: which LAN cable is assigned |
| `hdmi_id` | Slot: which HDMI cable is assigned |
| `powercord_id` | Slot: which power cord is assigned |
| `powercordcpu_id` | Slot: which CPU power cord is assigned |

#### Unit-Item Mapping Tables (Convention: `u{type}`)

For each equipment type, a mapping table links items to units:

```sql
CREATE TABLE `u{type}` (
  id int PK,
  record_id int FK → units.id,
  item_id int FK → {type}.id
)
```

Examples:
- `umonitor` - Maps monitors to unit slots
- `ukeyboard` - Maps keyboards to unit slots
- `usysunit` - Maps system units to unit slots
- (etc. for all types)

These are queried dynamically via raw SQL (not registered in EF DbSet).

#### Borrowing System Tables

| Table | Purpose | Key Fields |
|-------|---------|-----------|
| `borrowlist` | Available equipment inventory | `name` (category), `quantity`, `availability`, `pic` (image), `display_name` |
| `borrow` | Borrow requests | `studentid`, `item_id` (FK→borrowlist), `quantity`, `borrowstatus` (FK→bstatus), `datecreated`, `duedate`, `recordid` (FK→record) |
| `record` | Audit record for borrow transaction | `borrowid` (FK→borrow), `dateissued`, `datereturned`, `releasedby` |
| `recorditem` | Items assigned to a borrow record | `record_id`, `table_name`, `item_id`, `tag` |

#### User Tables

| Table | Purpose | Key Fields |
|-------|---------|-----------|
| `studentinfo` | Student profile | `studentid`, `studentfname`, `studentlname`, `studentmname`, `email`, `mobilenum`, `yearandsection` |
| `accounts` | Student login credentials | `userid` (FK→studentinfo), `password` (BCrypt hash) |
| `yands` | Year/Section reference | `yearandsection` (unique) |

#### Audit & Notification

| Table | Purpose | Key Fields |
|-------|---------|-----------|
| `activity_log` | System-wide activity trail | `description`, `action`, `time` |
| `notifications` | User notifications | `notif` (message), `read` (boolean), `studentid` |
| `import` | Staging table for CSV imports | `tag`, `type`, `serial_no`, `status`, `building`, `room`, `from` |

### Database Relationships

```
Units ──┬─────→ Sysunit (via usysunit mapping)
        ├─────→ Monitor (via umonitor mapping)
        ├─────→ Keyboard (via ukeyboard mapping)
        ├─────→ Mouse (via umouse mapping)
        ├─────→ AVR (via uavr mapping)
        ├─────→ LAN (via ulan mapping)
        ├─────→ HDMI (via uhdmi mapping)
        ├─────→ Powercord (via upowercord mapping)
        └─────→ PowercordCPU (via upowercordcpu mapping)

All Equipment ───→ Status
             ───→ Location (Loc)
             ───→ Source (From)

Borrow ──→ Student (studentinfo)
       ──→ Equipment (borrowlist)
       ──→ Status (bstatus)
       ──→ Record

Record ──→ Borrow
       ──→ RecordItems (multiple items borrowed)

Student ──→ Accounts
        ──→ Notifications
        ──→ Year/Section (yands)
```

### Important Schema Notes

1. **Equipment Tag Uniqueness**: Each equipment item has a unique `tag` (asset ID). This is a business key and should be maintained as unique.

2. **Status Semantics**:
   - ID 1: Usually "Broken" or "In Repair"
   - ID 2: Usually "Available" (default for new items)
   - ID 3: Usually "In Use"
   - Custom statuses can be added via `status` table

3. **Borrowing Status Semantics**:
   - ID 3: "Reserved" - request pending, expires in 7 days
   - Other IDs defined via `bstatus` table
   - Exact mapping depends on database seed data

4. **Mapping Table Cleanup**: Deleting equipment also removes related mapping entries automatically via foreign key constraints.

5. **Slot Columns on Units**: If all items are removed from a unit slot, the corresponding `{type}_id` column should be NULL. This is handled in code via `ActionController` and `UnitController`.

---

## Docker / Deployment

### Docker Architecture

The application uses Docker Compose to orchestrate two services:

#### Service 1: MySQL Database
- **Image**: `mysql:8.4`
- **Container Name**: `inventoryweb-mysql`
- **Port**: 3306 (exposed to network only, not host)
- **Volume**: `inventoryweb-mysql-data` (persistent database storage)
- **Network**: `inventoryweb-network`
- **Health Check**: MySQL ping every 10 seconds
- **Auto-Restart**: Unless stopped
- **Log Management**: JSON logs, max 10MB per file, 5 files retained

#### Service 2: ASP.NET Core Application
- **Image**: `inventoryweb-app:latest` (built from Dockerfile)
- **Container Name**: `inventoryweb-app`
- **Port**: 8084 (exposed to network)
- **Network**: `inventoryweb-network` (can reach MySQL at `inventoryweb-mysql:3306`)
- **Volume**: `inventoryweb-runtime` (persistent runtime configuration)
- **Environment Variables**: Set via `.env` file
- **Health Check**: HTTP GET `http://localhost:8084/` every 30 seconds
- **Auto-Restart**: Unless stopped
- **Startup**: Waits for MySQL health check to pass

### Docker Build Process

The `Dockerfile` uses a multi-stage build:

```dockerfile
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY inventoryweb.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish ./
RUN mkdir -p /app/runtime
ENV ASPNETCORE_URLS=http://+:8084
ENV RUNTIME_CONFIG_DIR=/app/runtime
EXPOSE 8084
ENTRYPOINT ["dotnet", "inventoryweb.dll"]
```

**Build stages:**
1. **Build stage**: Compiles application in Release mode
2. **Runtime stage**: Minimal ASP.NET Core image (~200MB) with curl for health checks
3. **Runtime directory**: Created for persistent auth settings

### Docker Compose Configuration

Key configuration from `docker-compose.yml`:

```yaml
services:
  inventoryweb-mysql:
    environment:
      MYSQL_ROOT_PASSWORD: ${DB_ROOT_PASSWORD}
      MYSQL_DATABASE: ${DB_NAME}
      MYSQL_USER: ${DB_USER}
      MYSQL_PASSWORD: ${DB_PASSWORD}
    volumes:
      - inventoryweb-mysql-data:/var/lib/mysql
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost"]
      interval: 10s
      timeout: 5s
      retries: 5

  inventoryweb-app:
    depends_on:
      inventoryweb-mysql:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: ${ASPNETCORE_ENVIRONMENT}
      APP_PORT: ${APP_PORT}
      DB_HOST: inventoryweb-mysql
      DB_PORT: 3306
      DB_NAME: ${DB_NAME}
      DB_USER: ${DB_USER}
      DB_PASSWORD: ${DB_PASSWORD}
    volumes:
      - inventoryweb-runtime:/app/runtime

volumes:
  inventoryweb-mysql-data:
  inventoryweb-runtime:

networks:
  inventoryweb-network:
```

### Environment File (`.env`)

Create `.env` file in project root:

```env
# Database
DB_HOST=inventoryweb-mysql
DB_PORT=3306
DB_NAME=inventorywebdb
DB_USER=inventoryweb
DB_PASSWORD=your_secure_password_here
DB_ROOT_PASSWORD=root_password_here

# Application
ASPNETCORE_ENVIRONMENT=Production
APP_PORT=8084

# Admin Authentication
SYSTEM_PASSWORD=your_admin_password_here
PASSWORD_VERSION=1

# Email/SMTP
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_SSL=true
SMTP_USERNAME=your-email@gmail.com
SMTP_PASSWORD=your-app-password

# Runtime
RUNTIME_CONFIG_DIR=/app/runtime
```

### Running with Docker Compose

```bash
# Build and start services
docker-compose up -d

# Verify services are running
docker-compose ps

# View logs
docker-compose logs -f inventoryweb-app
docker-compose logs -f inventoryweb-mysql

# Stop services
docker-compose down

# Stop and remove volumes (CAUTION: deletes database)
docker-compose down -v
```

### First Run Setup

After starting containers:

```bash
# Wait for MySQL to be ready (~30 seconds)
# Then run database initialization if schema doesn't exist
docker-compose exec inventoryweb-mysql mysql -u root -p$DB_ROOT_PASSWORD < database-setup.sql
```

### Deployment Considerations

1. **Database Persistence**: `inventoryweb-mysql-data` volume persists data across container restarts
2. **Runtime Configuration**: `inventoryweb-runtime` volume persists authentication settings for password change survival across deployments
3. **Network Security**: Containers communicate via internal network; only expose port 8084 to reverse proxy/load balancer
4. **SSL/TLS**: Use nginx/HAProxy reverse proxy with SSL termination (see `nginx/nginx.conf`)
5. **Backups**: Use `backup-db.sh` script for regular database backups before major updates
6. **Rollback**: Use `rollback.sh` script for emergency rollback to previous version

---

## Running the Application

### Development

```bash
# Restore dependencies
dotnet restore

# Build solution
dotnet build

# Run application (hot reload enabled by default)
dotnet run

# Application runs on http://localhost:5000
# Access admin dashboard at: http://localhost:5000/Login
# Access student portal at: http://localhost:5000/api/auth/login (API endpoint)
```

### Production (Docker)

```bash
# Create .env file with production values
nano .env

# Build and start services
docker-compose up -d

# Application runs on http://container-host:8084
# Access through reverse proxy (nginx, HAProxy, etc.)
```

### Production Build (Without Docker)

```bash
# Build Release version
dotnet publish -c Release -o ./publish

# Run from published directory
cd publish
dotnet inventoryweb.dll

# Set environment variables before running:
export ASPNETCORE_ENVIRONMENT=Production
export DB_HOST=your-db-host
export SYSTEM_PASSWORD=your-password
export SMTP_HOST=smtp.gmail.com
# ... (other variables)
```

### Important Startup Notes

- **Database Connection**: Must succeed before app starts. If MySQL is unreachable, application will throw `InvalidOperationException`.
- **Runtime Config Directory**: Auto-created if doesn't exist. Requires write permissions.
- **Background Services**: `ReservationChecker` starts automatically, runs every hour.
- **First Access**: Default route is `/Login` (admin login). Students use API at `/api/auth/login`.

---

## API Documentation

### Authentication Endpoints

#### Student Signup
```
POST /api/auth/signup
Content-Type: application/json

{
  "id_Number": "2024001",
  "first_Name": "Juan",
  "last_Name": "Dela Cruz",
  "middle_Name": "Santos",
  "phone": "09123456789",
  "email": "juan@example.com",
  "section": "2024-Spring",
  "password": "SecurePass123"
}

Response: 200 OK
{
  "message": "Signup successful!"
}

Response: 409 Conflict
{
  "message": "ID Number Already Registered."
}
```

#### Student Login
```
POST /api/auth/login
Content-Type: application/json

{
  "id_Number": "2024001",
  "password": "SecurePass123"
}

Response: 200 OK
{
  "message": "Login Successful!",
  "student": {
    "id": 1,
    "firstName": "Juan",
    "lastName": "Dela Cruz",
    "middleName": "Santos",
    "email": "juan@example.com",
    "phone": "09123456789",
    "section": "2024-Spring"
  }
}

Response: 401 Unauthorized
{
  "message": "Invalid ID Number or Password."
}
```

#### Send Password Reset OTP
```
POST /api/password/send-otp
Content-Type: application/json

{
  "email": "juan@example.com"
}

Response: 200 OK
(Email sent with 6-digit OTP, valid for 5 minutes)

Response: 404 Not Found
{
  "message": "Email not yet registered"
}
```

#### Admin Login (Session)
```
POST /Login/Index
Content-Type: application/x-www-form-urlencoded

password=YourAdminPassword

Response: 302 Redirect to /Home/Dashboard (if successful)
Response: 200 OK with error message (if failed)
```

#### Admin Logout
```
POST /Login/Logout

Response: 302 Redirect to /Login
```

### Inventory Endpoints

#### Get Equipment List
```
GET /api/inventory/list

Response: 200 OK
[
  {
    "type": "monitor",
    "displayName": "Monitors",
    "items": [
      {
        "id": 1,
        "tag": "MON-001",
        "serialno": "SN12345",
        "status": "Available",
        "building": "Building A",
        "room": "Lab 1",
        "source": "Purchase"
      },
      ...
    ]
  },
  ...
]
```

#### Get Equipment by Type
```
GET /api/inventory/{type}

Response: 200 OK
[
  {
    "id": 1,
    "tag": "MON-001",
    "serialno": "SN12345",
    "status_id": 2,
    "locid": 5,
    "from": 1
  },
  ...
]
```

### Unit Management Endpoints

#### Get All Units
```
GET /api/unit/list

Response: 200 OK
[
  {
    "id": 1,
    "tag": "PC-SET-001",
    "status": "Available",
    "location": "Building A, Lab 1",
    "source": "Purchase",
    "items": {
      "sysunit": { "id": 10, "tag": "SYS-001" },
      "monitor": { "id": 20, "tag": "MON-001" },
      "keyboard": { "id": 30, "tag": "KB-001" },
      ...
    }
  },
  ...
]
```

#### Create New Unit
```
POST /api/unit/register
Content-Type: application/json

{
  "tag": "PC-SET-002",
  "statusid": 2,
  "locid": 5,
  "from": 1,
  "categories": {
    "sysunit": [{ "tag": "SYS-005", "serialno": "SN5005" }],
    "monitor": [{ "tag": "MON-005", "serialno": "SN5005" }],
    ...
  }
}

Response: 200 OK
{
  "message": "Unit created successfully",
  "unitId": 2
}
```

#### Update Unit
```
PUT /api/unit/{id}
Content-Type: application/json

{
  "tag": "PC-SET-002-UPDATED",
  "statusid": 3
}

Response: 200 OK
{
  "message": "Unit updated successfully"
}
```

#### Delete Unit
```
DELETE /api/unit/{id}

Response: 200 OK
{
  "message": "Unit deleted successfully"
}
```

### Borrowing Endpoints

#### Get Borrow List
```
GET /api/borrow/list

Response: 200 OK
[
  {
    "name": "monitor",
    "displayName": "Monitors",
    "quantity": 5,
    "pic": "base64-encoded-image"
  },
  ...
]
```

#### Get Borrow Requests
```
GET /api/record/list?filter=pending
OR
GET /api/record/list?filter=request
OR
GET /api/record/list?filter=approved

Response: 200 OK
[
  {
    "id": 1,
    "studentId": 2024001,
    "studentName": "Juan Dela Cruz",
    "itemName": "Monitors",
    "quantity": 1,
    "status": "Reserved",
    "dateCreated": "2024-01-15T10:30:00",
    "dueDate": "2024-01-22T10:30:00",
    "tags": ["MON-001"]
  },
  ...
]
```

#### Create Borrow Request
```
POST /api/borrow/request
Content-Type: application/json

{
  "studentid": 2024001,
  "itemid": 1,
  "quantity": 2,
  "duedate": "2024-01-22"
}

Response: 200 OK
{
  "message": "Borrow request created",
  "borrowId": 1
}
```

#### Accept Borrow Request (Assign Items)
```
POST /api/borrowaction/{borrowId}/accept-request
Content-Type: application/json

{
  "itemIds": [20, 21]  // Specific item IDs to assign
}

Response: 200 OK
{
  "message": "Request accepted",
  "record": {
    "id": 1,
    "dateIssued": "2024-01-15T10:30:00"
  }
}
```

#### Get Available Items for Request
```
GET /api/borrowaction/{borrowId}/available-items

Response: 200 OK
{
  "display_name": "Monitors",
  "table_name": "monitor",
  "quantity": 2,
  "items": [
    { "id": 20, "tag": "MON-001" },
    { "id": 21, "tag": "MON-002" }
  ]
}
```

### Dashboard/Statistics Endpoints

#### Get Activity Log
```
GET /Home/GetActivityLog

Response: 200 OK
[
  {
    "time": "10:30",
    "date": "01-15-2024",
    "day": "Monday",
    "description": "Created new unit PC-SET-001",
    "action": "CREATE"
  },
  ...
]
```

#### Get Statistics
```
GET /Home/GetStats

Response: 200 OK
{
  "monitor": {
    "available": 10,
    "inuse": 2,
    "broken": 1
  },
  "keyboard": {
    "available": 15,
    "inuse": 3,
    "broken": 0
  },
  ...
}
```

### Import Endpoints

#### Upload CSV
```
POST /api/import/upload
Content-Type: multipart/form-data

file: <csv-file>

CSV format (7 columns):
tag,type,serial_no,status,building,room,from
MON-001,monitor,SN12345,Available,Building A,Lab 1,Purchase
KB-001,keyboard,SN54321,Available,Building A,Lab 1,Donation
```

#### Get Import Rows
```
GET /api/import/rows

Response: 200 OK
[
  {
    "id": 1,
    "tag": "MON-001",
    "type": "monitor",
    "serial_no": "SN12345",
    "status": "Available",
    "building": "Building A",
    "room": "Lab 1",
    "from": "Purchase"
  },
  ...
]
```

#### Clear Import Table
```
DELETE /api/import/clear

Response: 200 OK
{
  "message": "Import table cleared."
}
```

### Session Management Endpoints

#### Register Tab
```
POST /Login/RegisterTab
Content-Type: application/json

{
  "tabId": "unique-tab-id-123"
}

Response: 200 OK
(Session updated with new tab)
```

#### Close Tab
```
POST /Login/TabClose
Content-Type: application/x-www-form-urlencoded

tabId=unique-tab-id-123

Response: 200 OK
(Tab removed from session)
```

---

## Authentication and Authorization

### Authentication System Overview

S.M.A.R.T. implements a **dual authentication system**:

1. **Administrator Authentication** (Single shared account)
   - Simple password-based
   - Session-based with tab tracking
   - Protects admin dashboard functions

2. **Student Authentication** (Individual accounts)
   - Student ID + Password
   - BCrypt password hashing
   - Supports password reset via OTP

### Admin Authentication Flow

```
Login Form (POST /Login)
    ↓
Check admin password from runtime/authsettings.json
    ↓
[Correct] → Set session["Authenticated"] = "true"
        → Set session["PasswordVersion"] = current version
        → Store active tab IDs
        → Redirect to /Home/Dashboard
    ↓
[Incorrect] → Display error message
           → Redirect to /Login
```

**Session Details:**
- Key: `Authenticated` (value: "true")
- Key: `ActiveTabs` (value: JSON array of tab IDs)
- Key: `PasswordVersion` (for invalidation on password change)
- Cookie: `.Smart.Session`
- HttpOnly: true
- SameSite: Lax
- Timeout: 2 hours

### Student Authentication Flow

```
POST /api/auth/signup
    ↓
Validate input (ID, email, etc.)
    ↓
Check if ID already registered
    ↓
[Already registered] → Return 409 Conflict
    ↓
[New student] → Create/fetch year/section (yands)
             → Create studentinfo record
             → Hash password with BCrypt
             → Create accounts record
             → Create notification
             → Return 200 OK


POST /api/auth/login
    ↓
Look up student by ID in accounts table
    ↓
[Not found] → Return 401 Unauthorized
    ↓
[Found] → Verify BCrypt hash
        ↓
        [Hash mismatch] → Return 401 Unauthorized
        ↓
        [Hash matches] → Fetch full student info
                     → Return 200 OK with student data
```

### Student Password Reset Flow

```
POST /api/password/send-otp
    ↓
Validate email exists in studentinfo
    ↓
[Not found] → Return 404 Not Found
    ↓
[Found] → Generate 6-digit OTP
       → Store in memory: _otpStore[email] = (otp, expires_in_5_mins)
       → Send OTP via email (MailKit/MimeKit SMTP)
       → Return 200 OK


POST /api/password/verify-otp (implied from OTP email)
    ↓
Check if OTP in memory and not expired
    ↓
[Invalid/expired] → Return error
    ↓
[Valid] → Allow password change endpoint
```

### Authorization Strategy

#### Admin-Protected Routes

All admin routes use `[AuthGuard]` action filter:

```csharp
[AuthGuard]
public IActionResult Dashboard() { ... }
```

The `AuthGuard` filter:
1. Checks `session["Authenticated"] == "true"`
2. If missing → Redirect to `/Login`
3. Checks password version hasn't changed (invalidates on password reset)
4. If changed → Clear session and redirect to `/Login`

**Protected Admin Views:**
- `/Home/Dashboard` - Main dashboard
- `/Home/fullList` - Complete inventory
- `/Home/unit` - Unit management
- `/Home/borrow` - Borrow request processing
- `/Home/import` - CSV import
- `/Home/statistics` - Statistics view

#### Student-Accessible APIs

Some APIs are publicly accessible (student signup/login):
- `POST /api/auth/signup`
- `POST /api/auth/login`
- `POST /api/password/send-otp`

Most other APIs don't currently enforce authentication but should be protected in production:
- `/api/inventory/*`
- `/api/unit/*`
- `/api/borrow/*`
- `/api/record/*`

**Recommended**: Add student session validation to APIs if using from client-side.

### Important Security Notes

1. **Admin Password Storage**: Stored in `runtime/authsettings.json` (plaintext in config, not hashed). Change via `/Login/ForgotPassword` endpoint which updates both config file and session version.

2. **Tab Tracking**: Multi-tab logout is managed by tracking tab IDs. If all tabs close, session is effectively invalidated (though not explicitly cleared).

3. **Password Version**: Changing admin password increments version. Old sessions become invalid on next request check.

4. **BCrypt Configuration**: Student passwords use BCrypt.Net-Next 4.1.0. Work factor is default (usually 10-12 rounds).

5. **Email OTP**: Stored in-memory dictionary with 5-minute expiry. Resets on app restart. For production, consider persistent storage (Redis, database).

6. **CORS**: Configured with `AllowCredentials` + any origin. This supports cookie-based auth but may be overly permissive for public deployment.

---

## Core Application Workflows

### Workflow 1: Equipment Inventory Management

```
Admin adds new equipment type via UI
    ↓
Type is registered in type_peri table (iscoretype=1 for core, 0 for dynamic)
    ↓
Database admin creates new equipment table (monitor, keyboard, etc.)
    ↓
If needed, creates mapping table (umonitor, ukeyboard, etc.) for units
    ↓
Admin can now create equipment items via /api/inventory/register
    ↓
Each item has:
    - Unique tag (asset ID)
    - Serial number
    - Status (available, in-use, broken)
    - Location (building + room)
    - Source (purchase, donation, etc.)
    ↓
Items appear in:
    - Full inventory list (/Home/fullList)
    - Equipment search
    - Unit assignment UI
    - Borrow request options
```

**Key Files:**
- [ActionController.cs](Controllers/ActionController.cs) - Get edit options, delete items
- [InventoryController.cs](Controllers/InventoryController.cs) - Add items, edit, register
- [EditDeleteController.cs](Controllers/EditDeleteController.cs) - Bulk edit, delete
- Database: `type_peri`, `{type}` tables (e.g., `monitor`, `keyboard`)

---

### Workflow 2: PC-Set (Unit) Creation & Management

```
Admin selects "Create Unit" on /Home/unit
    ↓
Enters unit details:
    - Unit tag (e.g., PC-SET-001)
    - Status (available, in-use, etc.)
    - Location (building + room)
    - Source (purchase, donation, etc.)
    ↓
For each equipment type (monitor, keyboard, sysunit, etc.):
    - Select specific items from available inventory
    - (System searches equipment table for items with status="available")
    ↓
POST /api/unit/register with selected items
    ↓
Backend creates:
    1. units record with tag, status, location, source
    2. For each selected item:
       - Create mapping record in u{type} table
       - Links: u{type}.record_id = units.id, u{type}.item_id = equipment.id
       - Update units.{type}_id = equipment.id
    ↓
Unit now appears as composite PC-Set in dashboard
    - Can be borrowed as complete unit
    - Can view all component items
    - Can modify/unassign items later
```

**Key Files:**
- [UnitController.cs](Controllers/UnitController.cs) - Create, update, delete units
- [ActionController.cs](Controllers/ActionController.cs) - Assign/unassign items
- Database: `units` table, `u{type}` mapping tables

---

### Workflow 3: Equipment Borrow Request Processing

```
STEP 1: Student submits borrow request
────────────────────────────────────
Student (via API or portal) makes request:
    POST /api/borrow/request
    {
      "studentid": 2024001,
      "itemid": 1,           // ID from borrowlist table
      "quantity": 2,
      "duedate": "2024-02-01"
    }
    ↓
System creates borrow record:
    - borrowstatus = 3 (reserved/pending)
    - datecreated = NOW()
    - duedate = provided date
    ↓
Student receives notification of request submission


STEP 2: Background reservation expiry check (hourly)
──────────────────────────────────────────────────
ReservationChecker runs every 1 hour:
    ↓
    Find all borrow records where:
        borrowstatus = 3 (reserved)
        AND datecreated < NOW() - 7 days
    ↓
    For each expired reservation:
        - Restore quantity to borrowlist table
        - Delete borrow record
    ↓
    Log number of cancelled reservations


STEP 3: Admin processes request
─────────────────────────────
Admin views /Home/borrow (REQUEST tab)
    ↓
Sees list of "reserved" borrow requests
    ↓
Clicks "Accept" on a request
    ↓
System shows available items:
    GET /api/borrowaction/{borrowId}/available-items
    ↓
    Shows equipment of requested type with status=2 (available)
    ↓
Admin selects specific items to assign
    ↓
POST /api/borrowaction/{borrowId}/accept-request
    {
      "itemIds": [20, 21]  // IDs of specific items
    }
    ↓
Backend creates record:
    1. record table: borrowid, dateissued=NOW()
    2. recorditem table: multiple rows for each item
       - record_id, table_name (type), item_id, tag
    3. Update status on items to 3 (in-use)
    4. Update borrow.borrowstatus = accepted
    ↓
Student receives notification of acceptance
    with list of assigned items (tags)


STEP 4: Student returns equipment
──────────────────────────────────
Student brings items back
    ↓
Admin receives items, verifies against borrow record
    ↓
Admin marks as returned via UI
    ↓
Backend updates:
    1. record.datereturned = NOW()
    2. Update items status back to 2 (available)
    3. Update borrow.borrowstatus = returned
    ↓
Student notified of return confirmation
```

**Sync with borrowlist quantity:**
```
BorrowList.quantity is auto-synced based on count of items
with status_id = 2 (available) in each equipment table:

SYNC PROCESS (called after add/edit/delete/status-change):
    ↓
For each type in type_peri:
    COUNT items from {type} table WHERE status_id = 2
    ↓
Compare with current borrowlist.quantity for that type
    ↓
If different:
        UPDATE borrowlist SET quantity = new_count WHERE name = type
    ↓
This keeps borrowlist.quantity always accurate
```

**Key Files:**
- [BorrowController.cs](Controllers/BorrowController.cs) - Sync borrow list
- [BorrowActionController.cs](Controllers/BorrowActionController.cs) - Accept/deny requests
- [RecordController.cs](Controllers/RecordController.cs) - View borrow history
- Database: `borrow`, `borrowlist`, `record`, `recorditem`, `bstatus`

---

### Workflow 4: Activity Logging & Audit Trail

```
ANY action that modifies inventory:
    - Create equipment
    - Edit equipment
    - Delete equipment
    - Assign to unit
    - Accept borrow request
    - Return equipment
    - Import data
    ↓
System automatically inserts into activity_log:
    INSERT INTO activity_log (description, action, time)
    VALUES (descriptive message, action type, NOW())
    ↓
    Examples:
    - "Created monitor MON-001", "CREATE"
    - "Accepted borrow request #5 for student 2024001", "ACCEPT"
    - "Imported 50 items from CSV", "IMPORT"
    ↓
Admin views activity log on /Home/Dashboard
    ↓
GET /Home/GetActivityLog
    ↓
Returns last 50 activities with:
    - Time (HH:MM format)
    - Date (MM-DD-YYYY format)
    - Day of week
    - Description
    - Action type
    ↓
Log is searchable/filterable on UI
```

**Key Files:**
- [DashboardController.cs](Controllers/DashboardController.cs) - GetActivityLog endpoint
- Database: `activity_log` table

---

### Workflow 5: CSV Bulk Import

```
Admin prepares CSV file with equipment data:
    ┌─────────────────────────────────────────┐
    │ tag,type,serial_no,status,building,room,from
    │ MON-001,monitor,SN12345,Available,Building A,Lab 1,Purchase
    │ KB-001,keyboard,SN54321,Available,Building A,Lab 1,Donation
    │ ...
    └─────────────────────────────────────────┘
    ↓
Admin navigates to /Home/import
    ↓
Uploads CSV via POST /api/import/upload
    ↓
Backend processes:
    - Reads file line by line (skips header)
    - Splits on comma
    - Validates 7 columns
    - For each row, inserts into import staging table:
        INSERT INTO import (tag, type, serial_no, status, building, room, from)
    ↓
Admin views staged import data:
    GET /api/import/rows
    ↓
    Shows all rows with ability to edit/delete individually
    ↓
    Can PUT /api/import/rows/{id} to fix incorrect values
    ↓
Admin clicks "Process Import" or "Clear & Re-upload"
    ↓
If approved, data is moved to actual equipment tables
    and import table is cleared via DELETE /api/import/clear
    ↓
Activity log records the import action
```

**Key Files:**
- [ImportController.cs](Controllers/ImportController.cs) - Upload, list, clear, update
- Database: `import` staging table

---

### Workflow 6: Student Registration & Password Reset

```
STUDENT SIGNUP:
    ↓
Student visits app, clicks "Register"
    ↓
POST /api/auth/signup with:
    {
      "id_Number": "2024001",
      "first_Name": "Juan",
      "last_Name": "Dela Cruz",
      "middle_Name": "Santos",
      "phone": "09123456789",
      "email": "juan@example.com",
      "section": "2024-Spring",
      "password": "SecurePass123"
    }
    ↓
Backend validates and processes:
    1. Check if ID already registered in accounts table
    2. Look up or create year/section in yands table
    3. Create studentinfo record
    4. Hash password with BCrypt
    5. Create accounts record with hashed password
    6. Create notification: "{Name} has created an account"
    ↓
Student can now login with ID + password


STUDENT PASSWORD RESET (ForgotPassword):
    ↓
Student clicks "Forgot Password" on login page
    ↓
Enters email address
    ↓
POST /api/password/send-otp
    {
      "email": "juan@example.com"
    }
    ↓
Backend:
    1. Validates email exists in studentinfo
    2. Generates 6-digit OTP
    3. Stores in _otpStore[email] = (otp, expiry_5_mins)
    4. Sends formatted HTML email via SMTP
    5. Returns 200 OK
    ↓
Email arrives with OTP and instructions
    ↓
Student enters OTP on form (endpoint implied but not shown in code)
    ↓
System verifies OTP matches and hasn't expired
    ↓
Student sets new password
    ↓
Password is BCrypt hashed and stored in accounts table
```

**Key Files:**
- [AuthController.cs](Controllers/AuthController.cs) - Signup, login
- [PasswordControllers.cs](Controllers/PasswordControllers.cs) - Send OTP
- [EmailService.cs](Services/Emailservice.cs) - SMTP integration
- Database: `studentinfo`, `accounts`, `yands`

---

## Maintenance Guide

### Adding New Equipment Categories

1. **Insert into type_peri table:**
   ```sql
   INSERT INTO type_peri (type, display_name, iscoretype)
   VALUES ('projector', 'Projectors', 1);  -- 1 = core type
   ```

2. **Create equipment table** (if table name == type):
   ```sql
   CREATE TABLE projector (
     id INT NOT NULL AUTO_INCREMENT,
     tag VARCHAR(255) NOT NULL UNIQUE,
     serialno VARCHAR(255) NULL,
     serial_number VARCHAR(255) GENERATED ALWAYS AS (serialno) VIRTUAL,
     status_id INT NULL DEFAULT 2,
     locid INT NULL,
     from INT NULL,
     PRIMARY KEY (id),
     UNIQUE KEY uq_projector_tag (tag),
     KEY ix_projector_status (status_id),
     KEY ix_projector_loc (locid),
     KEY ix_projector_from (from),
     CONSTRAINT fk_projector_status FOREIGN KEY (status_id) REFERENCES status (id) ON UPDATE CASCADE ON DELETE RESTRICT,
     CONSTRAINT fk_projector_loc FOREIGN KEY (locid) REFERENCES loc (id) ON UPDATE CASCADE ON DELETE SET NULL,
     CONSTRAINT fk_projector_from FOREIGN KEY (from) REFERENCES from (id) ON UPDATE CASCADE ON DELETE SET NULL
   ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
   ```

3. **If category needs to be part of Units**, create mapping table:
   ```sql
   CREATE TABLE uprojector (
     id INT NOT NULL AUTO_INCREMENT,
     record_id INT NOT NULL,
     item_id INT NOT NULL,
     PRIMARY KEY (id),
     KEY ix_uprojector_record (record_id),
     KEY ix_uprojector_item (item_id),
     CONSTRAINT fk_uprojector_record FOREIGN KEY (record_id) REFERENCES units (id) ON UPDATE CASCADE ON DELETE CASCADE,
     CONSTRAINT fk_uprojector_item FOREIGN KEY (item_id) REFERENCES projector (id) ON UPDATE CASCADE ON DELETE CASCADE
   ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
   ```
   
   And add column to units table:
   ```sql
   ALTER TABLE units ADD COLUMN projector_id INT NULL;
   ```

4. **Code picks up new category automatically** (via dynamic SQL queries from type_peri table)

5. **Update UI** (if needed) to include new category in forms/templates

### Modifying Common Functionality

| Feature | Files to Modify |
|---------|-----------------|
| **Add new status type** | Database only: `INSERT INTO status (status) VALUES ('...')` |
| **Change borrow approval workflow** | [BorrowActionController.cs](Controllers/BorrowActionController.cs), [RecordController.cs](Controllers/RecordController.cs) |
| **Modify equipment visibility** | [InventoryController.cs](Controllers/InventoryController.cs) GetList method, equipment status filtering |
| **Change activity logging** | Any controller that calls `LogActivity()` method |
| **Modify password reset email** | [PasswordControllers.cs](Controllers/PasswordControllers.cs) - HTML template in `message.Body` |
| **Change session timeout** | [Program.cs](Program.cs) - `options.IdleTimeout = TimeSpan.FromHours(2)` |
| **Add new API endpoint** | Create method in existing controller or new controller file |
| **Modify database queries** | Either use EF Core in [AppDbContext.cs](Data/AppDbContext.cs) or raw SQL in appropriate controller |

### Modifying API Endpoints

All controllers follow pattern:
```csharp
[ApiController]
[Route("api/[controller]")]
public class NameController : ControllerBase
{
    [HttpGet("endpoint")]
    public async Task<IActionResult> MethodName() { ... }
    
    [HttpPost("endpoint")]
    public async Task<IActionResult> Create([FromBody] Dto dto) { ... }
}
```

To add endpoint:
1. Add method to controller
2. Decorate with appropriate `[HttpGet]`, `[HttpPost]`, etc.
3. Return `Ok()`, `BadRequest()`, `NotFound()`, etc.
4. Call from frontend JavaScript

To modify behavior:
1. Find controller method
2. Adjust business logic
3. Modify SQL queries or EF operations
4. Test with tool like Postman

### Database Maintenance

#### Backup Database
```bash
./backup-db.sh
# Or manually:
mysqldump -u inventoryweb -p inventorywebdb > backup-$(date +%Y%m%d-%H%M%S).sql
```

#### Restore Database
```bash
mysql -u inventoryweb -p inventorywebdb < backup-20240115-120000.sql
```

#### Monitor Activity Log
```sql
-- View recent activities
SELECT * FROM activity_log ORDER BY time DESC LIMIT 100;

-- Count activities by action
SELECT action, COUNT(*) FROM activity_log GROUP BY action;

-- Clean old logs (keep last 3 months)
DELETE FROM activity_log WHERE time < DATE_SUB(NOW(), INTERVAL 3 MONTH);
```

#### Check Data Integrity
```sql
-- Find orphaned equipment (items not in any unit)
SELECT e.id, e.tag FROM monitor e
LEFT JOIN umonitor um ON e.id = um.item_id
WHERE um.id IS NULL;

-- Find units with missing items
SELECT u.id, u.tag, u.monitor_id, m.id as monitor_exists
FROM units u
LEFT JOIN monitor m ON u.monitor_id = m.id
WHERE u.monitor_id IS NOT NULL AND m.id IS NULL;

-- Check borrow records without corresponding items
SELECT b.id, b.studentid, r.id as record_id
FROM borrow b
LEFT JOIN record r ON b.id = r.borrowid
WHERE b.borrowstatus NOT IN (1,2) AND r.id IS NULL;
```

---

## Important Implementation Details

### Dynamic Type System

The system uses a sophisticated dynamic type system that allows new equipment categories without code changes:

1. **type_peri table** defines all categories with:
   - `type`: Database table name (must be alphanumeric + underscore)
   - `display_name`: User-friendly name for UI
   - `iscoretype`: 1 = cannot delete, 0 = deletable

2. **Raw SQL queries** use dynamic table names:
   ```csharp
   var sql = $"SELECT * FROM `{EscapeIdentifier(tableName)}`";
   ```
   
   **Important**: Always validate table names with regex before use:
   ```csharp
   if (!Regex.IsMatch(tableName, @"^[a-zA-Z0-9_]+$")) throw new Exception();
   ```

3. **Mapping tables** follow convention `u{type}` but must exist beforehand. No auto-creation.

### Status IDs and Semantics

Status IDs are defined in the `status` table. Common defaults:
- ID 1: "Broken" or "Defective"
- ID 2: "Available" (default for new items)
- ID 3: "In Use" (during borrow)

When code references status, always check against status name or use constants:
```csharp
// Good:
var count = await cmd.ExecuteScalarAsync(
    "SELECT COUNT(*) FROM monitor WHERE status_id = 2"  // Available
);

// Better (if constant existed):
const int STATUS_AVAILABLE = 2;
```

### Borrow Status Flow

```
Borrow request lifecycle:
    ↓
1. CREATE (status 3: "Reserved") ← Student requests
    ↓
2. [Expiry check] ← Auto-cancel after 7 days (ReservationChecker)
    OR
3. ACCEPT (status updated) ← Admin accepts
    ↓
4. ISSUE (Record created with dateissued)
    ↓
5. RETURN (Record updated with datereturned)
```

### Unit Slot Architecture

Units can hold one item per type in separate "slots":
```
Unit
  ├─ sysunit_id (slot for one system unit)
  ├─ monitor_id (slot for one monitor)
  ├─ keyboard_id (slot for one keyboard)
  ├─ mouse_id (slot for one mouse)
  ├─ avr_id (slot for one AVR)
  ├─ lan_id (slot for one LAN cable)
  ├─ hdmi_id (slot for one HDMI cable)
  ├─ powercord_id (slot for one power cord)
  └─ powercordcpu_id (slot for one CPU power cord)
```

Each slot is:
- Optional (can be NULL)
- References an item ID in the corresponding type table
- Backed by mapping table (u{type}) for detailed tracking
- Automatically updated when items assigned/unassigned

### Activity Logging Pattern

Most controllers implement activity logging:
```csharp
private async Task LogActivity(string action, string description)
{
    using var conn = new MySqlConnection(_connStr);
    await conn.OpenAsync();
    using var cmd = new MySqlCommand(
        "INSERT INTO activity_log (description, action, time) VALUES (@desc, @act, NOW())", 
        conn);
    cmd.Parameters.AddWithValue("@desc", description);
    cmd.Parameters.AddWithValue("@act", action.ToUpper());
    await cmd.ExecuteNonQueryAsync();
}
```

**Important**: Always call after successful operations, include meaningful descriptions for audit.

### Password Version Invalidation

When admin password changes:
1. Update runtime/authsettings.json with new password
2. Increment PASSWORD_VERSION
3. On next request, AuthGuard checks:
   ```csharp
   if (sessionVersion != currentVersion)
       session.Clear();  // Logout user
   ```
4. This invalidates all old sessions (forces re-login with new password)

### Email OTP Storage (In-Memory)

```csharp
private static Dictionary<string, (string otp, DateTime expiry)> _otpStore = new();

// Store OTP
_otpStore[email] = (otp, DateTime.UtcNow.AddMinutes(5));

// Validate OTP
if (_otpStore.TryGetValue(email, out var stored))
{
    if (DateTime.UtcNow > stored.expiry) return Expired;
    if (stored.otp != submittedOtp) return Invalid;
    _otpStore.Remove(email);  // Invalidate after use
}
```

### Session Tab Tracking

Admin sessions track open browser tabs:
```
Tab 1 opens browser → RegisterTab → Added to session.ActiveTabs
Tab 2 opens app in browser → RegisterTab → Added to session.ActiveTabs
Tab 1 closes → TabClose → Removed from session.ActiveTabs
Tab 2 still active → Session remains valid

All tabs close → ActiveTabs = []
                → AuthGuard can detect and logout user
```

This enables multi-tab session management for better UX.

---

## Testing

### Existing Tests
Testing is manual.

### Manual Testing Recommendations

#### Equipment Management
```bash
1. Add new equipment item
   - POST /api/inventory/register with valid data
   - Verify item appears in GET /api/inventory/list
   - Check activity_log has CREATE entry

2. Edit equipment
   - PUT /api/inventory/{id} with updated values
   - Verify changes reflected in list
   - Check activity_log

3. Delete equipment
   - DELETE /api/inventory/{id}
   - Verify removed from list
   - Verify no orphan references in mapping tables
```

#### Unit Management
```bash
1. Create unit
   - POST /api/unit/register with multiple item types
   - Verify units record created
   - Verify all u{type} mapping records created
   - Verify units.{type}_id columns filled

2. Modify unit
   - PUT /api/unit/{id} with different items
   - Verify mapping records updated
   - Verify old items unassigned

3. Delete unit
   - DELETE /api/unit/{id}
   - Verify units record deleted
   - Verify u{type} mapping records deleted
   - Verify items remain in equipment tables (not deleted)
```

#### Borrow Workflow
```bash
1. Create borrow request
   - POST /api/borrow/request as student
   - Verify borrow record created with borrowstatus=3
   - Verify notification created

2. Admin accepts request
   - POST /api/borrowaction/{borrowId}/accept-request
   - Verify record created with dateissued
   - Verify items status changed to 3 (in-use)
   - Verify notification sent

3. Return items
   - Update record with datereturned
   - Verify items status changed back to 2 (available)
   - Verify borrowlist.quantity updated

4. Reservation expiry
   - Create borrow request with status 3
   - Wait/mock time to >7 days
   - Run ReservationChecker
   - Verify request cancelled and quantity restored
```

#### Authentication
```bash
1. Admin login
   - POST /Login with correct password → redirect to dashboard
   - POST /Login with wrong password → error message
   - session["Authenticated"] should be "true"

2. Admin logout
   - POST /Login/Logout
   - Verify session cleared
   - Redirect to login page

3. Student signup
   - POST /api/auth/signup with new ID
   - Verify accounts, studentinfo created
   - Verify can login with ID + password

4. Student password reset
   - POST /api/password/send-otp with email
   - Verify email received with OTP
   - Use OTP to reset password
   - Verify can login with new password
```

#### Activity Logging
```bash
1. Perform any inventory change
   - Check activity_log table
   - Verify entry has: description, action, time
   - Verify GET /Home/GetActivityLog returns in UI
```

#### CSV Import
```bash
1. Upload CSV
   - POST /api/import/upload with multipart file
   - Verify data in import table

2. View and edit
   - GET /api/import/rows
   - PUT /api/import/rows/{id} to fix data
   - Verify updates reflected

3. Clear
   - DELETE /api/import/clear
   - Verify import table empty
```

### Testing Tools

**Postman** - API testing:
```
1. Create collection "S.M.A.R.T."
2. Define requests for each endpoint
3. Use environment variables for base URLs
4. Add tests to verify response status, schema
5. Document expected request/response
```

**MySQL Client** - Database verification:
```bash
mysql -u inventoryweb -p inventorywebdb
mysql> SELECT * FROM activity_log ORDER BY time DESC LIMIT 10;
mysql> SELECT * FROM borrow WHERE id = 1;
```

**Browser DevTools** - Frontend testing:
```
1. Open Network tab
2. Monitor API calls as you interact with UI
3. Check response payloads and status codes
4. Verify session cookies are set/updated
```

---

## Troubleshooting

### Database Connection Issues

**Error**: `Invalid connection string. Unable to connect to MySQL server.`

**Possible causes**:
1. MySQL server not running
2. Wrong hostname/port in connection string
3. Wrong username/password
4. Wrong database name
5. MySQL requires root password for first run

**Solutions**:
```bash
# Check MySQL is running
mysql -u root -p  # If this fails, start MySQL

# Verify connection string format
# Should be: Server=HOST;Port=PORT;Database=DB_NAME;User=USER;Password=PASS;SslMode=None;

# Check credentials
mysql -u inventoryweb -p inventorywebdb  # Use password from config

# Verify database exists
mysql -u root -p -e "SHOW DATABASES LIKE 'inventorywebdb';"

# Re-create if needed
mysql -u root -p < database-setup.sql
```

### Application Won't Start

**Error**: `InvalidOperationException: Database connection is not configured.`

**Cause**: No valid connection string found in configuration sources

**Solution**:
1. Check appsettings.json has `ConnectionStrings:DefaultConnection`
2. OR set environment variables: `DB_HOST`, `DB_USER`, `DB_PASSWORD`, `DB_NAME`
3. Verify values are not empty strings

**Error**: `System.NotSupportedException: Specified methods aren't supported for querying`

**Cause**: Trying to use EF LINQ on non-DbSet query or raw SQL issue

**Solution**:
```csharp
// Wrong:
var data = _context.Database.SqlQueryRaw("SELECT ...").Where(x => ...);

// Right:
var data = await _context.Database
    .SqlQueryRaw("SELECT ...")
    .ToListAsync();
// Then filter in memory if needed
```

### Docker Issues

**Error**: `Connection refused: inventoryweb-mysql:3306`

**Cause**: MySQL container not healthy yet or network issue

**Solution**:
```bash
# Check if MySQL container is running
docker-compose ps

# View MySQL logs
docker-compose logs inventoryweb-mysql

# Wait for health check to pass
docker-compose logs inventoryweb-mysql | grep "healthy"

# Manually test connection
docker exec inventoryweb-app ping inventoryweb-mysql
```

**Error**: `Standard_init_linux.go:228: exec user process caused: no such file or directory`

**Cause**: Binary not found in Docker image or wrong entrypoint

**Solution**:
```bash
# Verify Dockerfile publishes to correct location
# Check ENTRYPOINT references correct DLL name (must match .csproj name)
# For project "inventoryweb.csproj", DLL should be "inventoryweb.dll"
```

### Authentication Issues

**Error**: `Admin password not working or session expires immediately`

**Cause**: Password not set in runtime/authsettings.json or version mismatch

**Solution**:
```bash
# Check runtime config
cat runtime/authsettings.json

# Should contain:
# { "Auth": { "SystemPassword": "your-password", "PasswordVersion": "1" } }

# If missing, create it:
mkdir -p runtime
echo '{"Auth":{"SystemPassword":"admin","PasswordVersion":"1"}}' > runtime/authsettings.json
```

**Error**: `Student password reset email not received`

**Cause**: SMTP configuration incorrect

**Solution**:
```bash
# Verify SMTP settings in appsettings.json or environment variables
# For Gmail:
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_SSL=true
SMTP_USERNAME=your-email@gmail.com
SMTP_PASSWORD=app-specific-password  # NOT your Gmail password

# If using Gmail:
# 1. Enable 2-factor authentication on Gmail account
# 2. Generate app-specific password at myaccount.google.com/apppasswords
# 3. Use that password in config
```

### Data Inconsistency

**Problem**: `borrowlist.quantity doesn't match available equipment count`

**Cause**: Sync didn't run after status change or manual SQL update

**Solution**:
```csharp
// Manually trigger sync (call from controller action if needed):
await SyncBorrowList(connection);
```

Or manually:
```sql
-- For each type, update borrowlist
UPDATE borrowlist bl
SET quantity = (SELECT COUNT(*) FROM monitor WHERE status_id = 2)
WHERE name = 'monitor';
```

**Problem**: `Unit has deleted item reference`

**Cause**: Item deleted but unit's {type}_id column not cleared

**Solution**:
```sql
-- Find orphan references
SELECT u.id, u.tag, u.monitor_id, m.id as monitor_exists
FROM units u
LEFT JOIN monitor m ON u.monitor_id = m.id
WHERE u.monitor_id IS NOT NULL AND m.id IS NULL;

-- Fix by clearing slot
UPDATE units SET monitor_id = NULL WHERE monitor_id NOT IN (SELECT id FROM monitor);
```

---

## Known Limitations / Technical Debt

### Confirmed Limitations

1. **Single Admin Account**
   - Only one admin password for entire system
   - No per-admin audit trail or role differentiation
   - All admin actions appear anonymous in activity log
   - **Workaround**: If multi-admin needed, would require refactoring auth system

2. **Tab-Based Logout**
   - Admin session tracking via browser tabs unreliable
   - Doesn't survive browser crashes or forced closes
   - `visibilitychange` event may not fire in all scenarios
   - **Recommendation**: Implement server-side session timeout check on each request

3. **Dynamic Type Validation**
   - Type names validated by regex only: `^[a-zA-Z0-9_]+$`
   - No length limit checks (MySQL max 64 chars for identifiers)
   - No validation that mapping tables exist
   - **Risk**: Can create broken types if mapping tables missing
   - **Recommendation**: Add pre-validation when creating types


### Technical Debt & Unfinished Areas

1. **Missing Input Validation**
   - Many endpoints don't validate input thoroughly
   - SQL injection guards via parameterization but not all paths covered
   - Client-side validation missing from UI
   - **Recommendation**: Add FluentValidation library for server-side validation

2. **API Response Inconsistency**
   - Some endpoints return `{ message: "..." }`
   - Others return `{ data: [...] }`
   - No standardized error format
   - **Recommendation**: Create response wrapper class

3. **No Authorization Enforcement**
   - Most API endpoints don't check authentication/authorization
   - Students could theoretically access admin endpoints
   - No role-based access control (RBAC)
   - **Recommendation**: Add authorization checks to all APIs

4. **Frontend Asset Pipeline**
   - No build process for CSS/JS
   - No minification or bundling
   - **Recommendation**: Add Webpack or Vite for asset pipeline

5. **Connection String Flexibility**
   - Supports environment variables but mixing appsettings + env vars can be confusing
   - **Recommendation**: Clear precedence documentation

6. **No Migration System**
   - Database created from SQL script, no EF Core migrations
   - Hard to version schema changes
   - **Recommendation**: Use EF Core migrations for schema management


### Possible Future Improvements

- [ ] Multi-admin support with roles (Admin, Manager, View-Only)
- [ ] Student self-service equipment return scanning
- [ ] Barcode/QR code generation for equipment tags
- [ ] Mobile app for student borrowing
- [ ] Advanced inventory analytics and forecasting
- [ ] Email notifications for overdue returns
- [ ] Integration with student information system (SIS)
- [ ] Equipment maintenance scheduling
- [ ] Equipment depreciation tracking
- [ ] Multi-location/branch support
- [ ] API rate limiting
- [ ] Webhook support for external integrations

---

## Quick Reference

### Important Directories

| Path | Purpose |
|------|---------|
| `Controllers/` | API endpoints and view controllers |
| `Models/` | Entity models and DTOs |
| `Views/` | Razor templates (admin dashboard, forms) |
| `Services/` | Business logic (email, background tasks) |
| `Data/` | EF Core DbContext |
| `wwwroot/` | Static assets (CSS, JS, images) |
| `runtime/` | Persistent auth configuration (created at runtime) |

### Important Configuration Files

| File | Purpose |
|------|---------|
| `appsettings.json` | Default configuration |
| `appsettings.Development.json` | Development overrides |
| `Program.cs` | ASP.NET startup configuration, DI |
| `docker-compose.yml` | Container orchestration |
| `Dockerfile` | Application container build |
| `inventoryweb.csproj` | Project file, dependencies |
| `.env` | Docker environment variables (not in repo) |

### Important Commands

```bash
# Development
dotnet restore                    # Restore NuGet packages
dotnet build                      # Build solution
dotnet run                        # Run development server

# Database
mysql -u root -p < database-setup.sql    # Initialize database
mysqldump -u user -p db > backup.sql     # Backup database

# Docker
docker-compose up -d              # Start services
docker-compose down               # Stop services
docker-compose logs -f app        # View logs

# Deployment
./deploy.sh                       # Deploy to production
./rollback.sh                     # Rollback to previous version
./backup-db.sh                    # Backup database
```

### Important API Endpoints

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/api/auth/signup` | POST | Student registration |
| `/api/auth/login` | POST | Student login |
| `/api/password/send-otp` | POST | Send password reset OTP |
| `/api/inventory/list` | GET | Get all equipment |
| `/api/unit/list` | GET | Get all units (PC-Sets) |
| `/api/unit/register` | POST | Create new unit |
| `/api/borrow/list` | GET | Get available equipment for borrowing |
| `/api/record/list` | GET | Get borrow requests/history |
| `/api/borrowaction/{id}/accept-request` | POST | Accept borrow request |
| `/Login` | GET/POST | Admin login |
| `/Home/Dashboard` | GET | Admin dashboard |
| `/api/import/upload` | POST | Bulk CSV import |

### Important Database Tables

| Table | Purpose |
|-------|---------|
| `type_peri` | Equipment category definitions |
| `status` | Equipment condition states |
| `bstatus` | Borrow request states |
| `studentinfo` | Student profiles |
| `accounts` | Student login credentials |
| `units` | PC-Set definitions |
| `{type}` | Equipment items (monitor, keyboard, etc.) |
| `u{type}` | Unit-to-item mapping |
| `borrow` | Borrow requests |
| `borrowlist` | Available equipment inventory |
| `record`, `recorditem` | Audit trail |
| `activity_log` | System activity |

### Environment Variables Summary

```bash
# Database
DB_HOST=localhost               # MySQL hostname
DB_PORT=3306                    # MySQL port
DB_NAME=inventorywebdb          # Database name
DB_USER=inventoryweb            # DB username
DB_PASSWORD=password123         # DB password

# Admin
SYSTEM_PASSWORD=admin123        # Admin login password
PASSWORD_VERSION=1              # For session invalidation

# Email
SMTP_HOST=smtp.gmail.com        # SMTP server
SMTP_PORT=587                   # SMTP port
SMTP_USERNAME=email@gmail.com   # SMTP username
SMTP_PASSWORD=app-password      # SMTP password

# Application
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8084
RUNTIME_CONFIG_DIR=/app/runtime
```

---

## Summary

S.M.A.R.T. is a comprehensive inventory management system for institutional equipment. It provides administrators with powerful tools to manage complex equipment hierarchies (units/PC-Sets containing multiple components) and handle borrowing requests, while students have a simple interface for requesting and returning equipment.

The architecture is straightforward (MVC with APIs) but includes sophisticated features like:
- Dynamic equipment type management without code changes
- Real-time availability synchronization for borrowing
- Complete audit trails for compliance
- Automatic reservation expiration
- Multi-tab session management

For developers maintaining or extending this system, the key things to remember:
1. Always validate table/column names with regex before using in SQL
2. Use parameterized queries to prevent SQL injection
3. Call `LogActivity()` after any data modification
4. Update `borrowlist.quantity` after status changes
5. Ensure mapping tables exist before registering new equipment types
6. Test thoroughly with Docker Compose to replicate production environment

The codebase is well-organized with clear separation of concerns. Focus on [UnitController.cs](Controllers/UnitController.cs), [InventoryController.cs](Controllers/InventoryController.cs), and [BorrowActionController.cs](Controllers/BorrowActionController.cs) for understanding the core workflows.
