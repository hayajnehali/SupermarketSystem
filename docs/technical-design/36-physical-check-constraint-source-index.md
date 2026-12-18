# TD-36 — Physical CHECK Constraint Source Index

**Status:** Source-extracted audit index; not deployed-schema evidence  
**Date:** 2026-12-03  
**Scope:** Named CHECK constraint references in TD-32A through TD-32M and the TD-12 durable messaging baseline  
**Source baseline:** `master` at the time this index was generated

## 1. Purpose and limits

This index consolidates source lines containing named `CK_...` constraint references from the TD-32 physical-schema supplements. It is intended to make the next review pass systematic and searchable.

- The entries below are **design-document declarations only**. They do not prove that SQL Server contains the constraint.
- The index deliberately preserves source file and line number. The authoritative full rule remains in the referenced TD-32 document.
- Some entries are code allowlists; others are conditional, JSON, quantity, relationship, or actor-consistency checks. Do not classify every CHECK as a numeric-code allowlist.
- Repeated constraints across Branch/Central copies are expected where both databases enforce the same source contract. Where predicates differ by bounded context, the difference must remain explicit.
- Absence of a `CK_` line in a document is not proof that the schema has no constraint; it means this extraction did not find a named CHECK reference in that file.

**Extracted source references:** 446 reference lines across 13 documents (263 line citations, 112 summary-table rows and 71 contract bullets; recounted 2026-12-09).

## 2. Source-extracted constraint references

### TD-32A — `docs/technical-design/32a-central-identity-organization-physical-schema.md`

```text
L177: For Central `org.RegisteredDevices`, enforce `DeviceType` with named constraint `CK_RegisteredDevices_DeviceType_Code`: `DeviceType IN (1,2,3,4,5)`. Enforce `Status` with `CK_RegisteredDevices_Status_Code`: `Status IN (1,2,3,4)` (TD-34 Section 15). `DeviceType` is the TD-34 `RegisteredDeviceType` family and must not be mapped to TD-23 `AssetType`. These are row-local allowlists; device credential validation and activation/revocation workflow remain Application responsibilities.
L185: | `auth.Users.AccountType` | `CK_Users_AccountType_Code` | `AccountType IN (1,2)` |
L186: | `auth.LoginAttempts.Result` | `CK_LoginAttempts_Result_Code` | `Result IN (1,2,3)` |
L187: | `auth.CustomerSessions.RevocationReason` | `CK_CustomerSessions_RevocationReason_Code` | `RevocationReason IS NULL OR RevocationReason IN (1,2,3,4,5)` |
L197: | Central | `org.Branches.Status` | BranchStatus | `CK_Branches_Status_Code` | `Status IN (1,2)` |
L198: | Central | `org.Employees.EmploymentStatus` | EmployeeStatus | `CK_Employees_EmploymentStatus_Code` | `EmploymentStatus IN (1,2,3)` |
L199: | Branch access snapshot | `org.BranchAccessSnapshotEmployees.EmploymentStatus` | EmployeeStatus | `CK_BranchAccessSnapshotEmployees_EmploymentStatus_Code` | `EmploymentStatus IN (1,2,3)` |
L200: | Central | `org.EmployeePermissionGrants.Effect` | EmployeePermissionGrantEffect | `CK_EmployeePermissionGrants_Effect_Code` | `Effect IN (1,2)` |
L293: - `org.RegisteredDevices`: `CK_RegisteredDevices_RevokedByActor_Representation`.
L294: - `org.EmployeeSessions`: `CK_EmployeeSessions_RevokedByActor_Representation`.
```

### TD-32B — `docs/technical-design/32b-central-product-catalog-physical-schema.md`

```text
L121: Central `catalog.Products.ProductStatus` must have named CHECK `CK_Products_ProductStatus_Code` with `ProductStatus IN (1,2,3)`. Central `catalog.ProductUnits.UnitKind` must have named CHECK `CK_ProductUnits_UnitKind_Code` with `UnitKind IN (1,2,3,4,5)`. The ProductStatus and ProductUnitKind values are explicitly declared in `Central.Domain.ProductCatalog` and must remain numerically aligned with TD-34. The existing `IsWeightBased`/UnitKind semantic rule remains an additional validation; it does not replace the allowlist CHECK.
L129: | `catalog.ProductAttributeDefinitions.ValueType` | `CK_ProductAttributeDefinitions_ValueType_Code` | `ValueType IN (1,2,3,4)` |
L130: | `catalog.ProductAttributes.ValueType` | `CK_ProductAttributes_ValueType_Code` | `ValueType IN (1,2,3,4)` |
L151: | `catalog.ProductBranchAvailability.AvailabilityStatus` | `CK_ProductBranchAvailability_AvailabilityStatus_Code` | `AvailabilityStatus IN (1,2)` |
L152: | `catalog.ProductBarcodes.BarcodeType` | `CK_ProductBarcodes_BarcodeType_Code` | `BarcodeType IN (1,2,3,4,5,6,7,8,9)` |
L153: | `catalog.ProductMedia.MediaType` | `CK_ProductMedia_MediaType_Code` | `MediaType IN (1)` |
L154: | `catalog.ProductRequests.RequestStatus` | `CK_ProductRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
L155: | `catalog.ProductRequestDecisions.Decision` | `CK_ProductRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |
```

### TD-32C — `docs/technical-design/32c-central-procurement-physical-schema.md`

```text
L211: - `CK_SupplierPayments_PaymentMethod_Code`: `PaymentMethod IN (1,2,3,4,5)`.
L87: L210: - `CK_SupplierPayments_PaymentStatus_Code`: `PaymentStatus IN (1,2,3,4,5)`.
L215: `procurement.SupplierReturnLines` exists as a Branch-originated line with a synchronized Central copy. Both copies enforce `CK_SupplierReturnLines_ReturnReason_Code` (`ReturnReason IN (1,2,3,4,5,6,7)`) and `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther` (Other=7 requires `ReturnReasonDetails` to remain non-empty after removing ordinary space, tab, line-feed, carriage-return and non-breaking-space characters; all other reasons require it to be NULL). The Application Layer rejects other Unicode whitespace-only values. The two databases use the same constraint names and definitions independently; no cross-database FK is introduced. See TD-17 Section 14 for the added nullable line detail field and exact expression.
L224: | Central | `procurement.Suppliers.SupplierStatus` | SupplierStatus | `CK_Suppliers_SupplierStatus_Code` | `SupplierStatus IN (1,2,3)` |
L225: | Central | `procurement.SupplierReturnTerms.TransportCostResponsibility` (nullable) | SupplierReturnTransportCostResponsibility | `CK_SupplierReturnTerms_TransportCostResponsibility_Code` | `TransportCostResponsibility IS NULL OR TransportCostResponsibility IN (1,2,3)` |
L226: | Central | `procurement.SupplierReturnTerms.CompensationMethod` (nullable) | SupplierReturnCompensationMethod | `CK_SupplierReturnTerms_CompensationMethod_Code` | `CompensationMethod IS NULL OR CompensationMethod IN (1,2,3,4)` |
L227: | Branch and Central copy | `procurement.PurchaseRequests.RequestStatus` | PurchaseRequestStatus | `CK_PurchaseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
L228: | Central | `procurement.PurchaseRequestDecisions.Decision` | PurchaseRequestDecision | `CK_PurchaseRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |
L229: | Central | `procurement.PurchaseRequestDecisionLines.LineDecision` | PurchaseRequestLineDecision | `CK_PurchaseRequestDecisionLines_LineDecision_Code` | `LineDecision IN (1,2,3)` |
L230: | Central | `procurement.PurchaseOrders.PurchaseOrderStatus` | PurchaseOrderStatus | `CK_PurchaseOrders_PurchaseOrderStatus_Code` | `PurchaseOrderStatus IN (1,2,3,4,5)` |
L231: | Branch and Central copy | `procurement.PurchaseReceipts.ReceiptStatus` | PurchaseReceiptStatus | `CK_PurchaseReceipts_ReceiptStatus_Code` | `ReceiptStatus IN (1,2,3,4,5)` |
L232: | Central | `procurement.PurchaseReceiptDecisions.Decision` | PurchaseReceiptDecision | `CK_PurchaseReceiptDecisions_Decision_Code` | `Decision IN (1,2,3)` |
L233: | Central | `procurement.PurchaseReceiptDecisions.DecisionType` | PurchaseReceiptDecisionType | `CK_PurchaseReceiptDecisions_DecisionType_Code` | `DecisionType IN (1,2,3)` |
L234: | Central | `procurement.PurchaseReceiptDecisionLines.Decision` | PurchaseReceiptDecisionLine | `CK_PurchaseReceiptDecisionLines_Decision_Code` | `Decision IN (1,2)` |
L235: | Branch and Central copy | `procurement.SupplierInvoices.InvoiceStatus` | SupplierInvoiceStatus | `CK_SupplierInvoices_InvoiceStatus_Code` | `InvoiceStatus IN (1,2,3,4,5)` |
L236: | Central | `procurement.SupplierInvoiceMatchLines.MatchStatus` | SupplierInvoiceMatchStatus | `CK_SupplierInvoiceMatchLines_MatchStatus_Code` | `MatchStatus IN (1,2,3,4)` |
L237: | Central | `procurement.SupplierInvoiceDiscrepancies.DiscrepancyType` | SupplierInvoiceDiscrepancyType | `CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code` | `DiscrepancyType IN (1,2,3,4)` |
L238: | Central | `procurement.SupplierInvoiceDiscrepancies.ResolutionStatus` | SupplierInvoiceDiscrepancyResolutionStatus | `CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3,4)` |
L211: | Central | `procurement.SupplierPayments.PaymentMethod` | SupplierPaymentMethod | `CK_SupplierPayments_PaymentMethod_Code` | `PaymentMethod IN (1,2,3,4,5)` |
L87: | Central | `procurement.SupplierPayments.PaymentStatus` | SupplierPaymentStatus | `CK_SupplierPayments_PaymentStatus_Code` | `PaymentStatus IN (1,2,3,4,5)` |
L241: | Branch and Central copy | `procurement.SupplierReturns.ReturnStatus` | SupplierReturnStatus | `CK_SupplierReturns_ReturnStatus_Code` | `ReturnStatus IN (1,2,3,4,5,6,7,8)` |
L215: | Branch and Central copy | `procurement.SupplierReturnLines.ReturnReason` | SupplierReturnReason | `CK_SupplierReturnLines_ReturnReason_Code` | `ReturnReason IN (1,2,3,4,5,6,7)` |
L243: | Branch and Central history copy | `procurement.SupplierReturnEvents.EventType` | SupplierReturnEventType | `CK_SupplierReturnEvents_EventType_Code` | `EventType IN (1,2,3,4)` |
L244: | Central | `procurement.SupplierReturnSettlements.CompensationMethod` | SupplierReturnCompensationMethod | `CK_SupplierReturnSettlements_CompensationMethod_Code` | `CompensationMethod IN (1,2,3,4)` |
L245: | Central | `procurement.SupplierReturnSettlements.SettlementStatus` | SupplierReturnSettlementStatus | `CK_SupplierReturnSettlements_SettlementStatus_Code` | `SettlementStatus IN (1,2,3)` |
L212: Add `CK_SupplierPayments_OtherApproved_ExternalReference_Required`:
```

### TD-32D — `docs/technical-design/32d-branch-access-offline-physical-schema.md`

```text
L144: On Branch `org.BranchAccessSnapshotDevices`, enforce `CK_BranchAccessSnapshotDevices_DeviceType_Code` with `DeviceType IN (1,2,3,4,5)` and `CK_BranchAccessSnapshotDevices_DeviceStatus_Code` with `DeviceStatus IN (1,2,3,4)`. These are exact projections of Central `RegisteredDeviceType` and `RegisteredDeviceStatus`; the Branch must not reinterpret, renumber or map them to the TD-23 asset catalogue. Snapshot application rejects an unknown code before activating the snapshot, and the SQL CHECK is the final persistence boundary.
```

### TD-32E — `docs/technical-design/32e-branch-inventory-physical-schema.md`

