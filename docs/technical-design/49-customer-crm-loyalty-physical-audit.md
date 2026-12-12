# TD-49 — Customer CRM, Loyalty and Complaints Central/Branch Physical Audit (Batch 9)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #247 merge (`7592ce1385ca00a909f62c22ecaba8d23cc6e9a7`)  
**Scope:** TD-13 §3.10 Customers/Loyalty/Complaints; TD-14 §9 relationships; TD-22 §§2, 7–8 logical specifications; TD-32I Central/Branch physical mapping, code constraints and FK/delete audit.  
**Status:** Source crosswalk and targeted integrity review completed; findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the 11 CRM/Loyalty/Complaints tables against TD-22 and TD-32I. It checks customer identity/OTP handling, duplicate resolution, loyalty account ownership, point-ledger/lot allocation integrity, source transaction typing, complaint assignment history, actor relationships and restricted Branch projections.

A documented relationship is not proof of deployed SQL enforcement. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 11 Customer CRM/Loyalty/Complaints entries have identifiable logical and physical sources.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `crm.Customers` | TD-22 §2.1 | TD-32I §§2.1, 8.1 |
| 2 | `crm.CustomerPhoneVerifications` | TD-22 §2.2 | TD-32I §§2.1, 8.1, 15 |
| 3 | `crm.CustomerDuplicateResolutions` | TD-22 §2.3 | TD-32I §§2.1, 8.1, 15 |
| 4 | `crm.LoyaltyProgramRules` | TD-22 §7.1 | TD-32I §§2.3, 7, 15 |
| 5 | `crm.LoyaltyAccounts` | TD-22 §7.2 | TD-32I §§2.3, 8.3, 15 |
| 6 | `crm.LoyaltyPointTransactions` | TD-22 §7.3 | TD-32I §§2.3, 4, 8.3, 8.5, 15 |
| 7 | `crm.LoyaltyPointLots` | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 |
| 8 | `crm.LoyaltyPointLotAllocations` | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 |
| 9 | `crm.CustomerComplaints` | TD-22 §8.1 | TD-32I §§2.3, 7, 8.3, 15 |
| 10 | `crm.ComplaintAssignments` | TD-22 §8.2 | TD-32I §§2.3, 4, 8.3, 8.5 |
| 11 | `crm.ComplaintActions` | TD-22 §8.2 | TD-32I §§2.3, 8.3, 8.5, 15 |

**Crosswalk result:** 11/11 CRM/Loyalty/Complaints entries have identifiable logical and physical source locations. This is source coverage, not final composite-key or SQL Server verification.

## 3. Reconciliations confirmed

1. **Customer identity:** Central Customers is the business profile linked to the shared Identity User by a unique Central FK. Credentials/tokens are not copied into the customer profile. Branch customer data is restricted to the minimum approved local projection.
2. **Phone verification:** OTP verifier is stored as a one-way hash only. OTP expiry, attempts, resend cooldown and rate limits are fixed Application constants, not editable database policy.
3. **Duplicate resolution:** Central resolves duplicates while preserving both customer identities and historical order/payment/loyalty references. No destructive merge or history rewrite is allowed.
4. **Loyalty authority:** Central owns rules, accounts, point ledger, earned lots and lot allocations. Branch POS may persist approved offline earning facts, but they do not increase redeemable balance until Central validates and posts them. Branch POS redemption is disabled.
5. **Loyalty accounting:** Point balance is derived from the immutable ledger and lots; a cached balance is updated only in the same transaction. Redemption consumes non-expired lots deterministically; expiry and returns create compensating ledger transactions rather than editing originals.
6. **Complaints:** Complaints, actions and assignments are Central-only append/history workflows. Branch employees cannot browse customer profiles or complaints.
7. **Code families:** TD-32I §§7 and 15 enumerate named code CHECKs for CustomerStatus, verification/duplicate status, loyalty transaction/source/lot/allocation, complaint status/action and related order/fulfillment families.
8. **Delete behavior:** TD-32I §8.3 enumerates local NO ACTION FKs for the relationships it explicitly approves. Actor references and cross-source transaction IDs remain unresolved until their exact local target/key is approved.

