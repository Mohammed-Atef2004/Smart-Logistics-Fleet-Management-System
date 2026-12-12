# Architectural Decisions and Constraints

Updated: 12 December 2026

## ADR-001 — Preserve current four-role model until requirements change

**Status:** Current code fact / recommendation.

The persisted `UserRole` enum is Customer, Dispatcher, Admin, and SuperAdmin. Do not introduce Buyer or a driver login role without a confirmed use case and migration/authorization plan. Drivers are currently operations-managed records.

## ADR-002 — Customer data access is owner scoped

**Status:** Implemented and integration tested for covered APIs.

Customer shipment, claim, invoice, and payment reads must derive ownership from the authenticated account and associated business records, never from a caller-supplied customer ID. Foreign resource paths should not disclose existence. Preserve this rule in new endpoints and tests.

## ADR-003 — Payment gateway is demo-only

**Status:** Current code fact / production constraint.

Infrastructure currently registers `MockPaymentGateway`. A mock result is not evidence of money movement. A real provider must be introduced behind the gateway abstraction, with signed callbacks, idempotency, reconciliation, and explicit state transitions before real financial use.

## ADR-004 — Test hosts must not run application demo seeders

**Status:** Implemented.

API integration tests explicitly disable application and demo seed configuration. Test fixtures should create only the records they need, preventing environment-specific seed data from changing assertions.

## ADR-005 — Keep email verification; make the journey observable

**Status:** Development and application flow verified; real delivery remains environment dependent.

Do not remove email verification as a workaround for delivery/configuration problems. API tests now verify both development auto-confirm mode and SMTP-mode confirmation/reset links through an isolated test sink. Still verify the actual sender configuration, resend behavior, token expiry, and user-facing guidance in the deployed environment. For local demos, use the Development-only auto-confirm path or documented seeded accounts; do not weaken production account verification implicitly.

## ADR-006 — In-process domain event publication is not an external delivery guarantee

**Status:** Current architecture includes outbox/background processing; exact delivery/retry guarantees need operational verification.

Keep business state transitions explicit and test failure/retry paths. For external provider events and notifications, use durable idempotent processing and observable poison-message handling.

## ADR-007 — Reserve privileged account administration for SuperAdmin

**Status:** Implemented.

The SuperAdmin role cannot be assigned or changed through normal role-management operations. Standard Admin actors may manage non-admin user roles but cannot grant Admin or change an Admin account's role. The use case checks the actor's persisted role and records denied attempts, so authorization does not rely solely on a potentially stale role claim in an existing JWT.