```text
L120: - `inventory.WarehouseLocations.LocationType`: `CK_WarehouseLocations_LocationType_Code`, predicate `LocationType IN (1,2,3,4)`.
L121: - `inventory.InventoryBatches.BatchStatus`: `CK_InventoryBatches_BatchStatus_Code`, predicate `BatchStatus IN (1,2,3,4,5)`.
L122: - `inventory.InventoryMovements.MovementType`: `CK_InventoryMovements_MovementType_Code`, predicate `MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12)`.
L123: - `inventory.StockReservations.ReservationStatus`: `CK_StockReservations_ReservationStatus_Code`, predicate `ReservationStatus IN (1,2,3,4,5,6)`.
L124: - Nullable `inventory.StockReservations.ReleaseReason`: `CK_StockReservations_ReleaseReason_Code`, predicate `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)`.
L125: | Branch source fact | `inventory.StockTransferBranchEvents.BranchEventType` | StockTransferBranchEventType | `CK_StockTransferBranchEvents_BranchEventType_Code` | `BranchEventType IN (1,2,3)` |
```

### TD-32F — `docs/technical-design/32f-central-pricing-promotions-physical-schema.md`

```text
L193: | `pricing.PriceVersions.VersionStatus` | PricingVersionStatus | `CK_PriceVersions_VersionStatus_Code` | `VersionStatus IN (1,2,3,4)` |
L194: | `pricing.PromotionVersions.VersionStatus` | PricingVersionStatus | `CK_PromotionVersions_VersionStatus_Code` | `VersionStatus IN (1,2,3,4)` |
L195: | `pricing.Promotions.PromotionScope` | PromotionScope | `CK_Promotions_PromotionScope_Code` | `PromotionScope IN (1,2)` |
L196: | `pricing.Promotions.PromotionStatus` | PromotionStatus | `CK_Promotions_PromotionStatus_Code` | `PromotionStatus IN (1,2,3,4,5,6)` |
L197: | `pricing.Promotions.CombinationMode` | CombinationMode | `CK_Promotions_CombinationMode_Code` | `CombinationMode IN (1,2)` |
L198: | `pricing.PromotionConditions.LogicalOperator` | LogicalOperator | `CK_PromotionConditions_LogicalOperator_Code` | `LogicalOperator IN (1,2)` |
L199: | `pricing.PromotionConditions.ConditionType` | ConditionType | `CK_PromotionConditions_ConditionType_Code` | `ConditionType IN (1,2,3,4)` |
L200: | `pricing.PromotionConditions.Operator` | Operator | `CK_PromotionConditions_Operator_Code` | `Operator IN (1,2,3,4,5,6,7)` |
L201: | `pricing.PromotionRewards.RewardType` | RewardType | `CK_PromotionRewards_RewardType_Code` | `RewardType IN (1,2,3,4)` |
L202: | `pricing.Coupons.CouponStatus` | CouponStatus | `CK_Coupons_CouponStatus_Code` | `CouponStatus IN (1,2,3,4)` |
L203: | `pricing.PromotionRedemptions.TransactionType` | PromotionRedemptionTransactionType | `CK_PromotionRedemptions_TransactionType_Code` | `TransactionType IN (1,2)` |
L204: | `pricing.CouponRedemptions.TransactionType` | CouponRedemptionTransactionType | `CK_CouponRedemptions_TransactionType_Code` | `TransactionType IN (1,2)` |
L205: | `pricing.CouponRedemptions.RedemptionStatus` | RedemptionStatus | `CK_CouponRedemptions_RedemptionStatus_Code` | `RedemptionStatus IN (1,2,3)` |
L206: | `pricing.PromotionUsageQuotas.QuotaStatus` | QuotaStatus | `CK_PromotionUsageQuotas_QuotaStatus_Code` | `QuotaStatus IN (1,2,3,4,5)` |
L207: | `pricing.CouponUsageQuotas.QuotaStatus` | QuotaStatus | `CK_CouponUsageQuotas_QuotaStatus_Code` | `QuotaStatus IN (1,2,3,4,5)` |
L303: | Central + Branch | `pricing.PriceVersions` | `CK_PriceVersions_VersionNumber_Positive` | `VersionNumber > 0` |
L304: | Central + Branch | `pricing.PriceVersions` | `CK_PriceVersions_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
L305: | Central + Branch | `pricing.ProductPrices` | `CK_ProductPrices_UnitPrice_NonNegative` | `UnitPrice >= 0` |
L306: | Central + Branch | `pricing.ProductPrices` | `CK_ProductPrices_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
L307: | Central + Branch | `pricing.PromotionVersions` | `CK_PromotionVersions_VersionNumber_Positive` | `VersionNumber > 0` |
L308: | Central + Branch | `pricing.PromotionVersions` | `CK_PromotionVersions_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
L309: | Central + Branch | `pricing.Promotions` | `CK_Promotions_Version_Positive` | `Version > 0` |
L310: | Central + Branch | `pricing.Promotions` | `CK_Promotions_EffectivePeriod_Valid` | `EffectiveToUtc > EffectiveFromUtc` |
L311: | Central + Branch | `pricing.Promotions` | `CK_Promotions_BenefitLimits_NonNegative` | `(MaxBenefitQuantityPerOrder IS NULL OR MaxBenefitQuantityPerOrder >= 0) AND (MaxBenefitQuantityPerCustomer IS NULL OR MaxBenefitQuantityPerCustomer >= 0) AND (MaxUsesPerCustomer IS NULL OR MaxUsesPerCustomer >= 0)` |
L312: | Central + Branch | `pricing.PromotionConditions` | `CK_PromotionConditions_ConditionGroup_NonNegative` | `ConditionGroup >= 0` |
L313: | Central + Branch | `pricing.PromotionConditions` | `CK_PromotionConditions_NumericThresholds_NonNegative` | `(MinimumQuantity IS NULL OR MinimumQuantity >= 0) AND (MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0)` |
L314: | Central + Branch | `pricing.PromotionRewards` | `CK_PromotionRewards_NumericValues_NonNegative` | `(DiscountPercent IS NULL OR DiscountPercent >= 0) AND (DiscountAmount IS NULL OR DiscountAmount >= 0) AND (FixedUnitPrice IS NULL OR FixedUnitPrice >= 0) AND (RewardQuantity IS NULL OR RewardQuantity >= 0) AND (MaximumDiscountAmount IS NULL OR MaximumDiscountAmount >= 0)` |
L315: | Central + Branch | `pricing.PromotionRedemptions` | `CK_PromotionRedemptions_DiscountAmount_NonNegative` | `DiscountAmount >= 0` |
L316: | Central + Branch | `pricing.PromotionRedemptions` | `CK_PromotionRedemptions_AppliedQuantity_Positive_WhenPresent` | `AppliedQuantity IS NULL OR AppliedQuantity > 0` |
L317: | Central + Branch | `pricing.Coupons` | `CK_Coupons_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |
L318: | Central + Branch | `pricing.Coupons` | `CK_Coupons_MinimumOrderAmount_NonNegative` | `MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0` |
L319: | Central + Branch | `pricing.Coupons` | `CK_Coupons_UsageLimits_Positive_WhenPresent` | `(MaximumTotalUses IS NULL OR MaximumTotalUses > 0) AND (MaximumUsesPerCustomer IS NULL OR MaximumUsesPerCustomer > 0)` |
L320: | Central + Branch | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_UseBounds` | `AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses` |
L321: | Central + Branch | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_QuantityBounds` | `AllocatedQuantity >= 0 AND ConsumedQuantity BETWEEN 0 AND AllocatedQuantity` |
L322: | Central + Branch | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |
L323: | Central + Branch | `pricing.CouponUsageQuotas` | `CK_CouponUsageQuotas_UseBounds` | `AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses` |
L324: | Central + Branch | `pricing.CouponUsageQuotas` | `CK_CouponUsageQuotas_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |
```

### TD-32G — `docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md`

```text
L234: - `sales.CashierShifts.ShiftStatus`: `CK_CashierShifts_ShiftStatus_Code`, predicate `ShiftStatus IN (1,2,3)`.
L235: - `sales.CashDrawerTransactions.TransactionType`: `CK_CashDrawerTransactions_TransactionType_Code`, predicate `TransactionType IN (1,2,3,4,5,6)`.
L236: - `sales.SuspendedSales.SuspendedStatus`: `CK_SuspendedSales_SuspendedStatus_Code`, predicate `SuspendedStatus IN (1,2,3)`.
L237: - `sales.SalesInvoices.InvoiceStatus`: `CK_SalesInvoices_InvoiceStatus_Code`, predicate `InvoiceStatus IN (1,2,3)`.
L238: - `sales.SalesReturns.ReturnStatus`: `CK_SalesReturns_ReturnStatus_Code`, predicate `ReturnStatus IN (1,2,3,4,5,6)`.
L248: | Branch and Central `sales.SalesInvoiceLineAttributeSnapshots.ValueType` | `CK_SalesInvoiceLineAttributeSnapshots_ValueType_Code` | `ValueType IN (1,2,3,4)` |
L249: | Branch `sales.SalesInvoiceLines.WeightSource` | `CK_SalesInvoiceLines_WeightSource_Code` | `WeightSource IS NULL OR WeightSource IN (1,2)` |
L250: | Branch `payments.RefundExecutions.SourceType` | `CK_RefundExecutions_SourceType_Code` | `SourceType IN (1,2)` |
L252: Add the separate conditional constraint `CK_SalesInvoiceLines_ManualWeightActor_Consistency`: Manual (WeightSource=2) requires `ManualWeightEnteredByEmployeeId IS NOT NULL`; NULL or Scale (WeightSource IS NULL OR WeightSource=1) requires `ManualWeightEnteredByEmployeeId IS NULL`. This is not part of the WeightSource allowlist itself.
L263: | Branch and Central history copy | `sales.SalesInvoiceDiscounts.DiscountSourceType` | DiscountSourceType | `CK_SalesInvoiceDiscounts_DiscountSourceType_Code` | `DiscountSourceType IN (1,2,3)` |
L264: | Branch and Central financial history | `sales.SalePaymentAllocations.AllocationStatus` | SalePaymentAllocationStatus | `CK_SalePaymentAllocations_AllocationStatus_Code` | `AllocationStatus IN (1,2,3,4)` |
L265: | Branch | `sales.InvoicePrintRecords.PrintType` | InvoicePrintType | `CK_InvoicePrintRecords_PrintType_Code` | `PrintType IN (1,2)` |
L126: | Branch and Central review copy | `sales.InvoiceCancellationRequests.RequestStatus` | InvoiceCancellationRequestStatus | `CK_InvoiceCancellationRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
L267: | Central | `sales.InvoiceCancellationDecisions.Decision` | InvoiceCancellationDecision | `CK_InvoiceCancellationDecisions_Decision_Code` | `Decision IN (1,2)` |
L268: | Branch and Central synchronized history | `sales.SalesReturnInspections.InspectionOutcome` | SalesReturnInspectionOutcome | `CK_SalesReturnInspections_InspectionOutcome_Code` | `InspectionOutcome IN (1,2,3)` |
L269: | Branch and Central synchronized history | `sales.SalesReturnDispositions.DispositionType` | SalesReturnDispositionType | `CK_SalesReturnDispositions_DispositionType_Code` | `DispositionType IN (1,2,3)` |
L270: | Central | `sales.SalesReturnExceptionDecisions.Decision` | SalesReturnExceptionDecision | `CK_SalesReturnExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |
L466: | Branch | `payments.RefundExecutions` | `CK_RefundExecutions_RefundAmount_Positive` | `RefundAmount > 0` |
L467: | Branch | `payments.RefundExecutions` | `CK_RefundExecutions_CentralCommandId_Representation` | `((SourceType = 2 AND CentralCommandId IS NOT NULL) OR SourceType = 1)` |
```

### TD-32H — `docs/technical-design/32h-payments-refunds-physical-schema.md`

```text
L149: - Both databases enforce `CK_PaymentTransactions_TransactionStatus_Code` with `TransactionStatus IN (1,2,3,4,5)`.
L150: - Branch POS enforces `CK_PaymentTransactions_SourceType_Code` with `SourceType IN (1)` and `CK_PaymentTransactions_ConfirmationSource_Code` with `ConfirmationSource IN (1)`. These are the exact Branch.Domain subsets `PosInvoice=1` and `CashierRecorded=1`.
L151: - Central online-payment storage enforces the Central catalogues: `CK_PaymentTransactions_SourceType_Code` with `SourceType IN (1,2)` and `CK_PaymentTransactions_ConfirmationSource_Code` with `ConfirmationSource IN (1,2)`. Central values are POSInvoice=1 / OnlineOrder=2 and CashierRecorded=1 / CentralProviderVerified=2.
L162: | Central | `payments.PaymentProviders.ProviderStatus` | PaymentProviderStatus | `CK_PaymentProviders_ProviderStatus_Code` | `ProviderStatus IN (1,2,3)` |
L163: | Central and Branch projection | `payments.PaymentMethods.MethodType` | PaymentMethodType | `CK_PaymentMethods_MethodType_Code` | `MethodType IN (1,2)` |
L164: | Central and Branch projection | `payments.PaymentMethods.IntegrationMode` | PaymentIntegrationMode | `CK_PaymentMethods_IntegrationMode_Code` | `IntegrationMode IN (1,2)` |
L165: | Central | `payments.PaymentProviderConfigurations.Environment` | ProviderEnvironment | `CK_PaymentProviderConfigurations_Environment_Code` | `Environment IN (1,2)` |
L166: | Central | `payments.PaymentProviderAccounts.Environment` | ProviderEnvironment | `CK_PaymentProviderAccounts_Environment_Code` | `Environment IN (1,2)` |
L151: | Central online | `payments.PaymentTransactions.SourceType` | PaymentTransactionSourceType | `CK_PaymentTransactions_SourceType_Code` | `SourceType IN (1,2)` |
L150: | Branch POS | `payments.PaymentTransactions.SourceType` | Branch PaymentSourceType subset | `CK_PaymentTransactions_SourceType_Code` | `SourceType IN (1)` |
L151: | Central online | `payments.PaymentTransactions.ConfirmationSource` | PaymentConfirmationSource | `CK_PaymentTransactions_ConfirmationSource_Code` | `ConfirmationSource IN (1,2)` |
L150: | Branch POS | `payments.PaymentTransactions.ConfirmationSource` | Branch PaymentConfirmationSource subset | `CK_PaymentTransactions_ConfirmationSource_Code` | `ConfirmationSource IN (1)` |
L149: | Branch POS and Central online | `payments.PaymentTransactions.TransactionStatus` | PaymentTransactionStatus | `CK_PaymentTransactions_TransactionStatus_Code` | `TransactionStatus IN (1,2,3,4,5)` |
L172: | Central | `payments.PaymentAttempts.AttemptStatus` | PaymentAttemptStatus | `CK_PaymentAttempts_AttemptStatus_Code` | `AttemptStatus IN (1,2,3,4,5)` |
L173: | Central | `payments.PaymentProviderEvents.ProcessingStatus` | PaymentProviderEventProcessingStatus | `CK_PaymentProviderEvents_ProcessingStatus_Code` | `ProcessingStatus IN (1,2,3,4,5)` |
L174: | Central | `payments.Refunds.SourceType` | PaymentRefundSourceType | `CK_Refunds_SourceType_Code` | `SourceType IN (1,3,4)` |
L175: | Branch | `payments.Refunds.SourceType` | PaymentRefundSourceType POS subset | `CK_Refunds_SourceType_Code` | `SourceType IN (1,3)` |
L176: | Central and Branch | `payments.Refunds.RefundStatus` | PaymentRefundStatus | `CK_Refunds_RefundStatus_Code` | `RefundStatus IN (1,2,3,4,5,6,7)` |
L177: | Branch request origin and Central copy | `payments.RefundMethodExceptionRequests.RequestStatus` | RefundMethodExceptionRequestStatus | `CK_RefundMethodExceptionRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3)` |
L178: | Central | `payments.RefundMethodExceptionDecisions.Decision` | RefundMethodExceptionDecision | `CK_RefundMethodExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |
L179: | Central | `payments.PaymentReconciliations.ReconciliationStatus` | PaymentReconciliationStatus | `CK_PaymentReconciliations_ReconciliationStatus_Code` | `ReconciliationStatus IN (1,2,3,4,5,6)` |
L180: | Central | `payments.PaymentReconciliationLines.MatchStatus` | PaymentReconciliationMatchStatus | `CK_PaymentReconciliationLines_MatchStatus_Code` | `MatchStatus IN (1,2,3,4,5)` |
L181: | Central | `payments.PaymentReconciliationLines.ResolutionStatus` | PaymentReconciliationResolutionStatus | `CK_PaymentReconciliationLines_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3)` |
L347: `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` remains required (§17.3); exact predicate `AllocatedRefundAmount > 0` (TD-21 L294, Central and Branch).
L391: `CK_Refunds_RequestedByActor_Representation`: `((SourceType IN (1,3) AND RequestedByEmployeeId IS NOT NULL AND RequestedByUserId IS NULL) OR (SourceType = 4 AND RequestedByEmployeeId IS NULL AND RequestedByUserId IS NOT NULL))`.
L402: `CK_PaymentTransactions_Amount_Positive`: `Amount > 0` (Central and Branch).
L403: `CK_PaymentAttempts_AttemptNumber_Positive`: `AttemptNumber > 0` (Central).
L404: `CK_Refunds_RefundAmount_Positive`: `RefundAmount > 0` (Central and Branch).
L405: `CK_PaymentProviderConfigurations_EffectivePeriod_Valid`: `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`.
L406: `CK_PaymentReconciliationLines_Amounts_NonNegative`: `ProviderAmount >= 0 AND (SystemAmount IS NULL OR SystemAmount >= 0)`.
L407: `CK_PaymentReconciliationLines_DifferenceAmount_Consistent`: `DifferenceAmount = ProviderAmount - COALESCE(SystemAmount, 0)`.
L408: `CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation`: `((Decision = 1 AND ApprovedRefundMethodId IS NOT NULL) OR (Decision = 2 AND ApprovedRefundMethodId IS NULL))`.
L433: `CK_PaymentProviders_SupportedCurrencies_Representation`: `(SupportedCurrencies IS NULL AND SupportedCurrenciesSchemaVersion IS NULL) OR (SupportedCurrencies IS NOT NULL AND SupportedCurrenciesSchemaVersion = 1 AND ISJSON(SupportedCurrencies, ARRAY) = 1 AND DATALENGTH(SupportedCurrencies) <= 4096)` (JSON ARRAY, schema version 1, maximum 4,096 bytes).
L434: `CK_PaymentProviderConfigurations_PublicConfiguration_Representation`: `(PublicConfiguration IS NULL AND PublicConfigurationSchemaVersion IS NULL) OR (PublicConfiguration IS NOT NULL AND PublicConfigurationSchemaVersion = 1 AND ISJSON(PublicConfiguration, OBJECT) = 1 AND DATALENGTH(PublicConfiguration) <= 16384)` (JSON OBJECT, schema version 1, maximum 16,384 bytes).
L435: `CK_PaymentProviderEvents_PayloadFormat_Code`: `PayloadFormat IN ('JSON','XML','TEXT')`.
L436: `CK_PaymentProviderEvents_SanitizedPayload_Representation`: `(SanitizedPayload IS NULL OR DATALENGTH(SanitizedPayload) <= 65536) AND (PayloadFormat <> 'JSON' OR SanitizedPayload IS NULL OR ISJSON(SanitizedPayload, OBJECT) = 1)` (sanitized payload <=65,536 bytes; JSON format requires valid JSON OBJECT).
L437: `CK_PaymentProviderEvents_AdapterSchemaVersion_Valid`: `LEN(LTRIM(RTRIM(AdapterSchemaVersion))) > 0 AND (ProviderSchemaVersion IS NULL OR LEN(LTRIM(RTRIM(ProviderSchemaVersion))) > 0)` (AdapterSchemaVersion nonblank; ProviderSchemaVersion NULL or nonblank).
L438: `CK_PaymentReconciliations_ImportMetadata_Representation`: `(SanitizedImportMetadata IS NULL AND ImportMetadataSchemaVersion IS NULL) OR (SanitizedImportMetadata IS NOT NULL AND ImportMetadataSchemaVersion = 1 AND ISJSON(SanitizedImportMetadata, OBJECT) = 1 AND DATALENGTH(SanitizedImportMetadata) <= 16384)` (JSON OBJECT, schema version 1, maximum 16,384 bytes).
```

