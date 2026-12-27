# Technical Design — API Boundaries and External Integrations

**Document:** TD-07  
**Version:** 0.1  
**Status:** Approved by project owner — baseline accepted for detailed design  
**Depends on:** Approved BRS, TD-01 through TD-06.

## 1. Purpose and principles

This document defines API boundaries between the Angular applications, Branch APIs, Central APIs, background workers, and approved external providers.

- Angular applications communicate only with application APIs, never directly with SQL databases.
- POS uses Branch.Api for branch operations and does not require Central availability for each sale.
- Store and customer workflows use Central.Api.
- Branch.Worker initiates synchronization with Central using the TD-05 contract.
- APIs enforce authentication, authorization, branch scope, validation, and workflow rules server-side.
- Retriable commands with financial, stock, order, or approval effects require idempotency.
- APIs expose business capabilities, not database tables or ORM entities.
- External providers are accessed through backend adapters; provider credentials never enter Angular bundles.
- API contracts are versioned and documented.
- No API design decision overrides an approved BRS rule.

## 2. Application-to-API boundaries

| Client / caller | API boundary | Responsibility |
|---|---|---|
| supermarket-pos | Branch.Api | POS sales, shifts, local stock, returns and branch tasks |
| supermarket-store | Central.Api | Customer account, catalogue, cart, checkout, online orders and payment status |
| supermarket-admin | Central.Api and explicitly authorized Branch.Api capabilities | Central governance, reports, approvals and branch administration |
| Branch.Worker | Central synchronization API | Durable branch-to-central and central-to-branch synchronization |
| Central.Worker | Internal services and provider adapters | Publication, webhooks, reconciliation and notifications |
| Online payment provider | Central payment adapter | Website payment status, online refunds and verified callbacks |
| POS bank payment terminal | No system integration | Independent bank device operated manually by cashier; no API, SDK, network or device connection to Branch.Api or Central.Api |
| OTP/notification provider | Central notification adapter | OTP and approved notifications |

Admin may call branch-scoped capabilities only through authenticated APIs. It must never connect directly to a branch database.

## 3. Logical API ownership

### 3.1 Branch.Api

Branch.Api owns branch-local operations:

- Local employee authentication and authorization snapshot validation.
- POS device and cashier/shift context.
- Reads of locally approved product, unit, price and promotion snapshots.
- Sale validation, completion and invoice retrieval.
- Local tender recording for supported payment methods, including cashier-recorded confirmation of an independently operated bank POS terminal.
- Return inspection and authorized branch return actions.
- Stock availability, receiving, movement, stocktake and adjustment workflows.
- Fulfillment tasks assigned to the branch for online orders.
- Branch expense and maintenance workflows.
- Local operational status and synchronization diagnostics.

Branch.Api commits branch-owned business changes and Outbox records within the required local transaction boundary.

### 3.2 Central.Api

Central.Api owns centrally governed operations:

- Customer registration, OTP verification, sign-in and account recovery.
- Published catalogue, product information, base prices and promotions.
- Online cart, checkout, order lifecycle and stock reservation coordination.
- Online payment initiation, status, refund orchestration and verified provider callbacks. POS bank-terminal payments are not initiated or verified by Central.
- Employee, role, permission, branch and POS-device governance.
- Central approvals, loyalty policy, complaints and customer-service capabilities.
- Authorized central reporting and audit access.
- Synchronization endpoints for registered Branch Worker identities.

Central coordinates cross-boundary workflows through durable messages and explicit state transitions, not distributed SQL transactions.

## 4. API contract conventions

Proposed conventions, to be finalized in the detailed endpoint specification:

