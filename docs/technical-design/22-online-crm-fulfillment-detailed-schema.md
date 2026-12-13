# TD-22 — Detailed Logical Schema: Online Orders, Customer, Loyalty and Fulfillment

**Version:** 0.2  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Customer profiles/verification/duplicate resolution, carts, online orders and reservations, delivery areas/fees, cancellation, customer notifications, loyalty points, complaints, picking, delivery/pickup, failed-delivery returns, disputes and uncollected pickup orders.  
**Depends on:** Approved BRS Units 08–09 and 11, WEB-001–WEB-026, DLV-001–DLV-019, CRM-CUS/LOY/CMP requirements, P31–P40, ADR/ORD/DLV decisions, TD-03, TD-04, TD-05, TD-09, TD-13, TD-14, TD-19, TD-20 and TD-21.

> This is a logical/physical table specification for review, not executable DDL, EF Core code or a migration. It does not add saved customer addresses, guest checkout, order splitting, customer-selected delivery time, automatic product substitution, a second delivery attempt, or automatic refund on dispute.

## 1. Shared rules and ownership

1. Every PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
2. Central owns customer identity/profile, online order lifecycle, delivery-area/fee policies, loyalty rules/ledger, complaint management, fulfillment assignments, delivery disputes and pickup non-collection decisions.
3. Branch stores only the minimum assigned-order/customer data needed to execute its own picking, handover and delivery work. Branch/delivery employees cannot search customer profiles.
4. One online order is assigned to exactly one branch. No split fulfillment across branches.
5. An online order cannot be confirmed unless the selected branch is online/available and all requested products/quantities are available.
6. Cart contents and branch may change only before order confirmation/reservation. After confirmation, the customer cannot edit order contents or branch.
7. Central owns the 15-minute online reservation/payment lifecycle. Branch stock reservation acceptance is authoritative for physical stock exclusion.
8. Payment status, order status, fulfillment status, delivery attempt, dispute and refund status are independent.
9. No order may be restored after the 15-minute reservation expires and it is cancelled. A late payment is linked to the original cancelled order, does not reserve stock or start preparation, and follows the approved default refund/Central notification handling.
10. Customer notification channels for order status are website and email only; no SMS. Failed notification delivery does not change order/payment state.
11. Customer delivery disputes have no submission deadline, preserve the original delivery confirmation and require a Central decision; submission alone does not trigger a refund.
12. Loyalty points are credited only after completed sale and confirmed payment; earned points for returned items are reversed proportionally under approved rules; redemption occurs after discounts.
13. All cross-site references are GUID correlations with no cross-database FK.

## 2. Customer profiles, OTP verification and duplicate resolution

### 2.1 `crm.Customers` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CustomerId | uniqueidentifier | No | PK; UUID v4 |
| UserId | uniqueidentifier | No | Unique FK → `auth.Users.UserId`; linked user must have `AccountType = Customer` |
| CustomerNumber | nvarchar(40) | No | Unique stable customer reference |
| FullName | nvarchar(200) | No | Customer display name |
| NormalizedPhone | nvarchar(32) | No | Unique normalized mobile number |
| PhoneVerifiedAtUtc | datetime2(3) | Yes | UTC; required before account activation |
| Email | nvarchar(254) | Yes | Optional email |
| CustomerStatus | tinyint | No | PendingVerification / Active / Suspended / Merged |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique CustomerNumber, unique NormalizedPhone and unique UserId.
- CustomerStatus cannot be Active until PhoneVerifiedAtUtc is populated.
- Customer phone is the unique customer identifier. Existing duplicates are resolved centrally; no duplicate new account is allowed.
- No saved address columns/table are introduced. Delivery address is stored per order.
- Do not duplicate passwords or authentication tokens in Customers; customer authentication uses the shared `auth.Users` Identity store. `crm.Customers` is business-profile data only.
- The linked `auth.Users.AccountType` must be Customer; one account cannot also have an `org.Employees` profile.

### 2.2 `crm.CustomerPhoneVerifications` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CustomerPhoneVerificationId | uniqueidentifier | No | PK; UUID v4 |
| CustomerId | uniqueidentifier | No | FK → Customers; verification belongs to a pending customer account |
| PhoneNumber | nvarchar(32) | No | Normalized target phone |
| OtpHash | varbinary(64) | No | One-way verifier; never plaintext OTP |
| ProviderReference | nvarchar(150) | Yes | OTP delivery provider reference |
| IssuedAtUtc | datetime2(3) | No | UTC |
| ExpiresAtUtc | datetime2(3) | No | UTC |
| VerifiedAtUtc | datetime2(3) | Yes | UTC |
| AttemptCount | int | No | Non-negative |
| VerificationStatus | tinyint | No | Pending / Verified / Expired / Failed / Locked |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Index PhoneNumber + VerificationStatus + ExpiresAtUtc.
- OTP hash only; no plaintext OTP or reusable secret.
- Named row-local CHECKs: `CK_CustomerPhoneVerifications_AttemptCount_NonNegative` (`AttemptCount >= 0`) and `CK_CustomerPhoneVerifications_ExpiryPeriod_Valid` (`ExpiresAtUtc > IssuedAtUtc`); exact predicates in TD-32I §16.
- OTP expiry duration, maximum verification attempts, resend cooldown and resend/rate limits are fixed in application code as constants; they are not editable through Central settings and are not stored as configurable database policy values.
- Customer account becomes Active only after successful verification of the same normalized phone number.

### 2.3 `crm.CustomerDuplicateResolutions` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CustomerDuplicateResolutionId | uniqueidentifier | No | PK; UUID v4 |
| DuplicateCustomerId | uniqueidentifier | No | FK → Customers |
| CanonicalCustomerId | uniqueidentifier | No | FK → Customers |
| ResolutionStatus | tinyint | No | Proposed / Approved / Rejected / Completed |
| Reason | nvarchar(1000) | No | Central review reason |
| DecidedByUserId | uniqueidentifier | Yes | Central actor |
| DecidedAtUtc | datetime2(3) | Yes | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- DuplicateCustomerId must differ from CanonicalCustomerId; named CHECK `CK_CustomerDuplicateResolutions_DifferentCustomers` enforces `DuplicateCustomerId <> CanonicalCustomerId` (TD-32I §16). Merge-cycle prevention and one-canonical-target remain audited transaction rules, not row-local CHECKs.
- A duplicate customer can be merged into only one canonical customer; enforce unique DuplicateCustomerId and prohibit merge cycles.
- No physical deletion or destructive rewrite of historical order/payment/loyalty references. A resolution preserves both identities and records a canonical lookup/merge mapping.
- Central-only operation; all affected customer profile/loyalty links are updated through an audited, transaction-safe process.

## 3. Online carts and orders

### 3.1 `online.Carts` and `CartLines` — Central