### TD-32I — `docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md`

```text
L208: | `online.FreeDeliveryRules.ConditionType` | `CK_FreeDeliveryRules_ConditionType_Code` | `ConditionType IN (1,2,3,4)` |
L209: | `fulfillment.FulfillmentExceptionDecisions.Decision` | `CK_FulfillmentExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |
L210: | `fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome` | `CK_FulfillmentExceptionDecisionLines_ApprovedOutcome_Code` | `ApprovedOutcome IN (1,2)` |
L211: | `online.OrderNotifications.NotificationType` | `CK_OrderNotifications_NotificationType_Code` | `NotificationType IN (1,2,3,4,5,6,7)` |
L212: | `crm.CustomerComplaints.ComplaintCategory` | `CK_CustomerComplaints_ComplaintCategory_Code` | `ComplaintCategory IN (1,2,3,4,5,6,7)` |
L213: | `fulfillment.PickupNonCollectionDecisions.Decision` | `CK_PickupNonCollectionDecisions_Decision_Code` | `Decision IN (1,2,3)` |
L214: | `fulfillment.PickupNonCollectionDecisions.ProductDisposition` | `CK_PickupNonCollectionDecisions_ProductDisposition_Code` | `ProductDisposition IN (1,2,3,4)` |
L216: Additional payload validation: `CK_FreeDeliveryRules_ConditionPayload_IsJson` enforces `ISJSON(ConditionPayload, OBJECT) = 1` (SQL Server 2022+ syntax; target SQL Server 2025). The Application Layer must validate the versioned payload shape against `ConditionType`; SQL JSON validity alone does not establish semantic validity. No dynamic SQL, executable expression or arbitrary predicate is permitted.
L227: | Central | `crm.Customers.CustomerStatus` | CustomerStatus | `CK_Customers_CustomerStatus_Code` | `CustomerStatus IN (1,2,3,4)` |
L228: | Central | `crm.CustomerPhoneVerifications.VerificationStatus` | CustomerVerificationStatus | `CK_CustomerPhoneVerifications_VerificationStatus_Code` | `VerificationStatus IN (1,2,3,4,5)` |
L229: | Central | `crm.CustomerDuplicateResolutions.ResolutionStatus` | CustomerMergeResolutionStatus | `CK_CustomerDuplicateResolutions_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3,4)` |
L230: | Central | `online.Carts.CartStatus` | CartStatus | `CK_Carts_CartStatus_Code` | `CartStatus IN (1,2,3)` |
L231: | Central and Branch order projection | `online.Orders.SourceType` | OrderSourceType | `CK_Orders_SourceType_Code` | `SourceType IN (1,2,3)` |
L232: | Central and Branch order projection | `online.Orders.FulfillmentType` | FulfillmentType | `CK_Orders_FulfillmentType_Code` | `FulfillmentType IN (1,2)` |
L233: | Central and Branch order projection | `online.Orders.OrderStatus` | OrderStatus | `CK_Orders_OrderStatus_Code` | `OrderStatus IN (1,2,3,4,5,6,7,8,9,10)` |
L234: | Central | `online.OrderStatusHistory.PreviousStatus` (nullable) | OrderStatus | `CK_OrderStatusHistory_PreviousStatus_Code` | `PreviousStatus IS NULL OR PreviousStatus IN (1,2,3,4,5,6,7,8,9,10)` |
L235: | Central | `online.OrderStatusHistory.NewStatus` | OrderStatus | `CK_OrderStatusHistory_NewStatus_Code` | `NewStatus IN (1,2,3,4,5,6,7,8,9,10)` |
L236: | Central | `online.OrderReservations.ReservationStatus` | OrderReservationStatus | `CK_OrderReservations_ReservationStatus_Code` | `ReservationStatus IN (1,2,3,4,5,6)` |
L237: | Central | `online.OrderReservations.ReleaseReason` (nullable) | ReservationReleaseReason | `CK_OrderReservations_ReleaseReason_Code` | `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)` |
L238: | Central | `online.OrderCancellationRequests.CancellationStage` | CancellationStage | `CK_OrderCancellationRequests_CancellationStage_Code` | `CancellationStage IN (1,2)` |
L239: | Central | `online.OrderCancellationRequests.RequestStatus` | CancellationRequestStatus | `CK_OrderCancellationRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3)` |
L240: | Central | `online.OrderCancellationDecisions.Decision` | CancellationDecision | `CK_OrderCancellationDecisions_Decision_Code` | `Decision IN (1,2)` |
L241: | Central | `online.OrderCancellationDecisionLines.ProductDisposition` | OrderCancellationProductDisposition | `CK_OrderCancellationDecisionLines_ProductDisposition_Code` | `ProductDisposition IN (1,2,3,4)` |
L242: | Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskType` | FulfillmentTaskType | `CK_FulfillmentTasks_TaskType_Code` | `TaskType IN (1,2,3)` |
L243: | Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskStatus` | FulfillmentTaskStatus | `CK_FulfillmentTasks_TaskStatus_Code` | `TaskStatus IN (1,2,3,4,5)` |
L244: | Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionType` | FulfillmentExceptionType | `CK_FulfillmentExceptions_ExceptionType_Code` | `ExceptionType IN (1,2,3,4)` |
L245: | Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionStatus` | FulfillmentExceptionStatus | `CK_FulfillmentExceptions_ExceptionStatus_Code` | `ExceptionStatus IN (1,2,3)` |
L246: | Central | `online.OrderNotifications.Channel` | CustomerNotificationChannel | `CK_OrderNotifications_Channel_Code` | `Channel IN (1,2)` |
L247: | Central | `online.OrderNotifications.NotificationStatus` | CustomerNotificationStatus | `CK_OrderNotifications_NotificationStatus_Code` | `NotificationStatus IN (1,2,3)` |
L248: | Central | `online.NotificationDeliveryAttempts.DeliveryStatus` | CustomerNotificationDeliveryStatus | `CK_NotificationDeliveryAttempts_DeliveryStatus_Code` | `DeliveryStatus IN (1,2)` |
L249: | Central and restricted Branch projection | `crm.LoyaltyAccounts.AccountStatus` | LoyaltyAccountStatus | `CK_LoyaltyAccounts_AccountStatus_Code` | `AccountStatus IN (1,2)` |
L250: | Central and Branch durable event | `crm.LoyaltyPointTransactions.TransactionType` | LoyaltyTransactionType | `CK_LoyaltyPointTransactions_TransactionType_Code` | `TransactionType IN (1,2,3,4,5,6)` |
L251: | Central and Branch durable event | `crm.LoyaltyPointTransactions.SourceType` | LoyaltySourceType | `CK_LoyaltyPointTransactions_SourceType_Code` | `SourceType IN (1,2,3,4,5)` |
L252: | Central | `crm.LoyaltyPointLots.LotStatus` | LoyaltyLotStatus | `CK_LoyaltyPointLots_LotStatus_Code` | `LotStatus IN (1,2,3,4,5)` |
L253: | Central | `crm.LoyaltyPointLotAllocations.AllocationType` | LoyaltyAllocationType | `CK_LoyaltyPointLotAllocations_AllocationType_Code` | `AllocationType IN (1,2,3)` |
L254: | Central | `crm.CustomerComplaints.ComplaintStatus` | ComplaintStatus | `CK_CustomerComplaints_ComplaintStatus_Code` | `ComplaintStatus IN (1,2,3,4,5,6)` |
L255: | Central | `crm.ComplaintActions.ActionType` | ComplaintActionType | `CK_ComplaintActions_ActionType_Code` | `ActionType IN (1,2,3,4,5,6)` |
L256: | Central | `crm.ComplaintActions.PreviousStatus` (nullable) | ComplaintStatus | `CK_ComplaintActions_PreviousStatus_Code` | `PreviousStatus IS NULL OR PreviousStatus IN (1,2,3,4,5,6)` |
L257: | Central | `crm.ComplaintActions.NewStatus` (nullable) | ComplaintStatus | `CK_ComplaintActions_NewStatus_Code` | `NewStatus IS NULL OR NewStatus IN (1,2,3,4,5,6)` |
L258: | Branch | `fulfillment.PickingSessions.SessionStatus` | PickingSessionStatus | `CK_PickingSessions_SessionStatus_Code` | `SessionStatus IN (1,2,3,4)` |
L259: | Branch | `fulfillment.PickingLines.LineStatus` | FulfillmentLineStatus | `CK_PickingLines_LineStatus_Code` | `LineStatus IN (1,2,3,4,5)` |
L260: | Branch | `fulfillment.PickingLineScans.ScanResult` | BarcodeScanResult | `CK_PickingLineScans_ScanResult_Code` | `ScanResult IN (1,2,3)` |
L261: | Central and Branch assignment projection | `fulfillment.DeliveryAssignments.AssignmentStatus` | FulfillmentAssignmentStatus | `CK_DeliveryAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3,4,5)` |
L262: | Branch and Central synchronized copy | `fulfillment.DeliveryAttempts.AttemptStatus` | DeliveryAttemptStatus | `CK_DeliveryAttempts_AttemptStatus_Code` | `AttemptStatus IN (1,2)` |
L263: | Branch and Central synchronized copy | `fulfillment.PickupHandovers.VerificationMethod` | VerificationMethod | `CK_PickupHandovers_VerificationMethod_Code` | `VerificationMethod IN (1)` |
L264: | Branch and Central synchronized copy | `fulfillment.PickupHandovers.HandoverStatus` | HandoverStatus | `CK_PickupHandovers_HandoverStatus_Code` | `HandoverStatus IN (1,2)` |
L265: | Branch | `fulfillment.FailedDeliveryReturns.ReturnStatus` | CustomerReturnStatus | `CK_FailedDeliveryReturns_ReturnStatus_Code` | `ReturnStatus IN (1,2,3,4,5)` |
L266: | Branch | `fulfillment.DeliveryReturnInspections.InspectionOutcome` | ReturnInspectionOutcome | `CK_DeliveryReturnInspections_InspectionOutcome_Code` | `InspectionOutcome IN (1,2,3)` |
L267: | Central | `fulfillment.DeliveryDisputes.DisputeStatus` | DisputeStatus | `CK_DeliveryDisputes_DisputeStatus_Code` | `DisputeStatus IN (1,2,3,4,5)` |
L268: | Central | `fulfillment.DeliveryDisputeDecisions.Decision` | DisputeDecision | `CK_DeliveryDisputeDecisions_Decision_Code` | `Decision IN (1,2)` |
L269: | Central | `fulfillment.PickupRetentionPolicies.RetentionDurationUnit` | RetentionDurationUnit | `CK_PickupRetentionPolicies_RetentionDurationUnit_Code` | `RetentionDurationUnit IN (1,2)` |
L270: | Central | `fulfillment.PickupNonCollectionCases.CaseStatus` | RetentionCaseStatus | `CK_PickupNonCollectionCases_CaseStatus_Code` | `CaseStatus IN (1,2,3,4)` |
L274: `fulfillment.DeliveryAttempts.AttemptNumber` is a sequence/count field, not an enum. The single-attempt business rule requires the named constraint `CK_DeliveryAttempts_AttemptNumber_OnlyOne` with predicate `AttemptNumber = 1`. Technical retries reuse the same OperationId and never create a second attempt row.
```

### TD-32J — `docs/technical-design/32j-operations-maintenance-audit-physical-schema.md`

```text
L122: | Branch and Central copy | `operations.ExpenseRequests.RequestStatus` | ExpenseRequestStatus | `CK_ExpenseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6,7)` |
L123: | Branch and Central reference | `operations.ExpenseRequestDocuments.DocumentStage` | ExpenseDocumentStage | `CK_ExpenseRequestDocuments_DocumentStage_Code` | `DocumentStage IN (1,2,3,4,5)` |
L124: | Central | `operations.ExpenseApprovals.Decision` | ExpenseDecision | `CK_ExpenseApprovals_Decision_Code` | `Decision IN (1,2,3)` |
L125: | Branch and Central copy | `operations.ExpenseExecutions.ExecutionStatus` | ExpenseExecutionStatus | `CK_ExpenseExecutions_ExecutionStatus_Code` | `ExecutionStatus IN (1,2,3)` |
L126: | Central | `operations.CashDeposits.DepositStatus` | DepositStatus | `CK_CashDeposits_DepositStatus_Code` | `DepositStatus IN (1,2,3,4,5,6)` |
L127: | Central and Branch asset projection | `maintenance.MaintainableAssets.AssetType` | AssetType | `CK_MaintainableAssets_AssetType_Code` | `AssetType IN (1,2,3,4,5,6)` |
L128: | Central and Branch asset projection | `maintenance.MaintainableAssets.AssetStatus` | AssetStatus | `CK_MaintainableAssets_AssetStatus_Code` | `AssetStatus IN (1,2,3)` |
L129: | Branch and Central workflow copy | `maintenance.MaintenanceRequests.Urgency` | MaintenanceUrgency | `CK_MaintenanceRequests_Urgency_Code` | `Urgency IN (1,2,3,4)` |
L130: | Branch and Central workflow copy | `maintenance.MaintenanceRequests.RequestStatus` | MaintenanceRequestStatus | `CK_MaintenanceRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6,7,8)` |
L131: | Central | `maintenance.MaintenanceAssignments.AssignmentStatus` | MaintenanceAssignmentStatus | `CK_MaintenanceAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3,4)` |
L132: | Central | `maintenance.MaintenanceDocuments.DocumentType` | MaintenanceDocumentType | `CK_MaintenanceDocuments_DocumentType_Code` | `DocumentType IN (1,2,3,4,5)` |
L133: | Central | `maintenance.MaintenanceRequestEvents.EventType` | MaintenanceEventType | `CK_MaintenanceRequestEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6,7,8)` |
L134: | Central | `alerts.AlertDefinitions.Importance` | AlertImportance | `CK_AlertDefinitions_Importance_Code` | `Importance IN (1,2,3,4,5)` |
L135: | Central | `alerts.AlertEvents.ImportanceSnapshot` | AlertImportance | `CK_AlertEvents_ImportanceSnapshot_Code` | `ImportanceSnapshot IN (1,2,3,4,5)` |
L136: | Central | `alerts.AlertEvents.AlertStatus` | AlertStatus | `CK_AlertEvents_AlertStatus_Code` | `AlertStatus IN (1,2,3,4,5)` |
L137: | Central | `alerts.AlertRecipients.RecipientStatus` | AlertRecipientStatus | `CK_AlertRecipients_RecipientStatus_Code` | `RecipientStatus IN (1,2,3,4)` |
L138: | Central | `alerts.AlertDeliveries.Channel` | AlertNotificationChannel | `CK_AlertDeliveries_Channel_Code` | `Channel IN (1,2,3)` |
L139: | Central | `alerts.AlertDeliveries.DeliveryStatus` | AlertDeliveryStatus | `CK_AlertDeliveries_DeliveryStatus_Code` | `DeliveryStatus IN (1,2,3)` |
L140: | Central | `alerts.AlertActions.ActionType` | AlertActionType | `CK_AlertActions_ActionType_Code` | `ActionType IN (1,2,3,4)` |
L141: | Central and Branch local | `audit.AuditEntries.ActorType` | AuditActorType | `CK_AuditEntries_ActorType_Code` | `ActorType IN (1,2,3,4)` |
L142: | Central and Branch local | `audit.AuditEntries.Source` | AuditSource | `CK_AuditEntries_Source_Code` | `Source IN (1,2,3,4)` |
L143: | Central and Branch local | `audit.AuditEntries.Outcome` | AuditOutcome | `CK_AuditEntries_Outcome_Code` | `Outcome IN (1,2,3)` |
L144: | Central and Branch-originated | `audit.SecurityEvents.EventType` | SecurityEventType | `CK_SecurityEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6)` |
L145: | Central and Branch-originated | `audit.SecurityEvents.Severity` | SecuritySeverity | `CK_SecurityEvents_Severity_Code` | `Severity IN (1,2,3,4)` |
L146: | Central and Branch-originated | `audit.SecurityEvents.Source` | SecuritySource | `CK_SecurityEvents_Source_Code` | `Source IN (1,2)` |
L147: | Central and Branch-originated | `audit.SecurityEvents.ReviewStatus` | SecurityReviewStatus | `CK_SecurityEvents_ReviewStatus_Code` | `ReviewStatus IN (1,2,3,4)` |
L148: | Central | `audit.SecurityEventReviews.ReviewOutcome` | SecurityReviewOutcome | `CK_SecurityEventReviews_ReviewOutcome_Code` | `ReviewOutcome IN (1,2,3,4)` |
L149: | Central | `reporting.ReportRunRecords.RunStatus` | ReportRunStatus | `CK_ReportRunRecords_RunStatus_Code` | `RunStatus IN (1,2,3,4)` |
L204: | `operations.ExpenseRequests` | `CK_ExpenseRequests_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
L205: | `operations.ExpenseApprovals` | `CK_ExpenseApprovals_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
L206: | `operations.ExpenseApprovals` | `CK_ExpenseApprovals_ApprovedAmount_ByDecision` | Approve requires `(Decision = 1 AND ApprovedAmount > 0) OR (Decision IN (2,3) AND ApprovedAmount IS NULL)` |
L207: | `operations.ExpenseRequestDocuments` | `CK_ExpenseRequestDocuments_SizeBytes_Positive` | `SizeBytes > 0` |
L208: | `maintenance.MaintenanceWorkLogs` | `CK_MaintenanceWorkLogs_BranchConfirmation_Complete` | (`BranchOperationalConfirmation IS NULL AND ConfirmedByEmployeeId IS NULL AND ConfirmedAtUtc IS NULL AND ConfirmationOperationId IS NULL`) OR (`BranchOperationalConfirmation IS NOT NULL AND ConfirmedByEmployeeId IS NOT NULL AND ConfirmedAtUtc IS NOT NULL AND ConfirmationOperationId IS NOT NULL`) |
L209: | `alerts.AlertDeliveries` | `CK_AlertDeliveries_AttemptNumber_Positive` | `AttemptNumber > 0` |
L210: | `alerts.AlertDeliveries` | `CK_AlertDeliveries_TerminalFailure_Outcome` | `IsTerminalFailure = 0 OR DeliveryStatus = 3` |
L211: | `reporting.ReportRunRecords` | `CK_ReportRunRecords_ReportVersion_Positive` | `ReportVersion > 0` |
L212: | `reporting.ReportRunRecords` | `CK_ReportRunRecords_RowCount_NonNegative` | `RowCount IS NULL OR RowCount >= 0` |
```

### TD-32K — `docs/technical-design/32k-bilingual-product-catalog-physical-schema.md`

No named `CK_` references found by this extraction.

### TD-32L — `docs/technical-design/32l-central-inventory-physical-schema.md`

```text
L390: - `inventory.WarehouseLocations.LocationType`: `CK_WarehouseLocations_LocationType_Code`, `LocationType IN (1,2,3,4)`.
L391: - `inventory.InventoryBatches.BatchStatus`: `CK_InventoryBatches_BatchStatus_Code`, `BatchStatus IN (1,2,3,4,5)`.
L392: - `inventory.InventoryMovements.MovementType`: `CK_InventoryMovements_MovementType_Code`, `MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12)`.
L393: - Central `inventory.StockReservations.ReservationStatus`: `CK_StockReservations_ReservationStatus_Code`, `ReservationStatus IN (1,2,3,4,5,6)`.
L394: - Nullable Central `inventory.StockReservations.ReleaseReason`: `CK_StockReservations_ReleaseReason_Code`, `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)`.
L405: | Central | `inventory.Stocktakes.StocktakeType` | StocktakeType | `CK_Stocktakes_StocktakeType_Code` | `StocktakeType IN (1,2,3)` |
L406: | Central | `inventory.Stocktakes.StocktakeStatus` | StocktakeStatus | `CK_Stocktakes_StocktakeStatus_Code` | `StocktakeStatus IN (1,2,3,4,5,6,7,8)` |
L407: | Central | `inventory.StocktakeFreezeAcknowledgements.AcknowledgementStatus` | StocktakeFreezeAcknowledgementStatus | `CK_StocktakeFreezeAcknowledgements_AcknowledgementStatus_Code` | `AcknowledgementStatus IN (1,2,3,4)` |
L408: | Central | `inventory.StocktakeAssignments.AssignmentStatus` | StocktakeAssignmentStatus | `CK_StocktakeAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3)` |
L409: | Central | `inventory.StocktakeVarianceCases.VarianceReasonCode` (nullable) | VarianceReasonCode | `CK_StocktakeVarianceCases_VarianceReasonCode_Code` | `VarianceReasonCode IS NULL OR VarianceReasonCode IN (1,2,3,4,5,6,7)` |
L410: | Central | `inventory.StocktakeVarianceCases.CaseStatus` | VarianceCaseStatus | `CK_StocktakeVarianceCases_CaseStatus_Code` | `CaseStatus IN (1,2,3,4)` |
L411: | Central | `inventory.StocktakeVarianceDecisions.Decision` | VarianceDecision | `CK_StocktakeVarianceDecisions_Decision_Code` | `Decision IN (1,2)` |
L412: | Central | `inventory.StocktakeSessionEvents.EventType` | StocktakeSessionEventType | `CK_StocktakeSessionEvents_EventType_Code` | `EventType IN (1,2,3,4,5)` |
L413: | Central | `inventory.StockTransfers.TransferStatus` | TransferStatus | `CK_StockTransfers_TransferStatus_Code` | `TransferStatus IN (1,2,3,4,5,6,7,8)` |
L414: | Central | `inventory.StockTransferEvents.EventType` | StockTransferEventType | `CK_StockTransferEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6,7,8,9)` |
L415: | Central synchronized Branch facts | `inventory.StockTransferBranchEvents.BranchRole` | StockTransferBranchRole | `CK_StockTransferBranchEvents_BranchRole_Code` | `BranchRole IN (1,2)` |
L416: | Central synchronized Branch facts | `inventory.StockTransferBranchEvents.EventType` | StockTransferBranchEventType | `CK_StockTransferBranchEvents_EventType_Code` | `EventType IN (1,2,3)` |

