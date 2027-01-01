# TD-61 — Branch Connection, Branch Sign-in and Offline Operation

**Status:** Owner-approved decisions (2026-12-28 and 2026-12-29); stages 1 to 5 implemented
**Depends on:** TD-05, TD-06, TD-09, TD-29, TD-30.1, TD-41, TD-56 and TD-58
**Scope:** How a branch proves its identity to Central, how its devices are registered, how employees sign in at the branch, what continues without internet, and the order of the work up to branch inventory and receiving.

## Why this comes before inventory

Domain has the inventory rules, but a branch cannot use them yet:

- Branch.Api has no sign-in, and every stock movement needs an employee.
- Products do not reach the branch, so there is nothing to hold a balance for.
- Approved purchase orders do not reach the branch, so there is nothing to receive against.

## Decisions

| # | Subject | Decision |
|---|---|---|
| 1 | Order of work | Connect the branch first, then inventory, then receiving |
| 2 | Branch identity | One long random secret key for each branch, over TLS. Mutual TLS stays the stronger option for later |
| 3 | Direction | The branch always calls Central. Central never opens a connection to a branch (approved in TD-05) |
| 4 | Devices | Central registers each device. A single-use activation code activates it, and every branch session needs an active device |
| 5 | Branch sign-in, first version | Needs internet. Central verifies the password |
| 6 | Offline sign-in | Required before the first real sale at a point of sale. Built after its security review (TD-65) |
| 7 | Longest offline operation | Starts at 24 hours. Central can change it for all branches together (OFF-002) |
| 8 | Fractional quantities | A quantity cannot have more decimals than its unit allows (`QuantityPrecision`): 1.5 kg is valid, 1.5 boxes is not |
| 9 | Products and orders (2026-12-29) | The branch asks for what changed after the last number it stored. No Outbox is needed for this data |
| 10 | Which products (2026-12-29) | Every product except drafts. A deactivated product arrives as inactive |
| 11 | Purchase price (2026-12-29) | Arrives with the order, because it becomes the cost of the batch. Seeing it needs its own permission |

## Branch identity

- Central creates the key and shows it once. It stores only a hash, because a random key of this length needs no slow hash.
- The branch keeps the key in protected secret storage, never in source control or `appsettings.json`.
- A branch can have two valid keys for a short time, so that a key can be replaced without stopping the branch. Central can revoke a key at once.
- The key identifies the branch and nothing else. The branch comes from the key, never from the request, and the key gives no employee permission.
- An unknown or revoked key, or a suspended branch, is rejected.

This is weaker than mutual TLS, which TD-06 prefers: whoever copies the key can call Central as that branch until it is revoked. The owner accepts this for the simpler installation. The requests do not depend on the key format, so a later change to certificates replaces only the authentication step.

## Devices

1. Central registers the device for one branch, and gets an activation code that works once and expires.
2. The code is entered on the device at the branch. The device receives its own credential, and the code stops working.
3. Central can suspend or revoke the device. The branch applies this with the next access snapshot.

## Employee access at the branch

- Central publishes an access snapshot for each branch: its employees, their final branch permissions and its devices. TD-41 defines its content and activation.
- Permission names of the branch start with `branch.` and are separate from the Central names.
- In the first version, Branch.Api sends the user name and password to Central over TLS, with the branch identity. Central checks the password, the temporary lock and the current assignment to this branch. The branch never stores or logs the password.
- The branch then opens a local session for the employee and the device. Permissions come from the active snapshot on every request.
- An employee with a temporary password must replace it before working at the branch.

## Without internet

The point of sale works against the branch server on the local network, so it does not need the internet itself.

| Continues | Stops |
|---|---|
| Sales with the last approved prices | New online orders for the branch |
| Invoices and cashier shifts | Approvals from Central |
| Receiving an order that arrived before the interruption | New prices, products and orders |

Card payments depend on the connection of the bank terminal.

| Limit | Value | Source |
|---|---|---|
| Idle session | 30 minutes | TD-41 |
| Sign-in without a Central check | 24 hours after the last successful check | OFF-003 |
| Selling without internet | Set by Central, 24 hours at first | OFF-002 |

- **Closed gap of the first version:** nobody could sign in again without internet after 30 idle minutes. TD-65 closes it.
- When the selling limit ends, sales stop. They resume only after synchronization is complete and Central authorizes it (OFF-013 to OFF-018).
- **Accepted risk:** a branch without internet does not learn that an employee was suspended. The 24-hour limit reduces this risk but does not remove it.
- **Recommendation for each branch:** a second internet line over 4G or 5G, and a battery backup for the server and the network.

## Security review that opens offline sign-in

