# TD-59 — Supplier Administration

**Status:** Owner-approved decision (2026-12-28); the backend is implemented
**Depends on:** TD-30, TD-54, TD-55, TD-57 and TD-58
**Scope:** Central administration of suppliers, their contacts, purchase prices, product identifiers and return terms, through Central.Api. Purchase orders, branch requests, receiving, invoices and returns are separate slices.

## Requirements

| Requirement | Result |
|---|---|
| BRS-PUR-001, create, update and deactivate suppliers | Done; deactivation is suspension (TD-55) |
| BRS-PUR-002, supplier information | Done; the related transactions arrive with their slices |
| BRS-PUR-003 and 004, return terms | Done, with versions |
| BRS-PUR-005, warning when no terms exist | Left for the supplier return slice |
| SUPP-01 to 03, several suppliers for a product, with their own code and price | Done |
| Block purchases from a supplier that is not approved | Left for the purchase order slice |

## Owner decisions

1. **Price change.** An open price is ended at a time, and the next price starts at or after it. Periods of the same supplier, product and unit never overlap.
2. **Suspended supplier.** Nothing can change except its return terms, because goods bought earlier may still be returned.
3. **Return terms.** The system numbers the versions. A new version must start after the latest one starts, and it ends that version at its own start.

## Rules

- A new supplier is pending until a user with the approve permission approves it. Only an approved supplier can be suspended, with a reason, and reactivation returns it to approved.
- The supplier code has no surrounding whitespace, never changes and is case-sensitive.
- Ending and cancelling a price are different. An ended price stays active and applies until its end. Cancelling is for a price entered by mistake; it no longer applies, but its start time stays reserved for the same unit.
- A price is between 0 and 999,999,999,999,999.999, with three decimal places, in JOD. The upper limit is what `decimal(18,3)` can store.
- A supplier's own product code or barcode is kept exactly as written and stays reserved after deactivation (TD-55). A blank value is rejected.
- A price or identifier needs an existing product, and a unit that belongs to it. The product does not have to be active.

## API

| Endpoint | Permission `central.suppliers.` |
|---|---|
| `GET api/Suppliers`, `{id}`, `prices`, `product-identifiers` | `view` |
| `POST api/Suppliers` | `create` |
| `PUT api/Suppliers/{id}` | `update` |
| `POST {id}/approve` | `approve` |
| `POST {id}/suspend`, `{id}/reactivate` | `suspend` |
| `POST {id}/contacts`, `{id}/contacts/{contactId}/make-primary` or `deactivate` | `update` |
| `POST {id}/return-terms` | `update` |
| `POST {id}/products/{productId}/identifiers`, `.../{identifierId}/deactivate` | `update` |
| `POST {id}/products/{productId}/prices`, `.../{priceId}/end` or `deactivate` | `manage-prices` |

`prices` accepts a supplier, a product and `isCurrent`, so it also compares the suppliers of one product. Run `sync-permissions` once after deployment to store the new permissions.

## Implementation notes

- A supplier can have thousands of prices, so `ISupplierRepository` loads only the part that a use case needs: contacts, return terms, or the prices or identifiers of one product. That is all that the matching rule needs.
- Every price change also changes the supplier row. Two parallel price changes of one supplier therefore conflict instead of both being stored.
- `SupplierReturnTerms` reads and writes the stored list of accepted reasons itself, so callers use `SupplierReturnReason` only.
- The generated schema is unchanged. No package and no migration is added.
- Checked through the real API on a temporary database: 93 checks, including every rule above, the permissions, Arabic messages and three rounds of six parallel prices.

## Not covered

- `SupplierProductTerms`: no requirement defines the content of its payload, so no endpoint uses it.
- Correcting a wrong future version of the return terms with one that starts earlier.
- Editing a contact. A wrong contact is deactivated and added again.
- User interface.
