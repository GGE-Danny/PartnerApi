# Claude Code Prompt — Merchant Portal Backend API

## Project Context

I have a .NET 8 REST API template at the current working directory. It uses:
- **EF Core 8** with SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`)
- **Generic Repository Pattern** (sync `BaseRepositorySync<T>` used by `BaseController<T,R>`, plus async `BaseRepository<T>`)
- **Serilog** for logging
- **Swagger** for API docs
- Namespace: `Todo.API` (rename to `MerchantPortal.API` across ALL files)

I need you to transform this into a **Merchant Transaction Portal API** that reads from an **existing** SQL Server database `[MYGAMPAYPORTAL].[dbo].[ApiCalls]`.

**No auth for now** — we'll add JWT later.

---

## Database Schema (EXISTING — do NOT create migrations)

The table already exists with data. Map to it exactly:

```sql
[MYGAMPAYPORTAL].[dbo].[ApiCalls]
- Id              int (PK, identity)
- Channel         varchar(30)       -- e.g. 'GTSWITCH.API', NULL for GTWorld
- RequestParam    varchar(4000)     -- JSON string with transaction details
- IpAddress       varchar(50)
- Controller      varchar(50)
- EndPoint        varchar(4000)
- RequestDate     datetime
- ResponseCode    varchar(5)        -- '200', '400', etc.
- ResponseParam   nvarchar(MAX)     -- JSON response
- ReponseTime     datetime          -- NOTE: typo in column name, keep as-is "ReponseTime"
- RequestID       varchar(500)      -- NOT NULL
- APIService      varchar(100)
- Amount          decimal(18,2)
- UserAgent       varchar(1000)
- Userid          varchar(500)
- TraceId         nvarchar(MAX)
```

---

## What To Build

### 1. Rename Project
- Rename namespace from `Todo.API` to `MerchantPortal.API` across all files
- Rename `.csproj` and `.sln` accordingly
- Update `launchSettings.json` project name

### 2. Entity Model — `Entities/Models/ApiCall.cs`
- Delete `TodoItem.cs` and `BaseEntity.cs`
- Create `ApiCall.cs` mapped to `[dbo].[ApiCalls]` with `[Table("ApiCalls")]` attribute
- Map ALL 16 columns with correct types and column name attributes
- Keep `ReponseTime` (the typo) exactly as it is in the DB
- `Id` is `int` with `[Key]` and `[DatabaseGenerated(DatabaseGeneratedOption.Identity)]`
- Mark nullable columns appropriately

### 3. DbContext — `Persistence/ApplicationDbContext.cs`
- Replace `DbSet<TodoItem>` with `DbSet<ApiCall> ApiCalls`
- Remove the `SaveChangesAsync` override (we're read-only for now)
- Add `OnModelCreating` to configure the entity mapping if needed

### 4. DTOs — `DTOs/` folder (NEW)
Create these DTOs:

```csharp
// DTOs/TransactionDto.cs — main response DTO
public class TransactionDto
{
    public int Id { get; set; }
    public string? Channel { get; set; }
    public string? EndPoint { get; set; }
    public DateTime? RequestDate { get; set; }
    public string? ResponseCode { get; set; }
    public decimal? Amount { get; set; }
    public string? APIService { get; set; }
    public string? Userid { get; set; }
    public string? RequestID { get; set; }
    public string? TraceId { get; set; }
    // Parse from RequestParam JSON:
    public string? SourceAccountId { get; set; }
    public string? DestinationAccountId { get; set; }
    public string? Currency { get; set; }
    public string? Remarks { get; set; }
    public string? ChannelReference { get; set; }
    public string? ChannelId { get; set; }
    // Computed:
    public double? ResponseTimeMs { get; set; } // (ReponseTime - RequestDate).TotalMilliseconds
    public bool IsSuccess { get; set; } // ResponseCode == "200"
}

// DTOs/TransactionDetailDto.cs — full detail with raw JSON
public class TransactionDetailDto : TransactionDto
{
    public string? RequestParam { get; set; }
    public string? ResponseParam { get; set; }
    public string? IpAddress { get; set; }
    public string? Controller { get; set; }
    public DateTime? ReponseTime { get; set; }
    public string? UserAgent { get; set; }
}

// DTOs/TransactionFilterDto.cs — query parameters
public class TransactionFilterDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Channel { get; set; }         // filter by Channel or ChannelId in RequestParam
    public string? ResponseCode { get; set; }    // filter by "200", "400", etc.
    public string? APIService { get; set; }
    public string? EndPoint { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? SearchTerm { get; set; }      // search in RequestParam, RequestID, Userid
    public string? SortBy { get; set; } = "RequestDate";
    public bool SortDesc { get; set; } = true;
}