- Controller routes use `api/[controller]` without module, version or audience segments, as required by `AGENTS.md` section 12. This replaces the earlier /api/v1 base path.
- JSON DTO contracts; do not expose ORM entities.
- UTC timestamps in ISO 8601 format.
- Opaque stable identifiers; avoid exposing sequential database keys unnecessarily.
- Monetary values use decimal amounts with explicit currency code and approved JOD rounding.
- Consistent pagination with bounded page sizes.
- Every body uses the shared `ApiResponse<T>` envelope (`success`, `message`, `data`, `errors`) from `Supermarket.Contracts`; business errors carry a specific code such as `Product.SkuInUse`, and general errors reuse the category names in 4.1. A 204 response has no body.
- Error responses carry the trace identifier in the `X-Trace-Id` header.
- Every request receives or propagates a CorrelationId.
- Retriable commands accept a stable OperationId/idempotency key.
- Responses never expose stack traces, secrets, database details or unnecessary personal data.
- Server-side authorization and validation are mandatory; hiding frontend controls is not security.

### 4.1 Common error categories

| Category | Meaning |
|---|---|
| Validation | Malformed request or invalid input |
| Unauthenticated | Missing, invalid or expired identity |
| Forbidden | Caller lacks permission or scope |
| Not found | Resource unavailable within authorized scope |
| Conflict | Workflow state prevents the requested transition |
| Rate limited | Configured request limit exceeded |
| Unavailable | Required service temporarily unavailable |
| Idempotent replay | Operation already completed; return recorded result |

Exact HTTP status mapping and error schema belong in the API specification. A successful HTTP response must not falsely imply a business operation is durably complete.

## 5. Initial API groups

### Branch API

- auth — local employee sign-in and session validation.
- devices — POS device identity and approved registration snapshot.
- shifts — cashier shift and drawer lifecycle.
- catalog — local approved product, unit and price snapshot reads.
- sales — sale validation, completion and invoice retrieval.
- tenders — tender recording and status.
- returns — return inspection and authorized return workflow.
- inventory — stock lookup, receipts, movements, counts and adjustments.
- fulfillment — assigned web-order picking, packing and delivery evidence.
- expenses — branch expense submission and status.
- maintenance — branch maintenance requests and status.
- sync-status — last sync, queue health, conflicts and Offline policy status.

### Central API

- customer-auth — registration, OTP verification, sign-in and recovery.
- customers — customer profile and privacy-scoped self-service.
- catalog — published catalogue and product details.
- pricing — centrally approved prices and promotions.
- cart — customer cart operations and validation.
- checkout — order placement and reservation initiation.
- orders — customer order view and central order lifecycle.
- payments — payment initiation, status and refund orchestration.
- payment-webhooks — provider callback intake and verification.
- employees — employee lifecycle and branch assignment.
- roles-permissions — role and permission governance.
- branches — branch configuration and status.
- pos-devices — device enrollment, authorization and revocation.
- approvals — authorized central approvals and conflict decisions.
- loyalty — centrally governed loyalty operations.
- complaints — customer complaint submission and case management.
- delivery-disputes — customer delivery dispute submission, Central Administration review, decision and recorded reason. No separate dispute submission deadline is introduced; customers may dispute at any time under the approved BRS.
- reports — authorized central reporting.
- sync — branch authentication, upload, download, acknowledgement and checkpoints.

These are logical groups, not separate deployable microservices. The solution remains a Modular Monolith unless an architecture change is separately approved.

## 6. Critical workflow contracts

### 6.1 POS sale

1. POS reads locally approved product, price and stock data from Branch.Api.
2. POS submits a sale command with cashier, shift, device, lines, quantities, tender details and stable OperationId.
3. Branch.Api validates authorization, active shift, local price validity, stock, reservations and sale rules. For a bank-card tender, the cashier first operates the independent bank terminal outside the system, then records the displayed outcome and optional bank receipt/reference in POS.
4. Branch.Api records the cashier-confirmed successful tender outcome and commits invoice, stock movements, tender records, audit records and Outbox messages within the required local transaction boundaries. A failed or cancelled terminal outcome must not be recorded as a successful tender. The application records the cashier's confirmation; it does not independently verify the bank transaction.
5. The API returns the durable local invoice result and invoice number.
6. Central synchronization happens asynchronously through TD-05.

Retrying with the same OperationId returns the original outcome and must not create a second invoice.

### 6.2 Online checkout and payment