## 4. Findings requiring resolution

### F-49-01 — Central loyalty transaction account/source references are incomplete

**Severity:** High — point-ledger ownership and source traceability.

TD-22 §7.3 defines LoyaltyPointTransactions.LoyaltyAccountId as required and SourceType + SourceTransactionId as the source identity. TD-32I §8.5 says the Branch-origin event carries a Central account GUID correlation and that the Central authoritative transaction must resolve it to its Central account; however, TD-32I §8.3 does not enumerate a Central-local FK from authoritative LoyaltyPointTransactions.LoyaltyAccountId to LoyaltyAccounts.

SourceType values include POSInvoice, OnlineOrder, SalesReturn, Expiry and CentralAdjustment. SourceTransactionId is therefore polymorphic across sales/order/return sources and internal expiry/adjustment events.

**Required reconciliation:** add a Central-local NO ACTION FK from authoritative LoyaltyPointTransactions.LoyaltyAccountId to LoyaltyAccounts.LoyaltyAccountId. Keep the Branch-origin pending event's account GUID as a Central correlation value, with validation at Central posting. Define a type-to-source mapping for every SourceType, including which values have a local FK, which are Branch-origin correlations, and which are internal events with no external source row. Reconcile TD-14 §9 and TD-32I §§8.3/8.5. No cross-database FK is permitted.

**Disposition — design reconciled (2026-12-09):** Central authoritative `LoyaltyPointTransactions` rows get a local `ON DELETE NO ACTION` FK `LoyaltyAccountId` → `LoyaltyAccounts.LoyaltyAccountId`; the Branch durable pending event keeps its Central account GUID as correlation validated atomically at Central posting. The closed `SourceType` map (numeric codes already registered in TD-34: `POSInvoice=1`, `OnlineOrder=2`, `SalesReturn=3`, `Expiry=4`, `CentralAdjustment=5`) is recorded in TD-22 §7.3, TD-14 §9 and TD-32I §8.3: POSInvoice → Branch `sales.SalesInvoices`/`SalesInvoiceLines` and their Central synchronized history; OnlineOrder → Central `online.Orders`/`OrderLines`; SalesReturn → Branch `sales.SalesReturns` and its Central synchronized copy; Expiry and CentralAdjustment → internal events with no external source row. `SourceTransactionId` remains a typed correlation validated in the posting transaction — no universal polymorphic FK, no typed FK column and no new column. TD-32I §8.5 no longer lists `LoyaltyAccountId` as unresolved. SQL Server 2025 evidence recorded in PR #295 (2026-12-12): missing `LoyaltyAccountId` parent rejected (error 547), the closed SourceType map accepts 1..5 and rejects 0 and 6 (error 547), FK `ON DELETE NO ACTION` enabled and trusted in `sys.foreign_keys`.

### F-49-02 — Loyalty lots and allocations do not prove same-account ownership

**Severity:** Critical — cross-customer points leakage risk.

TD-22 §7.4 defines LoyaltyPointLots with EarnTransactionId and LoyaltyAccountId, and LoyaltyPointLotAllocations with LoyaltyPointLotId and LoyaltyPointTransactionId. TD-32I §8.3 lists separate FKs for these references, but no composite key proves that:

- The earning transaction belongs to the same LoyaltyAccountId as the created lot.
- The allocation transaction and allocated lot belong to the same LoyaltyAccountId.

The current allocation row has no LoyaltyAccountId helper column, so two independent FKs cannot prevent a transaction for Customer A from consuming a lot belonging to Customer B.

**Required decision/reconciliation:** choose a database-enforced same-account tuple or explicitly approve atomic Application enforcement with concurrency protection. Recommended database shape:
- Add/declare a unique alternate key on LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId).
- Add/declare a unique alternate key on LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId).
- Add LoyaltyAccountId to LoyaltyPointLotAllocations and composite FKs to both the referenced lot and transaction using that same account ID.