**`Carts`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CartId | uniqueidentifier | No | PK; UUID v4 |
| CustomerId | uniqueidentifier | No | FK → crm.Customers |
| SelectedBranchId | uniqueidentifier | Yes | FK → org.Branches; selected branch before confirmation |
| CartStatus | tinyint | No | Active / ConvertedToOrder / Abandoned |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`CartLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CartLineId | uniqueidentifier | No | PK; UUID v4 |
| CartId | uniqueidentifier | No | FK → Carts |
| ProductId | uniqueidentifier | No | Central Product GUID |
| ProductUnitId | uniqueidentifier | No | Central ProductUnit GUID |
| Quantity | decimal(18,3) | No | Positive; unit precision validated |
| AddedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Cart → Lines is 1:N.
- Named row-local CHECK `CK_CartLines_Quantity_Positive` (`Quantity > 0`); exact predicate in TD-32I §17. Unit-precision validation against the referenced ProductUnit is an Application validation; a SQL CHECK cannot inspect another row.
- Customer must be Active and phone-verified to checkout.
- Before confirmation, customer may change items/quantities/selected branch. Every relevant change revalidates stock, branch availability, prices, promotions, delivery fee and minimum order amount.
- Cart price fields are not authoritative snapshots; checkout recalculates using current approved rules.

### 3.2 `online.Orders` and `OrderLines` — Central authoritative; Branch assigned-order projection

**`Orders`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderId | uniqueidentifier | No | PK; UUID v4 |
| OrderNumber | nvarchar(50) | No | Unique human-readable reference |
| CustomerId | uniqueidentifier | No | FK → crm.Customers |
| BranchId | uniqueidentifier | No | FK → org.Branches; exactly one fulfillment branch |
| SourceType | tinyint | No | OnlineStore=1 / BranchCreatedPaidPickup=2 / BranchCreatedUnpaidPickup=3 |
| FulfillmentType | tinyint | No | Delivery / BranchPickup |
| OrderStatus | tinyint | No | PendingPayment / Confirmed / Preparing / Ready / OutForDelivery / Delivered / PickupCompleted / Cancelled / Disputed / Closed |
| CurrencyCode | char(3) | No | JOD for current project |
| SubtotalAmount | decimal(18,3) | No | Pre-discount snapshot |
| DiscountAmount | decimal(18,3) | No | Promotion/coupon discounts |
| DeliveryFeeAmount | decimal(18,3) | No | Snapshot; zero for approved free delivery/pickup |
| LoyaltyRedemptionAmount | decimal(18,3) | No | Points value applied after discounts |
| FinalAmount | decimal(18,3) | No | Final order amount |
| ConfirmedAtUtc | datetime2(3) | Yes | UTC |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`OrderLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderLineId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Unit GUID |
| SKU | nvarchar(60) | No | Historical SKU snapshot |
| ProductName | nvarchar(200) | No | Historical product-name snapshot |
| Quantity | decimal(18,3) | No | Confirmed quantity |
| UnitPrice | decimal(18,3) | No | Approved unit-price snapshot |
| GrossLineAmount | decimal(18,3) | No | Pre-discount line total |
| DiscountAmount | decimal(18,3) | No | Product-level discount snapshot |
| NetLineAmount | decimal(18,3) | No | Line total after product discounts |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Orders exposes alternate keys (OrderId, BranchId) and (OrderId, CustomerId); OrderLines exposes alternate key (OrderId, OrderLineId) for same-order projection and tuple FKs (F-48-02/F-49-03).
- Unique OrderNumber.
- Order → Lines is 1:N; order must contain at least one line.
- One BranchId per order; no split orders.
- Customer and Branch FKs are Central-local.
- Order lines preserve product/unit/name/price/discount snapshots.
- After confirmation, customer cannot change order contents or selected Branch.
- Order status is independent of PaymentTransaction and Refund status.
- Branch receives only orders assigned to that Branch.
- The assigned-order projection includes the order number and status, product details, quantities and approved price snapshots, plus the customer's name and phone number.
- For delivery orders, the projection also includes the delivery address and delivery instructions. Pickup orders receive only the customer contact details needed for handover.
- Branch employees cannot search or browse customer profiles, view unassigned orders, or access the customer's other orders or additional profile data.
- The projection contains only the minimum information needed to prepare, hand over or deliver the assigned order.

### 3.3 `online.OrderStatusHistory` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderStatusHistoryId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| PreviousStatus | tinyint | Yes | Null for initial status |
| NewStatus | tinyint | No | New order status |
| ChangedByUserId | uniqueidentifier | Yes | System/customer/employee actor GUID |
| ChangedAtUtc | datetime2(3) | No | UTC |
| ReasonCode | nvarchar(50) | Yes | Stable reason code |
| Reason | nvarchar(1000) | Yes | Explanation |
| CorrelationId | uniqueidentifier | No | Workflow correlation |

Status transitions are append-only. Payment status is never encoded as an OrderStatus value.

## 4. Reservation, delivery location, fees and store policies

### 4.1 `online.OrderReservations` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderReservationId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| ReservationStatus | tinyint | No | Pending / Accepted / PaymentConfirmed / Released / Expired / Rejected |
| RequestedAtUtc | datetime2(3) | No | UTC |
| ExpiresAtUtc | datetime2(3) | No | OnlineStore: RequestedAtUtc + 15 minutes; BranchCreatedUnpaidPickup: RequestedAtUtc + 5 hours |
| PaymentConfirmedAtUtc | datetime2(3) | Yes | UTC |
| ReleasedAtUtc | datetime2(3) | Yes | UTC |
| ReleaseReason | tinyint | Yes | PaymentExpired / Cancelled / FulfillmentConsumed / CentralDecision |
| OperationId | uniqueidentifier | No | Idempotency key; unique within the OrderReservations authority |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique OrderId; alternate key (OrderReservationId, OrderId); one reservation per confirmed checkout. Reservation lifecycle changes are retained in OrderStatusHistory and synchronization events.
- The expiry deadline is centrally calculated by source: OnlineStore remains exactly 15 minutes; BranchCreatedUnpaidPickup is exactly 5 hours from its reservation request. Branch does not independently extend either deadline.
- BranchCreatedUnpaidPickup is initiated by an authenticated Branch employee. Central creates the authoritative order/reservation; the assigned Branch accepts the physical stock reservation atomically.
- If payment is not confirmed by the applicable expiry, Central cancels the order and sends an idempotent release command to the Branch. A late payment is recorded against the original cancelled order and cannot reactivate it, restore stock, or start fulfillment; it follows the approved late-payment handling path.
- If payment is confirmed in time, the order proceeds to fulfillment; the 15-minute deadline no longer cancels it.
- Late payment is recorded against the original cancelled order, does not restore it or re-reserve stock, and follows the approved refund/Central follow-up path.
- Branch stock reservation acceptance is authoritative for physical stock exclusion. Because Branch creates one StockReservation per OrderLine, the Central OrderReservations header does not store one singular BranchStockReservationId; Branch rows are correlated by OrderReservationId + OrderLineId + SourceBranchId, with no cross-database FK.

### 4.2 `online.OrderDeliveryDetails` — Central; minimal assigned projection to Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderDeliveryDetailId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | Unique FK → Orders |
| DeliveryCityId | uniqueidentifier | Yes | FK → DeliveryCities; required for delivery |
| DeliveryAreaId | uniqueidentifier | Yes | FK → DeliveryAreas; required for delivery |
| AddressDetails | nvarchar(1000) | Yes | Free text street/building/apartment/landmark; required for delivery |
| CustomerContactName | nvarchar(150) | Yes | Minimal fulfillment contact |
| CustomerContactPhone | nvarchar(32) | Yes | Minimal fulfillment contact |
| DeliveryInstructions | nvarchar(500) | Yes | Optional instructions |
| RowVersion | rowversion | No | Concurrency token |

No reusable customer address table is created. The customer selects city/area and enters address details for every order. No customer-selected delivery date or time window exists.

### 4.3 `online.DeliveryCities`, `DeliveryAreas`, `DeliveryFeeRules` and `FreeDeliveryRules` — Central

**`DeliveryCities`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryCityId | uniqueidentifier | No | PK; UUID v4 |
| CityCode | nvarchar(40) | No | Unique code |
| Name | nvarchar(120) | No | City display name |
| IsActive | bit | No | Availability |
| DisplayOrder | int | No | Non-negative |

**`DeliveryAreas`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryAreaId | uniqueidentifier | No | PK; UUID v4 |
| DeliveryCityId | uniqueidentifier | No | FK → DeliveryCities |
| AreaCode | nvarchar(50) | No | Unique within city |
| Name | nvarchar(120) | No | Village/area display name |
| IsActive | bit | No | Availability |
| DisplayOrder | int | No | Non-negative |

