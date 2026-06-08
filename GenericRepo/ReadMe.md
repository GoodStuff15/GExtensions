## Generic Repository for ASP.NET Core

A generic repository and unit of work implementation for EF Core with optional soft delete, audit fields, and pagination support.

---

### Registration

Add the following to your `Program.cs`. Replace `UseSqlServer` with your database provider of choice and `ApplicationDbContext` with your own `DbContext`.

```csharp
builder.Services.AddGenericRepository<ApplicationDbContext>(
    dbOptions: options => options.UseSqlServer(connectionString),
    options: opt =>
    {
        opt.UseSoftDelete  = true;
        opt.UseAuditFields = true;
    });
```

---

### Options

| Option | Default | Description |
|---|---|---|
| `UseSoftDelete` | `false` | Intercepts deletes and marks entities as deleted instead of removing them |
| `UseAuditFields` | `false` | Automatically sets `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy` on save |
| `DefaultPageSize` | `20` | Default number of items per page in `ListAsync` |
| `MaxPageSize` | `100` | Maximum allowed page size — requests above this are capped |
| `UseSplitQuery` | `true` | Uses `AsSplitQuery()` by default to avoid cartesian explosion on complex includes |
| `NoTrackingByDefault` | `true` | Uses `AsNoTracking()` on read operations for better performance |

---

### Soft Delete

When `UseSoftDelete` is enabled, calling `Delete` or `DeleteRange` on an entity that implements `ISoftDeletable` will set `IsDeleted = true` and `DeletedAt` instead of removing the row.

```csharp
public class Player : ISoftDeletable
{
    public int       Id        { get; set; }
    public string    Name      { get; set; }
    public bool      IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
```

Soft deleted entities are automatically excluded from all queries via a global query filter. To include them, use `IgnoreQueryFilters()`:

```csharp
var allPlayers = await _unitOfWork.GetRepository<Player>()
    .GetLambdaAsync(include: q => q.IgnoreQueryFilters());
```

---

### Audit Fields

When `UseAuditFields` is enabled, entities implementing `IAuditable` are automatically stamped on save.

```csharp
public class Competition : IAuditable
{
    public int       Id        { get; set; }
    public string    Name      { get; set; }
    public DateTime  CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string?   CreatedBy { get; set; }
    public string?   UpdatedBy { get; set; }
}
```

The current user is resolved automatically from the HTTP context. See [Current User Service](#current-user-service).

---

### Paged Result

`ListAsync` returns a `PagedResult<T>` containing the items and pagination metadata.

```csharp
var page = await _unitOfWork.GetRepository<Competition>().ListAsync<CompetitionDto>(
    selector: c => new CompetitionDto { Id = c.Id, Name = c.Name },
    page: 1,
    pageSize: 10,
    filter: c => c.IsActive,
    orderBy: q => q.OrderByDescending(c => c.CreatedAt));
```

**`PagedResult<T>` properties:**

| Property | Description |
|---|---|
| `Items` | The items for the current page |
| `TotalCount` | Total number of items across all pages |
| `Page` | Current page number |
| `PageSize` | Number of items per page |
| `TotalPages` | Total number of pages |
| `HasNext` | Whether there is a next page |
| `HasPrevious` | Whether there is a previous page |

---

### Current User Service

`ICurrentUserService` is registered automatically and resolves the current user from the HTTP context. It can be injected anywhere in your application.

```csharp
public class CompetitionService
{
    private readonly ICurrentUserService _currentUser;

    public CompetitionService(ICurrentUserService currentUser)
        => _currentUser = currentUser;

    public async Task CreateAsync(CreateCompetitionRequest request)
    {
        var userId = _currentUser.UserId;
    }
}
```

| Property | Description |
|---|---|
| `UserId` | The current user's ID from the `NameIdentifier` claim |