Also define that EarnTransactionId must reference an Earn transaction, and AllocationType must be compatible with the parent transaction type. Do not silently add the helper column or alter the approved schema without the explicit design decision.

**Disposition — design reconciled (2026-12-09):** the owner explicitly approved the recommended database shape (schema-shape change). `crm.LoyaltyPointLotAllocations` gains a required `LoyaltyAccountId` column (`uniqueidentifier`, NOT NULL); `crm.LoyaltyPointTransactions` exposes alternate key `(LoyaltyPointTransactionId, LoyaltyAccountId)` and `crm.LoyaltyPointLots` exposes alternate key `(LoyaltyPointLotId, LoyaltyAccountId)` on existing columns; two composite Central `NO ACTION` FKs from the allocation — `(LoyaltyPointLotId, LoyaltyAccountId)` → `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` and `(LoyaltyPointTransactionId, LoyaltyAccountId)` → `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` — prove that the lot, the allocation and the consuming transaction all belong to the same loyalty account, closing the cross-customer points-leakage risk at database level. The existing single-column allocation FKs and the unique `(LoyaltyPointTransactionId, LoyaltyPointLotId, AllocationType)` key are preserved. `EarnTransactionId` must reference an earn transaction and `AllocationType` must be compatible with the parent transaction type; both are cross-row type rules validated atomically in the posting transaction because a row-local CHECK cannot inspect the referenced row. Recorded in TD-22 §7.4, TD-32I §4/§8.3 and TD-14 §9. This is the only new column introduced by phase 5d; SQL Server 2025 positive/negative evidence recorded in PR #295 (2026-12-12): the allocation rejects NULL `LoyaltyAccountId` (error 515), a wrong-account allocation is rejected by both composite FKs (error 547), the preserved unique `(LoyaltyPointTransactionId, LoyaltyPointLotId, AllocationType)` rejects duplicates (2601/2627), and all keys are enabled and trusted; the cross-row type rules remain Application runtime gates.

### F-49-03 — Customer/order and complaint assignment relationships need composite ownership rules

**Severity:** High — customer privacy and complaint-history integrity.

TD-32I §8.3 lists separate FKs for CustomerComplaints.CustomerId and optional RelatedOrderId. Separate FKs do not prove that the referenced order belongs to the same customer. Likewise, ComplaintActions.ComplaintAssignmentId and CustomerComplaintId are separate references; the optional assignment could belong to a different complaint. ComplaintAssignments.AssignedEmployeeId is a Central employee identity but is not listed in the local FK matrix.

**Required reconciliation:**
- Define an alternate key on Orders (OrderId, CustomerId) and a composite FK from CustomerComplaints (RelatedOrderId, CustomerId) where RelatedOrderId is populated, or document an atomic Application validation contract.
- Define a composite relationship from ComplaintActions to ComplaintAssignments using both ComplaintAssignmentId and CustomerComplaintId, or document the same-complaint validation contract.
- Define the local Central actor/employee FK policy for ComplaintAssignments.AssignedEmployeeId, AssignedByUserId, ComplaintActions.ActorUserId and CustomerComplaints.CreatedByUserId.
- Confirm one active assignment per complaint and enforce it with a filtered unique index or an explicitly tested transactional rule.

