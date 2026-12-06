# SLFMS Frontend (Angular 22)

Enterprise Angular frontend for **Smart Logistics & Fleet Management System (SLFMS)**, located alongside the `.NET 10` backend repository.

## Implemented Modules

- **Authentication & Security**: Login, TOTP 2FA verification, Register, Email Confirmation, Email Change Confirmation, Forgot/Reset Password
- **Control Tower Dashboard**: Aggregated live KPIs across shipments, drivers, shifts, warehouses, inventory, invoices, payments, and pending claims
- **Shipments**: Filterable shipment list, create shipment, full detail lifecycle (Add/Remove Package, Assign Carrier, Dispatch, Route Checkpoints, Update Address, Mark Delivered / Failed, Cancel)
- **Vehicles**: Lookup by UUID, local workspace fleet registry, register vehicle, update operational status, fuel consumption logs, schedule/reschedule/complete maintenance, retire vehicle
- **Drivers**: Roster list, hire driver, update profile & license, record trip ratings, assign/clear shifts, suspend, reactivate, terminate
- **Shifts**: Filter by driver & status, create shift, start, reschedule, complete, abort, cancel
- **Warehouses**: Facility list & details, add/remove storage locations, slot utilization, assign/unassign inventory items, update address, deactivate
- **Inventory**: Stock list with reorder & out-of-stock health badges, create item, add/remove stock, adjust reorder threshold, update product info & weight, deactivate
- **Invoices & Payments**: Draft/Issued/Paid/Cancelled invoices, add line items, issue/cancel, payment history & details, process payment (CreditCard / BankTransfer / Cash), issue refunds
- **Insurance Claims**: Pending queue & status filter, submit claim with optional document metadata, start review, approve, reject, process payout
- **AI Operations**: Fleet assistant over a live snapshot, predictive maintenance, fuel anomaly detection, inventory demand forecasting, shipment ETA prediction, claim risk scoring, and claim document extraction (text or image)
- **Profile & 2FA**: View profile, update name/email/password/phone, generate TOTP QR code (`qrcode`) and enable/disable 2FA
- **Admin Console** (`Admin` / `SuperAdmin`): Change user role, deactivate, reactivate, unlock account, soft delete

## Running Locally

1. Start the SLFMS backend API (HTTP profile on `http://localhost:5022`):
   ```bash
   cd ../Smart-Logistics-Fleet-Management-System
   dotnet run --project API --launch-profile http
   ```
2. Start the Angular dev server (uses `proxy.conf.json` to forward `/api` and `/health` to `http://localhost:5022`):
   ```bash
   npm start
   ```
3. Open `http://localhost:4200`.

## Session & Connectivity

- **Refresh & retry** — `authInterceptor` attaches the access token. On a `401` it calls `POST /api/authentication/refresh-token`, rotates the stored pair, replays the original request once, and shares a single refresh across concurrent calls. If rotation fails the session is cleared and the user is sent to `/auth/login`.
- **Reactive expiry** — `isAuthenticated` reads a 30-second clock, so a token that expires while the app stays open is noticed without a reload.
- **Real API status** — the shell pill polls the anonymous `/health/live` probe every 60 seconds and shows `Online` / `Offline` instead of a hard-coded label. Both the dev proxy and nginx forward `/health`.
- **Route titles** — every route declares a `title`, so the browser tab tracks the current page.

## Testing

```bash
npm test -- --watch=false
```

Vitest specs cover the auth service (decode, expiry, refresh, single-flight), the refresh-and-retry interceptor, the route guards, the API-status probe, error parsing, and the root component.

## Known Backend Contract Notes

- `VehiclesController` currently exposes `GET /api/vehicles/{id}` and `POST /api/vehicles` without a `GET /api/vehicles` list endpoint; newly registered or looked-up vehicles are cached in `localStorage` for quick navigation.
- `AdminController` exposes user action endpoints keyed by `userId` without a `GET /api/admin/users` list endpoint.
- `WarehousesController.GetById`, `InventoryController.GetById`, and `InvoiceController` (`GetById`, `AddItem`, `Issue`, `Cancel`) bind strongly-typed IDs (`WarehouseId`, `InventoryItemId`, `InvoiceId`) from route/header without ASP.NET Core `TypeConverter`s, which may return `400 Bad Request` until the backend switches those route/header parameters to `Guid`.