**`DeliveryFeeRules`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryFeeRuleId | uniqueidentifier | No | PK; UUID v4 |
| DeliveryAreaId | uniqueidentifier | No | FK → DeliveryAreas |
| FeeAmount | decimal(18,3) | No | Non-negative delivery fee |
| CurrencyCode | char(3) | No | JOD |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current rule |
| RowVersion | rowversion | No | Concurrency token |

**`FreeDeliveryRules`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FreeDeliveryRuleId | uniqueidentifier | No | PK; UUID v4 |
| RuleCode | nvarchar(60) | No | Unique code |
| DeliveryAreaId | uniqueidentifier | Yes | Null = all areas; otherwise FK → DeliveryAreas |
| ConditionType | tinyint | No | MinimumOrderAmount=1, Campaign=2, ProductCategory=3, SpecificProduct=4 |
| ConditionPayload | nvarchar(max) | No | Version-1 JSON condition envelope (`schemaVersion=1`); `free-delivery-rule/v1` validated against ConditionType; maximum 8,192 bytes; contract in TD-32I §16 |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | No | UTC |
| IsActive | bit | No | Current rule |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- DeliveryCity → DeliveryAreas is 1:N.
- DeliveryAreas exposes alternate key (DeliveryAreaId, DeliveryCityId); the OrderDeliveryDetails composite FK (DeliveryCityId, DeliveryAreaId) → DeliveryAreas (DeliveryAreaId, DeliveryCityId) proves a selected area belongs to the selected city when both columns are populated (F-48-02, owner-approved 2026-12-09).
- DeliveryArea → DeliveryFeeRules is 1:N effective-dated history.
- Named row-local CHECKs: `CK_DeliveryFeeRules_FeeAmount_NonNegative` (`FeeAmount >= 0`), `CK_DeliveryFeeRules_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`) and `CK_FreeDeliveryRules_EffectivePeriod_Valid` (`EffectiveToUtc > EffectiveFromUtc`); exact predicates in TD-32I §17. Delivery-fee period overlap remains an Application transaction contract.
- FreeDeliveryRules are centrally defined and may target one area or all areas.
- Exactly one effective delivery fee applies to the selected area unless a valid free-delivery rule makes the fee zero.
- Free delivery is centrally controlled; the website does not invent free-delivery conditions.
- `ConditionPayload` is a version-1 JSON object (`schemaVersion`, `conditionType`, `condition`) validated by the strict `free-delivery-rule/v1` Application schema against the selected `ConditionType` allowlist; maximum 8,192 bytes. Named CHECKs: `CK_FreeDeliveryRules_ConditionPayload_IsJson` and `CK_FreeDeliveryRules_ConditionPayload_Size` (exact predicates in TD-32I §16). It is never executable code, SQL or an arbitrary expression.

### 4.4 `online.StorePolicies` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StorePolicyId | uniqueidentifier | No | PK; UUID v4 |
| Version | bigint | No | Monotonic Central version |
| MinimumOrderAmount | decimal(18,3) | No | Uniform minimum across all areas |
| CurrencyCode | char(3) | No | JOD |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current approved policy |
| ApprovedByUserId | uniqueidentifier | No | Central actor |
| ApprovedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

Minimum order value is uniform across cities/areas. Confirmation is blocked below the effective centrally approved amount. Named row-local CHECK `CK_StorePolicies_MinimumOrderAmount_NonNegative` (`MinimumOrderAmount >= 0`); exact predicate in TD-32I §17.

**Physical actor relationship (owner-approved 2026-12-01):** `ApprovedByUserId` is a local Central-database FK to `auth.Users.UserId` with restrictive delete behavior. The approving account must be an active Employee account with the required policy-approval permission; enforce the account/profile/permission condition in the Application Layer. Do not create a cross-database actor reference.

## 5. Order cancellation and fulfillment exceptions

### 5.1 `online.OrderCancellationRequests`, `OrderCancellationDecisions` and `OrderCancellationDecisionLines`

**`OrderCancellationRequests`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderCancellationRequestId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| RequestedByCustomerId | uniqueidentifier | Yes | Customer GUID if customer initiated |
| RequestedByUserId | uniqueidentifier | Yes | Employee/system actor if internally initiated |
| RequestedAtUtc | datetime2(3) | No | UTC |
| CancellationStage | tinyint | No | BeforePreparation / AfterPreparationStarted |
| Reason | nvarchar(1000) | No | Required reason |
| RequestStatus | tinyint | No | Submitted / Approved / Rejected |
| RowVersion | rowversion | No | Concurrency token |

**`OrderCancellationDecisions`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderCancellationDecisionId | uniqueidentifier | No | PK; UUID v4 |
| OrderCancellationRequestId | uniqueidentifier | No | FK → OrderCancellationRequests |
| Decision | tinyint | No | Approve / Reject |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**`OrderCancellationDecisionLines`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderCancellationDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| OrderCancellationDecisionId | uniqueidentifier | No | FK → OrderCancellationDecisions |
| OrderLineId | uniqueidentifier | No | FK → OrderLines |
| ProductDisposition | tinyint | No | AwaitBranchReturnInspection / ReturnToSellableAfterInspection / Quarantine / OtherApprovedDisposition |
| Quantity | decimal(18,3) | No | Affected quantity |
| Reason | nvarchar(500) | Yes | Line-specific reason |

Cancellation before preparation requires Central approval. Cancellation after preparation begins also requires a Central decision for each affected product's disposition. Products are not automatically returned to sellable stock.

**Order-line ownership contract (F-48-02, owner-approved 2026-12-09):** neither `OrderCancellationDecisions` nor `OrderCancellationDecisionLines` carries an `OrderId` column, so the rule that `OrderCancellationDecisionLines.OrderLineId` belongs to the order identified by the parent decision chain (decision → request → order) cannot be expressed as a composite FK with existing columns. It is an atomic Application validation inside the decision-creation transaction, with negative and concurrency tests for a decision line referencing an order line of a foreign order. No column is added.

### 5.2 `fulfillment.FulfillmentTasks`, `FulfillmentExceptions`, `FulfillmentExceptionDecisions` and `FulfillmentExceptionDecisionLines`

**`FulfillmentTasks`** — Central assignment; Branch assigned-work projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FulfillmentTaskId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| TaskType | tinyint | No | Picking / Delivery / Pickup; one Picking task and exactly one terminal task (Delivery for Delivery orders, Pickup for BranchPickup orders) |
| TaskStatus | tinyint | No | Assigned / InProgress / Blocked / Completed / Cancelled |
| AssignedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Task cardinality and constraints**
- Each order has exactly one `Picking` task and exactly one terminal task: `Delivery` for Delivery orders or `Pickup` for BranchPickup orders, created only after the order is paid/confirmed and the Branch stock reservation is accepted.
- Enforce UNIQUE `(OrderId, TaskType)`; `BranchId` on every task must equal the order's assigned BranchId, proven by composite FK `(OrderId, BranchId)` → `Orders (OrderId, BranchId)` (F-48-02, owner-approved 2026-12-09). A task type inconsistent with the order's FulfillmentType is rejected by Central Application validation.
- Atomic task-creation contract (F-48-03, owner-approved 2026-12-09): when a paid order is accepted for fulfillment, one Central transaction creates exactly the two required task rows — one `Picking` task and one terminal `Delivery`/`Pickup` task matching `FulfillmentType`, both on the order's assigned Branch. Required-task existence and type matching cannot be expressed as row-local CHECKs (a row cannot inspect sibling rows); negative tests cover a missing task, duplicate tasks and a mismatched terminal task type.
- Picking execution references only the Picking task; delivery assignment/attempt references only the Delivery task; pickup handover references only the Pickup task. Retries reuse the same task/OperationId and do not create duplicate tasks.

