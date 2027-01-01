# TD-66 — Cashier Shift and Cash Sale

**Status:** Owner-approved decisions (2027-01-01); the backend of parts A and B-1 is implemented
**Depends on:** TD-05, TD-31, TD-35, TD-62, TD-64 and TD-65
**Scope:** Opening and closing a cashier shift, cash in the drawer, and selling for cash in the branch, also without internet.

## Parts

| Part | Content | State |
|---|---|---|
| 8-A | Shift, drawer and cash sale inside the branch | Implemented |
| 8-B-1 | Invoices and shifts reach Central, and Central reviews cash differences | Implemented |
| 8-B-2 | Selling stops after the offline limit, and Central authorizes it again | Next |

## Requirements

| Requirement | Result |
|---|---|
| POS-01, a shift with its opening cash comes first | Done |
| POS-02, find a product by barcode, name or SKU | Done with the product endpoints of TD-61 |
| POS-03 and POS-20, pieces and weight | Done. The source of every weight is stored, and the employee when it was typed in. Reading the scale belongs to the user interface |
| POS-05 and POS-08, approved prices only | Done for base prices. The cashier cannot set a price or a discount |
| POS-09, the whole total is paid | Done for cash |
| POS-10 and POS-11, invoice number | Done |
| POS-14 and POS-15, expected and counted cash | Done. The expected cash cannot be edited and a difference cannot be deleted |
| POS-16, offline limit | Selling stops with the access of the branch, at most 24 hours after the last check by Central. The gate for selling again is part B-2 |
| POS-17 and POS-19, only sellable stock | Done |
| POS-18 and PRC-10, the invoice keeps its values | Done |
| PRC-12, a changed price is confirmed first | Done |
| BRS-INV-011 to 016, batches and their real costs | Done |
| POS-04, 06, 07, 12 and 13: composite products, suspended sales, cancellation and reprint | Later stages |

## Owner decisions

1. **One shift on a device** that is not closed, and one for a cashier (TD-31).
2. **The cashier counts first.** Nobody sees the expected cash of an open shift. The count is stored, then the difference appears, and then the cashier writes the reason.
3. **A forgotten shift** is closed by an employee with a special permission.
4. **Cash in or out** of the drawer, apart from sales, needs its own permission and a reason.
5. **Cash is not rounded to coins.** The total is rounded to two decimals only, as in TD-31.
6. **A line keeps its exact amount**, and only the total of the invoice is rounded. This changes the three decimals of TD-31, section 7, for the amounts of a line and for their sum.
7. **Two parts**, each with its own pull request.

## Example

| Step | Result |
|---|---|
| Ahmad opens his shift with 50.00 | The drawer should hold 50.00 |
| Rice, 1.255 kg at 2.35 | 2.94925 |
| Milk, 6 pieces at 0.65 | 3.90 |
| Milk, one box at 7.25 | 7.25 |
| Sum 14.09925 | The customer pays **14.10** |
| The customer hands over 20.00 | The change is **5.90**, and the invoice is `BR1-2027-000001` |
| A manager takes out 40.00 | The drawer should hold 24.10 |
| Ahmad counts 22.10 | A difference of -2.00 appears, and he writes the reason |

## The sale

The point of sale sends the whole basket once, with the price that the cashier saw on every line. One save stores all of it or nothing:

1. The invoice with its number.
2. The payment, with the cash that the customer handed over.
3. The stock that leaves each batch, and its movement.
4. The cash in the drawer of the shift.

**Price.** The displayed price never sets the price. If it differs from the current one, the sale is refused with the current price, so the cashier shows it and sends the sale again.

**Stock.** The sale takes the batch that expires first. Batches without an expiry date follow, the oldest receipt first. Only active locations that are marked for selling count. Expired, reserved, quarantined and otherwise unavailable quantities are never sold. `SellableStock` in Branch.Domain holds this rule.

**Cost.** Every line stores the batches it came from and their real cost.

**Number.** `InvoiceSequence` counts for each year of the branch calendar. The branch code comes from Central with the access of the branch.

**A repeated sale.** If the answer is lost, the point of sale sends the same `OperationId` again and gets the same invoice.

**Registers at the same time.** Two registers that finish together need the same next number, and often the same batch. The one that comes second does not fail: everything is read and checked again, up to 12 times. Therefore a number is never skipped or repeated, and the last piece is sold once.

## The shift

| State | Meaning |
|---|---|
| Open | Sales, and cash in and out |
| Closing | The cash is counted and differs; the reason is missing. No sale and no new shift |
| Closed | Finished. Without a difference, the count closes the shift at once |

- The count is final. A wrong count stays visible with its reason, also in Central.
- The shift keeps its expected cash and changes it with every cash transaction. The count compares it with the sum of all transactions. A sale and a count at the same moment cannot both be saved without knowing of each other.
- A shift opens only on a registered point of sale.
- Cash out cannot be more than the drawer should hold.

## Part B: owner decisions

The owner approved these on 2027-01-01 (BRC-46 to BRC-53):

1. **A shift without a difference** needs no review.
2. **A review** ends with an approval. Before that it can be put under investigation, and then the approval needs a note. The counted cash never changes.
3. **The reviewer** is an employee with a special permission who did not count the cash or close the shift.
4. **An invoice with an issue** is stored with a warning and not refused, because the customer already paid.
5. **Costs** of the sold goods are visible in Central with a special permission.
6. **A branch that was closed** and recorded nothing during the interruption needs no authorization to sell again. This is an exception to OFF-017, which otherwise stays.
7. **Before the authorization** Central checks that every invoice arrived without a missing number, that the totals match, that no issue is open, and that the branch confirms that its stock matches its movements.
8. **The offline limit** stays at 24 hours for now. A longer one is not possible, because sign-in ends then (OFF-003).

