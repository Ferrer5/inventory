# Database Schema Usage Guide

This document explains how each database table and its attributes are used in the S.M.A.R.T. inventory management system.

## Core System Tables

### `activity_log`
**Purpose**: Audit trail for all system actions (CREATE, UPDATE, DELETE operations)

**Key Attributes**:
- `id` - Primary key
- `description` - Human-readable description of the action (e.g., "Added keyboard K-001")
- `action` - Action type (INSERT, UPDATE, DELETE)
- `time` - Timestamp of the action

**Usage in Code**:
- `DashboardController.GetActivityLog()` - Displays recent activity on dashboard (last 50 entries)
- `BorrowActionController.LogActivity()` - Logs borrowing actions
- `InventoryController.LogActivity()` - Logs inventory changes
- `ActionController.LogActivity()` - Logs equipment assignment/removal
- `ItemController.LogActivity()` - Logs item additions
- `EditDeleteController.LogActivity()` - Logs item edits/deletions
- `YandController.LogActivity()` - Logs year/section changes
- `AiController` - Exposes activity log via API endpoint

**Important**: Every data modification should call `LogActivity()` for compliance tracking

---

### `status`
**Purpose**: Equipment status codes (Available, Borrowed, Defective, etc.)

**Key Attributes**:
- `id` - Primary key (1=Active, 2=Inactive, 3=Defective typically)
- `status` - Status name (e.g., "active", "inactive", "defective")

**Usage in Code**:
- All equipment tables (`sysunit`, `monitor`, `keyboard`, etc.) reference this via `status_id`
- `UnitController.GetMappedItems()` - Resolves status names for unit components
- `UnitController.SetItemStatusRaw()` - Updates item status directly
- `UnitController.DeleteUnit()` - Sets items to inactive (status_id=2) when unit deleted
- `DashboardController.GetStats()` - Counts items by status for dashboard stats
- `UnitSearchController.Search()` - Filters for inactive items (status_id=2) for unit assignment

**Status Values**:
- `status_id = 1` - Active/Borrowed
- `status_id = 2` - Inactive/Available (default for new items)
- `status_id = 3` - Defective (preserved during unit deletion)

---

### `bstatus`
**Purpose**: Borrow request status codes (Pending, Approved, Borrowed, Returned, etc.)

**Key Attributes**:
- `id` - Primary key
- `sts` - Status name (e.g., "request", "tobeclaimed", "borrowed", "returned", "defect")

**Usage in Code**:
- `borrow.borrowstatus` references this table
- `RecordController` - Filters records by status for different tabs (request, tobeclaimed, borrowed, defect)
- `DashboardController.GetPendingRequests()` - Shows pending requests (borrowstatus=3)
- `DashboardController.GetPendingReturns()` - Shows pending returns (borrowstatus=4)
- `BorrowController` - Updates borrow status through workflow

**Common Status Values**:
- `borrowstatus = 3` - Pending request
- `borrowstatus = 4` - To be claimed
- `borrowstatus = 5` - Borrowed
- `borrowstatus = 6` - Returned
- `borrowstatus = 7` - Defective

---

### `from`
**Purpose**: Source tracking (where equipment came from - donations, purchases, etc.)

**Key Attributes**:
- `id` - Primary key
- `source` - Source name (e.g., "Donation", "Purchase", "Transfer")

**Usage in Code**:
- All equipment tables reference this via `from` column
- `UnitSearchController.Search()` - Provides lookup for static "from" column
- `RecordController` - Displays source information in borrowing records
- `InventoryController.GetList()` - Resolves source names for inventory display

---

### `building`
**Purpose**: Building names for location tracking

**Key Attributes**:
- `id` - Primary key
- `name` - Building name
- `building_name` - Generated column alias for compatibility

**Usage in Code**:
- `room.buildingid` references this table
- `UnitController.GetUnits()` - Resolves building names for unit locations
- `InventoryController.GetList()` - Resolves building names for inventory items
- `DashboardController.GetFullInventory()` - Joins building information

---

### `room`
**Purpose**: Room names within buildings

**Key Attributes**:
- `id` - Primary key
- `name` - Room name
- `buildingid` - Foreign key to `building.id`

**Usage in Code**:
- `loc.roomid` references this table
- `UnitController.GetUnits()` - Resolves room names via `loc → room` join
- `InventoryController.GetList()` - Resolves room names for inventory items

---

### `loc`
**Purpose**: Location references (links building + room)

**Key Attributes**:
- `id` - Primary key
- `roomid` - Foreign key to `room.id`
- `buildingid` - Foreign key to `building.id`