L417: | Branch and Central projection | `inventory.InventoryQuarantines.QuarantineReason` | QuarantineReason | `CK_InventoryQuarantines_QuarantineReason_Code` | `QuarantineReason IN (1,2,3,4)` |
L418: | Branch and Central projection | `inventory.InventoryQuarantines.QuarantineStatus` | QuarantineStatus | `CK_InventoryQuarantines_QuarantineStatus_Code` | `QuarantineStatus IN (1,2,3,4)` |
L419: | Branch origin and Central copy | `inventory.InventoryDisposalRequests.RequestStatus` | InventoryDisposalRequestStatus | `CK_InventoryDisposalRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4)` |
L420: | Central | `inventory.InventoryDisposalDecisions.Decision` | InventoryDisposalDecision | `CK_InventoryDisposalDecisions_Decision_Code` | `Decision IN (1,2)` |
L421: | Central and Branch policy projection | `inventory.ExpiryAlertPolicies.AlertImportance` | AlertImportance | `CK_ExpiryAlertPolicies_AlertImportance_Code` | `AlertImportance IN (1,2,3,4,5)` |
L422: | Branch origin and Central copy | `inventory.StockIncreaseRequests.RequestStatus` | StockIncreaseRequestStatus | `CK_StockIncreaseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6)` |
L423: | Central | `inventory.StockIncreaseRequestDecisions.Decision` | StockIncreaseRequestDecision | `CK_StockIncreaseRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |
```