Decisions 1 to 5 are implemented in B-1. Decisions 6 to 8 belong to B-2.

## Sales and shifts in Central (B-1)

The worker of the branch sends what is new every minute: invoices first, then shifts.

| Record | When it is sent | Afterwards |
|---|---|---|
| Invoice | After the sale | Never changes |
| Shift | After the cash is counted | Once more when the reason closes it |

- **An open shift is not sent**, so nobody sees its expected cash in Central either. Its invoices are visible.
- **Nothing is lost or stored twice.** The branch moves on only after Central confirmed a page of at most 200 records. Sending a page again changes nothing.
- Central stores what happened in the branch and never changes it: `BranchSalesInvoice` and `BranchCashierShift`.
- The details of a shift show how many invoices of it arrived and their sum, next to what the branch counted. The sum covers all invoices, which are cash only until the card stage.

### Issues of an invoice

| Issue | Meaning |
|---|---|
| Unknown product | Central does not know a product or its unit |
| Duplicate number | Another invoice of the branch has the same number |
| Amounts do not match | The lines, the total and the payments do not fit together |

- An employee looks into it and writes a note. This closes the issue and does not change the invoice.
- Only content that is no invoice at all is refused, for example one without lines or from another branch. The branch keeps it with the reason in `SyncRejections`.

### Review of a cash difference

| Status | Meaning |
|---|---|
| `AwaitsReason` | The cash is counted, and the branch has not explained the difference yet |
| `NotNeeded` | The cash matched |
| `AwaitsReview` | A difference waits for Central |
| `UnderInvestigation` | Somebody looks into it; the note says what |
| `Approved` | Finished |

- Every step is kept with its employee, time and note.
- The cashier of the shift cannot review it either, also when a manager counted the cash.
- A shift whose expected cash does not follow from its opening cash, sales and movements also waits for a review, even without a difference.

## API

| Endpoint of the branch | Permission |
|---|---|
| `POST api/CashierShifts`, `GET current`, `POST current/cash-count`, `POST current/cash-difference-reason` | `branch.cashier-shifts.work` |
| `GET api/CashierShifts`, `GET {id}` | `branch.cashier-shifts.view` |
| `POST api/CashierShifts/{id}/cash-count`, `POST {id}/cash-difference-reason` | `branch.cashier-shifts.close-for-others` |
| `POST api/CashierShifts/{id}/cash-movements` | `branch.cashier-shifts.move-cash` |
| `POST api/SalesInvoices` | `branch.sales-invoices.create` |
| `GET api/SalesInvoices`, `GET {id}` | `branch.sales-invoices.view` |

| Endpoint of Central | Permission |
|---|---|
| `GET api/SalesInvoices`, `GET {id}` | `central.sales-invoices.view` |
| Costs in an invoice | `central.sales-invoices.view-costs` as well |
| `POST api/SalesInvoices/{id}/resolve-issues` | `central.sales-invoices.resolve-issues` |
| `GET api/CashierShifts`, `GET {id}` | `central.cashier-shifts.view` |
| `POST api/CashierShifts/{id}/investigate-difference`, `/approve-difference` | `central.cashier-shifts.review-differences` |
| `POST api/BranchSynchronization/sales-invoices`, `/cashier-shifts` | The key of the branch |

- A cashier needs `cashier-shifts.work`, `sales-invoices.create` and `products.view`.
- `sales-invoices.view` shows the sales of every shift, so its holder can work out the expected cash. Do not give it to a cashier.
- The cost of an invoice line needs `branch.stock.view-costs` as well.

## Changes to the model

- **Branch, new tables:** shifts with their cash transactions and count, invoices with lines, payment allocations and batch issues, payments, and the yearly invoice counters.
- The amount of a line and the sum of the lines keep six decimals, the cost of a batch issue nine. The payable total keeps its two decimals in `decimal(18,3)`.
- `BranchAccessSnapshot` records the branch code, so the access content has schema version 4 (TD-41).
- **Central, new tables:** invoices of the branches with lines and payments, and their shifts with cash movements and review steps.
- `PaymentMethodIds.Cash` is a fixed identity. Central will define the list of electronic methods with the card stage, and must use the same identity for cash.
- Discounts, composite components, attribute values and print records of an invoice have no tables until their stages.
- A deadlock that SQL Server resolves by undoing a save is now a normal conflict in both hosts, so a sale is tried again.

## Known limits

- **Selling again after the offline limit.** When the connection returns, the branch can sell again without an authorization by Central. OFF-013 to OFF-018 require one. It needs the sales in Central, so it belongs to part B-2 and must exist before the first real sale.
- Central learns about a sale about a minute later, or when the connection returns. It does not see the stock of the branch.
- A refused record is not sent again by itself. Part B-2 must let the branch send it again after the cause is corrected.
- Nothing alerts Central about a new issue or difference yet. Employees find them in the lists.
- Bank deposits of the collected cash, and deducting missing cash from a salary, are later stages.
- **Tax and electronic invoicing** are not supported by an earlier decision. The owner must clear with the accountant before the first real sale whether they apply and whether prices include tax.
- A paid invoice cannot be cancelled and goods cannot be returned yet.
- If the system shows less stock than the shelf holds, the sale is refused. The stocktake that corrects it is not built.
- A composite product cannot be sold from the stock of its components yet.
- Basket discounts still expect line amounts with three decimals. The promotion stage must adapt them to exact amounts.
- Central and the branches must be deployed together, and `sync-permissions` must run in Central.
- No migration and no user interface.