**`FulfillmentExceptions`** — Branch fact; Central review copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FulfillmentExceptionId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| FulfillmentTaskId | uniqueidentifier | No | Task GUID |
| OrderLineId | uniqueidentifier | No | Central order line GUID |
| ExceptionType | tinyint | No | Unavailable / Damaged / BarcodeMismatch / Other |
| AffectedQuantity | decimal(18,3) | No | Positive quantity |
| ReportedByEmployeeId | uniqueidentifier | No | Branch employee |
| ReportedAtUtc | datetime2(3) | No | UTC |
| Description | nvarchar(1000) | Yes | Details |
| ExceptionStatus | tinyint | No | Submitted / UnderCentralReview / Resolved |

**`FulfillmentExceptionDecisions`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FulfillmentExceptionDecisionId | uniqueidentifier | No | PK; UUID v4 |
| FulfillmentExceptionId | uniqueidentifier | No | Central exception GUID |
| Decision | tinyint | No | ApproveResolution=1, RejectResolution=2 |
| Reason | nvarchar(1000) | No | Required |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**`FulfillmentExceptionDecisionLines`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FulfillmentExceptionDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| FulfillmentExceptionDecisionId | uniqueidentifier | No | FK → FulfillmentExceptionDecisions |
| OrderLineId | uniqueidentifier | No | FK → Central OrderLines |
| ApprovedOutcome | tinyint | No | RemoveAffectedQuantity=1, ContinueAvailableQuantity=2; substitution is never permitted |
| Quantity | decimal(18,3) | No | Affected quantity |
| Reason | nvarchar(500) | Yes | Line-specific explanation |

**Rules**
- Branch stops preparation of the affected order/line and refers the issue to Central.
- Neither Branch nor system proposes or applies a substitute.
- Central decision is sent to Branch as an authenticated command; Branch executes only the approved outcome and reports acknowledgement.
- Order status remains separate from payment/refund status.

## 6. Customer notifications

### 6.1 `online.OrderNotifications` and `NotificationDeliveryAttempts` — Central

**`OrderNotifications`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| OrderNotificationId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| CustomerId | uniqueidentifier | No | FK → Customers |
| NotificationType | tinyint | No | OrderConfirmed=1, Preparing=2, ReadyForPickup=3, OutForDelivery=4, Delivered=5, PickupCompleted=6, Cancelled=7 |
| Channel | tinyint | No | Website / Email only |
| Subject | nvarchar(200) | Yes | Email subject where applicable |
| MessageReference | nvarchar(300) | No | Template/content reference |
| CreatedAtUtc | datetime2(3) | No | UTC |
| NotificationStatus | tinyint | No | Pending / Sent / Failed |

**`NotificationDeliveryAttempts`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| NotificationDeliveryAttemptId | uniqueidentifier | No | PK; UUID v4 |
| OrderNotificationId | uniqueidentifier | No | FK → OrderNotifications |
| AttemptNumber | int | No | Positive sequence |
| AttemptedAtUtc | datetime2(3) | No | UTC |
| DeliveryStatus | tinyint | No | Sent / Failed |
| ProviderReference | nvarchar(150) | Yes | Email provider reference |
| FailureReason | nvarchar(500) | Yes | Sanitized failure |

**Constraints**
- Order → notifications is 1:N; notification → attempts is 1:N.
- Composite FK `(OrderId, CustomerId)` → `Orders (OrderId, CustomerId)`: the notification customer is the order customer (F-48-02, owner-approved 2026-12-09); `CustomerId` keeps its plain FK → `crm.Customers`.
- Named row-local CHECK `CK_NotificationDeliveryAttempts_AttemptNumber_Positive` (`AttemptNumber > 0`); exact predicate in TD-32I §17.
- Channel allowlist is Website and Email. SMS is prohibited for customer order-status notifications.
- Delivery failure does not change OrderStatus or PaymentTransaction status.

## 7. Customer loyalty and points

### 7.1 `crm.LoyaltyProgramRules` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoyaltyProgramRuleId | uniqueidentifier | No | PK; UUID v4 |
| Version | bigint | No | Monotonic version |
| EarningRulePayload | nvarchar(max) | No | Centrally configured earn calculation and eligible-spend basis; version-1 JSON envelope (`schemaVersion=1`), `loyalty-earn-rules/v1`, maximum 16,384 bytes; contract in TD-32I §16 |
| RedemptionRulePayload | nvarchar(max) | No | Centrally configured redemption value, minimum and limits; version-1 JSON envelope (`schemaVersion=1`), `loyalty-redemption-rules/v1`, maximum 16,384 bytes; contract in TD-32I §16 |
| PointsValidityDays | int | No | Centrally defined validity period |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current rule |
| ApprovedByUserId | uniqueidentifier | No | Central actor |
| ApprovedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique Version; PointsValidityDays > 0.
- Structured rule payloads are schema-validated and versioned; do not hardcode earning/redemption rates in invoice code.
- Named CHECKs for this table: `CK_LoyaltyProgramRules_EarningRulePayload_IsJson`, `CK_LoyaltyProgramRules_EarningRulePayload_Size`, `CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson`, `CK_LoyaltyProgramRules_RedemptionRulePayload_Size`, `CK_LoyaltyProgramRules_PointsValidityDays_Positive` (`PointsValidityDays > 0`) and `CK_LoyaltyProgramRules_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`); exact predicates in TD-32I §16.
- Rule version applied is snapshotted in every loyalty transaction.
- Points apply after discounts. Customers may earn points from completed, paid Branch POS and Online Store sales under Central rules. Redemption is Online Store only; Branch POS redemption is disabled in this release.

### 7.2 `crm.LoyaltyAccounts` — Central; restricted Branch projection where required

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoyaltyAccountId | uniqueidentifier | No | PK; UUID v4 |
| CustomerId | uniqueidentifier | No | Unique FK → Customers |
| AccountStatus | tinyint | No | Active / Suspended |
| CurrentPointsBalance | decimal(18,3) | No | Cached projection; ledger remains source of truth |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique CustomerId; one loyalty account per customer.
- Balance is reconciled from the immutable point ledger and lot allocations; never treat it as independent authority.

### 7.3 `crm.LoyaltyPointTransactions` — Central authoritative; Branch durable event for approved Offline POS

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoyaltyPointTransactionId | uniqueidentifier | No | PK; generated at origin and preserved centrally |
| LoyaltyAccountId | uniqueidentifier | No | Loyalty account GUID |
| TransactionType | tinyint | No | Earn / Redeem / Expire / EarnReversal / RedeemReversal / Adjustment |
| PointsDelta | decimal(18,3) | No | Signed points change |
| MonetaryValue | decimal(18,3) | Yes | Monetary value for redemption/adjustment where applicable |
| SourceType | tinyint | No | POSInvoice / OnlineOrder / SalesReturn / Expiry / CentralAdjustment |
| SourceTransactionId | uniqueidentifier | No | Invoice/order/return GUID |
| RuleVersion | bigint | No | Loyalty rule version applied |
| OccurredAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Idempotency key; unique within the LoyaltyPointTransactions authority |
| Reason | nvarchar(500) | Yes | Required for adjustment/reversal exception |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Central authoritative rows: local NO ACTION FK `LoyaltyAccountId` → `crm.LoyaltyAccounts.LoyaltyAccountId` (F-49-01). A Branch durable pending event keeps its Central account GUID as correlation data validated atomically at Central posting; Branch has no local loyalty account store.
- Closed `SourceType` map (numeric codes per TD-34 `LoyaltySourceType`): `POSInvoice=1` → Branch `sales.SalesInvoices`/`sales.SalesInvoiceLines` and their Central synchronized history; `OnlineOrder=2` → Central `online.Orders`/`online.OrderLines`; `SalesReturn=3` → Branch `sales.SalesReturns` and its Central synchronized copy; `Expiry=4` and `CentralAdjustment=5` are internal events with no external source row. `SourceTransactionId` is a typed correlation validated atomically in the posting transaction — no universal polymorphic FK, no typed FK column and no new column (F-49-01, owner-approved 2026-12-09).

