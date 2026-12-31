# TD-64 — Selling Prices

**Status:** Owner-approved decisions (2026-12-31); the backend is implemented
**Depends on:** TD-05, TD-31, TD-60 and TD-61
**Scope:** Base selling prices: preparing, approving and publishing them in Central, and applying them in the branch, also without internet.

## Requirements

| Requirement | Result |
|---|---|
| PRC-01, only Central changes prices | Done. The branch only reads them |
| PRC-02, one price for all branches | Done. An exception for one branch is a later stage |
| PRC-03, start and end of a price | Done |
| PRC-04, history with actor, approval and time | Done. A published list never changes, so the lists are the history |
| PRC-08, last approved prices without internet | Done. Prices that start later arrive in advance |
| PRC-10, old invoices keep their price | Belongs to the sale, which copies the price |
| PRC-05 to 07 and 09, promotions and coupons | Later stage |

## Owner decisions

1. **Price lists.** A price changes through a list that holds only the prices that change. Everything else keeps its price. A list is a draft, then approved, then published.
2. **Approval** has its own permission, apart from preparing a list. One person can hold both.
3. **Period.** The start is required and the end is optional. After the end the previous price applies again.
4. **One price** for all branches.
5. **A unit without a price** is not sold, and Central can list such units. A price of zero is refused.
6. **Overlap.** Of two effective prices, the one that started last applies, also when it is a normal price that starts during a temporary one.
7. **Place of the order.** The order of the prices stays in `PublishedPriceQueries` in shared Infrastructure, as a named exception in `AGENTS.md`. A copy in each host could make the price in the branch differ from the price in Central.
8. **Slow reading of a large list.** It does not block the merge, but it must be solved before the first branch starts (see Known limits).

The owner also moved branch requests, supplier invoices and supplier returns after the first sale.

## Which price applies

Among the prices of a unit that are effective now:

1. The one that **started last** applies.
2. If two started at the same moment, the one that was **published last** applies.

| List | Price | From | To |
|---|---|---|---|
| 1 | 1.00 | 1 January | — |
| 2 | 0.90 | 1 March | 8 March |
| 3 | 1.10 | 1 April | — |

The price is 1.00 in February, 0.90 from 1 to 7 March, 1.00 again from 8 March, and 1.10 from April.

- A normal price that starts during a temporary one replaces it, because it started later.
- **For users:** to let an offer run to its end, the new normal price starts at the exact time when the offer ends, not only on the same day. In the example the offer ends at the start of 8 March. A price of 1.10 that starts on 5 March ends the offer on that day; with a start at the start of 8 March the offer is complete.
- The same rule stops a wrong offer: a new list that starts now replaces it, and the wrong one stays in the history.
- Nothing warns the user yet that a new price cuts a running offer short. This is a recommended addition to the approval.
- A mistake is corrected with a new list. A list that has not started yet is replaced by a new list with the same start.
- `PublishedPrice` in `Supermarket.Domain.Shared` states this rule once, and `PublishedPriceQueries` applies it in the queries of both hosts.

## API

| Endpoint | Permission |
|---|---|
| Central `GET api/PriceVersions`, `{id}` | `central.prices.view` |
| Central `POST api/PriceVersions`, `PUT {id}` | `central.prices.create` |
| Central `POST api/PriceVersions/{id}/approve`, `/publish` | `central.prices.approve` |
| Central `GET api/SellingPrices`, with `hasPrice=false` for units without a price | `central.prices.view` |
| Central `GET api/SellingPrices/history` | `central.prices.view` |
| Central `price-changes` on `api/BranchSynchronization` | The branch key |
| Branch `GET api/Products/{id}` and `by-barcode/{barcode}`: `sellingPrice` of each unit | `branch.products.view` |

Run `sync-permissions` in Central after deployment.

## Rules

- **Units.** Each unit has its own price. The unit must be active and for sale. The product can still be a draft, so that it has a price on its first day, but it cannot be deactivated. Approval checks this again.
- **Amounts.** A price is above zero and has at most three decimals. Only the invoice total is rounded (TD-31, section 7).
- **Size.** One list has 1 to 1000 prices, and a unit appears once.
- **Never in the past.** If the start has passed when the list is published, the price starts at the publication. A list whose period is over cannot be published.
- **Version number.** A list gets its number when it is published. Two parallel publications take the same number, one of them ends with a conflict, and the user repeats it.
- **Before approval** each price is shown beside the price that applies now.

## Arrival at the branch

- The branch receives every published list by change number, like products (TD-61, stage 3). No Outbox is needed.
- Each list arrives once and complete. The branch compares the periods with its own clock, so a price starts and ends on time without internet.
- A price can arrive before its product, so there is no database relation between them in the branch.
- An invalid list is isolated in `SyncRejections`, and the others arrive.

## Changes to the model

- **Central:** `PriceVersion` and its prices are now stored. The period, the currency and the publisher belong to the list. These are removed, because nothing uses them now: a separate period for each price, a price for one branch, and the state `Superseded`.
- **Branch:** `BranchPriceVersion` is new, with its prices.
- `ProcurementInput` is now `InputChecks`, because prices need the same input checks.

## Known limits

- An approved list cannot return to draft, and a draft cannot be deleted. Neither has any effect until it is published.
- A sale does not exist yet, so nothing stops the sale of a unit without a price. The point of sale must do it.
- Prices of composite products can be entered, but their components do not reach the branch yet.
- The branch does not show the time of the last price update.
- In the checks, reading a list of 1000 prices stopped twice after 30 seconds. It took less than a second in every later run, and the cause was not found. **Open point before the first branch starts:** repeat the full scenario and watch for locks. A small separate test used a query plan that was made for almost empty tables, and reading 1000 prices took 0.6 seconds, so an outdated plan does not explain it. Low memory was ruled out too.
- No migration and no user interface.
