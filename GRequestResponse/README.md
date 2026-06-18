# ApiDefaults

Drop-in middleware package for ASP.NET Core 9 APIs. Gives you correlation IDs, structured request logging, and standardized error responses in three lines of code.

---

## What's included

| Feature | What it does |
|---|---|
| **Correlation IDs** | Reads or generates `X-Correlation-Id` per request. Propagates through logs and responses. Passes through from upstream services. |
| **Request Logging** | Logs every request with method, path, status code, and duration via Serilog. Scrubs sensitive fields from request bodies. |
| **Error Handling** | Catches unhandled exceptions and returns RFC 7807 `ProblemDetails` JSON. Maps common exceptions to appropriate status codes. |
| **Serilog Setup** | Pre-configured with console + rolling file sinks, log level overrides, and environment enrichment. |

---

## Setup

### 1. Program.cs

```csharp
using ApiDefaults.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Serilog — call before anything else
builder.Host.UseApiDefaultsLogging(appName: "MyApi", logFolder: "logs");

builder.Services.AddControllers();
builder.Services.AddApiDefaults(
    configureErrors: opts =>
    {
        opts.ExposeExceptionDetails = builder.Environment.IsDevelopment();
        opts.AddMapping<NotFoundException>(HttpStatusCode.NotFound, "Resource not found");
    },
    configureLogging: opts =>
    {
        opts.LogRequestBody = builder.Environment.IsDevelopment();
        opts.SkipPaths.Add("/swagger");
    }
);

var app = builder.Build();

app.UseApiDefaults(); // before MapControllers
app.MapControllers();
app.Run();
```

### 2. Inject the correlation ID anywhere

```csharp
public class MyService(ICorrelationIdAccessor correlation)
{
    public void DoWork()
    {
        var id = correlation.CorrelationId;
        // pass it to outbound HTTP clients, log it, store it, etc.
    }
}
```

### 3. Pass correlation ID to outbound HTTP calls

```csharp
// In a DelegatingHandler:
protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
{
    var id = _correlation.CorrelationId;
    if (id is not null)
        request.Headers.TryAddWithoutValidation("X-Correlation-Id", id);
    return base.SendAsync(request, ct);
}
```

---

## Error response shape

All unhandled exceptions return `application/problem+json`:

```json
{
  "status": 404,
  "title": "Resource not found",
  "detail": "No user with id 42 exists",   // only in Development
  "instance": "/api/users/42",
  "correlationId": "a3f1c9e2b84d4f0e"
}
```

---

## Default exception mappings

| Exception | Status |
|---|---|
| `ArgumentException` | 400 Bad Request |
| `ArgumentNullException` | 400 Bad Request |
| `InvalidOperationException` | 400 Bad Request |
| `KeyNotFoundException` | 404 Not Found |
| `UnauthorizedAccessException` | 401 Unauthorized |
| `NotSupportedException` | 405 Method Not Allowed |
| `TimeoutException` | 504 Gateway Timeout |
| `OperationCanceledException` | 503 Service Unavailable |
| Everything else | 500 Internal Server Error |

Add your own mappings with `opts.AddMapping<MyException>(HttpStatusCode.Conflict, "Already exists")`.

---

## Sensitive field scrubbing

When `LogRequestBody` is enabled, these fields are automatically redacted:

`password`, `confirmPassword`, `currentPassword`, `secret`, `token`, `accessToken`, `refreshToken`, `apiKey`, `creditCard`, `cardNumber`, `cvv`

Add more via `opts.SensitiveFields.Add("myField")`.

---

## Log output format

```
[14:32:01 INF] a3f1c9e2b84d4f0e         HTTP POST /api/users responded 201 in 43ms
[14:32:01 WRN] a3f1c9e2b84d4f0e         HTTP GET /api/users/999 responded 404 in 12ms
[14:32:01 ERR] a3f1c9e2b84d4f0e         Unhandled exception [a3f1c9e2b84d4f0e]: Object reference not set...
```