### 7.4 `crm.LoyaltyPointLots` and `LoyaltyPointLotAllocations` — Central

**`LoyaltyPointLots`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoyaltyPointLotId | uniqueidentifier | No | PK; UUID v4 |
| EarnTransactionId | uniqueidentifier | No | Unique FK → earning LoyaltyPointTransactions |
| LoyaltyAccountId | uniqueidentifier | No | FK → LoyaltyAccounts |
| EarnedPoints | decimal(18,3) | No | Positive earned points |
| RemainingPoints | decimal(18,3) | No | Current lot balance projection |
| EarnedAtUtc | datetime2(3) | No | UTC |
| ExpiresAtUtc | datetime2(3) | No | UTC expiry from applied rule |
| LotStatus | tinyint | No | Active / PartiallyConsumed / Exhausted / Expired / Reversed |
| RowVersion | rowversion | No | Concurrency token |

**`LoyaltyPointLotAllocations`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoyaltyPointLotAllocationId | uniqueidentifier | No | PK; UUID v4 |
| LoyaltyPointLotId | uniqueidentifier | No | FK → LoyaltyPointLots |
| LoyaltyPointTransactionId | uniqueidentifier | No | FK → LoyaltyPointTransactions |
| LoyaltyAccountId | uniqueidentifier | No | FK → crm.LoyaltyAccounts; same-account helper so lot, allocation and consuming transaction belong to one account (F-49-02, owner-approved 2026-12-09) |
| AllocatedPoints | decimal(18,3) | No | Positive allocated amount |
| AllocationType | tinyint | No | Redeem / Restore / Reverse |
| AllocatedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Idempotency key |

**Constraints and rules**
- Unique EarnTransactionId on LoyaltyPointLots.
- Unique LoyaltyPointTransactionId + LoyaltyPointLotId + AllocationType on LoyaltyPointLotAllocations; idempotency is enforced by the parent LoyaltyPointTransactions.OperationId.
- Same-account ownership (F-49-02, owner-approved 2026-12-09): alternate key `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` and alternate key `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)`; composite FKs from the allocation `(LoyaltyPointLotId, LoyaltyAccountId)` → `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` and `(LoyaltyPointTransactionId, LoyaltyAccountId)` → `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` prove lot, allocation and consuming transaction belong to the same loyalty account. `EarnTransactionId` must reference an Earn transaction and `AllocationType` must be compatible with the parent transaction type; both are cross-row rules validated atomically in the posting transaction (a row-local CHECK cannot inspect the referenced row).
- Named row-local CHECKs: `CK_LoyaltyPointLots_EarnedPoints_Positive` (`EarnedPoints > 0`), `CK_LoyaltyPointLots_RemainingPoints_Bounded` (`RemainingPoints >= 0 AND RemainingPoints <= EarnedPoints`), `CK_LoyaltyPointLots_ExpiryPeriod_Valid` (`ExpiresAtUtc > EarnedAtUtc`) and `CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive` (`AllocatedPoints > 0`); exact predicates in TD-32I §16. Allocation/expiry totals remain transaction contracts.
- Customer → LoyaltyAccount is 1:0..1.
- Account → PointTransactions is 1:N.
- Earn transaction creates one point lot with expiry based on the rule version used.
- Redeem transaction allocates against one or more non-expired lots; expired lots cannot be redeemed.
- Expiry posts an immutable Expire transaction and consumes the remaining points in the lot.
- Return of goods creates an EarnReversal proportional to the returned value under the approved rules. Previously redeemed points are handled according to the approved refund/return policy and recorded as separate RedeemReversal/adjustment transactions; no ledger row is rewritten.
- Points are credited only after completed sale and trusted payment confirmation.
- Offline Branch POS earning events are durably recorded as pending facts and reconciled idempotently; they do not increase the redeemable balance until Central validates and posts them. Branch POS cannot redeem points.

## 8. Customer complaints

### 8.1 `crm.CustomerComplaints` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CustomerComplaintId | uniqueidentifier | No | PK; UUID v4 |
| ComplaintNumber | nvarchar(50) | No | Unique reference number |
| CustomerId | uniqueidentifier | No | FK → Customers |
| RelatedOrderId | uniqueidentifier | Yes | Optional FK → online.Orders |
| ComplaintCategory | tinyint | No | ProductQuality=1, MissingOrIncorrectItems=2, DeliveryOrPickup=3, PaymentOrRefund=4, OrderCancellation=5, CustomerService=6, Other=7 |
| Description | nvarchar(2000) | No | Complaint details |
| ComplaintStatus | tinyint | No | New / Assigned / InProgress / WaitingCustomer / Resolved / Closed |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| ClosedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Composite FK `(RelatedOrderId, CustomerId)` → `online.Orders(OrderId, CustomerId)` when `RelatedOrderId` is populated: the referenced order belongs to the same customer; `CustomerId` keeps its plain FK → `crm.Customers` (F-49-03, owner-approved 2026-12-09).
- `CreatedByUserId` is a Central-local NO ACTION FK → `auth.Users(UserId)` (F-49-04).

### 8.2 `crm.ComplaintAssignments` and `ComplaintActions` — Central

**`ComplaintAssignments`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ComplaintAssignmentId | uniqueidentifier | No | PK; UUID v4 |
| CustomerComplaintId | uniqueidentifier | No | FK → CustomerComplaints |
| AssignedEmployeeId | uniqueidentifier | No | Central responsible employee |
| AssignedByUserId | uniqueidentifier | No | Central actor |
| AssignedAtUtc | datetime2(3) | No | UTC |
| UnassignedAtUtc | datetime2(3) | Yes | UTC |
| AssignmentReason | nvarchar(500) | Yes | Optional |

**`ComplaintActions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ComplaintActionId | uniqueidentifier | No | PK; UUID v4 |
| CustomerComplaintId | uniqueidentifier | No | FK → CustomerComplaints |
| ComplaintAssignmentId | uniqueidentifier | Yes | FK → active/relevant assignment |
| ActionType | tinyint | No | Note / StatusChanged / Contacted / Resolved / Reopened / Closed |
| ActionDescription | nvarchar(2000) | No | Action/note |
| PreviousStatus | tinyint | Yes | Previous status |
| NewStatus | tinyint | Yes | New status |
| ActorUserId | uniqueidentifier | No | Central actor |
| OccurredAtUtc | datetime2(3) | No | UTC |

**Constraints**
- ComplaintNumber unique.
- Complaint → Assignments and Actions are 1:N.
- Current responsible employee is the latest active assignment; assignment history remains preserved.
- Named row-local CHECK `CK_ComplaintAssignments_UnassignedAfterAssigned` (`UnassignedAtUtc IS NULL OR UnassignedAtUtc > AssignedAtUtc`); exact predicate in TD-32I §16.
- At most one active assignment per complaint is database-enforced by filtered unique index `UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL` on `ComplaintAssignments` (F-49-03, owner-approved 2026-12-09); a reassignment closes the previous row first in the same transaction.
- Alternate key `ComplaintAssignments (ComplaintAssignmentId, CustomerComplaintId)` and composite FK from `ComplaintActions (ComplaintAssignmentId, CustomerComplaintId)` prove the optional assignment belongs to the same complaint (F-49-03).
- `ComplaintAssignments.AssignedEmployeeId` is a Central-local NO ACTION FK → `org.Employees(EmployeeId)`; `AssignedByUserId` and `ComplaintActions.ActorUserId` are Central-local NO ACTION FKs → `auth.Users(UserId)` (F-49-04).
- Complaint management is Central-only; Branch employees cannot browse customer profiles or complaints.

## 9. Picking and order preparation

### 9.1 `fulfillment.PickingSessions` and `PickingLines` — Branch

**`PickingSessions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickingSessionId | uniqueidentifier | No | PK; UUID v4 |
| FulfillmentTaskId | uniqueidentifier | No | Central task GUID; no cross-db FK |
| OrderId | uniqueidentifier | No | Central order GUID; no cross-db FK |
| PickedByEmployeeId | uniqueidentifier | No | Branch employee |
| StartedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| SessionStatus | tinyint | No | Started / InProgress / Blocked / Completed |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- UNIQUE `FulfillmentTaskId`; one PickingSession per Picking task.
- Index (OrderId, StartedAtUtc).