1. Store asks Central.Api to validate cart, current catalogue/prices, customer eligibility and fulfillment branch availability.
2. Central creates the order/reservation workflow and the approved 15-minute payment reservation window.
3. Central initiates payment through a backend payment adapter.
4. The customer uses the provider-approved hosted or tokenized payment experience.
5. Online provider callbacks are verified server-side; a browser return URL is not proof of payment. POS bank-terminal outcomes are entered by the cashier after checking the independent terminal.
6. Central records verified payment status and confirms or releases the reservation according to the BRS.
7. The selected branch receives a fulfillment instruction.
8. Branch fulfillment facts are reported to Central through synchronization.

**Stock concurrency requirement:** Before Central treats website stock as reserved, the selected Branch.Api must have durably accepted the reservation in the Branch database. Branch.Api serializes that reservation against POS sale validation using the same local stock/reservation state. A successful HTTP send alone is not acceptance; Central relies on the durable branch acknowledgement defined by TD-05. Exact endpoint DTOs, acknowledgement timeout and exceptional payment/release outcomes remain part of the detailed API contract.

Duplicate checkout/payment requests must not create duplicate orders, charges or reservations.

### 6.3 Returns and refunds

- Branch return inspection and permitted local actions use Branch.Api.
- Central.Api owns the approval workflow for customer cash refunds when the original payment included an electronic tender.
- All customer refunds are paid in cash from the responsible Branch cash drawer, including refunds for card-paid invoices/orders. No refund is paid back to a bank card or through the online payment provider.
- If the original payment included an electronic tender, the Branch must receive Central approval and record the approved reason before paying cash. Refunds remain linked to original successful payment transaction(s) for refund-limit enforcement and audit.
- For POS bank-card payments, the cashier operates the independent bank terminal for the original sale and records the observed payment outcome; refunds are paid in cash, not through the terminal.
- Refund requests have stable OperationIds and explicit pending, succeeded, failed or reconciliation states.
- A provider timeout is not proof of success or failure. Reconcile provider state before issuing another financial operation.

### 6.4 Branch synchronization

- Branch.Worker authenticates and uploads bounded Outbox batches.
- Central validates branch identity, message contract, authorization, idempotency and dependencies.
- Central returns durable per-operation outcomes and checkpoints.
- Branch.Worker downloads centrally published data and applies it transactionally to local snapshots.
- Central never connects directly to branch databases.
- Synchronization retry follows TD-05 and is not a second customer delivery attempt.

### 6.5 Delivery dispute

- The customer may submit a dispute about a recorded delivery outcome at any time; the API must not impose a new fixed dispute window.
- The dispute references the original order and its preserved delivery confirmation/evidence.
- Central Administration reviews and accepts or rejects the dispute, recording the decision, reason, actor and timestamp.
- Submission of a dispute alone does not automatically cancel the order or trigger a refund.
- Any refund or corrective financial action follows the separately approved refund authorization and payment workflow.
- The original delivery confirmation and the single delivery-attempt history remain immutable; dispute review does not create another delivery attempt.

## 7. External integration boundaries

External providers are wrapped behind backend interfaces/adapters so provider-specific behavior does not leak into business modules.

| Integration | Owning side | Required behavior |
|---|---|---|
| Online electronic payment provider | Central | Hosted/tokenized website payment, verified webhooks and payment reconciliation; customer refunds are handled as approved Branch cash payouts, not provider refunds |
| POS bank payment terminal | External to the application | Operated manually by the cashier for POS card payments; no technical integration or automated result verification |
| OTP/SMS provider | Central | OTP generated and verified internally; provider only delivers message |
| Email/notification provider | Central | Template-based notification, delivery status and controlled retry |
| Tax/e-invoicing authority | Central, future placeholder | No active implementation until legal scope is approved |
| Monitoring/telemetry | Central and Branch | Redacted operational metrics and diagnostics |

Provider selection, contracts, credentials, sandbox accounts, callback URLs and certification remain open decisions. No provider is selected by this document.

## 8. Webhooks and callbacks

- Receive provider callbacks only through dedicated backend endpoints.
- Verify provider authenticity/signature, timestamp/replay controls, merchant account and event schema.
- Persist callback receipt before acknowledging it.
- Deduplicate provider event IDs and map them to internal OperationIds.
- Never trust browser redirects or client-supplied payment status.
- Process callbacks asynchronously when needed, using durable Inbox/Outbox patterns.
- Reconcile ambiguous payment states with provider query APIs; do not blindly create another charge or refund.
- Log event identifiers and outcomes, never card data, secrets, OTPs or full sensitive payloads.