### TD-32M — `docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md`

```text
L266: Central `inventory.StocktakeScopeLineBatchSnapshots.BatchStatusSnapshot` preserves the source Branch `InventoryBatchStatus` at the stocktake freeze boundary. Enforce named CHECK `CK_StocktakeScopeLineBatchSnapshots_BatchStatusSnapshot_Code` with `BatchStatusSnapshot IN (1,2,3,4,5)`. The snapshot must preserve the original code and must not recompute status from current batch state. This constraint is separate from the current-state `CK_InventoryBatches_BatchStatus_Code` allowlist.
L275: | `inventory.StocktakeVarianceDecisionAllocations.AllocationType` | AllocationType | `CK_StocktakeVarianceDecisionAllocations_AllocationType_Code` | `AllocationType IN (1,2,3)` |
L276: | `inventory.StocktakeVarianceDecisionAllocations.CostBasisCode` (nullable) | CostBasisCode | `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_Code` | `CostBasisCode IS NULL OR CostBasisCode IN (1,2,3)` |
L278: Add the separate conditional constraint `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_RequiredForNewAdjustmentBatch` with predicate `AllocationType <> 3 OR CostBasisCode IS NOT NULL`. The code allowlist and the AllocationType-dependent requirement are separate invariants.
```

## 3. Required next verification

1. Normalize the extracted entries into one row per physical database/table/column/constraint, retaining duplicate Central and Branch copies as separate rows.
2. Classify each constraint as numeric-code allowlist, nullable-code allowlist, conditional/state invariant, typed-value invariant, JSON/payload validation, quantity invariant, or other.
3. Cross-reference every numeric-code allowlist against TD-34. Flag missing constraints, extra/unregistered values, stale predicates, duplicate names with different definitions, and mismatched Central/Branch subsets.
4. For each required code field, record the exact parent table, exact column, expected predicate, source authority, projection authority and intended constraint trust state.
5. Only a SQL Server 2025 integration test that queries `sys.check_constraints` and performs positive/negative inserts can establish implementation. Verify `is_disabled = 0` and `is_not_trusted = 0`.
6. Keep this audit separate from the remaining Branch physical-schema approval and final Central/Branch reconciliation gates. It does not authorize DbContexts, EF configurations, DDL or migrations.

## 4. Important known boundaries

- TD-21 Central payment source/confirmation code checks intentionally allow wider sets than Branch POS checks.
- TD-18 inventory status/type values and TD-32L Central projections must retain identical source semantics.
- TD-22 order notifications and TD-23 alert delivery channels are different code families.
- TD-23 AssetType is not TD-15 RegisteredDeviceType.
- Non-enum sequence/count constraints such as DeliveryAttempts.AttemptNumber, Stocktake CountSequence and RecountSequence must not be added to the numeric code registry.

## 5. Procurement typed-value and quantity constraints added by TD-32C §15

| Owning database | Physical field(s) | Required named CHECK | Exact predicate |
|---|---|---|---|
| Central | `procurement.SupplierProductIdentifiers.SupplierProductCode`, `SupplierBarcode` | `CK_SupplierProductIdentifiers_AtLeastOneIdentifier` | `NULLIF(SupplierProductCode, N'') IS NOT NULL OR NULLIF(SupplierBarcode, N'') IS NOT NULL` |
| Central | `procurement.SupplierProductPrices.UnitPurchasePrice` | `CK_SupplierProductPrices_UnitPurchasePrice_NonNegative` | `UnitPurchasePrice >= 0` |
| Central | `procurement.SupplierProductPrices.EffectiveFromUtc`, `EffectiveToUtc` | `CK_SupplierProductPrices_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Branch and Central copy | `procurement.PurchaseRequestLines.RequestedQuantity` | `CK_PurchaseRequestLines_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
| Branch and Central copy | `procurement.SupplierInvoiceLines.InvoicedQuantity` | `CK_SupplierInvoiceLines_InvoicedQuantity_Positive` | `InvoicedQuantity > 0` |
| Branch and Central copy | `procurement.SupplierInvoiceLines.UnitPrice` | `CK_SupplierInvoiceLines_UnitPrice_NonNegative` | `UnitPrice >= 0` |
| Branch and Central copy | `procurement.SupplierInvoiceLines.LineAmount` | `CK_SupplierInvoiceLines_LineAmount_NonNegative` | `LineAmount >= 0` |