**Usage in Code**:
- `units.locid` references this table
- All equipment tables (`sysunit`, `monitor`, etc.) reference this via `locid`
- `UnitController.GetUnits()` - Joins to resolve building/room names
- `UnitController.DeleteUnit()` - Cleans up orphaned loc rows
- `InventoryController.GetList()` - Resolves location for inventory items

**Important**: When deleting a unit, the system dynamically finds all tables referencing `loc(id)` and nulls their `locid` before deleting the loc row to prevent orphaned references.

---

### `type_peri`
**Purpose**: Equipment type definitions (dynamic category system)

**Key Attributes**:
- `id` - Primary key
- `type` - Table name for this equipment type (e.g., "monitor", "keyboard")
- `display_name` - Human-readable name for UI
- `iscoretype` - Whether this type is a core component of PC-sets (1=yes, 0=no)

**Usage in Code**:
- `UnitController.GetCategoriesAsync()` - Loads all equipment categories
- `UnitController.ToggleCategory()` - Toggles iscoretype to add/remove unit slots
- `InventoryController.GetList()` - Dynamically builds UNION ALL queries per type
- `DashboardController.GetStats()` - Dynamically queries all type tables
- `AiController.GetTypes()` - Exposes equipment categories via API
- `UnitSearchController.Search()` - Resolves table names from type_peri

**Architecture Note**: This is the core of the dynamic equipment system. Adding a new equipment type requires:
1. Adding a row to `type_peri`
2. Creating the equipment table (e.g., `projector`)
3. Creating the mapping table (e.g., `uprojector`)
4. Adding the slot column to `units` (e.g., `projector_id`)

---

## Equipment Management Tables

### Equipment Item Tables
**Tables**: `sysunit`, `monitor`, `keyboard`, `mouse`, `avrs`, `lan`, `hdmi`, `powercord`, `powercordcpu`

**Common Schema**:
- `id` - Primary key
- `tag` - Asset tag (e.g., "K-001", "M-042")
- `serial_number` - Manufacturer serial number
- `status_id` - Foreign key to `status.id`
- `locid` - Foreign key to `loc.id`
- `from` - Foreign key to `from.id`

**Usage in Code**:
- `InventoryController.GetList()` - UNION ALL query to list all equipment across types
- `UnitController.GetMappedItems()` - Gets items assigned to unit slots
- `UnitController.SetItemStatusRaw()` - Updates item status directly
- `UnitSearchController.Search()` - Searches for available items by tag
- `BorrowActionController.GetAvailableItems()` - Gets available items for borrowing
- `DashboardController.GetFullInventory()` - Displays all equipment with locations
- `AiController.GetInventory()` - Exposes inventory via API

**Status Management**:
- Items assigned to units: status_id = 1 (Active)
- Items available for assignment/borrowing: status_id = 2 (Inactive)
- Defective items: status_id = 3 (Defective)

---

### `units`
**Purpose**: PC-sets/Units (composite equipment containing multiple components)

**Key Attributes**:
- `id` - Primary key
- `tag` - Unit tag (auto-generated as 3-digit ID, e.g., "001", "042")
- `status_id` - Foreign key to `status.id` (unit availability status)
- `locid` - Foreign key to `loc.id` (unit location)
- `from` - Foreign key to `from.id` (unit source)
- `sysunit_id` - Foreign key to `usysunit.record_id` (CPU slot)
- `monitor_id` - Foreign key to `umonitor.record_id` (Monitor slot)
- `keyboard_id` - Foreign key to `ukeyboard.record_id` (Keyboard slot)
- `mouse_id` - Foreign key to `umouse.record_id` (Mouse slot)
- `avrs_id` - Foreign key to `uavrs.record_id` (AVR slot)
- `lan_id` - Foreign key to `ulan.record_id` (LAN cable slot)
- `hdmi_id` - Foreign key to `uhdmi.record_id` (HDMI cable slot)
- `powercord_id` - Foreign key to `upowercord.record_id` (Power cord slot)
- `powercordcpu_id` - Foreign key to `upowercordcpu.record_id` (CPU power cord slot)

**Usage in Code**:
- `UnitController.GetUnits()` - Lists all units with their components
- `UnitController.CreateUnit()` - Creates new unit with auto-generated tag
- `UnitController.DeleteUnit()` - Deletes unit and returns components to inactive
- `UnitController.UpdateUnit()` - Updates unit status, tag, or location
- `UnitController.AddItemToUnit()` - Assigns item to unit slot
- `UnitController.RemoveItemFromUnit()` - Removes item from unit slot
- `UnitController.ReplaceItemInUnit()` - Swaps item in unit slot
- `UnitController.ToggleCategory()` - Dynamically adds/removes slot columns