**`PickingLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickingLineId | uniqueidentifier | No | PK; UUID v4 |
| PickingSessionId | uniqueidentifier | No | FK → PickingSessions |
| OrderLineId | uniqueidentifier | No | Central order line GUID |
| OrderedProductId | uniqueidentifier | No | Ordered product GUID |
| OrderedQuantity | decimal(18,3) | No | Ordered quantity |
| PickedProductId | uniqueidentifier | Yes | Actual scanned product GUID; only equal match can be accepted |
| PickedQuantity | decimal(18,3) | No | Actual picked quantity |
| LineStatus | tinyint | No | Pending / Matched / Mismatch / Unavailable / Completed |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- UNIQUE (PickingSessionId, OrderLineId); local FK to PickingSessions.
- OrderLineId is a Central order-line correlation GUID, not a cross-database FK.
- Named row-local CHECK `CK_PickingLines_PickedQuantity_Bounded` (`PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity`); exact predicate in TD-32I §17. Shortage/overage resolution and LineStatus transitions remain Application/transaction contracts.

### 9.2 `fulfillment.PickingLineScans` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickingLineScanId | uniqueidentifier | No | PK; UUID v4 |
| PickingLineId | uniqueidentifier | No | FK → PickingLines |
| ScannedBarcode | nvarchar(64) | No | Exact scanned value |
| ResolvedProductId | uniqueidentifier | Yes | Product identified by barcode |
| ScanResult | tinyint | No | Match / Mismatch / UnknownBarcode |
| ScannedByEmployeeId | uniqueidentifier | No | Branch employee |
| ScannedAtUtc | datetime2(3) | No | UTC |

**Constraints**
- Local FK to PickingLines; index (PickingLineId, ScannedAtUtc); retain every scan attempt.
- Named row-local CHECK `CK_PickingLineScans_ScannedBarcode_NotEmpty` (`LEN(LTRIM(RTRIM(ScannedBarcode))) > 0`); exact predicate in TD-32I §17.
- PickingSession → Lines → Scans is 1:N.
- A mismatch or unknown barcode is rejected and cannot be recorded as the ordered product.
- Ordered and actual picked product/quantity remain visible for Central review.
- No substitute product is selected automatically or by Branch employee.

## 10. Delivery shift coordination, assignment and single attempt

### 10.1 `fulfillment.DeliveryShiftCoordinators` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryShiftCoordinatorId | uniqueidentifier | No | PK; UUID v4 |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| ShiftDate | date | No | Branch-local shift date |
| ShiftCode | nvarchar(30) | No | Stable shift identifier |
| CoordinatorEmployeeId | uniqueidentifier | No | Central-appointed employee |
| AppointedByUserId | uniqueidentifier | No | Central actor |
| AppointedAtUtc | datetime2(3) | No | UTC |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique BranchId + ShiftDate + ShiftCode + EffectiveFromUtc.
- Only Central appoints/changes the coordinator. Coordinator may assign delivery tasks but cannot administer users, prices, inventory, policies or permissions.

### 10.2 `fulfillment.DeliveryAssignments` — Central; assigned-task projection to Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryAssignmentId | uniqueidentifier | No | PK; UUID v4 |
| FulfillmentTaskId | uniqueidentifier | No | FK → Central FulfillmentTasks |
| DeliveryShiftCoordinatorId | uniqueidentifier | No | FK → DeliveryShiftCoordinators |
| DeliveryEmployeeId | uniqueidentifier | No | Assigned employee GUID |
| AssignedByCoordinatorId | uniqueidentifier | No | Coordinator GUID |
| AssignedAtUtc | datetime2(3) | No | UTC |
| AssignmentStatus | tinyint | No | Assigned / Accepted / InProgress / Completed / Cancelled |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- At most one active assignment per FulfillmentTask; assignment history is preserved when coordinator or delivery employee changes.
- Same-Branch assignment contract (F-48-02, owner-approved 2026-12-09): `DeliveryAssignments` carries no `BranchId` column, so the rule that the assigned task and the coordinating `DeliveryShiftCoordinator` belong to the order's single assigned Branch cannot be expressed as a composite FK with existing columns. It is an atomic Application validation inside the assignment transaction, with negative and concurrency tests for assigning a coordinator/task of a foreign Branch. No column is added.

### 10.3 `fulfillment.DeliveryAttempts` — Branch execution; Central synchronized

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryAttemptId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | Central order GUID |
| DeliveryAssignmentId | uniqueidentifier | No | Central assignment GUID |
| AttemptNumber | tinyint | No | Must equal 1 |
| AttemptStatus | tinyint | No | Delivered / Failed |
| AttemptedAtUtc | datetime2(3) | No | UTC |
| RecordedByEmployeeId | uniqueidentifier | No | Delivery employee |
| FailureReason | nvarchar(1000) | Yes | Required if failed |
| OperationId | uniqueidentifier | No | Idempotency key |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique OrderId; exactly one delivery attempt per order.
- AttemptNumber check = 1. Technical retries use the same OperationId and cannot create a second customer attempt.
- A failed attempt triggers return-to-branch workflow; no further delivery attempt is scheduled.

### 10.4 Delivery completion recording — part of `fulfillment.DeliveryAttempts`

The delivery employee records the final `AttemptStatus`, `AttemptedAtUtc`, `RecordedByEmployeeId`, and (when failed) `FailureReason` directly on the single `DeliveryAttempts` row. This is the complete operational record for the attempt.

No separate delivery-proof/evidence table, photo, document, OTP, electronic signature, or proof upload is required or stored. A successful delivery is recorded by the authorized employee as `AttemptStatus = Delivered`; a failed delivery records the reason and starts the failed-delivery return workflow.

## 11. Pickup handover, failed delivery returns and disputes

### 11.1 `fulfillment.PickupHandovers` — Branch execution; Central synchronized

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickupHandoverId | uniqueidentifier | No | PK; UUID v4 |
| FulfillmentTaskId | uniqueidentifier | No | Central task GUID |
| OrderId | uniqueidentifier | No | Central order GUID |
| HandedOverByEmployeeId | uniqueidentifier | No | Branch employee |
| CustomerIdentityVerified | bit | No | Must be true before handover |
| VerificationMethod | tinyint | No | ManualDocumentOrIdentityCheck; no OTP/e-signature |
| HandedOverAtUtc | datetime2(3) | No | UTC |
| HandoverStatus | tinyint | No | Completed / Rejected |
| Notes | nvarchar(500) | Yes | Optional |

**Constraints and indexes**
- UNIQUE FulfillmentTaskId and UNIQUE OrderId; one final handover per Pickup task/order.

### 11.2 `fulfillment.FailedDeliveryReturns`, `FailedDeliveryReturnLines` and `DeliveryReturnInspections` — Branch

**`FailedDeliveryReturns`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FailedDeliveryReturnId | uniqueidentifier | No | PK; UUID v4 |
| DeliveryAttemptId | uniqueidentifier | No | FK → local DeliveryAttempts |
| OrderId | uniqueidentifier | No | Central order GUID |
| ReceivedByEmployeeId | uniqueidentifier | No | Branch employee |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| ReturnStatus | tinyint | No | Expected / Received / InspectionPending / Inspected / Closed |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- UNIQUE DeliveryAttemptId; local FK to DeliveryAttempts. One failed delivery attempt can create at most one failed-delivery return header.

**`FailedDeliveryReturnLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| FailedDeliveryReturnLineId | uniqueidentifier | No | PK; UUID v4 |
| FailedDeliveryReturnId | uniqueidentifier | No | FK → FailedDeliveryReturns |
| OrderLineId | uniqueidentifier | No | Central order line GUID |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Unit GUID |
| ReturnedQuantity | decimal(18,3) | No | Actual quantity returned to branch |

