# TD-51 — Durable Messaging and Offline/Sync Physical Audit (Batch 11)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #249 merge (`bcb34adfc602f4ce6a55fe0584c0588cb3fa4593`)  
**Scope:** TD-13 §3.13 Offline/Sync inventory; TD-14 §15 operational relationships; TD-10 durable messaging logical model; TD-11 worker/recovery behavior; TD-12 approved SQL Server physical schema; TD-26 physical standards; TD-34 numeric code registry.  
**Status:** All five infrastructure tables crosswalked; physical-contract findings remain open. Not final global schema approval.

## 1. Audit method and limits

This final inventory batch reconciles Outbox, Inbox, ProcessedOperations, BranchCommands and SyncCheckpoints across Central and Branch databases. It verifies message/operation identity separation, source-scoped deduplication, payload hashes, lease recovery, command outcome semantics, checkpoint direction/contiguous progress, SQL constraints/indexes and the standards required for production replay/retention.

TD-12 is owner-approved as the SQL Server physical schema baseline and TD-11 is owner-approved as the worker/recovery model. TD-10 still labels its overall logical model “Proposed for owner review”; that status is tracked below rather than silently changed.

## 2. TD-13 inventory-to-source crosswalk

All five infrastructure tables have authoritative source definitions.

| # | Table | Logical source | Physical source | Placement |
|---:|---|---|---|---|
| 1 | `sync.OutboxMessages` | TD-10 §3 | TD-12 §3.1 | Central + each Branch |
| 2 | `sync.InboxMessages` | TD-10 §4 | TD-12 §3.2 | Central + each Branch |
| 3 | `sync.ProcessedOperations` | TD-10 §5 | TD-12 §3.3 | Central + each Branch |
| 4 | `sync.BranchCommands` | TD-10 §6 | TD-12 §3.4 | Central only |
| 5 | `sync.SyncCheckpoints` | TD-10 §7 | TD-12 §3.5 | Central + each Branch |

**Crosswalk result:** 5/5 Offline/Sync inventory entries have logical and physical source definitions. TD-12 §3 is the authoritative physical table definition; do not create a second generic command-delivery table.

## 3. Reconciliations confirmed

1. **Message identity:** MessageId identifies one immutable envelope; OperationId identifies one business effect. They are not interchangeable. One operation may emit multiple message types, so no global unique OperationId index is permitted on OutboxMessages.
2. **Outbox:** MessageId is unique. Payload hash protects immutable envelope bytes. Aggregate sequence uniqueness applies only where ordered aggregate semantics are present. Retry changes delivery metadata, not MessageId/OperationId/payload.
3. **Inbox:** Unique authenticated SourceSystem + MessageId. Same identity/hash returns the stored receipt/outcome; same identity with a different hash is a protocol/security conflict and must be quarantined/audited.
4. **ProcessedOperations:** Filtered uniqueness separates Branch-owned scope (ProcessingScope, BranchId, OperationId) from Central-owned scope (ProcessingScope, OperationId with BranchId NULL). Same key/hash returns the stored result; different hash is an idempotency conflict.
5. **BranchCommands:** CommandStatus is transport delivery only. A durably applied or business-rejected command is Acknowledged; business rejection is stored in OutcomeCode/OutcomePayload. CommandStatus code 3 is reserved and must never be written; Quarantined retains code 4.
6. **Checkpoints:** Direction is fixed as 1 = CentralToBranch and 2 = BranchToCentral. Unique Direction + BranchId + StreamName. A checkpoint advances only after contiguous durable acknowledgement and uses RowVersion compare-and-update.
7. **Worker claims:** Claim and lease update are one atomic SQL operation/transaction. Read-then-update without concurrency protection is prohibited. Lease expiry enables recovery; it does not prove the prior attempt failed.
8. **Crash safety:** Domain mutation and Outbox insert are one local transaction. Inbox receipt/processing result and protected domain effect are committed according to the synchronous/asynchronous processing contract. ProcessedOperations is committed with the protected effect.
9. **No cross-database FKs:** BranchId and source identities are local scope/correlation fields. Durable messaging records remain local to each database; synchronization uses stable GUIDs and authenticated source scope.
10. **Physical baseline:** TD-12 defines all five SQL Server table shapes, indexes, status constants, transaction rules and EF mapping requirements. TD-12 explicitly defers retention duration and production DDL/migrations.

## 4. Findings requiring resolution

### F-51-01 — JSON payload columns lack explicit ISJSON and complete result-schema version contracts

**Severity:** High — durable replay/protocol integrity.