**Disposition — design reconciled (2026-12-09):** all required tuples use existing columns only (owner-approved; no helper `CustomerId` column is needed). `Orders` exposes alternate key `(OrderId, CustomerId)` and `CustomerComplaints` enforces composite FK `(RelatedOrderId, CustomerId)` when `RelatedOrderId` is populated; `ComplaintAssignments` exposes alternate key `(ComplaintAssignmentId, CustomerComplaintId)` and `ComplaintActions` enforces the matching composite FK. One active assignment per complaint is database-enforced by filtered unique index `UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL` (the owner chose the filtered index over the transactional-rule option). The actor/employee FK policy for `AssignedEmployeeId`/`AssignedByUserId`/`ActorUserId`/`CreatedByUserId` is recorded with F-49-04. TD-22 §8.1/§8.2, TD-32I §8.3 and TD-14 §9 are aligned. SQL Server 2025 evidence recorded in PR #295 (2026-12-12): the complaint order/customer composite FK rejects a foreign customer or missing order (error 547), the action-to-assignment composite FK rejects a mismatched pair (error 547), the filtered unique index allows one active assignment per complaint, rejects a second active one (2601) and allows a new assignment after unassignment, and the `Orders`/`ComplaintAssignments` alternate keys reject duplicates — all enabled and trusted.

### F-49-04 — Central CRM/Loyalty actor FK policy is not fully enumerated

**Severity:** Medium — audit actor referential-integrity ambiguity.

TD-22 contains Central actor fields including LoyaltyProgramRules.ApprovedByUserId, CustomerDuplicateResolutions.DecidedByUserId, CustomerComplaints.CreatedByUserId, ComplaintAssignments.AssignedByUserId and ComplaintActions.ActorUserId. TD-32I §8.5 leaves generic actor/user/employee references unresolved unless separately enumerated, while the corresponding Central auth.Users and org.Employees tables exist.

**Required reconciliation:** explicitly map each actor field to auth.Users.UserId or org.Employees.EmployeeId where appropriate, with NO ACTION, or document why it remains a non-FK actor correlation. Keep the account-type/profile/permission checks in the Application Layer. Do not create Branch FKs to Central auth.Users or org.Employees.

**Disposition — design reconciled (2026-12-09):** each enumerated actor field is mapped explicitly: `LoyaltyProgramRules.ApprovedByUserId`, `CustomerDuplicateResolutions.DecidedByUserId`, `CustomerComplaints.CreatedByUserId`, `ComplaintAssignments.AssignedByUserId` and `ComplaintActions.ActorUserId` → Central-local `ON DELETE NO ACTION` FKs to `auth.Users(UserId)`; `ComplaintAssignments.AssignedEmployeeId` → `org.Employees(EmployeeId)`. All are Central tables with the Central Identity store present. Branch rows never create FKs to Central `auth.Users`/`org.Employees` and keep actor GUIDs as correlation validated through the session/snapshot context. Account-type/profile/permission checks remain in the Application Layer. Recorded in TD-32I §8.3, TD-22 §8 and TD-14 §9. SQL Server 2025 evidence recorded in PR #295 (2026-12-12): all six actor FKs accept valid parents and reject missing parents (error 547), `DecidedByUserId` alone is nullable while the other five columns are NOT NULL (error 515 on NULL), all `ON DELETE NO ACTION` enabled and trusted in `sys.foreign_keys`.

### F-49-05 — CRM/Loyalty row-local checks and structured rule payloads need complete physical contracts

**Severity:** Medium — physical constraint and rule-evolution traceability gap.

TD-22 describes these row-local predicates without stable names in the source:
- CustomerPhoneVerifications.AttemptCount >= 0 and ExpiresAtUtc > IssuedAtUtc.
- LoyaltyProgramRules.PointsValidityDays > 0 and valid effective period.
- LoyaltyPointLots.EarnedPoints > 0, RemainingPoints between zero and EarnedPoints, and ExpiresAtUtc > EarnedAtUtc.
- LoyaltyPointLotAllocations.AllocatedPoints > 0.
- ComplaintAssignments.UnassignedAtUtc, when populated, must be later than AssignedAtUtc.
- CustomerDuplicateResolutions.DuplicateCustomerId must differ from CanonicalCustomerId; merge-cycle prevention is a cross-row invariant.

EarningRulePayload and RedemptionRulePayload are nvarchar(max) structured, versioned data but their serialization format, schema version and maximum payload size are not explicitly stated.

