# Implementation Roadmap

Updated: 12 December 2026. Status is based on code inspected in this repository.

## P0 — Customer access and test isolation (in progress)

- [x] Prevent Development/demo seed configuration from contaminating API integration tests.
- [x] Add integration coverage proving customers cannot read or act on other customers' shipments and claims.
- [x] Add integration coverage for issued invoice/payment ownership and forbidden customer financial writes.
- [x] Diagnose registration test-host 500: Data Protection attempted to write under a protected user profile; test host now uses ephemeral keys.
- [x] Exercise registration, Development-mode confirmation, login/JWT issuance, refresh rotation/replay rejection, and logout revocation through integration tests.
- [x] Verify confirmation links, unconfirmed-login blocking, password reset, refresh-token revocation, and uniform forgot-password responses through an isolated email test sink.
- [ ] Verify actual SMTP provider credentials, delivery, bounce/failure behavior, and production link host/HTTPS configuration.
- [x] Add negative authorization tests for customer access to staff routes and financial controls.
- [x] Verify the reserved SuperAdmin role cannot be assigned through the Admin API.
- [x] Prevent demotion of the seeded SuperAdmin and reserve Admin-account/role management for SuperAdmin.
- [x] Repair the customer shipment-detail AuthService test double and verify customer-only shipment actions render.

Acceptance: clean test database; no cross-tenant leakage; local registration/login and token lifecycle covered; full suite green.

## P1 — Authentication and authorization hardening

- [x] Verify refresh token digests, rotation/replay rejection, logout revocation, and password-reset revocation through code/tests.
- [ ] Review parallel refresh rotation atomicity and multi-instance persistence behavior.
- [ ] Review JWT configuration, key length/rotation, issuer/audience, HTTPS, CORS, and production secret sources.
- [x] Verify application email confirmation, password recovery, and unknown-account response through an isolated test sink.
- [ ] Verify expired/used links, resend throttling, delivery failure behavior, and actual provider configuration.
- [ ] Build a role-to-route/use-case matrix and test every sensitive route and command-level rule.
- [ ] Add/verify audit records for user and financial/claim decisions; prevent privilege escalation and unsafe self/admin operations.

Acceptance: documented production security configuration, negative authorization tests, and reproducible account recovery.

## P2 — Financial integrity

- [ ] Keep mock payment gateway explicitly limited to local/demo use.
- [ ] Select provider and implement signed webhook verification, idempotency, duplicate/replay handling, reconciliation, and refunds.
- [ ] Define transaction boundary and consistency behavior for payment and invoice state; cover failures and retries.
- [ ] Audit invoice issue/cancel and claim approval/payout permissions and history.

Acceptance: no invoice shown as settled without provider-confirmed payment; auditable and idempotent financial operations.

## P3 — Core logistics product completeness

- [ ] Confirm desired pricing/quote and customer acceptance rules.
- [ ] Add pickup scheduling, delivery instructions, proof-of-delivery, exception/retry handling, and customer notifications.
- [ ] Add claims evidence, request-for-information, decision reasons, and history.
- [ ] Add operational status timelines and customer-friendly tracking details.

Acceptance: agreed customer and operations journeys have explicit state transitions and end-to-end coverage.

## P4 — Scale and operability

- [ ] Add/complete pagination, filtering, and maximum page size on all list endpoints.
- [ ] Add concurrency tokens where simultaneous edits can overwrite business state; test 409 handling.
- [ ] Complete CI build/test/security checks and deployment smoke checks.
- [ ] Verify observability, alerting, backups, restore drills, migration/rollback procedures, and secret rotation.
- [x] Make the production frontend build independent of network access to Google Fonts; browser loads the already referenced stylesheet at runtime.

Acceptance: repeatable release process and measured recovery/operational readiness.

## Sequencing

Complete P0 authentication journey and authorization coverage before expanding UI workflows. Resolve P1 security behavior before exposing public accounts outside local/demo use. P2 is mandatory before real payments. P3 scope should be agreed with product stakeholders; P4 can proceed in parallel where it does not alter customer-visible behavior.