**Constraints and indexes**
- UNIQUE (FailedDeliveryReturnId, OrderLineId); local FK to FailedDeliveryReturns. OrderLineId remains a Central order-line correlation GUID.
- Named row-local CHECK `CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive` (`ReturnedQuantity > 0`); exact predicate in TD-32I §17.

**`DeliveryReturnInspections`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryReturnInspectionId | uniqueidentifier | No | PK; UUID v4 |
| FailedDeliveryReturnLineId | uniqueidentifier | No | FK → FailedDeliveryReturnLines |
| InspectionOutcome | tinyint | No | Sellable / QuarantineOrReview / DamagedOrExpired |
| InspectedByEmployeeId | uniqueidentifier | No | Authorized Branch inspector |
| InspectedAtUtc | datetime2(3) | No | UTC |
| Notes | nvarchar(1000) | Yes | Inspection details |
| InventoryMovementId | uniqueidentifier | Yes | Local stock movement when returned to sellable stock |
| InventoryQuarantineId | uniqueidentifier | Yes | Local quarantine when isolated |

**Constraints and indexes**
- Local FK to FailedDeliveryReturnLines; index (FailedDeliveryReturnLineId, InspectedAtUtc).
- Optional Branch-local NO ACTION FKs when populated: `InventoryMovementId` → `inventory.InventoryMovements.InventoryMovementId` and `InventoryQuarantineId` → `inventory.InventoryQuarantines.InventoryQuarantineId` (exact Branch PK targets per TD-18; F-48-01, owner-approved 2026-12-09). No Central synchronized copy of this table exists; any future copy must reference only same-database Central projections by `(SourceBranchId, SourceRecordId)` and never a cross-database FK.
- This table has no inspected-quantity column, so the F-48-04 inspected-quantity predicate does not apply here. The similarly named POS predicate `sales.SalesReturnInspections.InspectedQuantity > 0` is already covered by `CK_SalesReturnInspections_InspectedQuantity_Positive` (TD-32G §20). Full returned-quantity inspection coverage is a cross-row transaction contract, not a row-local CHECK (TD-32I §17).

**Rules**
- Exactly one failed delivery attempt is permitted.
- Goods return to the responsible Branch and enter pending inspection.
- No returned goods become sellable automatically. Inspection and Inventory disposition rules apply.

### 11.3 `fulfillment.DeliveryDisputes` and `DeliveryDisputeDecisions` — Central

**`DeliveryDisputes`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryDisputeId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| DeliveryAttemptId | uniqueidentifier | No | Delivery attempt GUID |
| CustomerId | uniqueidentifier | No | FK → Customers |
| DisputeDescription | nvarchar(2000) | No | Customer dispute |
| SubmittedAtUtc | datetime2(3) | No | UTC; no deadline |
| DisputeStatus | tinyint | No | Submitted / UnderReview / Accepted / Rejected / Closed |
| RowVersion | rowversion | No | Concurrency token |

**`DeliveryDisputeDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| DeliveryDisputeDecisionId | uniqueidentifier | No | PK; UUID v4 |
| DeliveryDisputeId | uniqueidentifier | No | FK → DeliveryDisputes |
| Decision | tinyint | No | Accept / Reject |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**Rules**
- Composite FK `(OrderId, CustomerId)` → `Orders (OrderId, CustomerId)`: the dispute customer is the order customer (F-48-02, owner-approved 2026-12-09); `CustomerId` keeps its plain FK → `crm.Customers`.
- No customer objection deadline is applied.
- Original delivery attempt, assignment, employee and timestamp remain unchanged.
- Dispute submission alone does not create a refund. Refund requires a separate approved Payments workflow.

## 12. Paid pickup orders not collected

### 12.1 `fulfillment.PickupRetentionPolicies` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickupRetentionPolicyId | uniqueidentifier | No | PK; UUID v4 |
| Version | bigint | No | Monotonic policy version |
| RetentionDurationValue | int | No | Positive duration value |
| RetentionDurationUnit | tinyint | No | Hours / Days |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current policy |
| ApprovedByUserId | uniqueidentifier | No | Central actor |
| ApprovedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Named row-local CHECK `CK_PickupRetentionPolicies_RetentionDurationValue_Positive` (`RetentionDurationValue > 0`); exact predicate in TD-32I §17.

### 12.2 `fulfillment.PickupNonCollectionCases` and `PickupNonCollectionDecisions` — Central

**`PickupNonCollectionCases`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickupNonCollectionCaseId | uniqueidentifier | No | PK; UUID v4 |
| OrderId | uniqueidentifier | No | FK → Orders |
| PickupRetentionPolicyId | uniqueidentifier | No | FK → PickupRetentionPolicies |
| PaidAtUtc | datetime2(3) | No | UTC |
| RetentionExpiresAtUtc | datetime2(3) | No | Calculated from centrally approved policy |
| CaseStatus | tinyint | No | Waiting / AwaitingCentralDecision / Decided / Closed |
| RowVersion | rowversion | No | Concurrency token |

**`PickupNonCollectionDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PickupNonCollectionDecisionId | uniqueidentifier | No | PK; UUID v4 |
| PickupNonCollectionCaseId | uniqueidentifier | No | FK → PickupNonCollectionCases |
| Decision | tinyint | No | ApproveRefund=1, NoRefund=2, ReturnForReview=3 |
| ProductDisposition | tinyint | No | AwaitInspection / ReturnToSellableAfterInspection / Quarantine / OtherApproved |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**Constraints and rules**
- Unique OrderId; one active non-collection case per paid pickup order.
- Paid pickup orders created through a Branch are treated as completed sales if the customer does not attend.
- Central retention duration is applied; after it expires, Central decides the next action.
- Products are not automatically returned to stock. They must be physically inspected before any inventory disposition.

## 13. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| WEB-001–WEB-002, CRM-CUS-001–006, P31/P34 | Customers, CustomerPhoneVerifications, unique normalized phone, identity boundary and duplicate resolution |
| WEB-003–WEB-006, WEB-014–WEB-020 | Orders/lines, one Branch, Cart/checkout validation, OrderReservations and late-payment handling |
| WEB-007–WEB-009, PDI-01–PDI-04 | Catalog tables in TD-16; online order product projections |
| WEB-010–WEB-013, ADR-01–ADR-04, DLV-01–DLV-03, ORD-01–ORD-02 | Delivery cities/areas/details/fees/free-delivery rules and uniform StorePolicies minimum |
| WEB-021–WEB-024 | Cancellation requests/decisions/lines and separate Payments refund workflow |
| WEB-025 | OrderNotifications and NotificationDeliveryAttempts; Website/Email only |
| WEB-026 | Assigned-order projections and restricted minimum customer data |
| DLV-001–DLV-007 | FulfillmentTasks, PickingSessions/Lines/Scans, FulfillmentExceptions |
| DLV-008–DLV-013 | DeliveryShiftCoordinators, DeliveryAssignments and one DeliveryAttempt with completion outcome recorded directly on the attempt; no separate proof |
| DLV-014–DLV-018 | FailedDeliveryReturns/Inspections, DeliveryDisputes and Central decisions |
| DLV-019 | PickupRetentionPolicies, PickupNonCollectionCases/Decisions |
| CRM-LOY-001–006, P32/P33/LOY-04 | Loyalty rules, accounts, immutable transactions, expiring lots and allocations |
| CRM-CMP-001–004, P35 | Complaint number, assignment history, action history and Central-only management |