**Slot Columns Convention**:
- Slot columns follow pattern: `{type}_id` (e.g., `monitor_id`, `keyboard_id`)
- Each slot column has a UNIQUE constraint (one item per slot)
- Slot columns are dynamically added/removed via `ToggleCategory` endpoint
- Only core types (iscoretype=1) have slot columns on units

**Important**: Unit deletion preserves defective items (status_id=3) but sets all other items to inactive (status_id=2).

---

### Mapping Tables (u{type})
**Tables**: `usysunit`, `umonitor`, `ukeyboard`, `umouse`, `uavrs`, `ulan`, `uhdmi`, `upowercord`, `upowercordcpu`

**Purpose**: Map equipment items to unit slots (many-to-many relationship with constraints)

**Common Schema**:
- `id` - Primary key
- `record_id` - Foreign key to `units.{type}_id` (the slot reference)
- `item_id` - Foreign key to `{type}.id` (the actual equipment item)

**Constraints**:
- UNIQUE on `(record_id, item_id)` - One item per slot
- UNIQUE on `item_id` - Item can only be in one unit at a time
- FK `item_id → {type}(id)` ON DELETE CASCADE
- FK `record_id → units({type}_id)` ON DELETE CASCADE

**Usage in Code**:
- `UnitController.GetMappedItems()` - Retrieves items assigned to a unit slot
- `UnitController.AddItemToUnit()` - Inserts mapping record
- `UnitController.RemoveItemFromUnit()` - Deletes mapping record
- `UnitController.ReplaceItemInUnit()` - Updates mapping record
- `UnitController.DeleteUnit()` - Deletes all mapping records for unit
- `UnitController.ToggleCategory()` - Creates/drops mapping tables dynamically

**Architecture Note**: Mapping tables are NOT registered in `AppDbContext`. They must be queried with raw SQL using the convention `u{type}`.

---

## Borrowing System Tables

### `studentinfo`
**Purpose**: Student information for borrowing system

**Key Attributes**:
- `studentid` - Primary key (student ID number)
- `studentfname` - First name
- `studentlname` - Last name
- `studentmname` - Middle name
- `mobilenum` - Mobile number
- `email` - Email address (used for password reset OTP)
- `yearandsection` - Foreign key to `yands.id`

**Usage in Code**:
- `RecordController` - Joins to display student names in borrowing records
- `BorrowController` - Validates student ID and retrieves student name
- `AuthController.Register()` - Creates new student accounts
- `AuthController.Login()` - Authenticates student login
- `PasswordControllers.SendOtp()` - Sends OTP to student email
- `DashboardController.GetPendingRequests()` - Shows pending requests with student info
- `AiController.GetBorrow()` - Exposes borrowing data with student info

**Authentication**: Students authenticate via `AuthController` using student ID and password. Password is stored in `studentinfo.password`.

---

### `yands`
**Purpose**: Year and section data (e.g., "1st Year - BSIT", "2nd Year - BSCS")

**Key Attributes**:
- `id` - Primary key
- `yearandsection` - Section name

**Usage in Code**:
- `studentinfo.yearandsection` references this table
- `YandController` - CRUD operations for year/section management
- `YandController.GetYands()` - Lists all sections with student counts
- `AuthController.Register()` - Allows students to select section during registration
- `RecordController` - Displays year/section in borrowing records

---

### `borrowlist`
**Purpose**: Borrowable catalog (what items can be borrowed and available quantities)

**Key Attributes**:
- `id` - Primary key
- `name` - Equipment type name (matches `type_peri.type`)
- `display_name` - Human-readable name for UI
- `quantity` - Available quantity (synced by counting inactive items)

**Usage in Code**:
- `borrow.item_id` references this table
- `BorrowController.Create()` - Creates borrow requests from borrowlist
- `BorrowActionController.GetAvailableItems()` - Gets available items for a borrow request
- `RecordController` - Displays item names in borrowing records
- `DashboardController.GetPendingRequests()` - Shows pending requests with item info
- `AiController.GetBorrowlist()` - Exposes borrowable catalog via API

**Quantity Sync**: The `quantity` field is automatically synchronized by counting items with `status_id = 2` (inactive/available) in the corresponding equipment table. This happens after add/edit/delete/status-change operations.

---

### `borrow`
**Purpose**: Borrow request records

**Key Attributes**:
- `id` - Primary key
- `studentid` - Foreign key to `studentinfo.studentid`
- `item_id` - Foreign key to `borrowlist.id`
- `quantity` - Number of items requested
- `borrowstatus` - Foreign key to `bstatus.id` (request status)
- `datecreated` - Timestamp when request was created
- `duedate` - Due date for return
- `record_id` - Foreign key to `record.id` (assigned record when approved)