// DTOs/DashboardStatsDto.cs
public class DashboardStatsDto
{
    public int TotalTransactions { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public double SuccessRate { get; set; }
    public decimal TotalAmount { get; set; }
    public double AvgResponseTimeMs { get; set; }
    public List<ChannelBreakdown> ByChannel { get; set; }
    public List<HourlyVolume> HourlyVolume { get; set; }
}

public class ChannelBreakdown
{
    public string Channel { get; set; }
    public int Count { get; set; }
    public int SuccessCount { get; set; }
    public int FailCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class HourlyVolume
{
    public int Hour { get; set; }
    public int Count { get; set; }
}

// DTOs/PagedResult.cs — generic paged response
public class PagedResult<T>
{
    public List<T> Items { get; set; }
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
```

### 5. Repository — `Repositories/ApiCallRepository.cs`
- Delete `TodoRepository.cs`
- Create `ApiCallRepository` extending `BaseRepositorySync<ApiCall>`
- Add these methods:

```csharp
(List<TransactionDto> Items, int TotalCount) GetTransactions(TransactionFilterDto filter);
TransactionDetailDto? GetTransactionById(int id);
DashboardStatsDto GetDashboardStats(DateTime? dateFrom, DateTime? dateTo, string? channel);
List<string> GetDistinctChannels();
List<string> GetDistinctEndpoints();
List<string> GetDistinctAPIServices();
```

- For `GetTransactions`: build IQueryable with filters, use `System.Text.Json` to parse `RequestParam` JSON in-memory after materialization (not in SQL) for DTO mapping. Apply SQL-side filtering for Channel, ResponseCode, APIService, EndPoint, dates. Apply search term against RequestParam/RequestID/Userid in SQL using `.Contains()`.
- For sorting: support sorting by `RequestDate`, `ResponseCode`, `Amount`, `Channel`
- For `GetDashboardStats`: use efficient SQL aggregation where possible

### 6. Controller — `Controllers/TransactionController.cs`
- Delete `TodoController.cs`
- Do NOT extend BaseController (we need custom endpoints)
- Create standalone `[ApiController]` with `[Route("api/transactions")]`

Endpoints:

```
GET  /api/transactions              — paginated list with filters (TransactionFilterDto from query)
GET  /api/transactions/{id}         — single transaction detail
GET  /api/transactions/stats        — dashboard stats (optional: dateFrom, dateTo, channel)
GET  /api/transactions/channels     — distinct channel list for filter dropdowns
GET  /api/transactions/endpoints    — distinct endpoint list
GET  /api/transactions/services     — distinct API service list
GET  /api/transactions/export       — CSV export with same filters as list endpoint
```

For the CSV export endpoint:
- Return `File()` with content type `text/csv`
- Include headers: Id, Channel, EndPoint, RequestDate, ResponseCode, Amount, SourceAccountId, DestinationAccountId, Currency, Remarks, ChannelReference, ResponseTimeMs, IsSuccess
- Limit to 10,000 rows max

### 7. Program.cs Updates
- Replace `TodoRepository` registration with `ApiCallRepository`
- Update CORS to allow `http://localhost:3000` and `http://localhost:5173` (Vite default)
- Add `AllowAnyMethod()` and `AllowAnyHeader()` to CORS policy
- Update Swagger title to "MerchantPortal.API"
- Connection string should point to: `Server=YOUR_SERVER;Database=MYGAMPAYPORTAL;User=YOUR_USER;Password=YOUR_PASS;TrustServerCertificate=True;`

### 8. appsettings.json
- Update connection string placeholder for MYGAMPAYPORTAL database
- Keep Serilog config

---

## Important Constraints
- **READ-ONLY**: No POST/PUT/DELETE endpoints — this API only reads from ApiCalls
- **No migrations**: The table already exists. Add `Database.EnsureCreated()` is NOT needed. Do NOT call `EnsureCreated` or add any migration code
- **Keep `ReponseTime`**: The typo exists in the DB, the entity must match it exactly
- **Keep the generic base repos**: They're useful for future entities. Just don't use BaseController for TransactionController
- **Parse RequestParam JSON safely**: Use try-catch with `System.Text.Json.JsonDocument` — some rows may have malformed JSON
- **NULL handling**: Many columns are nullable. The `Channel` column is NULL for GTWorld transactions — treat NULL channel as "GTWORLD" in the DTO mapping
- **Performance**: Add `.AsNoTracking()` to all read queries since we never modify data

---

## File Structure After Changes

```
MerchantPortal.API/
├── Controllers/
│   ├── BaseController.cs          (keep as-is for future use)
│   └── TransactionController.cs   (NEW)
├── DTOs/
│   ├── TransactionDto.cs
│   ├── TransactionDetailDto.cs
│   ├── TransactionFilterDto.cs
│   ├── DashboardStatsDto.cs
│   └── PagedResult.cs
├── Entities/Models/
│   └── ApiCall.cs                 (NEW, replaces TodoItem.cs)
├── Persistence/
│   └── ApplicationDbContext.cs    (updated)
├── Repositories/
│   ├── Interfaces/
│   │   ├── IAsyncRepository.cs    (keep)
│   │   └── ISyncRepository.cs     (keep)
│   ├── BaseRepository.cs          (keep)
│   ├── BaseRepositorySync.cs      (keep)
│   └── ApiCallRepository.cs       (NEW, replaces TodoRepository.cs)
├── Services/
│   └── PdfService.cs              (keep for later)
├── Program.cs                     (updated)
├── appsettings.json               (updated)
└── MerchantPortal.API.csproj      (renamed + updated)
```

---

## After completing all changes:
1. Make sure it compiles: `dotnet build`
2. Fix any compilation errors
3. Summarize all endpoints with example request/response