These are typed-value/quantity invariants, not numeric enum catalogues; they must not be added to TD-34. Branch and Central copies enforce their own local constraints independently. No cross-database FK is introduced.

## 5.1 Additional Procurement constraints added by TD-32C §15.7–§15.9

| Owning database | Physical field(s) | Required named CHECK | Exact predicate |
|---|---|---|---|
| Central | `procurement.SupplierProductTerms.EffectiveFromUtc`, `EffectiveToUtc` | `CK_SupplierProductTerms_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central | `procurement.SupplierProductTerms.TermsPayload` | `CK_SupplierProductTerms_TermsPayload_Json` | `TermsPayload IS NULL OR ISJSON(TermsPayload, OBJECT)=1` |
| Central | `procurement.SupplierProductTerms.TermsPayload` | `CK_SupplierProductTerms_TermsPayload_Size` | `TermsPayload IS NULL OR DATALENGTH(TermsPayload) <= 32768` |
| Central | `procurement.PurchaseOrderRevisions.SnapshotPayload` | `CK_PurchaseOrderRevisions_SnapshotPayload_Json` | `ISJSON(SnapshotPayload, OBJECT) = 1` |
| Central | `procurement.PurchaseOrderRevisions.SnapshotPayload` | `CK_PurchaseOrderRevisions_SnapshotPayload_Size` | `DATALENGTH(SnapshotPayload) <= 1048576` |
| Central | `procurement.SupplierReturnTerms.AcceptedReasons` | `CK_SupplierReturnTerms_AcceptedReasons_Json` | `AcceptedReasons IS NULL OR ISJSON(AcceptedReasons, OBJECT) = 1` |
| Central | `procurement.SupplierReturnTerms.AcceptedReasons` | `CK_SupplierReturnTerms_AcceptedReasons_Size` | `AcceptedReasons IS NULL OR DATALENGTH(AcceptedReasons) <= 16384` |
| Central | `procurement.PurchaseOrderLines.OrderedQuantity` | `CK_PurchaseOrderLines_OrderedQuantity_Positive` | `OrderedQuantity > 0` |
| Central | `procurement.PurchaseOrderLines.UnitPurchasePrice` | `CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative` | `UnitPurchasePrice >= 0` |
| Central | `procurement.PurchaseOrderLines.LineTotal` | `CK_PurchaseOrderLines_LineTotal_NonNegative` | `LineTotal >= 0` |
| Central | `procurement.SupplierInvoiceDueDates.DueAmount` | `CK_SupplierInvoiceDueDates_DueAmount_Positive` | `DueAmount > 0` |

## 5.2 Product Catalog and Refund line typed-value constraints

| Owning database | Physical field(s) | Required named CHECK | Exact predicate |
|---|---|---|---|
| Central and Branch projection | `catalog.ProductUnitConversions.ConversionFactor` | `CK_ProductUnitConversions_ConversionFactor_Positive` | `ConversionFactor > 0` |
| Central and Branch projection | `catalog.ProductUnitConversions.FromProductUnitId`, `ToProductUnitId` | `CK_ProductUnitConversions_DifferentUnits` | `FromProductUnitId <> ToProductUnitId` |
| Central and Branch projection | `catalog.ProductUnitConversions.EffectiveFromUtc`, `EffectiveToUtc` | `CK_ProductUnitConversions_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central and Branch projection | `catalog.CompositeProductComponents.CompositeProductId`, `ComponentProductId` | `CK_CompositeProductComponents_DifferentProducts` | `CompositeProductId <> ComponentProductId` |
| Central and Branch projection | `catalog.CompositeProductComponents.ComponentQuantity` | `CK_CompositeProductComponents_ComponentQuantity_Positive` | `ComponentQuantity > 0` |
| Central and Branch projection | `catalog.CompositeProductComponents.EffectiveFromUtc`, `EffectiveToUtc` | `CK_CompositeProductComponents_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Branch POS and Central online where RefundLines is persisted | `payments.RefundLines.RefundedQuantity` (nullable) | `CK_RefundLines_RefundedQuantity_Positive_WhenPresent` | `RefundedQuantity IS NULL OR RefundedQuantity > 0` |
| Branch POS and Central online where RefundLines is persisted | `payments.RefundLines.LineRefundAmount` | `CK_RefundLines_LineRefundAmount_Positive` | `LineRefundAmount > 0` |

These are typed-value/quantity invariants, not numeric enum catalogues. The Product Catalog constraints apply independently to Central authority and Branch read-only projection. Refund line constraints apply only in the database that persists the corresponding Refunds authority/copy.


## 7. Procurement batch 2 source additions — 2026-12-04

The following named row-local CHECK constraints were added in TD-32C §18. They are design declarations, not deployed SQL constraints.

- TD-32C L227: `CK_PurchaseRequests_RequestStatus_Code` — `RequestStatus IN (1,2,3,4,5)`.
- TD-32C L228: `CK_PurchaseRequestDecisions_Decision_Code` — `Decision IN (1,2,3)`.
- TD-32C L229: `CK_PurchaseRequestDecisionLines_LineDecision_Code` — `LineDecision IN (1,2,3)`.
- TD-32C L644: `CK_PurchaseRequestDecisionLines_ApprovedQuantity_Valid` — `(LineDecision = 2 AND ApprovedQuantity IS NULL) OR (LineDecision IN (1,3) AND ApprovedQuantity IS NOT NULL AND ApprovedQuantity >= 0)`.
- TD-32C L230: `CK_PurchaseOrders_PurchaseOrderStatus_Code` — `PurchaseOrderStatus IN (1,2,3,4,5)`.
- TD-32C L673: `CK_PurchaseOrders_ApprovalActorTimestamp_Paired` — `(ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL)`.
- TD-32C L231: `CK_PurchaseReceipts_ReceiptStatus_Code` — `ReceiptStatus IN (1,2,3,4,5)`.
- TD-32C L703: `CK_PurchaseReceipts_ExceptionalReason_Required` — `IsExceptionalReceipt = 0 OR NULLIF(LTRIM(RTRIM(ExceptionalReason)), N'') IS NOT NULL`.
- TD-32C L704: `CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission` — `IsExceptionalReceipt = 0 OR ReceiptStatus = 1 OR ExceptionalApprovalId IS NOT NULL`.
- TD-32C L705: `CK_PurchaseReceipts_ApprovalId_OnlyForExceptional` — `ExceptionalApprovalId IS NULL OR IsExceptionalReceipt = 1`.
- TD-32C L706: `CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired` — `(ReceivedAtUtc IS NULL AND ReceivedByEmployeeId IS NULL) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL)`.
- TD-32C L707: `CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted` — `ReceiptStatus IN (1,5) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL)`.
- TD-32C L736: `CK_PurchaseReceiptLines_ReceivedQuantity_Positive` — `ReceivedQuantity > 0`.
- TD-32C L737: `CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative` — `AcceptedQuantity >= 0`.
- TD-32C L738: `CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived` — `AcceptedQuantity <= ReceivedQuantity`.
- TD-32C L739: `CK_PurchaseReceiptLines_ExcessQuantity_NonNegative` — `ExcessQuantity >= 0`.
- TD-32C L740: `CK_PurchaseReceiptLines_UnitCost_NonNegative` — `UnitCost >= 0`.
- TD-32C L232: `CK_PurchaseReceiptDecisions_Decision_Code` — `Decision IN (1,2,3)`.
- TD-32C L233: `CK_PurchaseReceiptDecisions_DecisionType_Code` — `DecisionType IN (1,2,3)`.
- TD-32C L234: `CK_PurchaseReceiptDecisionLines_Decision_Code` — `Decision IN (1,2)`.
- TD-32C L785: `CK_PurchaseReceiptDecisionLines_ApprovedExcessQuantity_NonNegative` — `ApprovedExcessQuantity >= 0`.
- TD-32C L786: `CK_PurchaseReceiptDecisionLines_RejectedQuantity_Zero` — `Decision <> 2 OR ApprovedExcessQuantity = 0`.


## 8. Procurement batch 3 non-code source additions — 2026-12-04

TD-32C §19.6 introduces the following row-local integrity constraints. Code allowlists for invoice status, match status, discrepancy type and resolution status are already represented in the TD-34 code catalogue and the TD-36 code index above; the entries below cover non-code checks and the strict-match row-local guard.

- TD-32C L918: CK_SupplierInvoices_Subtotal_NonNegative — Subtotal >= 0.
- TD-32C L919: CK_SupplierInvoices_TotalAmount_Positive — TotalAmount > 0.
- TD-32C L920: CK_SupplierInvoices_ApprovalActorTimestamp_Paired — (ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL).
- TD-32C L921: CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive — MatchedQuantity > 0.
- TD-32C L922: CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative — MatchedUnitPrice >= 0.
- TD-32C L926: CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired — Open discrepancies have no resolution fields; terminal statuses require actor, timestamp and non-empty reason.
- TD-32C L928: CK_SupplierInvoiceMatchLines_POReceiptLine_Required — PurchaseOrderLineId IS NOT NULL; exceptional receipt lines are not eligible for three-way match.

The match-line CHECK is paired with a Central-local composite FK to the exact PurchaseReceiptLine/ PurchaseOrderLine tuple, preventing a match from pairing an invoice to a different PO line than the one recorded on the physical receipt. These are source declarations only, not evidence of deployed SQL Server constraints.


## 9. Procurement batch 4 non-code source additions — 2026-12-04

TD-32C §20 introduces the following row-local integrity constraints. The existing SupplierReturnStatus, SupplierReturnEventType, SupplierReturnCompensationMethod and SupplierReturnSettlementStatus allowlists remain in the code index above.

- TD-32C L981: CK_SupplierReturnLines_ReturnQuantity_Positive — ReturnQuantity > 0.
- TD-32C L982: CK_SupplierReturnLines_UnitCostSnapshot_NonNegative — UnitCostSnapshot >= 0.
- TD-32C L1028: CK_SupplierReturnSettlements_SettlementAmount_ByMethod — Refund/CreditNote require a positive amount; Replacement requires NULL; AgreedPerCase permits NULL or a positive amount.
- TD-32C L1029: CK_SupplierReturnSettlements_Confirmed_RequiresEvidence — Confirmed requires non-empty SupplierReference, SettledAtUtc and ConfirmedByUserId.

The quantity-availability rule is aggregate and concurrent, not a CHECK constraint. It is enforced by the Branch batch-level transaction/locking contract in TD-32C §20.5 and TD-32E Appendix B. These are source declarations only, not evidence of deployed SQL Server constraints.


## 10. Procurement payload-version and payment/revision checks — 2026-12-05
The following six TD-32C §17.2 row-local checks were present in the physical source but had not been carried into this index; they are now reconciled here (2026-12-13):

- TD-32C L523: `CK_Suppliers_SuspensionReason_Required` — `SupplierStatus <> 3 OR NULLIF(LTRIM(RTRIM(SuspensionReason)), N'') IS NOT NULL`.
- TD-32C L524: `CK_Suppliers_ApprovalActorTimestamp_Paired` — `(ApprovedAtUtc IS NULL AND ApprovedByUserId IS NULL) OR (ApprovedAtUtc IS NOT NULL AND ApprovedByUserId IS NOT NULL)`.
- TD-32C L525: `CK_Suppliers_SuspensionActorTimestamp_Paired` — `(SuspendedAtUtc IS NULL AND SuspendedByUserId IS NULL) OR (SuspendedAtUtc IS NOT NULL AND SuspendedByUserId IS NOT NULL)`.
- TD-32C L561: `CK_SupplierReturnTerms_Version_Positive` — `Version > 0`.
- TD-32C L562: `CK_SupplierReturnTerms_ReturnWindowDays_NonNegative` — `ReturnWindowDays IS NULL OR ReturnWindowDays >= 0`.
- TD-32C L563: `CK_SupplierReturnTerms_EffectivePeriod_Valid` — `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`.


TD-32C now declares these additional named row-local constraints. The source lines below are synchronized with the current TD-32C text; they remain design declarations, not deployed SQL evidence.

- TD-32C L87: `CK_SupplierPayments_PaymentAmount_Positive` — PaymentAmount > 0.
- TD-32C L104: `CK_SupplierPaymentAllocations_AllocatedAmount_Positive` — AllocatedAmount > 0.
- TD-32C L174: `CK_PurchaseOrders_CurrentRevisionNumber_Valid` — CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1.
- TD-32C L174: `CK_PurchaseOrderRevisions_RevisionNumber_Positive` — RevisionNumber >= 1.
- TD-32C L195: `CK_PurchaseOrderRevisions_SnapshotPayload_Json` — ISJSON(SnapshotPayload, OBJECT) = 1.
- TD-32C L564: `CK_SupplierReturnTerms_AcceptedReasons_Json` — AcceptedReasons IS NULL OR ISJSON(AcceptedReasons, OBJECT) = 1.
- TD-32C L196: `CK_PurchaseOrderRevisions_SnapshotPayload_Size` — DATALENGTH(SnapshotPayload) <= 1048576.
- TD-32C L395: `CK_SupplierProductTerms_TermsPayload_Size` — TermsPayload IS NULL OR DATALENGTH(TermsPayload) <= 32768.
- TD-32C L565: `CK_SupplierReturnTerms_AcceptedReasons_Size` — AcceptedReasons IS NULL OR DATALENGTH(AcceptedReasons) <= 16384.


## 11. Inventory/Stock row-local quantity CHECK contracts — 2026-12-05

The following 29 source declarations are row-local integrity checks. Branch and Central copies use the same logical names where applicable; the database scope is indicated by the source document.

- TD-32E L226: `CK_InventoryBatches_OriginalQuantity_Positive` — OriginalQuantity > 0.
- TD-32E L227: `CK_InventoryBatches_UnitCost_NonNegative` — UnitCost >= 0.
- TD-32E L228: `CK_InventoryBalances_QuantityBuckets_NonNegative` — OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0.
- TD-32E L229: `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` — ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity.
- TD-32E L230: `CK_InventoryMovementLines_Quantity_Positive` — Quantity > 0.
- TD-32E L231: `CK_StockReservations_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32E L232: `CK_StockReservations_Quantity_Positive` — Quantity > 0.
- TD-32E L233: `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` — BaseUnitConversionFactorSnapshot > 0.
- TD-32E L234: `CK_StockReservations_BaseQuantity_Conversion_Consistent` — Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3).
- TD-32E L235: `CK_StockReservationAllocations_AllocatedQuantity_Positive` — AllocatedQuantity > 0.
- TD-32E L236: `CK_InventoryQuarantines_Quantity_Positive` — Quantity > 0.
- TD-32E L237: `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32E L238: `CK_InventoryDisposalLines_DisposedQuantity_Positive` — DisposedQuantity > 0.
- TD-32E L239: `CK_StockIncreaseRequests_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32L L503: `CK_InventoryBatches_OriginalQuantity_Positive` — OriginalQuantity > 0.
- TD-32L L504: `CK_InventoryBatches_UnitCost_NonNegative` — UnitCost >= 0.
- TD-32L L505: `CK_InventoryBalances_QuantityBuckets_NonNegative` — OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0.
- TD-32L L506: `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` — ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity.
- TD-32L L507: `CK_InventoryMovementLines_Quantity_Positive` — Quantity > 0.
- TD-32L L508: `CK_StockReservations_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32L L509: `CK_StockReservations_Quantity_Positive` — Quantity > 0.
- TD-32L L510: `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` — BaseUnitConversionFactorSnapshot > 0.
- TD-32L L511: `CK_StockReservations_BaseQuantity_Conversion_Consistent` — Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3).
- TD-32L L512: `CK_InventoryQuarantines_Quantity_Positive` — Quantity > 0.
- TD-32L L513: `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32L L514: `CK_InventoryDisposalLines_DisposedQuantity_Positive` — DisposedQuantity > 0.
- TD-32L L515: `CK_StockIncreaseRequests_RequestedQuantity_Positive` — RequestedQuantity > 0.
- TD-32M L304: `CK_StocktakeScopeLineBatchSnapshots_QuantityBuckets_NonNegative` — OnHandQuantitySnapshot >= 0 AND ReservedQuantitySnapshot >= 0 AND QuarantinedQuantitySnapshot >= 0 AND OtherUnavailableQuantitySnapshot >= 0.
- TD-32M L305: `CK_StocktakeScopeLineBatchSnapshots_UnitCostSnapshot_NonNegative` — UnitCostSnapshot >= 0.

