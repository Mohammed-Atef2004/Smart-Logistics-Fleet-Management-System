# SLFMS — Smart Logistics & Fleet Management System

![.NET](https://img.shields.io/badge/.NET-10.0-purple)
![C#](https://img.shields.io/badge/C%23-14-blue)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-red)
![Architecture](https://img.shields.io/badge/Architecture-DDD%20%7C%20CQRS%20%7C%20Vertical%20Slice-success)
![Tests](https://img.shields.io/badge/Tests-xUnit%20%7C%20NetArchTest-informational)

SLFMS is a large-scale backend system built with .NET 10 to explore and apply modern enterprise software architecture patterns in a realistic logistics domain.

The system models real-world logistics operations: fleet management, driver lifecycle, shift scheduling, shipment tracking with full route history, warehouse and inventory management, billing, payment processing, insurance claims, and a complete identity layer.

The primary goal is to demonstrate practical, production-quality implementation of:

- Domain-Driven Design (DDD) with rich Aggregate Roots
- Vertical Slice Architecture (features own their full stack)
- CQRS with MediatR
- Rich Domain Models (behavior-first, not anemic)
- Domain Events collected on save and dispatched via MediatR **only after a successful database commit**
- Business Rules as first-class objects
- Result Pattern for explicit failure modeling
- Soft Delete & Audit Logging as cross-cutting infrastructure concerns
- ASP.NET Core Identity with JWT, Refresh Tokens, and TOTP 2FA
- Architecture Tests with NetArchTest (5 enforced layer rules)
- Interceptor regression tests against a real database (SQLite in-memory)

---

## Domain Model

The system is organized around 10 Aggregate Roots, each owning its own consistency boundary.

| Aggregate Root | Responsibility | Key Value Objects / Entities |
|----------------|---------------|------------------------------|
| `Vehicle` | Fleet lifecycle, maintenance, fuel tracking | `VehiclePlateNumber`, `VehicleSpecification`, `FuelConsumption` |
| `Driver` | Driver lifecycle, license, rating, shift assignment | `DriverLicense`, `DriverRating`, `PhoneNumber` |
| `Shift` | Shift creation, start/complete/cancel lifecycle | `ShiftId` |
| `Shipment` | Full shipment lifecycle, route history, packages | `TrackingInfo`, `DeliveryAddress`, `Weight`, `Dimensions`, `RoutePoint` |
| `Warehouse` | Storage locations, item assignment, capacity | `Address`, `Capacity`, `StorageLocationId` |
| `InventoryItem` | Stock tracking, reorder thresholds, product info | `StockLevel`, `ProductInfo`, `Weight` |
| `User` | Identity, login/logout, account management | *(via ASP.NET Core Identity + custom domain)* |
| `Invoice` | Draft → Issued → Paid / Cancelled lifecycle, line items, totals | `InvoiceItem` |
| `Payment` | Processing, refunds, gateway failure tracking | `TransactionInfo`, `PaymentMethod` |
| `InsuranceClaim` | Submission, review, approval/rejection, payment | `ClaimAmount`, `ClaimDocument`, `ClaimNumber`, `ClaimItem` |

---

## Architecture

The project combines Domain-Driven Design, Vertical Slice Architecture, and CQRS — all grounded in Clean Architecture layering.

```
┌─────────────────────────────────────┐
│               API Layer             │
│  Controllers · Middleware · Auth    │
└──────────────────┬──────────────────┘
                   │
                   ▼
┌─────────────────────────────────────┐
│          Application Layer          │
│  Features (Vertical Slices)         │
│  Commands · Queries · Handlers      │
│  Validators · DTOs · Mappings       │
│  Pipeline Behaviors                 │
└──────────────────┬──────────────────┘
                   │
                   ▼
┌─────────────────────────────────────┐
│             Domain Layer            │
│  Aggregates · Entities              │
│  Value Objects · Domain Events      │
│  Business Rules · SharedKernel      │
└──────────────────┬──────────────────┘
                   │
                   ▼
┌─────────────────────────────────────┐
│         Infrastructure Layer        │
│  EF Core · SQL Server               │
│  SaveChanges Interceptors           │
│  Repositories · Identity            │
│  Email · Token Blacklist            │
└─────────────────────────────────────┘
```

---

## Key Architectural Decisions

### Vertical Slice Architecture

Each Aggregate Root owns its full Application layer slice:

```
Application/Features/
├── Vehicles/
│   ├── Commands/
│   ├── Queries/
│   ├── DTOs/
│   └── Mappings/
├── Drivers/
├── Shifts/
├── Shipments/
├── Warehouses/
├── Inventory/
├── Invoices/
├── Payments/
├── Claim/
└── Users/
```

This keeps business capabilities cohesive and avoids horizontal coupling between unrelated features.

---

### Rich Domain Model

Business behavior lives inside the Aggregate, not in service classes.

```csharp
// Driver
var result = Driver.Hire(name, license);
driver.Suspend(DriverSuspensionReason.Misconduct);
driver.Reactivate();
driver.AssignShift(shiftId);
driver.RecordTripRating(4.5);

// Shipment
var shipment = Shipment.Create(senderId, address, trackingNumber);
shipment.AddPackage(description, weight, dimensions);
shipment.AssignCarrier("FedEx");
shipment.Dispatch();
shipment.AddRoutePoint(location, description, arrivedAt, RoutePointType.OutForDelivery);
shipment.MarkDelivered(deliveredAt, receivedBy);

// Vehicle
vehicle.ScheduleMaintenance(date, description);
vehicle.RecordFuelConsumption(consumption);
vehicle.Retire();
```

State transitions are never done by directly assigning properties. Every state change goes through a domain method that enforces the relevant business rules.

---

### Business Rules as First-Class Objects

Business invariants are encapsulated in dedicated rule classes.

```csharp
public sealed class DriverMustNotBeSuspendedRule : IBusinessRule
{
    private readonly DriverStatus _status;

    public DriverMustNotBeSuspendedRule(DriverStatus status) => _status = status;

    public bool IsBroken() => _status == DriverStatus.Suspended;

    public Error Error => DriverErrors.AlreadySuspended;
}
```

Aggregates check rules before executing any operation:

```csharp
public Result Suspend(DriverSuspensionReason reason)
{
    CheckRule(new DriverMustNotBeSuspendedRule(Status));
    // ...
}
```

The system contains **29 business rules** across all aggregates. Aggregates propagate the rule result instead of discarding it, so a rejected transition never mutates state.

---

### Domain Events

Aggregates raise Domain Events on every meaningful state change. There are **77 Domain Events** across the system.

```csharp
// Examples
VehicleRegisteredEvent
VehicleRetiredEvent
MaintenanceScheduledEvent
FuelConsumptionRecordedEvent

DriverHiredEvent
DriverSuspendedEvent
DriverReactivatedEvent
DriverPerformanceDroppedEvent
DriverShiftAssignedEvent

ShipmentCreatedEvent
ShipmentDispatchedEvent
ShipmentDeliveredEvent
ShipmentDeliveryFailedEvent
ShipmentCancelledEvent
RoutePointAddedEvent
ShipmentOutForDeliveryEvent

InvoiceCreatedEvent
InvoicePaidEvent
PaymentProcessedEvent
PaymentRefundedEvent

ClaimSubmittedEvent
UserRegisteredDomainEvent
UserTwoFactorEnabledDomainEvent
// ... and more
```

Domain Events are collected by an EF Core `SaveChangesInterceptor` and published **only after the database commit succeeds** — a failed save never triggers handler side effects:

```csharp
public sealed class DomainEventInterceptor : SaveChangesInterceptor
{
    // SavingChanges / SavingChangesAsync:
    //   Collect pending events from tracked aggregates, clear them from the
    //   aggregates, and stash them per-context. No publishing here.
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(...) { /* collect + clear + stash */ }

    // SavedChanges / SavedChangesAsync — runs only after a successful commit:
    //   Pop the stashed events first (so nested saves made by event handlers
    //   get their own list), then publish via MediatR.
    public override async ValueTask<int> SavedChangesAsync(...) { /* pop stash + publish */ }

    // SaveChangesFailed / SaveChangesFailedAsync — the commit failed:
    //   Discard the stashed events so no side effects run for a failed transaction.
    public override Task SaveChangesFailedAsync(...) { /* discard */ }
}
```

Known limitation: if the application crashes between the commit and the dispatch, the events are lost. The **Outbox pattern** is the planned follow-up for guaranteed delivery.

---

### Result Pattern

Expected failures are modeled explicitly — no exceptions for business rule violations.

```csharp
// Result<T> for operations that return a value
Result<Driver> result = Driver.Hire(name, license);

if (result.IsFailure)
    return result.Error; // typed Error, not an exception

var driver = result.Value;

// Result for void operations
Result suspendResult = driver.Suspend(reason);
```

Handlers treat a `Result` as data, never as a suggestion:

- every domain check is propagated — `CheckRule(...)` results are returned instead of ignored
- writes return the aggregate result, so an invalid transition can never persist partial state
- external input (money, currency, documents, payment methods) goes through `TryCreate` / `Create` factories that return `Result`, turning bad requests into 400s rather than 500s
- the same `Error` codes drive the HTTP status through `ErrorStatusMapper` (404 not found, 409 state conflict, 502 upstream payment failure, …)

---

### Read/Write Separation

Repositories expose two explicit paths:

- `EntityQuery` / `Query` is `AsNoTracking()` and is used by read-side projections
- `GetByIdAsync` is a tracked lookup used by command handlers that mutate and save the aggregate

Handlers persist through `IUnitOfWork.CompleteAsync(cancellationToken)`; there are no blocking `.Result` calls. Reads therefore never attach entities, and writes can never be lost because they were loaded through a no-tracking query.

---

### AI Integration

Six analytical capabilities are AI-assisted: maintenance forecasting, fuel
anomaly detection, claim risk scoring, claim document extraction, inventory
demand forecasting, and shipment ETA prediction. A fleet assistant answers
natural-language questions over a read-only snapshot.

The deterministic result is always the source of truth:

- Each feature computes a deterministic baseline with a pure calculator
  (`MaintenanceRiskCalculator`, `FuelAnomalyDetector`, `ClaimRiskCalculator`,
  `DemandForecastCalculator`, `EtaEstimator`), so it is unit-testable and works
  without any provider.
- An optional model call enriches the baseline with a short narrative. Any
  provider, timeout or parsing failure degrades to the deterministic result
  (`aiUsed = false`) instead of failing the request.
- The model is reached through `IAiService`; `OpenAiService` is the registered
  implementation and calls the OpenAI chat-completions API over a typed
  `HttpClient`.
- Model output is treated as untrusted: prompts fence the data, JSON is parsed
  strictly, scores and quantities are clamped, and invalid output falls back.
- AI is disabled by default (`Ai:Enabled = false`), so the suite and local runs
  never depend on a live provider.

Two append-only history tables support the analytical features, because the
aggregates only store current snapshots: `VehicleFuelReadings` (per-reading
consumption and odometer delta) and `InventoryMovements` (every stock change).

---

### Exception Handling

Unexpected and infrastructure exceptions never reach the client raw. A single
`IExceptionHandler` (`API/Exceptions/GlobalExceptionHandler.cs`) is registered as
the outermost middleware with `app.UseExceptionHandler()` and writes
[RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) Problem Details with
`application/problem+json`:

```json
{
  "type": "https://slfms.example/errors/validation",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/Authentication/register",
  "errors": {
    "Password": ["Password must contain at least one special character (!?*.)."],
    "Email": ["Invalid email format."]
  },
  "traceId": "00-...-..."
}
```

Exception-to-status mapping lives in small `IExceptionMapping` classes, so a new
exception type only needs a new mapping plus one registration line:

| Exception | Status |
|---|---|
| `FluentValidation.ValidationException` | 400 (grouped `errors`) |
| `ArgumentException`, `FormatException`, `JsonException`, `BadHttpRequestException` | 400 / status from the exception |
| `KeyNotFoundException` | 404 |
| `UnauthorizedAccessException` | 403 |
| `DbUpdateConcurrencyException` | 409 |
| `TimeoutException` | 504 |
| Anything else | 500 (generic detail, no stack trace) |

Expected client errors are logged at `Information`/`Warning` without a stack
trace; unexpected errors are logged at `Error` with the full exception and the
`traceId`, which is also returned to the client for correlation. The Developer
Exception Page is intentionally not used, so Development and Production share
the same safe contract.

---

### Soft Delete & Audit Logging

Implemented as cross-cutting infrastructure concerns via EF Core interceptors. Aggregates implement the relevant interfaces:

```csharp
public class Vehicle : AggregateRoot<VehicleId>, IAudiatable, ISoftDeletable
{
    // Soft delete
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAtUtc { get; private set; }

    // Audit
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public string? UpdatedBy { get; private set; }
}
```

The `SoftDeleteInterceptor` handles deletion automatically — business logic never touches deletion flags directly.

Authentication and profile actions are recorded through `IAuditService` into the `AuditLogs` table. Audit writes are **best-effort**: the audited operation has already succeeded or failed by the time the row is written, so `AuditLog.Create` trims and caps every free-text field to the column limits, and a transient database error is logged as a warning instead of turning a successful login/registration into a 500.

---

### CQRS

Commands mutate state. Queries read state. Never mixed.

**Commands (examples)**

```
HireDriverCommand
SuspendDriverCommand
CreateShipmentCommand
DispatchShipmentCommand
AssignCarrierCommand
ScheduleMaintenanceCommand
SubmitClaimCommand
ProcessPaymentCommand
```

**Queries (examples)**

```
GetDriverByIdQuery
GetShipmentByIdQuery
GetVehicleByIdQuery
GetWarehouseByIdQuery
GetProfileQuery
GetClaimsByStatusQuery
```

---

### MediatR Pipeline Behaviors

Every request passes through a shared pipeline before reaching its handler.

```
Request
  ↓
LoggingBehavior      (structured request/response logging)
  ↓
ValidationBehavior   (FluentValidation — fails fast before handler)
  ↓
Handler
```

---

## Features

### Fleet Management
- Vehicle registration with uniqueness enforcement (plate number)
- Fuel consumption recording
- Maintenance scheduling with date and description validation
- Vehicle status tracking (Available → InMaintenance → Retired)
- Soft delete with audit trail

### Driver Management
- Driver onboarding with license validation
- Suspension and reactivation with reason tracking
- Performance-based rating (triggers `DriverPerformanceDroppedEvent` below 3.5)
- Shift assignment with overlap prevention
- Name and license update

### Shift Management
- Shift creation with duration validation
- Lifecycle: Planned → Active → Completed / Cancelled

### Shipment Management
- Shipment creation with priority levels (Economy, Standard, Express, Overnight)
- Package management (weight, dimensions, fragile/refrigeration flags, declared value)
- Carrier assignment
- Dispatch with pre-conditions (must have packages + carrier)
- Route point recording (Transit, CustomsClearance, SortingFacility, OutForDelivery)
- Status auto-update on route events (e.g. `OutForDelivery` route point → `ShipmentOutForDeliveryEvent`)
- Delivery confirmation (with receiver name)
- Delivery failure recording
- Cancellation with reason

### Warehouse Management
- Warehouse registration with address
- Storage location management with capacity
- Item assignment/unassignment to locations

### Inventory Management
- Inventory item creation with product info and stock level
- Stock additions and removals
- Reorder threshold management
- Item deactivation
- Out-of-stock and reorder-needed events

### Insurance Claims
- Claim submission against a shipment with validated optional supporting document
- Claim item line management with currency matching and overflow guards
- Lifecycle: Submitted → UnderReview → Approved / Rejected → PaymentProcessed → Closed
- Approved amount cannot exceed the claimed amount or change currency
- Rejection reasons and descriptions are trimmed and length-bounded
- Payment processing on approved claims

### AI-Enhanced Analytics
- Predictive maintenance — per-vehicle risk from overdue schedules and odometer readings
- Fuel anomaly detection — consumption spikes measured against each vehicle's own baseline
- Claim risk/fraud scoring — explainable score from amount, customer history, documents and itemisation
- Claim document extraction — structured fields from text or image documents, with strict validation and warnings
- Inventory demand forecasting — average outflow, reorder point and suggested order quantity
- Shipment ETA prediction — predicted delivery date, confidence score and delay risk
- Fleet assistant — natural-language answers over a read-only fleet snapshot

Every endpoint returns its deterministic result even when the AI provider is disabled; the model only adds a narrative, and `aiUsed` reports whether it was used.

### Financial Operations
- Invoice lifecycle: Draft → Issued → Paid / Cancelled, with Draft-only item edits
- Line totals (`price × quantity`) and an invoice total derived from them
- A payment is only accepted for an issued, unpaid invoice — never a draft or cancelled one
- Payment processing via a mock gateway (injectable for real gateways), with provider/card validation
- Failed gateway attempts are persisted with their reason so payment history stays complete
- Payment refunds, payment history, and invoice state updated through a domain event

### Audit Trail
- `AuditLogs` records every authentication and profile action (login, lockout, password/email change, 2FA, admin actions)
- Free-text fields are normalised and capped to the configured column sizes
- Audit persistence is best-effort and cannot break the audited auth operation

### Identity & Access Management
- User registration and login
- Email confirmation workflow
- Password reset workflow
- JWT access tokens + sliding Refresh Tokens
- Two-Factor Authentication (TOTP via Otp.NET)
- Token blacklisting for logout revocation
- Role-Based and Claims-Based Authorization
- Account lock/unlock, deactivation, reactivation

---

## AI Endpoints

All AI endpoints live under `api/ai` and share the deterministic-first contract.

| Method | Route | Purpose |
|--------|-------|---------|
| `GET` | `api/ai/maintenance-forecast?vehicleId=` | Maintenance risk forecast (all vehicles when omitted) |
| `GET` | `api/ai/fuel-anomalies?vehicleId=&lookbackDays=90` | Fuel consumption anomalies |
| `GET` | `api/ai/inventory/demand-forecast?inventoryItemId=&lookbackDays=90&horizonDays=30` | Demand forecast and reorder suggestion |
| `GET` | `api/ai/shipments/{id}/eta` | Delivery ETA, confidence and delay risk |
| `GET` | `api/ai/claims/{id}/risk` | Claim risk/fraud assessment |
| `POST` | `api/ai/claims/extract-document` | Extract claim fields from a text or image document |
| `POST` | `api/ai/assistant` | Ask a question about the current fleet snapshot |

The document-extraction endpoint accepts base64 content (`fileName`, `contentType`, `contentBase64`, optional `claimId`) and supports plain text, CSV, JSON, PNG, JPEG and WebP up to 5 MB.

---

## Security

### Authentication Stack
- ASP.NET Core Identity (persistence + password hashing)
- JWT access tokens
- Refresh tokens (sliding expiry)
- Two-Factor Authentication — TOTP via `Otp.NET`, compatible with standard authenticator apps

### Token Revocation
Logged-out tokens are tracked in an in-memory blacklist service until their natural expiry. The `BlacklistMiddleware` rejects blacklisted tokens on every request.

### Authorization
- Role-Based Authorization
- Claims-Based Authorization
- Admin management endpoints separated into a dedicated `AdminController`

---

## Tech Stack

| Category | Technology |
|----------|------------|
| Runtime | .NET 10 |
| Language | C# 14 |
| API | ASP.NET Core |
| ORM | Entity Framework Core 10 |
| Database | SQL Server |
| Architecture | DDD + CQRS + Vertical Slice |
| Mediator | MediatR 14 |
| Validation | FluentValidation |
| Mapping | AutoMapper |
| Authentication | JWT + ASP.NET Core Identity |
| Two-Factor Auth | Otp.NET (TOTP) |
| Email | MailKit |
| Testing | xUnit + FluentAssertions |
| Architecture Testing | NetArchTest |
| Containerization | Docker + Docker Compose |
| CI | GitHub Actions |

---

## Project Structure

The tree below shows the logical layers; on disk they live under `Backend/src/`
and `Backend/tests/`, while the Angular app is in `Front-End/`.

```
SLFMS/
├── API/
│   ├── Controllers/          # AdminController, AuthenticationController,
│   │                         # ShipmentController, VehicleController, ...
│   ├── Exceptions/           # GlobalExceptionHandler + IExceptionMapping
│   └── Middleware/           # BlacklistMiddleware
│
├── Application/
│   ├── Features/
│   │   ├── Vehicles/         # Commands, Queries, DTOs, Mappings
│   │   ├── Drivers/
│   │   ├── Shifts/
│   │   ├── Shipments/
│   │   ├── Warehouses/
│   │   ├── Inventory/
│   │   ├── Invoices/
│   │   ├── Payments/
│   │   ├── Claim/
│   │   ├── Ai/               # Fleet assistant
│   │   └── Users/
│   └── Common/
│       ├── Ai/               # IAiService, prompts, JSON/narrative helpers
│       ├── Behaviors/        # LoggingBehavior, ValidationBehavior
│       └── Interfaces/       # IEmailService, ITokenService, ICacheService, ...
│
├── Domain/
│   ├── SharedKernel/         # AggregateRoot<T>, Entity<T>, ValueObject,
│   │                         # IBusinessRule, Result<T>, Error, DomainEvent
│   ├── Vehicles/
│   ├── Drivers/
│   ├── Shifts/
│   ├── Shipments/
│   ├── Warehouse/
│   ├── Inventory/
│   ├── Invoices/
│   ├── Payments/
│   ├── Claims/
│   └── Users/
│
├── Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/   # EF Core fluent configs per aggregate
│   │   └── Interceptors/     # DomainEventInterceptor, SoftDeleteInterceptor
│   ├── Repositories/         # One repository per aggregate root
│   ├── Services/             # EmailService, TokenBlacklistService,
│   │                         # InMemoryCacheService, MockPaymentGateway,
│   │                         # OpenAiService
│   └── Identity/             # ApplicationUser, IdentityService
│
├── Domain.Tests/
│   ├── DriverTests.cs
│   ├── ShipmentTests.cs
│   ├── VehicleTests.cs
│   ├── ShiftTests.cs
│   ├── WarehouseTests.cs
│   ├── InventoryItemTests.cs
│   ├── InvoiceTests.cs
│   ├── InsuranceClaimHardeningTests.cs
│   └── PaymentHardeningTests.cs
│
├── Application.Tests/
│   ├── Features/                      # handler tests with in-memory repositories
│   └── Fakes/                         # repositories, unit of work, gateway, audit
│
├── Architecture.Tests/
│   ├── LayerDependencyTests.cs        # 5 enforced layer rules (NetArchTest)
│   └── DomainEventInterceptorTests.cs # Post-commit event dispatch (SQLite in-memory)
│
└── API.Tests/
    ├── Errors/                        # unified Problem Details contract
    ├── Exceptions/                    # GlobalExceptionHandler + TestServer pipeline
    └── Infrastructure/                # audit normalisation + DI registration guards
```

---

## Running the Project

### Clone

```bash
git clone https://github.com/Mohammed-Atef2004/Smart-Logistics-Fleet-Management-System.git
```

### Configure

Never commit secrets. The API reads configuration from `appsettings.json`,
environment variables, and — in development — .NET user secrets (the API
project already declares a `UserSecretsId`).

```bash
cd Backend/src/API

# Required: JWT signing key (HS256 requires at least 32 characters)
dotnet user-secrets set "Jwt:SecretKey" "<long-random-value>"

# Optional: SMTP credentials for confirmation / reset emails
dotnet user-secrets set "EmailSettings:Email" "you@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "<app-password>"

# Optional: enable AI enrichment (OpenAI). Disabled by default.
dotnet user-secrets set "Ai:Enabled" "true"
dotnet user-secrets set "Ai:ApiKey" "<openai-api-key>"
```

Production uses environment variables instead: `Jwt__SecretKey`,
`EmailSettings__Password`, `Ai__ApiKey`, `ConnectionStrings__DefaultConnection`, and so on.

> AI is disabled unless `Ai:Enabled` is `true` **and** an API key is present.
> When disabled, every AI endpoint still returns its deterministic result with
> `aiUsed: false`; only the narrative is missing.

The non-secret defaults live in `API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=SLFMS;..."
  },
  "Jwt": {
    "Issuer": "SLFMS-API",
    "Audience": "SLFMS-Client",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 7
  },
  "EmailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587
  },
  "Ai": {
    "Enabled": false,
    "BaseUrl": "https://api.openai.com/v1",
    "Model": "gpt-4o-mini"
  }
}
```

> The API fails fast at startup if `Jwt:SecretKey` is missing or shorter than
> 32 characters, instead of throwing an opaque `ArgumentNullException` on the
> first authenticated request.

### Apply Migrations

```bash
dotnet ef database update \
  --project Backend/src/Infrastructure \
  --startup-project Backend/src/API
```

### Run

```bash
dotnet run --project Backend/src/API
```

Swagger UI: `https://localhost:{port}/swagger`

### Docker

The repository ships production images for both services plus a Compose stack
that runs SQL Server, the API and the Angular frontend together.

```bash
cp .env.example .env          # then edit the two secrets
docker compose up --build
```

| Service | URL |
|---------|-----|
| Frontend | http://localhost:4200 |
| API | http://localhost:5022 |
| SQL Server | `localhost:1433` |

The API image is multi-stage (`sdk` → `aspnet`) and runs as the non-root `app`
user. The frontend image builds the Angular bundle with Node 24 and serves it
through nginx, which also proxies `/api` to the API container so the browser
stays on one origin.

On startup the API applies EF Core migrations when `Database:AutoMigrate` is
`true`. Compose enables it so a fresh SQL Server volume is initialised
automatically; it stays `false` by default for normal `dotnet run` usage.

> Set `MSSQL_SA_PASSWORD` to a strong password (no semicolons) and
> `JWT_SECRET_KEY` to at least 32 characters. Both are read from `.env`, which
> is git-ignored.

---

## Continuous Integration

`.github/workflows/ci.yml` runs on every pull request and on pushes to `main`:

- **Backend** — restore, Release build, the full xUnit suite, and
  `dotnet ef migrations has-pending-model-changes`.
- **Frontend** — `npm ci`, production build, and the Vitest suite.
- **Docker** — builds both images with Buildx and GitHub Actions layer caching
  after the tests pass.

---

## Testing

```bash
dotnet test
```

The suite currently contains **729 passing tests**:

- **Domain Unit Tests** — aggregate behavior for all 10 aggregates (lifecycle transitions, invariants, value-object validation, money/currency rules, etc.)
- **Application Handler Tests** — commands and queries exercised with in-memory repositories, a fake unit of work, a fake payment gateway, a fake audit service and a fake AI service; they assert tracked reads, NotFound, invalid input, persistence, and that AI enrichment degrades cleanly when disabled
- **Architecture Tests** — 5 layer dependency rules enforced with NetArchTest (Domain has no Infrastructure references, handlers and aggregates are sealed, etc.)
- **Interceptor Regression Tests** — domain events are published only after a successful commit, and a failed save (real DB constraint violation on SQLite in-memory) triggers no side effects
- **API Contract Tests** — the unified Problem Details contract over a real TestServer, plus composition-root guards (for example, every notification handler is registered exactly once)

---

## Current Status

### Implemented

- All 10 domain aggregates with rich behavior
- 77 domain events dispatched **only after a successful database commit** (with regression tests)
- 29 business rules
- 34 value objects
- CQRS with 10 vertical slices
- Six AI-assisted analytics features plus a fleet assistant, all deterministic-first with optional OpenAI enrichment
- Full authentication stack (JWT + Refresh Tokens + TOTP 2FA + token blacklisting)
- Soft delete and best-effort audit logging
- Domain, application, architecture, interceptor and API contract tests (729 passing)
- Clean Domain layer (EF Core / ASP.NET / AutoMapper removed from Domain; enforced by architecture tests)
- All projects unified on a single target framework (net10.0), packages upgraded to remove known vulnerabilities
- Collection of known real bugs fixed (unassigned controller fields, shadowed repository context, null-dereference guards)

### Backend Core Hardening

The core modules below were hardened without changing the monolith / Clean Architecture / DDD-CQRS structure:

- **Inventory & Warehouse** — aggregate/value-object invariants, tracked writes, uniqueness checks, handler error propagation, validator alignment
- **Invoice** — explicit Draft → Issued → Paid / Cancelled lifecycle, `price × quantity` line totals, Draft-only edits, async `Result` handlers and a details projection
- **Claims** — every `CheckRule` result propagated, trimmed/bounded text, currency matching, overflow guards, validated amount/document factories
- **Payments** — invoice-state gating before charging, validated payment methods, gateway failures persisted and returned as 502, tracked refunds, status-filtered history
- **Audit** — DB-safe normalisation of audit rows, best-effort persistence, and a guard against duplicate notification-handler registration
- **Cross-cutting** — no blocking `.Result` calls, `CompleteAsync` always receives the request token, read queries are no-tracking, write queries are explicitly tracked

### Planned

- **Outbox Pattern** — guaranteed event delivery even on crash after commit (top priority)
- **Optimistic Concurrency** — real `rowversion` tokens on Version columns + `409 Conflict` handling
- **Security hardening** — hash refresh tokens at rest, move the token blacklist to Redis (survives restart / multi-instance)
- **Query side** — pagination for all list endpoints
- **Repository/UoW cleanup** — extend the tracked-read/no-tracking contract to the remaining slices
- **Housekeeping** — remove `bin/obj/.vs` from git tracking, fix any remaining legacy namespaces
- Docker support
- GitHub Actions CI/CD
- Background processing (HostedService / message bus)
- OpenTelemetry + structured logging
- Integration tests

---

## License

MIT License
