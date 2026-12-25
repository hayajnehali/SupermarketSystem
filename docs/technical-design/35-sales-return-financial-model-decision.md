# TD-35 — Approved POS Sales Return Financial Model

**Version:** 1.0
**Status:** Owner-approved decision
**Approval date:** 2026-12-01
**Scope:** Branch POS sales returns — financial document model and reporting
**Related decisions:** TD-31 and the approved Sales/Payments Domain decisions

## 1. Approved decision

A POS sales return is recorded as a separate **Sales Return transaction** linked to the original sales invoice. It is **not** issued as a second sales invoice or a separate return invoice.

The approved model consists of:

- The original `SalesInvoice`, which remains immutable.
- A `SalesReturns` record representing the return transaction.
- Its `SalesReturnLines`, representing the returned invoice lines and quantities.
- The cash refund execution and cash-drawer event when a refund is due, following the existing refund rules.

No new sales-invoice number is allocated for a return. The return is identified by its own return record identity and its reference to the original invoice.

## 2. Original invoice immutability

- The original invoice header, lines, quantities, prices, discounts, taxes and completed-sale snapshots are not edited to reflect a later return.
- A partial or full return does not rewrite, delete, cancel or replace the original invoice.
- The return record references the original invoice and the relevant original invoice line(s).
- Multiple return transactions may be associated with the same original invoice, subject to the approved return validation and refundable-balance controls.
- The original invoice remains available for historical printing and audit exactly as it was completed.

## 3. Return financial data

The return transaction records the financial effect of the returned goods using the original invoice's sale-time values and allocations. It does not create a second sale.

Keep these concepts distinct:

1. **Return Amount** — the value recognized for the returned goods against the original sale, calculated from the applicable original invoice snapshots and allocations.
2. **Refund Amount** — the cash amount actually payable/paid to the customer under the approved refund workflow. It must comply with the approved refund limits and authorization requirements.
3. **Restock Value** — the inventory valuation of quantities accepted back into stock. It is determined by the inventory costing rules and is not the customer's refund amount.

These values must not be treated as interchangeable. Inspection outcome and stock disposition do not rewrite the original invoice's sale price or historical cost snapshots.

## 4. Net sales reporting

- Net sales reporting derives from completed original sales and their posted/recognized sales-return transactions.
- The return's recognized Return Amount reduces the sales value attributable to the original sale.
- Reports must show original sales, return amounts and net sales separately so the original transaction remains visible.
- The cash Refund Amount is reported as a cash payout/refund measure; it is not used as a substitute for Return Amount when calculating net sales.
- This decision defines the POS return model and reporting relationship. It does not override statutory tax/accounting rules or introduce new tax treatment beyond the approved invoice and return calculation rules.

## 5. Refund execution

- Refunds remain cash-only, as already approved for the Payments Domain.
- The refund is recorded as a separate financial execution and corresponding cash-drawer transaction; it is not represented by editing the original invoice or by creating a new sales invoice.
- Existing approval requirements for returns against invoices with successful electronic tenders remain in force.
- Existing refundable-amount caps, concurrency controls, idempotency and audit requirements remain in force.

## 6. Inventory is a separate concern

- Recording the financial return does not automatically make returned goods available for sale.
- Inspection and disposition remain governed by the approved Sales and Inventory Domain behavior.
- Only quantities accepted as sellable may be posted to available stock.
- The physical method for reintroducing accepted quantities when the original batch is depleted, transferred or closed remains a separate batch-restoration business decision. This approval does **not** decide that policy and must not be interpreted as approval to restore stock directly to the original batch or to create a replacement batch.

## 7. Example

A customer purchases three units at JOD 10 each:

| Transaction | Amount |
|---|---:|
| Original invoice | JOD 30 |
| Return of two units | JOD 20 |
| Net sales attributable to the invoice after the return | JOD 10 |

The original invoice remains JOD 30. The JOD 20 return is recorded separately against it. The actual cash refund and inventory restock value are recorded independently according to the return outcome and applicable policies.

## 8. Explicit non-goals

This decision does not:

- Create a separate Sales Return Invoice or consume a sales-invoice sequence number.
- Modify or regenerate the original invoice.
- Decide no-invoice/exceptional returns.
- Change the approved cash-only refund policy.
- Decide tax-document issuance or statutory tax adjustments not already covered by approved requirements.
- Resolve the original-batch restoration policy.
- Approve any new physical table/column design beyond the conceptual use of the existing `SalesReturns` and `SalesReturnLines` model.

## 9. Implementation guidance

Implement the return as a distinct Branch POS transaction linked to the original invoice. Keep original invoice facts immutable; record return financial values, refund execution and inventory disposition as separate but correlated facts. Apply the existing Branch transaction, idempotency, concurrency, audit and Outbox rules to the relevant local effects.