## 12. POS/Sales/Returns row-local CHECK constraints — 2026-12-05

The named predicates below apply independently to Branch-authoritative rows and their Central immutable synchronized-history copies. They are row-local constraints; aggregate allocation/return/refund caps remain transaction-level invariants.

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Branch and Central synchronized history | `CK_SalesInvoiceLines_Quantity_Positive` | `Quantity > 0` | TD-32G L446 |
| Branch and Central synchronized history | `CK_SalesInvoiceLines_BaseQuantity_Positive` | `BaseQuantity > 0` | TD-32G L447 |
| Branch and Central synchronized history | `CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive` | `ConversionFactorSnapshot > 0` | TD-32G L448 |
| Branch and Central synchronized history | `CK_SalesInvoiceLines_MonetaryAmounts_NonNegative` | `UnitPrice >= 0 AND GrossLineAmount >= 0 AND DiscountAmount >= 0 AND NetLineAmount >= 0` | TD-32G L449 |
| Branch and Central synchronized history | `CK_SalesInvoiceLines_DiscountAmount_NotAboveGross` | `DiscountAmount <= GrossLineAmount` | TD-32G L450 |
| Branch and Central synchronized history | `CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount` | `NetLineAmount = GrossLineAmount - DiscountAmount` | TD-32G L451 |
| Branch and Central synchronized history | `CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative` | `DisplayOrder >= 0` | TD-32G L452 |
| Branch and Central synchronized history | `CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType` | `(ValueType = 1 AND TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (ValueType = 2 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (ValueType = 3 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL) OR (ValueType = 4 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)` | TD-32G L453 |
| Branch and Central synchronized history | `CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive` | `AllocationBasisAmount > 0` | TD-32G L454 |
| Branch and Central synchronized history | `CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative` | `AllocatedAmount >= 0` | TD-32G L455 |
| Branch and Central synchronized history | `CK_SalesReturnInspections_InspectedQuantity_Positive` | `InspectedQuantity > 0` | TD-32G L456 |
| Branch and Central synchronized history | `CK_SalesReturnDispositions_Quantity_Positive` | `Quantity > 0` | TD-32G L457 |

The typed-value-group CHECK is separate from the ValueType allowlist and enforces the exact one-group mapping, including a complete bilingual text pair. These are design declarations only; SQL Server 2025 positive/negative execution evidence is pending.

## 13. Product Catalog, CRM and Online payload/row-local CHECK declarations — 2026-12-08