## 9. API security

TD-06 applies to every API. Additionally:

- Every endpoint declares required identity type, permission, branch scope and resource constraints.
- Synchronization endpoints accept only registered branch service identities and authorized message types.
- Customer endpoints enforce resource ownership and prevent IDOR.
- Admin endpoints require explicit central permissions and audit high-impact actions.
- Online payment webhook endpoints use provider verification independent of employee/customer bearer tokens.
- Apply rate limits to login, OTP, cart/checkout, payment initiation and public catalogue endpoints.
- Validate request size, content type, schema version and allowed fields.
- Use allowlisted CORS origins for known Angular applications.
- Keep provider credentials and signing keys server-side.
- Apply CSRF protections if cookie-based sessions are selected.
- Document externally reachable endpoints and review for unintended data exposure.

## 10. Versioning and compatibility

- Routes carry no version segment. If a breaking change ever needs parallel versions, the versioning mechanism requires a separate owner decision.
- A change is breaking if it removes/renames fields, changes semantics or state transitions, or incompatibly changes authorization requirements.
- Prefer additive optional fields for compatible evolution.
- Version synchronization message schemas independently from HTTP route versioning, as defined in TD-05.
- Central must support the agreed compatibility window while branches are upgraded at different times.
- Unsupported schema versions are rejected with a clear durable outcome and operational alert.
- Maintain contract tests between Branch.Worker and Central synchronization APIs.
- The supported compatibility window is a release policy decision before staged rollout.

## 11. Observability

Record with sensitive data redacted:

- CorrelationId, OperationId and MessageId where relevant.
- API operation, caller identity category, BranchId and DeviceId where relevant.
- Result category, status, duration, retry count and provider event reference.
- Validation/conflict category without full customer payloads or secrets.

Monitor API availability/latency, authorization failures, payment callbacks and reconciliation, checkout/reservation failures, synchronization lag, Offline policy expiry and provider outages.

## 12. API acceptance criteria

The detailed API specification and implementation must demonstrate that:

1. Angular applications never access SQL databases directly.
2. POS sales complete locally through Branch.Api without Central availability, within approved Offline limits.
3. Repeated sale requests with the same OperationId return the same invoice outcome.
4. Store checkout cannot confirm payment based only on browser redirect.
5. Payment webhook replay cannot create duplicate payment or refund effects.
6. A customer cannot read another customer's orders by changing an identifier.
7. Branch A cannot submit or retrieve Branch B data using its service identity.
8. Unauthorized callers cannot invoke manager/central approval operations.
9. Reserved website stock cannot be sold by POS until the approved release outcome.
10. Branch fulfillment evidence does not change the single delivery attempt policy.
11. API/schema incompatibility is detected and reported explicitly.
12. Provider timeout does not silently duplicate financial operations.
13. Secrets and sensitive personal/payment data are absent from logs and client bundles.
14. High-impact API commands are attributable and auditable.
15. POS bank-terminal payments are recorded only after cashier confirmation; the system does not claim automated bank verification.

## 13. Decisions deferred to detailed API specification

1. Exact endpoint routes, HTTP verbs, DTO fields and examples.
2. OpenAPI publication and client generation strategy.
3. Online payment provider and hosted/tokenized integration method.
4. OTP/SMS and email provider selection.
5. Authentication/session/token protocol and browser storage strategy.
6. Payment callback signature scheme and provider reconciliation schedule.
7. Rate-limit values, request limits, timeouts and retry policies.
8. API compatibility window and branch rollout strategy.
9. Tax/e-invoicing provider and legal scope, if activated.
10. API gateway/reverse proxy and network exposure topology.

## 14. Approval boundary

TD-07 establishes logical API ownership, workflows, security expectations and integration boundaries. It does not finalize individual endpoint DTOs, choose external providers, configure hosting/network infrastructure, or authorize application coding.