**Required reconciliation:** assign deterministic CHECK names following TD-26 §2 for row-local predicates and add them to TD-36/TD-37. Document exact schema/version/size/validation for both rule payloads; if JSON, define ISJSON checks and versioned Application validation. Keep duplicate merge-cycle prevention and point allocation/expiry totals in their explicit transaction/concurrency contracts.

**Disposition — design reconciled (2026-12-08):** TD-32I §16.3 assigns ten deterministic row-local CHECK names with exact predicates — CustomerPhoneVerifications attempt/expiry, LoyaltyProgramRules points-validity/effective period, LoyaltyPointLots earned/remaining/expiry bounds, LoyaltyPointLotAllocations positive allocation, ComplaintAssignments unassignment ordering and CustomerDuplicateResolutions distinct customers — all indexed in TD-36 §13/TD-37 and recorded in TD-22 §§2.2, 2.3, 7.1, 7.4 and 8.2. `EarningRulePayload` and `RedemptionRulePayload` are NOT NULL version-1 JSON envelopes capped at 16,384 bytes with named ISJSON/size CHECKs (`loyalty-earn-rules/v1`, `loyalty-redemption-rules/v1`; TD-32I §16.2). Merge-cycle prevention, one-canonical-target, allocation/expiry totals and payload semantic validity remain Application/transaction contracts as required. SQL Server 2025 positive/negative CHECK and payload tests recorded in PR #295 (2026-12-12): all ten row-local CHECKs accept approved values and reject violations (error 547), the 16,384-byte payload boundary is enforced exactly, non-JSON payloads are rejected, and every constraint is enabled and trusted in `sys.check_constraints` (with TD-36 §13/TD-37 name and exact-predicate parity asserted for all 27 in-scope names); no column, table, DDL or migration is introduced.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for Central Customers.UserId, LoyaltyAccount references, same-account lot/transaction allocations, customer/order tuple, complaint assignment tuple and all named CHECKs.
- Concurrent point redemption, expiry, reversal and offline earning reconciliation tests proving no duplicate credit, negative lot balance or cross-customer allocation.
- OTP tests for hash-only persistence, expiry, attempt limits, resend cooldown, replay and account activation only after verifying the same normalized phone.
- Duplicate-customer resolution tests for self-merge, cycles, concurrent merge, historical order/payment/loyalty preservation and idempotent retries.
- Complaint assignment/action tests proving one active responsible employee per complaint and that an action's optional assignment belongs to that same complaint.
- Branch projection tests proving only the approved minimal customer/loyalty fields are copied and that Branch cannot access Central complaints or redeem points offline.
- Whole-package Central/Branch sign-off and SQL Server runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Customer CRM/Loyalty/Complaints source crosswalk: **11/11 located**.
- Central customer/loyalty authority and restricted Branch projection: **documented at source level; runtime/privacy proof pending**.
- F-49-01, F-49-03 and F-49-04: **design reconciled 2026-12-09; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** (LoyaltyAccountId FK + closed SourceType map; customer/complaint composite tuples + filtered unique active-assignment index; Central CRM/Loyalty actor FK enumeration — positive/negative execution, NO ACTION enabled and trusted). F-49-02: **design reconciled 2026-12-09; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** (owner-approved `LoyaltyPointLotAllocations.LoyaltyAccountId` helper column with same-account alternate keys and composite FKs; phase 5d — NOT NULL, wrong-account rejection and preserved unique proven; the `EarnTransactionId` cross-row type rule remains an Application runtime gate). F-49-05: **design reconciled 2026-12-08; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** (row-local CHECK names and rule-payload contracts — positive/negative execution, 16384-byte boundary, enabled and trusted). No schema shape was changed by this audit itself; the F-49-02 helper column is a separately owner-approved phase-5d design decision recorded in TD-22 §7.4 and TD-32I §4/§8.3.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Expenses, Cash Deposits, Maintenance, Alerts, Audit and Reporting using TD-13 §§3.11–3.15, TD-14 §§10–14, TD-23 and TD-32J. Findings must be recorded before any physical mapping is changed.
