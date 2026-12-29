# TD-62 — Branch Inventory

**Status:** Owner-approved decisions (2026-12-29); the backend is implemented
**Depends on:** TD-04, TD-05, TD-41, TD-55 and TD-61
**Scope:** Stage 4 of TD-61: warehouses, locations, batches, balances, movements, opening stock, transfers between locations and quarantine, through Branch.Api.

## Requirements

| Requirement | Result |
|---|---|
| BRS-INV-001 and 002, own stock for each branch | Done. The stock is in the branch database |
| BRS-INV-003, every movement with its source | Done |
| BRS-INV-005, held, reserved, quarantined and unavailable quantities | Done. Nothing reserves stock yet |
| BRS-INV-006 and 007, locations and transfers between them | Done |
| BRS-INV-008 to 010, separate batches with their own cost | Done |
| BRS-INV-011 and 012, first expired or first received first | Batches are listed in this order. Issuing comes with sales |
| BRS-INV-013 and 033, no sale of expired or quarantined stock | It never counts as available. The sale itself comes later |
| BRS-INV-032 and 035, quarantine with reason, employee and time | Done |
| BRS-INV-034, destruction with Central approval | Not in this stage |

## Owner decisions

1. **Opening stock.** The branch enters the stock that it already has, with a permission of its own that only Central grants. This works once for each product, and only while the product has no movement. It is the one exception to INV-09, which reserves manual quantity changes for Central.
2. **Quarantine.** A branch employee records it, and the sale stops at once. Returning goods to sale needs a separate permission. Destruction still needs Central approval. This settles the difference between the meeting minutes and BRS-INV-035.
3. **Warehouses and locations** are defined in the branch, with a permission.
4. **`InventoryBatch` is an Aggregate Root.**

## API of the branch

| Endpoint | Permission `branch.` |
|---|---|
| `GET api/Warehouses`, `{id}` | `warehouses.view` |
| `POST api/Warehouses`, `{id}/deactivate`, `{id}/locations`, `{id}/locations/{id}/deactivate` | `warehouses.manage` |
| `GET api/Stock` (totals by product), `{productId}` (batches by location) | `stock.view` |
| `POST api/Stock/opening` | `stock.enter-opening` |
| `POST api/Stock/location-transfers` | `stock.transfer` |
| `GET api/InventoryMovements`, `{id}` | `stock.view` |
| `GET api/InventoryQuarantines`, `{id}` | `stock.view` |
| `POST api/InventoryQuarantines` | `quarantines.create` |
| `POST api/InventoryQuarantines/{id}/release` | `quarantines.release` |

`stock.view-costs` adds the unit costs to stock and movements. Run `sync-permissions` in Central after deployment.

## Rules

- **Unit.** Stock is always counted in the inventory base unit of the product. A quantity cannot have more decimals than this unit allows (TD-61, decision 8).
- **Available** means on hand, without reserved, quarantined and otherwise unavailable quantities. A batch that expired or is fully quarantined adds nothing.
- **Expiry.** A batch can be used on its expiry date and not after it. The day is the calendar day of the branch, so Central sends the time zone of the branch with its access (TD-41).
- **Opening stock.** Every line becomes its own batch. The product must be active, and a product tracked by expiry needs an expiry date.
- **Transfers** stay inside one warehouse, because a batch belongs to one warehouse. Only available stock moves.
- **Closing a place.** A warehouse or a location that holds stock cannot be deactivated.
- **Deactivated products** can still be moved and quarantined, because their remaining stock has to go somewhere.
- **Costs** keep six decimals, because one piece of a box rarely has a round cost (GAP-03).

## Integrity

- The movement, the balances, the batch and the quarantine are saved in one commit. A movement is never changed or deleted.
- **Repeated requests.** The client sends an `OperationId` with a transfer or a quarantine and repeats it with a retry. A unique index allows one movement for it. The product identity plays this part for the opening stock, so two parallel entries cannot both be saved.
- **Parallel changes** of one balance end with a conflict for all but one. The user repeats the request.
- The movement number is not a sequence, because parallel sales would have to wait for each other.

## Known limits

- An opening stock with a mistake cannot be corrected in the branch. It needs the stocktake or a Central adjustment, which are not built.
- Movements do not check a stocktake freeze (INV-17) yet, because Central cannot start a stocktake at the branch.
- Central does not see the stock of the branch yet. This needs the messages from the branch to Central (TD-05).
- Nothing informs Central about a quarantine, and destruction cannot be requested yet.
- No migration and no user interface.