TD-12 defines nvarchar(max) payload/result fields, including OutboxMessages.Payload, InboxMessages.Payload, InboxMessages.OutcomePayload, ProcessedOperations.ResultPayload, BranchCommands.Payload and BranchCommands.OutcomePayload. TD-26 §4.1/§5 requires JSON-designated payload columns to have SQL ISJSON checks where supported and to be validated against a versioned application schema.

TD-12 includes SchemaVersion for the main Outbox/Inbox/BranchCommand envelope, but it does not define ISJSON checks. ResultPayload and OutcomePayload have no explicit result-schema version or fixed version-selection contract.

**Required reconciliation:** identify which of these fields are JSON; for each JSON field define the schema version, maximum size, canonical serialization and validation/rejection behavior. Add named ISJSON CHECKs for JSON-designated fields. For ResultPayload/OutcomePayload, either add a version field or explicitly bind the exact result schema version to OperationType/OutcomeCode and preserve backward-compatible replay behavior.

**Disposition — design reconciled (2026-12-08):** all six durable messaging payload fields are designated JSON in TD-12 §9 with 12 named ISJSON/size CHECKs. Envelope bodies `OutboxMessages.Payload`, `InboxMessages.Payload` and `BranchCommands.Payload` are JSON OBJECTs capped at 262,144 bytes under the single supported envelope `SchemaVersion = 1`; nullable `InboxMessages.OutcomePayload`, `ProcessedOperations.ResultPayload` and `BranchCommands.OutcomePayload` are capped at 65,536 bytes. Canonical serialization is deterministic-key JSON whose exact stored bytes feed `PayloadHash` (SHA-256 over UTF-8); oversized or malformed payloads are rejected at ingress and the CHECKs are the database-level guard. Result/outcome schema versions use the no-new-column option: they are bound to `OperationType`/`OutcomeCode` and selected as `operation-result/{OperationType}/v1` and `operation-outcome/{OutcomeCode}/v1`, with unchanged-bytes backward-compatible replay. Registry indexing of every TD-12 CHECK (including these twelve) is recorded under F-51-02 (design reconciled 2026-12-08). SQL Server 2025 positive/negative tests remain pending; no column, table, DDL or migration is introduced.

### F-51-02 — Durable messaging CHECKs are unnamed and SourceSystem code values are not registered

**Severity:** Medium — physical constraint/code-registry parity gap.

TD-12 §3 describes CHECK predicates for positive SchemaVersion, non-negative AttemptCount, valid Outbox/Inbox/Command status, positive AggregateSequence and valid checkpoint Direction/non-negative sequence, but does not assign stable names. TD-26 §2 requires deterministic names in the form CK_{Table}_{Rule}. TD-12 also stores OutboxMessages.SourceSystem and InboxMessages.SourceSystem as tinyint but does not specify their numeric values or exact CHECK allowlist. TD-34 does not currently list the durable messaging status/direction families.

**Required reconciliation:** assign deterministic names to every TD-12 CHECK, record exact predicates and owning databases, and add SourceSystem's stable numeric mapping. Either add the technical status/direction families to TD-34 or explicitly exempt them from the business code registry while keeping their numeric values and named SQL CHECKs authoritative in TD-12. Do not renumber the existing persisted status/direction values.

**Disposition — design reconciled (2026-12-08):** every TD-12 row-local predicate now has a deterministic TD-26 §2 name with its exact predicate and owning databases in TD-12 §10.1: 13 named CHECKs covering positive `SchemaVersion` (Outbox/Inbox/BranchCommands), non-negative `AttemptCount` (Outbox/Inbox), Outbox `DeliveryStatus IN (0,1,2,3)`, Inbox `ProcessingStatus IN (0,1,2,3,4)`, BranchCommand `CommandStatus IN (0,1,2,4)` (reserved code 3 remains excluded), positive `AggregateSequence`, valid checkpoint `Direction` and non-negative `LastAcknowledgedSequence`. `SourceSystem` receives its stable numeric mapping in TD-12 §4 — `1 = Central`, `2 = Branch` (owner-confirmed 2026-12-08; no prior numeric assignment existed) — enforced by `CK_OutboxMessages_SourceSystem_Code` and `CK_InboxMessages_SourceSystem_Code` (`SourceSystem IN (1,2)`). Together with the 12 payload CHECKs of F-51-01, TD-12 now declares 25 named CHECKs, all indexed in TD-36 §16 and TD-37. The five technical families (`SourceSystem`, Outbox `DeliveryStatus`, Inbox `ProcessingStatus`, BranchCommand `CommandStatus`, SyncCheckpoint `Direction`) take the explicitly exempt option: recorded in TD-34 §23 as transport/runtime codes with no Domain enum, authoritative values in TD-12 §4 and named CHECKs in TD-12 §9.2/§10.1, and deliberately absent from TD-38/TD-39/TD-40 parity — no value was renumbered and no Domain enum was created. SQL Server 2025 positive/negative tests remain pending; no column, table, DDL or migration is introduced.