The named predicates below are declared by TD-32B §15 and TD-32I §16 (design declarations; SQL Server 2025 execution evidence recorded in PR #295 (2026-12-12) for the FreeDelivery/CRM/Loyalty subset — the `CK_FreeDeliveryRules_*`, `CK_LoyaltyProgramRules_*`, `CK_CustomerPhoneVerifications_*`, `CK_LoyaltyPointLots_*`, `CK_LoyaltyPointLotAllocations_*`, `CK_ComplaintAssignments_*`, `CK_CustomerDuplicateResolutions_*` and `CK_LoyaltyPointTransactions_SourceType_Code` names with their exact predicates, executed positive/negative on SQL Server 2025 and verified enabled/trusted; the Product Catalog ProductRequestLines entries remain evidence-pending for Phase 6b2 (F-42-03)). Durable messaging CHECKs declared in TD-12 §9 and §10 are indexed in §16 below (F-51-02); they are deliberately not part of this section.

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Central | `CK_ProductRequestLines_ProposedAdditionalInfo_Json` | `ProposedAdditionalInfo IS NULL OR ISJSON(ProposedAdditionalInfo, OBJECT) = 1` | TD-32B L269 |
| Central | `CK_ProductRequestLines_ProposedAdditionalInfo_Size` | `ProposedAdditionalInfo IS NULL OR DATALENGTH(ProposedAdditionalInfo) <= 16384` | TD-32B L270 |
| Central | `CK_FreeDeliveryRules_ConditionPayload_Size` | `DATALENGTH(ConditionPayload) <= 8192` | TD-32I L416 |
| Central | `CK_LoyaltyProgramRules_EarningRulePayload_IsJson` | `ISJSON(EarningRulePayload, OBJECT) = 1` | TD-32I L424 |
| Central | `CK_LoyaltyProgramRules_EarningRulePayload_Size` | `DATALENGTH(EarningRulePayload) <= 16384` | TD-32I L425 |
| Central | `CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson` | `ISJSON(RedemptionRulePayload, OBJECT) = 1` | TD-32I L426 |
| Central | `CK_LoyaltyProgramRules_RedemptionRulePayload_Size` | `DATALENGTH(RedemptionRulePayload) <= 16384` | TD-32I L427 |
| Central | `CK_CustomerPhoneVerifications_AttemptCount_NonNegative` | `AttemptCount >= 0` | TD-32I L433 |
| Central | `CK_CustomerPhoneVerifications_ExpiryPeriod_Valid` | `ExpiresAtUtc > IssuedAtUtc` | TD-32I L434 |
| Central | `CK_LoyaltyProgramRules_PointsValidityDays_Positive` | `PointsValidityDays > 0` | TD-32I L435 |
| Central | `CK_LoyaltyProgramRules_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` | TD-32I L436 |
| Central | `CK_LoyaltyPointLots_EarnedPoints_Positive` | `EarnedPoints > 0` | TD-32I L437 |
| Central | `CK_LoyaltyPointLots_RemainingPoints_Bounded` | `RemainingPoints >= 0 AND RemainingPoints <= EarnedPoints` | TD-32I L438 |
| Central | `CK_LoyaltyPointLots_ExpiryPeriod_Valid` | `ExpiresAtUtc > EarnedAtUtc` | TD-32I L439 |
| Central | `CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive` | `AllocatedPoints > 0` | TD-32I L440 |
| Central | `CK_ComplaintAssignments_UnassignedAfterAssigned` | `UnassignedAtUtc IS NULL OR UnassignedAtUtc > AssignedAtUtc` | TD-32I L441 |
| Central | `CK_CustomerDuplicateResolutions_DifferentCustomers` | `DuplicateCustomerId <> CanonicalCustomerId` | TD-32I L442 |

## 14. Product Catalog row-local and localized-pair CHECK declarations — 2026-12-08

The named predicates below are declared by TD-32B §16 (design declarations only; SQL Server 2025 execution evidence is pending), closing TD-42 F-42-02.

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Central + Branch projection | `CK_ProductCategories_DisplayOrder_NonNegative` | `DisplayOrder >= 0` | TD-32B L288 |
| Central + Branch projection | `CK_ProductCategories_DifferentParent` | `ParentCategoryId <> ProductCategoryId` | TD-32B L289 |
| Central + Branch projection | `CK_ProductBranchAvailability_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` | TD-32B L290 |
| Central + Branch projection | `CK_ProductUnits_QuantityPrecision_Valid` | `QuantityPrecision BETWEEN 0 AND 3` | TD-32B L291 |
| Central + Branch projection | `CK_ProductAttributeDefinitions_DisplayOrder_NonNegative` | `DisplayOrder >= 0` | TD-32B L292 |
| Central + Branch projection | `CK_ProductAttributes_DisplayOrder_NonNegative` | `DisplayOrder >= 0` | TD-32B L293 |
| Central + Branch projection | `CK_ProductAttributes_ValueGroup_ExactlyOne` | `(TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)` | TD-32B L294 |
| Central + Branch projection | `CK_ProductMedia_SizeBytes_Positive` | `SizeBytes > 0` | TD-32B L295 |
| Central + Branch projection | `CK_ProductCategories_Description_Pair` | `(DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)` | TD-32B L305 |
| Central + Branch projection | `CK_Brands_Description_Pair` | `(DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)` | TD-32B L306 |
| Central + Branch projection | `CK_Products_Description_Pair` | `(DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)` | TD-32B L307 |
| Central + Branch projection | `CK_ProductAttributeDefinitions_Description_Pair` | `(DescriptionAr IS NULL AND DescriptionEn IS NULL) OR (DescriptionAr IS NOT NULL AND DescriptionEn IS NOT NULL)` | TD-32B L308 |
| Central + Branch projection | `CK_ProductAttributeDefinitions_UnitLabel_Pair` | `(UnitLabelAr IS NULL AND UnitLabelEn IS NULL) OR (UnitLabelAr IS NOT NULL AND UnitLabelEn IS NOT NULL)` | TD-32B L309 |
| Central + Branch projection | `CK_ProductMedia_AltText_Pair` | `(AltTextAr IS NULL AND AltTextEn IS NULL) OR (AltTextAr IS NOT NULL AND AltTextEn IS NOT NULL)` | TD-32B L310 |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedDescription_Pair` | `(ProposedDescriptionAr IS NULL AND ProposedDescriptionEn IS NULL) OR (ProposedDescriptionAr IS NOT NULL AND ProposedDescriptionEn IS NOT NULL)` | TD-32B L311 |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedBrandName_Pair` | `(ProposedBrandNameAr IS NULL AND ProposedBrandNameEn IS NULL) OR (ProposedBrandNameAr IS NOT NULL AND ProposedBrandNameEn IS NOT NULL)` | TD-32B L312 |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedUnitDescription_Pair` | `(ProposedUnitDescriptionAr IS NULL AND ProposedUnitDescriptionEn IS NULL) OR (ProposedUnitDescriptionAr IS NOT NULL AND ProposedUnitDescriptionEn IS NOT NULL)` | TD-32B L313 |

These are design declarations only; SQL Server 2025 positive/negative execution evidence is pending.

## 15. Online/Fulfillment row-local CHECK declarations — 2026-12-08

The named predicates below are declared by TD-32I §17 (design declarations; SQL Server 2025 positive/negative execution evidence recorded in PR #295 (2026-12-12): all seven Central and three Branch CHECKs executed with approved values accepted and violations rejected (error 547), catalog-verified enabled and trusted), closing TD-48 F-48-04.

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Central | `CK_CartLines_Quantity_Positive` | `Quantity > 0` | TD-32I L456 |
| Central | `CK_DeliveryFeeRules_FeeAmount_NonNegative` | `FeeAmount >= 0` | TD-32I L457 |
| Central | `CK_DeliveryFeeRules_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` | TD-32I L458 |
| Central | `CK_FreeDeliveryRules_EffectivePeriod_Valid` | `EffectiveToUtc > EffectiveFromUtc` | TD-32I L459 |
| Central | `CK_StorePolicies_MinimumOrderAmount_NonNegative` | `MinimumOrderAmount >= 0` | TD-32I L460 |
| Central | `CK_NotificationDeliveryAttempts_AttemptNumber_Positive` | `AttemptNumber > 0` | TD-32I L461 |
| Central | `CK_PickupRetentionPolicies_RetentionDurationValue_Positive` | `RetentionDurationValue > 0` | TD-32I L462 |
| Branch | `CK_PickingLines_PickedQuantity_Bounded` | `PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity` | TD-32I L470 |
| Branch | `CK_PickingLineScans_ScannedBarcode_NotEmpty` | `LEN(LTRIM(RTRIM(ScannedBarcode))) > 0` | TD-32I L471 |
| Branch | `CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive` | `ReturnedQuantity > 0` | TD-32I L472 |

These were design declarations; SQL Server 2025 positive/negative execution evidence recorded in PR #295 (2026-12-12) — all ten CHECKs executed against SQL Server 2025 with approved values accepted and violations rejected (error 547), each enabled and trusted in `sys.check_constraints`.

## 16. Durable messaging CHECK registry — 2026-12-08

The named predicates below are declared by TD-12 §9.2 (payload) and TD-12 §10.1 (row-local), closing TD-51 F-51-01 and F-51-02 at design level. They are design declarations; SQL Server 2025 positive/negative execution evidence is recorded in PR #294 (2026-12-12).

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Central and each Branch | `CK_OutboxMessages_Payload_IsJson` | `ISJSON(Payload, OBJECT) = 1` | TD-12 L285 |
| Central and each Branch | `CK_OutboxMessages_Payload_Size` | `DATALENGTH(Payload) <= 262144` | TD-12 L286 |
| Central and each Branch | `CK_InboxMessages_Payload_IsJson` | `ISJSON(Payload, OBJECT) = 1` | TD-12 L287 |
| Central and each Branch | `CK_InboxMessages_Payload_Size` | `DATALENGTH(Payload) <= 262144` | TD-12 L288 |
| Central and each Branch | `CK_InboxMessages_OutcomePayload_IsJson` | `OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1` | TD-12 L289 |
| Central and each Branch | `CK_InboxMessages_OutcomePayload_Size` | `OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536` | TD-12 L290 |
| Central and each Branch | `CK_ProcessedOperations_ResultPayload_IsJson` | `ResultPayload IS NULL OR ISJSON(ResultPayload, OBJECT) = 1` | TD-12 L291 |
| Central and each Branch | `CK_ProcessedOperations_ResultPayload_Size` | `ResultPayload IS NULL OR DATALENGTH(ResultPayload) <= 65536` | TD-12 L292 |
| Central only | `CK_BranchCommands_Payload_IsJson` | `ISJSON(Payload, OBJECT) = 1` | TD-12 L293 |
| Central only | `CK_BranchCommands_Payload_Size` | `DATALENGTH(Payload) <= 262144` | TD-12 L294 |
| Central only | `CK_BranchCommands_OutcomePayload_IsJson` | `OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1` | TD-12 L295 |
| Central only | `CK_BranchCommands_OutcomePayload_Size` | `OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536` | TD-12 L296 |
| Central and each Branch | `CK_OutboxMessages_SchemaVersion_Positive` | `SchemaVersion > 0` | TD-12 L316 |
| Central and each Branch | `CK_OutboxMessages_AttemptCount_NonNegative` | `AttemptCount >= 0` | TD-12 L317 |
| Central and each Branch | `CK_OutboxMessages_DeliveryStatus_Code` | `DeliveryStatus IN (0,1,2,3)` | TD-12 L318 |
| Central and each Branch | `CK_OutboxMessages_AggregateSequence_Positive` | `AggregateSequence IS NULL OR AggregateSequence > 0` | TD-12 L319 |
| Central and each Branch | `CK_OutboxMessages_SourceSystem_Code` | `SourceSystem IN (1,2)` | TD-12 L320 |
| Central and each Branch | `CK_InboxMessages_SchemaVersion_Positive` | `SchemaVersion > 0` | TD-12 L321 |
| Central and each Branch | `CK_InboxMessages_AttemptCount_NonNegative` | `AttemptCount >= 0` | TD-12 L322 |
| Central and each Branch | `CK_InboxMessages_ProcessingStatus_Code` | `ProcessingStatus IN (0,1,2,3,4)` | TD-12 L323 |
| Central and each Branch | `CK_InboxMessages_SourceSystem_Code` | `SourceSystem IN (1,2)` | TD-12 L324 |
| Central only | `CK_BranchCommands_SchemaVersion_Positive` | `SchemaVersion > 0` | TD-12 L325 |
| Central only | `CK_BranchCommands_CommandStatus_Code` | `CommandStatus IN (0,1,2,4)` | TD-12 L326 |
| Central and Branch | `CK_SyncCheckpoints_Direction_Code` | `Direction IN (1,2)` | TD-12 L327 |
| Central and Branch | `CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative` | `LastAcknowledgedSequence IS NULL OR LastAcknowledgedSequence >= 0` | TD-12 L328 |

The five technical messaging families (`SourceSystem`, Outbox `DeliveryStatus`, Inbox `ProcessingStatus`, BranchCommand `CommandStatus`, `SyncCheckpoint` `Direction`) are explicitly exempted from the TD-34 business registry and TD-38/TD-39/TD-40 parity coverage under the owner decision recorded in TD-34 §23; their authoritative numeric values are TD-12 §4.

## 17. Durable messaging lease/status/outcome pairing CHECKs - 2026-12-09

The ten named predicates below are declared by TD-12 §10.1 (added 2026-12-09), closing TD-51 F-51-03 at design level. They are row-local column-pair invariants only — state transitions, lease ownership and worker concurrency remain atomic transaction logic. They are design declarations; SQL Server 2025 positive/negative execution evidence is recorded in PR #294 (2026-12-12). These are not code allowlists and stay outside TD-34/TD-38/TD-39/TD-40 per TD-12 §10.2.

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Central and each Branch | `CK_OutboxMessages_Leased_RequiresLeaseFields` | `DeliveryStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)` | TD-12 L329 |
| Central and each Branch | `CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt` | `DeliveryStatus <> 2 OR AcknowledgedAtUtc IS NOT NULL` | TD-12 L330 |
| Central and each Branch | `CK_OutboxMessages_TerminalState_ClearsLease` | `DeliveryStatus NOT IN (2,3) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)` | TD-12 L331 |
| Central and each Branch | `CK_InboxMessages_Processing_RequiresLeaseFields` | `ProcessingStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)` | TD-12 L332 |
| Central and each Branch | `CK_InboxMessages_AppliedRejected_RequireProcessedOutcome` | `ProcessingStatus NOT IN (2,3) OR (ProcessedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)` | TD-12 L333 |
| Central and each Branch | `CK_InboxMessages_Quarantined_RequiresProcessedError` | `ProcessingStatus <> 4 OR (ProcessedAtUtc IS NOT NULL AND LastErrorCode IS NOT NULL)` | TD-12 L334 |
| Central and each Branch | `CK_InboxMessages_NonProcessing_ClearsLease` | `ProcessingStatus IN (0,1) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)` | TD-12 L335 |
| Central only | `CK_BranchCommands_Leased_RequiresLeaseFields` | `CommandStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)` | TD-12 L336 |
| Central only | `CK_BranchCommands_Acknowledged_RequiresResult` | `CommandStatus <> 2 OR (AcknowledgedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)` | TD-12 L337 |
| Central only | `CK_BranchCommands_TerminalState_ClearsLease` | `CommandStatus NOT IN (2,4) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)` | TD-12 L338 |

These ten CHECKs bring the TD-12 named-CHECK total to 35 (12 payload in §9.2, 13 row-local status/sequence in §10.1, 10 pairing in §10.1) and the TD-36 source-reference total to 446 (recounted 2026-12-09).


## 18. Branch access snapshot permission result code source reconciliation — 2026-12-13

The final Branch snapshot permission result catalogue is declared by TD-32D and cross-referenced by TD-32A. The same named physical CHECK is one Branch constraint, not separate Central and Branch constraints:

- TD-32A L209: `CK_BranchAccessSnapshotPermissions_Effect_Code` — `Effect IN (1,2)`.
- TD-32D L148: `CK_BranchAccessSnapshotPermissions_Effect_Code` — `Effect IN (1,2)`.

TD-34 §21 remains the numeric authority: Granted=1, Denied=2. A missing row in the active snapshot means denied by default.

## 19. Branch pricing snapshot lifecycle CHECK — 2026-12-15

The Branch-local `pricing.BranchPricingSnapshots` table declares one row-local integrity CHECK in TD-32F §15:

| Owning database | Required named CHECK | Exact predicate | Source |
|---|---|---|---|
| Each Branch | `CK_BranchPricingSnapshots_VersionNumbers_Positive` | `PriceVersionNumber > 0 AND PromotionVersionNumber > 0` | TD-32F L345 |

This is a positive-version integrity predicate, not a numeric-code allowlist. It is indexed here for source traceability and must not be added to the TD-34 code-family parity scope.