## 14. Technical risks for review

1. The customer identity mapping is governed by TD-29 and TD-32A: `crm.Customers.UserId` is a unique required FK to the shared `auth.Users` store, with `AccountType = Customer`. Profile exclusivity is enforced by `AccountType` and Central Application Layer validation. Do not add a cross-table XOR CHECK, trigger, or shared registry. This supersedes the earlier open question in this section.
2. OTP expiry duration, maximum verification attempts, resend cooldown and resend/rate limits are fixed in application code as constants. They are not centrally configurable and are not stored as configurable database policy values. Exact numeric values and provider/security implementation details remain for the security design.
3. Define the exact central/branch order projection fields and privacy minimization; Branch must not have customer search access.
4. Define whether an order may contain both delivery and pickup lines (this proposal assumes one FulfillmentType per order).
5. **Free-delivery precedence:** a valid free-delivery rule reduces the delivery fee to zero only. Product/order promotions are evaluated independently and remain applicable under their own rules. The delivery fee benefit cannot be applied more than once to the same order, and no duplicate delivery discount is recorded.
6. **Late payment after cancellation:** a late payment is recorded against the original cancelled order and never restores the order or its stock reservation. The system initiates the refund workflow for the received amount and notifies Central for follow-up. No fixed refund completion time is introduced by this decision.
7. **Fulfillment outcomes:** order-level outcomes use explicit stable result codes for successful preparation, preparation failure, delivery completion, delivery failure, pickup completion, pickup non-collection and cancellation. The detailed code catalogue and transition validation belong to the application/domain design. Product substitution is not allowed.
8. **Single delivery attempt under concurrency:** the Branch database must enforce at most one delivery-attempt record per OrderId with a unique constraint/index. Attempt creation is transactional and idempotent; a retried operation reuses the same OperationId and returns the recorded result instead of creating another attempt. AttemptNumber remains 1.
9. **Dispute evidence:** dispute evidence and attachments are retained under a centrally governed retention policy. Access is restricted to authorized users, and evidence access/actions are audited. No fixed customer dispute submission deadline is introduced.
10. **Loyalty point lots and partial returns:** redemption consumes eligible point lots by earliest expiry first (FEFO). A partial return reverses/returns only the proportional points attributable to the returned items under the approved return calculation. Restored points retain the original lot's expiry date; expired points are not made valid again. All changes are appended to the immutable loyalty ledger.
11. **Duplicate customer merge:** preserve historical orders, payments, complaints, loyalty transactions, credentials/audit references and their original transaction identifiers. Link the duplicate identity to the canonical customer through an audited, transaction-safe merge process. Reconcile balances without duplicating or losing loyalty points; do not rewrite or delete historical transaction records.
12. **Paid pickup non-collection:** the retention duration is configured and approved centrally using the existing PickupRetentionPolicies. When the configured period expires, the case moves to Central decision; the system does not invent a fixed duration or automatically dispose of the goods. Stock is released/returned only through the approved decision and required physical inspection.

## 15. Approval boundary and next step

TD-22 specifies Online Orders, Customer, Loyalty and Fulfillment only. It does not create SQL tables, EF Core entities, DDL or migrations. The next detailed group is Expenses, Payroll Tracking, Maintenance, Alerts, Audit and Reporting, followed by a full schema consistency review.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 14A. Closed customer-commerce and fulfillment code catalogues (owner-approved 2026-12-01)

The following catalogues are complete and stable. Numeric values are local to each family; identical numbers across families do not imply shared semantics.

- `FreeDeliveryRules.ConditionType`: MinimumOrderAmount=1, Campaign=2, ProductCategory=3, SpecificProduct=4. `ConditionPayload` must be versioned structured data validated against the selected condition type; it is never executable code or an arbitrary expression. It is a version-1 JSON envelope capped at 8,192 bytes with named ISJSON/size CHECKs (TD-32I §16).
- `FulfillmentExceptionDecisions.Decision`: ApproveResolution=1, RejectResolution=2. This is the Central header decision about the proposed resolution, not an order status or refund status.
- `FulfillmentExceptionDecisionLines.ApprovedOutcome`: RemoveAffectedQuantity=1, ContinueAvailableQuantity=2. A line outcome applies only to the affected quantity; it cannot introduce a substitute. Any resulting monetary refund follows the separate payment/refund workflow.
- `OrderNotifications.NotificationType`: OrderConfirmed=1, Preparing=2, ReadyForPickup=3, OutForDelivery=4, Delivered=5, PickupCompleted=6, Cancelled=7. Payment, refund and dispute state changes are not folded into this order-status notification catalogue.
- `CustomerComplaints.ComplaintCategory`: ProductQuality=1, MissingOrIncorrectItems=2, DeliveryOrPickup=3, PaymentOrRefund=4, OrderCancellation=5, CustomerService=6, Other=7.
- `PickupNonCollectionDecisions.Decision`: ApproveRefund=1, NoRefund=2, ReturnForReview=3. This decision does not itself change inventory; `ProductDisposition` remains a separate approved field and physical inspection remains mandatory before stock disposition.

`Other` categories require explanatory text. These assignments do not authorize substitutions, automatic refunds, automatic stock restoration, or changes to the separate OrderStatus, PaymentStatus, RefundStatus or ProductDisposition state machines.


## 16. Approved Central and Branch physical index reconciliation — 2026-12-03

The following indexes and concurrency protections implement the approved TD-32I §4 contracts. They are database-local and do not introduce cross-database foreign keys.

| Table/group | Required physical enforcement |
|---|---|
| `crm.Customers` | Unique NormalizedPhone, CustomerNumber and UserId (already specified in §2.1) |
| `online.Carts` | Filtered unique index on CustomerId WHERE CartStatus = 1 (Active); at most one active cart per customer |
| `online.CartLines` | Unique (CartId, ProductId, ProductUnitId) |
| `online.Orders` | Unique OrderNumber (already specified in §3.2); indexes (CustomerId, CreatedAtUtc) and (BranchId, OrderStatus, CreatedAtUtc) |
| `online.OrderReservations` | Unique OrderId and OperationId (already specified in §4.1); index (ReservationStatus, ExpiresAtUtc) |
| `online.OrderStatusHistory` | Index (OrderId, ChangedAtUtc); append-only history |
| `online.DeliveryFeeRules` | Index (AreaId, EffectiveFromUtc, EffectiveToUtc); Application transaction rejects overlapping active periods |
| `crm.LoyaltyPointTransactions` | Unique OperationId within the owning database authority; immutable ledger |
| `crm.LoyaltyPointLots` | Index (LoyaltyAccountId, ExpiresAtUtc, EarnedAtUtc); EarnedAtUtc is the existing lot timestamp column |
| `crm.LoyaltyPointLotAllocations` | Unique (LoyaltyPointTransactionId, LoyaltyPointLotId, AllocationType) |
| `fulfillment.FulfillmentTasks` | Unique (OrderId, TaskType) (already specified in §5.2); index (BranchId, TaskStatus, AssignedAtUtc) |
| `fulfillment.DeliveryAssignments` | Index (DeliveryShiftCoordinatorId, AssignmentStatus); enforce at most one active assignment per task with concurrency-safe Central transaction logic |
| Customer complaints and delivery disputes | Index customer/order reference with CreatedAtUtc; decisions/actions remain append-only |

The LoyaltyPointLots index uses `EarnedAtUtc`, the timestamp actually defined by TD-22 §7.4; no new `CreatedAtUtc` column is introduced. LoyaltyPointLotAllocations uniqueness includes `AllocationType`, matching the detailed table definition and allowing distinct allocation lifecycle types to remain separately represented. This section records physical index contracts only and does not authorize implementation or migrations.