**Usage in Code**:
- `BorrowController` - Creates and manages borrow requests
- `BorrowActionController.AcceptRequest()` - Approves request and creates record
- `BorrowActionController.ReturnItem()` - Processes item returns
- `RecordController` - Joins to display borrowing history
- `DashboardController.GetPendingRequests()` - Shows pending requests (borrowstatus=3)
- `DashboardController.GetPendingReturns()` - Shows pending returns (borrowstatus=4)
- `AiController.GetBorrow()` - Exposes borrowing data via API

**Workflow**:
1. Student creates request (borrowstatus=3/Pending)
2. Admin accepts request → creates `record` entry (borrowstatus=4/To Be Claimed)
3. Student claims items (borrowstatus=5/Borrowed)
4. Student returns items (borrowstatus=6/Returned)
5. If defective during return (borrowstatus=7/Defective)

---

### `record`
**Purpose**: Borrow transaction records (actual equipment assignments)

**Key Attributes**:
- `id` - Primary key
- `borrowid` - Foreign key to `borrow.id`
- `dateissued` - When items were issued to student
- `datereturned` - When items were returned
- `remarks` - Notes about the transaction

**Usage in Code**:
- `borrow.record_id` references this table
- `BorrowActionController.AcceptRequest()` - Creates record when request approved
- `BorrowActionController.ReturnItem()` - Updates datereturned when items returned
- `RecordController` - Lists all borrowing records with assigned item tags
- `RecordController.GetTagsForBorrowIds()` - Resolves equipment tags for records
- `AiController.GetRecords()` - Exposes records via API

**Important**: The `record` table tracks the actual physical assignment of equipment. The `borrow` table tracks the request workflow, while `record` tracks the transaction.

---

### `record_items`
**Purpose**: Maps specific equipment items to borrowing records

**Key Attributes**:
- `id` - Primary key
- `record_id` - Foreign key to `record.id`
- `table_name` - Equipment table name (e.g., "keyboard", "monitor")
- `item_id` - Foreign key to the equipment table

**Usage in Code**:
- `RecordController.GetTagsForBorrowIds()` - Resolves equipment tags for records
- `BorrowActionController.AcceptRequest()` - Creates record_items when assigning items
- `BorrowActionController.ReturnItem()` - Updates item status when returned

**Purpose**: This table enables tracking which specific equipment items (by tag) were assigned to each borrowing transaction.

---

## Other Tables

### `accounts`
**Purpose**: Admin user accounts (if multiple admins needed)

**Usage**: Currently not heavily used in the codebase - system primarily uses single admin password from `runtime/authsettings.json`.

---

### `notifications`
**Purpose**: System notifications

**Usage**: Table exists but usage in current codebase is minimal.

---

### `defective_info`
**Purpose**: Tracks defective equipment details

**Usage**: `RecordController` has a "defect" tab that shows records with defective items.

---

### `report`
**Purpose**: Reporting data

**Usage**: Table exists for reporting functionality.

---

### `template_new_assets`
**Purpose**: Templates for new asset entries

**Usage**: Table exists for asset template functionality.

---

## Important System Behaviors

### Borrow Quantity Sync
After any inventory mutation (add/edit/delete/status-change), the system automatically recalculates `borrowlist.quantity` by counting items with `status_id = 2` (available) in the corresponding equipment table. This ensures the borrowable catalog reflects actual availability.

### Unit Slot Management
- Unit slots are dynamically managed via `type_peri.iscoretype`
- When `iscoretype` toggled ON: adds column to `units`, creates `u{type}` table, adds FKs
- When `iscoretype` toggled OFF: drops FKs, drops column, drops `u{type}` table
- This enables adding new equipment types without code changes

### Activity Logging
All data modifications must call `LogActivity()` to maintain the audit trail in `activity_log`. This is critical for compliance and tracking.

### Status Transitions
- Equipment assignment to unit: status_id 2 → 1
- Equipment removal from unit: status_id 1 → 2
- Defective items: status_id 3 (preserved during unit deletion)
- Borrow workflow: request(3) → tobeclaimed(4) → borrowed(5) → returned(6) → defect(7)

### Location Cleanup
When deleting a unit, the system dynamically queries `information_schema` to find all tables with FKs referencing `loc(id)` and nulls their `locid` before deleting the loc row. This prevents orphaned location references.

### Raw SQL for Mapping Tables
Mapping tables (`u{type}`) are intentionally NOT registered in `AppDbContext`. They must be queried with raw SQL using the `MappingTable()` helper function. This is by design to support the dynamic equipment type system.