### F-51-03 — Lease/status/outcome column-pair invariants are not fully specified as row-local checks

**Severity:** High — worker recovery and command acknowledgement correctness.

TD-12 defines LeaseOwner, LeaseUntilUtc, status and acknowledgement/result columns but does not enumerate the complete row-local pairing predicates. Examples requiring explicit rules include:

- OutboxMessages DeliveryStatus=Leased requires LeaseOwner and LeaseUntilUtc; Acknowledged requires AcknowledgedAtUtc; terminal states must not retain an active lease.
- InboxMessages ProcessingStatus=Processing requires lease owner/expiry; Applied/Rejected/Quarantined require a durable processed timestamp and appropriate outcome/error code; non-processing states must not retain stale leases.
- BranchCommands CommandStatus=Leased requires lease owner/expiry; Acknowledged requires AcknowledgedAtUtc; the business result must be represented in OutcomeCode/OutcomePayload without writing reserved status code 3.

**Required reconciliation:** specify exact predicates for each persisted state and assign named CHECKs for row-local pairs. Keep transitions, lease ownership, late acknowledgements and worker concurrency in atomic transaction logic and integration tests; a CHECK does not replace the worker state machine.

### F-51-04 — Retention, quarantine remediation and idempotency replay horizons are still deferred

**Severity:** High — duplicate-effect prevention and audit/recovery lifecycle.

TD-10 §10 and TD-12 §8 explicitly defer exact retention duration. TD-12 §2 requires purge to preserve the replay/audit horizon, while ProcessedOperations is the durable record that prevents an already-applied OperationId from executing again. The sources do not define concrete retention windows, legal hold, purge ordering, or the operator-controlled remediation/replay path for Quarantined Outbox/Inbox/BranchCommands records.

**Required decision:** define separate retention classes/windows for Outbox, Inbox, ProcessedOperations, BranchCommands, SyncCheckpoints and quarantine evidence. ProcessedOperations/Inbox identity records must outlive the maximum retry, delayed delivery, offline recovery and manual replay horizon. Define which terminal rows may be purged, which hashes/results/audit facts remain, how legal/security holds work, and how quarantined records are corrected/replayed without changing the original MessageId/OperationId or repeating a completed business effect.

### F-51-05 — TD-10 logical approval status is inconsistent with the approved TD-12 physical baseline

**Severity:** Governance gate.

TD-11 is owner-approved and TD-12 is owner-approved as the SQL Server physical schema baseline. TD-10 still states “Proposed for owner review” and that the overall model remains proposed pending complete owner review, even though the BranchCommands acknowledgement semantics and SyncCheckpoints direction values are already recorded as owner-approved.

**Required reconciliation:** obtain explicit owner approval of the complete TD-10 logical model or list the exact remaining unapproved clauses and their decision owners. Keep already approved semantics unchanged: BranchCommands business rejection is OutcomeCode on Acknowledged delivery, code 3 is reserved, and SyncCheckpoints Direction 1=C2B/2=B2C. Do not silently change TD-10's status or numeric contracts.

## 5. Additional evidence gates

- SQL Server 2025 tests for every named CHECK, unique/filtered index, SourceSystem/status/direction allowlist and NO ACTION behavior.
- Concurrent Outbox/BranchCommand claim tests proving two workers cannot own the same active lease.
- Inbox duplicate identity/hash tests, same OperationId/same hash replay, same OperationId/different hash conflict and authenticated source-scope isolation.
- Crash/restart, lease expiry, late acknowledgement, worker shutdown and quarantine remediation/replay tests.
- Aggregate ordering tests proving a later sequence cannot pass an unresolved earlier sequence.
- Checkpoint compare-and-update tests proving no sequence gaps or advancement past failed prerequisites.
- Retention/purge tests proving no duplicate side effect can occur after an idempotency record is eligible for archival.
- Full owner approval of TD-10 and whole-package Central/Branch physical sign-off.

## 6. Batch disposition

- TD-13 Offline/Sync inventory: **5/5 crosswalked**.
- TD-12 physical table definitions: **5/5 present and owner-approved as a baseline**.
- F-51-01 and F-51-02: **design reconciled 2026-12-08** (JSON payload contracts and named CHECK registry with SourceSystem mapping respectively; SQL Server 2025 evidence pending). F-51-03 through F-51-05: **open; no schema shape changed by this audit**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked pending global reconciliation and closure of physical approval gates**.

This completes the 11 bounded inventory batches. The next step is not another module batch: perform the global 227-entry/226-defined-table reconciliation, consolidate all open findings, close approved physical decisions, and obtain Central/Branch owner sign-off before beginning EF Core.