The approved design is in the [threat model](reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md). Before code is written, choose and review the library and parameters, the storage of the branch key on the real operating system, and the detection of a changed clock. The [implementation review of 2026-12-31](reviews/2026-12-31-offline-sign-in-implementation-review.md) answers these, and [TD-65](65-offline-sign-in.md) describes what was built. The checks on the real branch computer are still needed before the first real sale.

## Stages

| Stage | Result | Pull request |
|---|---|---|
| 1. Connection (done) | Branch key, device registration, and employees with permissions arriving at the branch | One |
| 2. Branch sign-in (done) | An employee signs in on an active device, with internet | One |
| 3. Reference data (done) | Products, units, barcodes and approved purchase orders arrive at the branch | One |
| 4. Inventory (done) | Warehouses, locations, batches, balances, movements and quarantine: [TD-62](62-branch-inventory.md) | One |
| 5. Receiving (done) | Receiving against an order, with batches, expiry and excess quantities: [TD-63](63-purchase-receiving.md) | One |
| Before the point of sale (done) | Offline sign-in: [TD-65](65-offline-sign-in.md) | One |
| Cashier shift and cash sale, part A (done) | Shifts, the drawer and cash sales inside the branch: [TD-66](66-cashier-shift-and-cash-sale.md) | One |
| Sales in Central, part B-1 (done) | Invoices and counted shifts reach Central, and Central reviews cash differences: [TD-66](66-cashier-shift-and-cash-sale.md) | One |

The quantity rule (decision 8) is added to purchase orders in stage 1 and applies to receiving and inventory from their first version.

## Stage 1 as built

| Subject | Value |
|---|---|
| Branch key | 256 random bits, sent as `Authorization: BranchKey <key>`. At most two valid keys for a branch |
| Activation code | Ten characters, works once, valid for 30 minutes. Small letters and spaces are accepted |
| Device credential | In an `HttpOnly`, `Secure`, `SameSite=Strict` cookie on the device. Central and the branch keep only its hash |
| Asking Central for changes | Every minute, by Branch.Worker |
| Clock difference between the servers | At most 5 minutes. With more, the branch does not accept the answer |
| Activation attempts | Five in a minute from one address |

- **Central:** `BranchConnection` holds the keys of one branch, the time of its last request and the number of its last access version. `RegisteredDevice` holds the device and its state. `BranchAccessService` compares the current content with the last version and gives a new number only when the content changed.
- **Requests from the branch:** `BranchSynchronizationController` accepts the branch key and nothing else, and the key works on no other endpoint.
- **Branch:** `AccessSnapshotService` checks the answer, then replaces the active snapshot in one save. When nothing changed, only the verification time and the end of validity change, and no row is added.
- **Failures:** without Central, or with a rejected key or a damaged answer, the active snapshot stays as it is until its validity ends. The worker writes the reason to its log and tries again after a minute.
- **A key of another branch** on this server is refused, because the server already holds the data of its own branch.
- **Settings of a branch server:** `CentralConnection:BaseAddress` must use https, except for an address on the same machine. `CentralConnection:BranchKey` comes from User Secrets or the secret storage of the server. `CentralConnection:Timeout` is optional and starts at 20 seconds.
- **Branch permissions:** the content includes every permission that starts with `branch.`. Each one is added with its first operation; stage 3 added the first three.

## Stage 2 as built

| Subject | Value |
|---|---|
| Endpoints | `POST`, `GET` and `DELETE` on `api/EmployeeSessions` of Branch.Api; the last two on `/current` |
| Session | `BranchEmployeeSession` in the branch database. The cookie `__Host-branch-session` holds only its identifier |
| Idle limit | 30 minutes (TD-41) |
| Longest session | 24 hours after the password check (OFF-003). Activity does not extend it |
| Attempts | Ten in a minute from one device address, next to the account lock in Central |

Sign-in runs in this order:

1. The branch finds the active device that holds the credential from the device cookie. An unknown device is refused before the password leaves the branch.
2. Central checks the password, the lock, the employee and the current assignment to the branch of the key. A temporary password is refused.
3. The branch opens the session, if its active snapshot contains the employee and the device.

- **Every request** needs both cookies. `EmployeeSessionReadService` loads the session and only its rows of the active snapshot, and the Domain rules decide. The session cookie alone, or on another device, is refused.
- **A new snapshot** moves the open sessions to it in the same save. It ends those whose employee or device is no longer active, and those whose time is over (TD-41 section 3.4). A changed permission applies without a new sign-in.
- **Without Central**, open sessions continue until their own limits or the end of the snapshot. Since TD-65 an employee who signed in here in the last 24 hours can sign in too.
- **Clocks:** when Central is ahead, the branch moves the verification times back to its own clock. Otherwise a session would be refused until the branch clock catches up.
- **Recorded user:** the branch knows employees and no Central accounts, so its audit fields hold the employee identity.
- **Shared with Central:** the session cookie (`SessionCookie`), the detection of save conflicts (`SaveConflicts`, `PersistenceConflicts`) and the address limit exist once. In Central, `SignInVerification` serves both its own sign-in and the branch.
- **Calls to Central:** `ApiClient` in `Supermarket.Infrastructure.Shared` sends any request that uses the shared response envelope. `CentralConnectionClient` only chooses the address and gives each rejection its meaning. The addresses and the key scheme are constants in `CentralEndpointsForBranch`, which Central uses too, because both sides must change them together.

## Stage 3 as built

| Subject | Value |
|---|---|
| What arrives | Products with units, barcodes and unit conversions, and approved purchase orders of the branch |
| Central endpoints, branch key only | `product-changes` and `purchase-order-changes` on `api/BranchSynchronization` |
| Branch endpoints, read only | `GET api/Products`, `{id}` and `by-barcode/{barcode}`; `GET api/PurchaseOrders` and `{id}` |
| Permissions | `branch.products.view`, `branch.purchase-orders.view`, `branch.purchase-orders.view-prices` |
| Page | 200 changes. `Branch.Worker` asks every minute and reads all waiting pages at once |

**How Central finds the changes.** SQL Server gives every saved row a `RowVersion`, and the number grows with each change in the whole database. The branch sends the last number it stored, and Central returns what changed after it. Example: the branch knows 500, a barcode was added at 510, so Central sends that product complete and the branch stores 510.

- **Nothing is missed.** A transaction that is still open can hold a lower number than one that is already saved. `ChangeFeed` stops before the first open transaction, so its change arrives in a later page.
- **Nothing is applied by half.** The branch stores the records of a page and the new number in one save (`CentralToBranchSync`, `SyncCheckpoint` of TD-10). A repeated page changes nothing, because each record arrives complete.
- **After Central is restored from a backup** the branch can know a higher number than Central. Central then sends everything again.
- **No table is added in Central.** This replaces the Outbox of TD-05 and TD-10 for reference data only. Operations such as stock reservations still need it.

**At the branch.** `BranchProduct` and `BranchPurchaseOrder` are copies that only Central changes. They keep the Central identities, because stock and receipts will refer to them.

- A deactivated unit or barcode stays in the copy and is marked inactive.
- An amended order replaces its lines. Central keeps every revision (TD-60).
- A cancelled order arrives as cancelled. A draft never arrives.
- Reading works without internet. A user without `view-prices` gets an empty price.

**Permissions of the branch.** Central stores and grants them, and Branch.Api enforces them. Each host defines its own list (AGENTS.md section 13), so a new name must be added to `BranchPermissions` in Branch.Api and to `BranchPermissionNames` in Central.Api. Run `sync-permissions` after deployment.

**One bad record does not stop the others.** The branch refuses a record that breaks its rules, keeps the last valid state of it, and stores the reason in `SyncRejection`. The worker also writes it to its log. Correcting the record in Central sends it again, and the rejection is then marked as resolved. A page that cannot be read at all, or that cannot be saved, still stops its stream.

**One worker.** `SynchronizationWorker` runs access, products, prices, orders and receipts in this order every minute. A failed step does not stop the others.

### Known limits

- Branch.Api and Branch.Worker each need the branch key.
- If the answer to an activation is lost on the way, the code is already used. Central issues a new code.
- The branch keeps all earlier snapshots. Their number grows only when the content changes, and no cleanup exists.
- A device can sign in from the snapshot after its activation, so within about a minute. The same applies to a new employee.
- A temporary password is replaced in Central only. Branch.Api has no action for it.
- A password reset in Central ends the Central sessions only. An open branch session continues until its limits, or until the employee is suspended.
- Central does not see the sessions of the branch and cannot end a single one. Suspending the employee or the device ends them with the next snapshot. BRS-ORG-022 and BRS-ORG-023 are therefore not complete for branch sessions.
- The Data Protection keys that encrypt the cookie need protected, lasting storage on the branch server (TD-56).
- Refused records are visible in the log of the worker and in the table `SyncRejections`. No screen shows them yet.
- A field that is added to a contract later reaches the stored records only after a full resend. A new stream name does this.
- Prices arrive since TD-64. Composite products, attributes and the branches where a product may be sold do not arrive yet. The point of sale needs them.

The owner decided not to have a general audit log. Keys, devices and sessions therefore keep who acted and when on their own records, and nothing more.
