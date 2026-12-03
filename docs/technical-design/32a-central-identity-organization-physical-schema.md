# TD-32A — Central Identity and Organization Physical Schema

**Version:** 0.1  
**Status:** Delegated design approval — ready for implementation mapping, subject to the final TD-32 package gate.  
**Date:** 2026-11-28  
**Depends on:** TD-15, TD-26, TD-27, TD-28, TD-29, TD-30 and TD-31.

## 1. Scope and authority

This supplement resolves the physical implementation details for the first Central schema group: Identity, branches, employees, RBAC, devices, sessions and runtime policy. It supersedes conflicting older wording in TD-15. It does not authorize a migration until the complete Central/Branch schema package is approved.

## 2. Reconciliation decisions

1. TD-29 is authoritative over the old TD-15 section 4.4. Employee/Customer profile exclusivity is enforced by Application Layer workflows only. No cross-table XOR CHECK, trigger or shared subtype registry.
2. The Identity store is Central-only. Branch databases contain no Central password hashes, security stamps, reusable access/refresh tokens or Identity credential records.
3. `auth.Users` is one custom `IdentityUser<Guid>` table with required `AccountType` (Employee=1, Customer=2). Employee and Customer profile tables retain their unique required `UserId` FKs.
4. Login is `UserName + Password` only. `UserName` and `NormalizedUserName` are required and unique. Email and phone are optional contact methods, not login identifiers.
5. Login is allowed only when the account is administratively active and at least one contact method is confirmed. Confirmation flags are independent of administrative active status.
6. Lockout is enabled: five failed attempts cause a 15-minute lockout. Idle timeout is 30 minutes for both account types. Disabled accounts revoke all active sessions and cannot start new sessions.
7. Password minimum length is 12. Force password change after account creation and password reset. Password reset uses a one-time temporary token/code. MFA remains disabled.
8. Successful and failed login attempts are persisted. Unknown usernames are retained with nullable UserId. Passwords, OTP plaintext, tokens and secrets are never logged.
9. Employee role membership uses `auth.UserRoles` and the existing `org.Roles` catalogue. Do not create a second role table.
10. Only Identity relationship tables required by enabled features are created. No external-login, claim, role-claim or persisted token tables are added in this release unless a later approved feature requires them.

## 3. Central Identity tables

### 3.1 `auth.Users`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| UserId | uniqueidentifier | No | PK; UUID v4 |
| UserName | nvarchar(256) | No | Login name; original/display form |
| NormalizedUserName | nvarchar(256) | No | Required unique normalized login |
| Email | nvarchar(254) | Yes | Contact only; not login |
| NormalizedEmail | nvarchar(254) | Yes | Non-unique lookup index only |
| EmailConfirmed | bit | No | Default false |
| PhoneNumber | nvarchar(32) | Yes | Normalized contact phone; not login |
| PhoneNumberConfirmed | bit | No | Default false |
| PasswordHash | nvarchar(512) | Yes | ASP.NET Core Identity password hash only |
| SecurityStamp | nvarchar(64) | No | Identity security stamp |
| ConcurrencyStamp | nvarchar(64) | No | Identity concurrency value |
| AccountType | tinyint | No | Employee=1; Customer=2 |
| LockoutEnabled | bit | No | Default true |
| LockoutEndUtc | datetime2(3) | Yes | UTC lockout end |
| AccessFailedCount | int | No | Default 0; non-negative |
| TwoFactorEnabled | bit | No | Default false |
| IsActive | bit | No | Administrative account status; independent of contact confirmation |
| MustChangePassword | bit | No | Default true for new/reset credentials |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Indexes and constraints**
- Clustered PK on UserId.
- Unique index on NormalizedUserName.
- Non-unique index on NormalizedEmail where not null.
- Check AccountType in (1,2); AccessFailedCount >= 0.
- Account activation/login rule (IsActive and at least one confirmed contact method) is enforced by Identity/Application workflows, not a cross-table check.
- Map Identity's `Id` property explicitly to SQL column `UserId`; use explicit column names and lengths.
- Map Identity's LockoutEnd value to UTC `datetime2(3)` through a tested converter; never persist local time.

### 3.2 `auth.UserRoles`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| UserRoleId | uniqueidentifier | No | PK; UUID v4 |
| UserId | uniqueidentifier | No | FK → auth.Users |
| RoleId | uniqueidentifier | No | FK → org.Roles |
| AssignedAtUtc | datetime2(3) | No | UTC |
| AssignedByUserId | uniqueidentifier | No | Central actor |

**Indexes and constraints**
- Unique (UserId, RoleId).
- FKs are local Central FKs; no cascade delete.
- Application rejects role assignment to Customer accounts and checks AccountType=Employee.

### 3.3 `auth.LoginAttempts`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LoginAttemptId | uniqueidentifier | No | PK; UUID v4 |
| UserId | uniqueidentifier | Yes | FK → auth.Users when username resolves; null for unknown account |
| AttemptedUserName | nvarchar(256) | No | Normalized attempted username for audit/search |
| AttemptedAtUtc | datetime2(3) | No | UTC |
| DeviceId | uniqueidentifier | Yes | Registered device reference when known |
| IpAddress | nvarchar(45) | Yes | IPv4/IPv6 text |
| Result | tinyint | No | Success=1; Failure=2; LockedOut=3 |
| FailureReason | nvarchar(80) | Yes | Stable non-secret code |
| CorrelationId | uniqueidentifier | Yes | Request trace |
 
**Indexes and constraints**
- Index (AttemptedAtUtc).
- Index (UserId, AttemptedAtUtc).
- Index (AttemptedUserName, AttemptedAtUtc).
- Optional FK DeviceId → org.RegisteredDevices when the device is known and registered.
- Append-only for ordinary application roles; CHECK Result IN (1,2,3); no password, OTP, access token or secret columns.
- Retention follows the approved Data Retention policy; no unapproved fixed retention period is introduced.

## 4. Existing Organization schema retained

The following detailed definitions and relationships from TD-15 are retained unless amended below:
- `org.Branches`, `org.Employees`, `org.EmployeeBranchAssignments`
- `org.Roles`, `org.Permissions`, `org.RolePermissions`, `org.EmployeePermissionGrants`
- `org.RegisteredDevices`, `org.EmployeeSessions`, `org.RuntimePolicies`
- Branch-local `org.BranchAccessSnapshots`, `org.BranchAccessSnapshotEmployees`, `org.BranchAccessSnapshotPermissions`, `org.BranchRuntimePolicies`.

Physical mapping refinements:
- `org.Employees.UserId` is a unique required FK to `auth.Users.UserId`; `crm.Customers.UserId` is separately unique and required. The account/profile compatibility check is performed by application use cases in one transaction.
- `org.Roles` is the Identity role store as well as the business RBAC catalogue. Map the same RoleId to IdentityRole<Guid>; add required Identity `NormalizedName` and `ConcurrencyStamp` fields to this table. Do not create `auth.Roles`.
- `auth.UserRoles.RoleId` references `org.Roles.RoleId`. The composite (UserId,RoleId) unique index is mandatory.
- `org.EmployeeSessions` references the same Employee and Identity user pair through the approved composite relationship. No plaintext tokens are stored.
- Actor references to auth.Users are Central-local FKs only where the actor is guaranteed to be a user row; nullable system/service actors use an explicit actor-kind/reference strategy rather than a fake user ID.
- Branch access snapshots contain only the minimum approved employee, branch, permission, device and expiry data. No password verifier design is inferred here.

## 5. Identity tables intentionally omitted

No `auth.UserClaims`, `auth.UserLogins`, `auth.UserTokens`, or `auth.RoleClaims` table is included in the first release because the approved flows use username/password, employee RBAC from org.Roles/permissions, and token generation without a persisted Identity token store. If a future feature requires one of these capabilities, add it with Guid PKs and explicit constraints in a separate reviewed change.

## 6. EF Core mapping requirements

- Identity mappings exist only in Central.Infrastructure.
- Use custom Identity types with Guid keys and explicit table/schema/column mappings.
- Map `org.Roles` as the single Identity role store; never duplicate the role catalogue.
- Configure `auth.UserRoles` with Guid surrogate PK and unique UserId/RoleId.
- Configure LoginAttempts as append-only.
- Use SQL Server integration tests for normalized username uniqueness, lockout transitions, disabled-session revocation, role/account-type compatibility, user/profile creation transaction and unknown-user login auditing.
- The final `CentralDbContext` includes these entities plus all other approved Central tables; no partial production migration is generated from this supplement alone.

## 7. Approval record

The design authority granted by the owner on 2026-11-28 is applied to this physical Identity/Organization specification. The decisions above are approved for implementation mapping. Migration generation remains gated on the complete Central and Branch schema packages.


## 8. Proposed physical mapping for the owner-approved customer-session direction (2026-11-29)

The approved customer session boundary is separate from employee sessions. Add the following Central-only table; do not reuse `org.EmployeeSessions` for Customer accounts.

### 8.1 `auth.CustomerSessions`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CustomerSessionId | uniqueidentifier | No | PK; UUID v4 |
| UserId | uniqueidentifier | No | FK → auth.Users; AccountType must be Customer |
| SessionTokenHash | binary(32) | No | SHA-256 hash of opaque session/refresh secret; never persist raw token |
| TokenFamilyId | uniqueidentifier | No | Stable token-rotation family identifier |
| CreatedAtUtc | datetime2(3) | No | UTC |
| LastActivityAtUtc | datetime2(3) | No | UTC; updated only after successful authenticated activity |
| ExpiresAtUtc | datetime2(3) | No | Absolute expiry; must be later than CreatedAtUtc |
| RevokedAtUtc | datetime2(3) | Yes | UTC |
| RevocationReason | tinyint | Yes | Logout=1 / PasswordChanged=2 / AccountDisabled=3 / SecurityAction=4 / Rotation=5 |
| DeviceReference | nvarchar(150) | Yes | Sanitized non-secret device reference |
| IpAddress | nvarchar(45) | Yes | Optional IPv4/IPv6 audit value |
| RowVersion | rowversion | No | Concurrency token |

**Indexes and constraints**
- Unique SessionTokenHash.
- Filtered unique index on TokenFamilyId WHERE RevokedAtUtc IS NULL, enforcing at most one unrevoked token row per rotation family; token rotation revokes the old row and inserts the replacement in one transaction.
- Index (UserId, RevokedAtUtc, ExpiresAtUtc) for active-session lookup/revocation.
- Index (TokenFamilyId) for token-family rotation/revocation.
- CHECK ExpiresAtUtc > CreatedAtUtc and LastActivityAtUtc >= CreatedAtUtc; CHECK RevokedAtUtc IS NULL OR RevokedAtUtc >= CreatedAtUtc.
- AccountType=Customer is validated in the Application Layer in the same transaction as session creation; SQL cannot enforce the cross-row Users.AccountType predicate with a row-local CHECK.
- Application authentication enforces the approved 30-minute idle timeout and absolute ExpiresAtUtc; a session is invalid when revoked, expired, idle, or its UserId is inactive/not Customer.
- Refresh/rotation is atomic: revoke/consume the prior hash and persist the replacement hash in one Central transaction. Reuse of a consumed token family is rejected and audited.
- Password reset, account disablement and security revocation revoke all active CustomerSessions for the user.
- The table stores no password, raw access token, raw refresh token, OTP or provider secret. Customer browser token transport follows the approved Secure, HttpOnly and appropriately SameSite cookie contract with CSRF protection in TD-24 §13.1. Exact token format/claims and access/refresh lifetimes remain governed by the authentication security specification; this table is the persistence/revocation boundary, not a token-format decision.
- Retention of expired/revoked session rows follows the centrally approved security retention policy; no unapproved fixed purge period is introduced.

**Relationship:** auth.Users 1:N auth.CustomerSessions. Employee sessions remain in org.EmployeeSessions and are not represented in this table.

## 9. Updated Identity table inventory

The Central Identity physical inventory is `auth.Users`, `auth.UserRoles`, `auth.LoginAttempts` and `auth.CustomerSessions`, plus the existing `org.EmployeeSessions` for employees. The optional Identity claim/login/token tables remain excluded as specified in section 5.


## 10. Registered device code physical parity

For Central `org.RegisteredDevices`, enforce `DeviceType` with named constraint `CK_RegisteredDevices_DeviceType_Code`: `DeviceType IN (1,2,3,4,5)`. Enforce `Status` with `CK_RegisteredDevices_Status_Code`: `Status IN (1,2,3,4)` (TD-34 Section 15). `DeviceType` is the TD-34 `RegisteredDeviceType` family and must not be mapped to TD-23 `AssetType`. These are row-local allowlists; device credential validation and activation/revocation workflow remain Application responsibilities.

## 11. Identity code CHECK constraints

Central Identity code columns must have separate named allowlist constraints. The account/profile compatibility rule remains an Application Layer invariant; these CHECKs only validate the persisted code value.

| Physical field | Required named CHECK | Exact predicate |
|---|---|---|
| `auth.Users.AccountType` | `CK_Users_AccountType_Code` | `AccountType IN (1,2)` |
| `auth.LoginAttempts.Result` | `CK_LoginAttempts_Result_Code` | `Result IN (1,2,3)` |
| `auth.CustomerSessions.RevocationReason` | `CK_CustomerSessions_RevocationReason_Code` | `RevocationReason IS NULL OR RevocationReason IN (1,2,3,4,5)` |



## 12. Organization and Branch access-snapshot code constraints

The retained TD-15 organization tables contain additional numeric code columns beyond Identity AccountType and RegisteredDevice fields. Their stable values and named checks are:

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Central | `org.Branches.Status` | BranchStatus | `CK_Branches_Status_Code` | `Status IN (1,2)` |
| Central | `org.Employees.EmploymentStatus` | EmployeeStatus | `CK_Employees_EmploymentStatus_Code` | `EmploymentStatus IN (1,2,3)` |
| Branch access snapshot | `org.BranchAccessSnapshotEmployees.EmploymentStatus` | EmployeeStatus | `CK_BranchAccessSnapshotEmployees_EmploymentStatus_Code` | `EmploymentStatus IN (1,2,3)` |
| Central | `org.EmployeePermissionGrants.Effect` | EmployeePermissionGrantEffect | `CK_EmployeePermissionGrants_Effect_Code` | `Effect IN (1,2)` |

**Historical note — superseded 2026-12-02:** The unresolved wording above was closed by the owner-approved decision in TD-34 §21 and the Branch physical contract in TD-32D. The final result catalogue is `Granted=1`, `Denied=2`, with `CK_BranchAccessSnapshotPermissions_Effect_Code` requiring `Effect IN (1,2)`. Missing permission rows in the active snapshot mean denied by default. This is distinct from Central `EmployeePermissionGrantEffect` (`Grant=1`, `Revoke=2`).

These checks validate row-local codes only. Employee account/profile exclusivity, branch assignment effectiveness and permission calculation remain Application/Domain rules.


## 13. Owner-approved Branch snapshot permission result — 2026-12-02

TD-34 §21 is the authoritative numeric decision for Branch `org.BranchAccessSnapshotPermissions.Effect`: `Granted=1` and `Denied=2`. The named physical CHECK contract is `CK_BranchAccessSnapshotPermissions_Effect_Code` with `Effect IN (1,2)`. A missing permission row in the active snapshot is denied by default. This final authorization result is not the Central grant/revoke operation catalogue.

This section supersedes the historical unresolved note in §12. It changes the documented design contract only; it does not create an EF mapping, SQL constraint, migration or deployed database object.


## 14. Owner-approved physical mapping closure — 2026-12-02

The owner approved the following Identity/Organization mapping refinements to close the remaining TD-32A design gaps. These are physical-schema design contracts only; they do not authorize C# entities, EF Core mappings, DDL, migrations or deployment.

### 14.1 Employee session idle-time tracking

Add the following required column to `org.EmployeeSessions`:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| LastActivityAtUtc | datetime2(3) | No | UTC; initialized to IssuedAtUtc and updated only after successful authenticated activity |

The 30-minute employee idle timeout is evaluated against `LastActivityAtUtc`. `LastCentralVerifiedAtUtc` remains exclusively the timestamp used for the approved 24-hour Central-verification/offline validity boundary; it must not be treated as an idle-activity timestamp. A session is idle-expired when its last successful activity is at least 30 minutes old. Activity must not extend the independent absolute/offline validity boundary or the session's configured absolute expiry. The same 30-minute idle policy continues to apply to Customer sessions using `auth.CustomerSessions.LastActivityAtUtc`.

### 14.2 Device and active-branch consistency

A device-bound employee session must reference a registered device belonging to the session's active branch. Enforce this invariant in SQL Server using a composite relationship:

- Add an alternate unique key/index on `org.RegisteredDevices(DeviceId, BranchId)`.
- Add a composite FK from `org.EmployeeSessions(DeviceId, ActiveBranchId)` to `org.RegisteredDevices(DeviceId, BranchId)`.
- `DeviceId` remains nullable for sessions that are not device-bound. When it is non-null, the composite FK requires the registered device's BranchId to equal ActiveBranchId.
- Retain the existing individual Employee, Identity user, Branch and Device relationships and the approved EmployeeId/IdentityUserId consistency relationship. No cascade delete.

This is a database-enforced relationship invariant, not merely an Application validation rule.

### 14.3 Complete IdentityRole physical mapping for `org.Roles`

The existing `org.Roles` table remains the single role catalogue and is mapped to `IdentityRole<Guid>`; no `auth.Roles` table is introduced. Preserve the approved business/display-name column as `Name nvarchar(120) NOT NULL`. The Identity mapping must explicitly configure `Name` with maximum length 120; do not widen the physical column to 256 merely to match Identity's general default. Add and explicitly map these additional Identity fields:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| Name | nvarchar(120) | No | Existing role display name; explicit Identity property maximum length 120 |
| NormalizedName | nvarchar(256) | No | ASP.NET Core Identity normalized role name |
| ConcurrencyStamp | nvarchar(64) | No | Identity optimistic-concurrency stamp |

Required mapping and indexes:

- Explicitly configure `IdentityRole<Guid>.Name` as required with maximum length 120 (for example, `Property(r => r.Name).HasMaxLength(120).IsRequired()`); do not rely on provider or Identity defaults.
- Explicitly configure `NormalizedName` as required with maximum length 256 and `ConcurrencyStamp` as required with maximum length 64.
- Unique index on `NormalizedName`, named `UX_Roles_NormalizedName`.
- Retain the existing unique `RoleCode` constraint/index independently.
- The Application/Identity role-management workflow must populate and maintain Name, NormalizedName and ConcurrencyStamp consistently; normalized-name uniqueness is enforced by SQL Server.
- Map `RoleId` explicitly to Identity's `Id` property and map all Identity fields explicitly. Do not create a second role store.

The 120-character Name limit is the approved business schema contract; the wider NormalizedName column is a separate Identity lookup key and does not change the display-name limit.

### 14.4 Central actor foreign-key and actor-kind closure

For actor columns whose contract guarantees that the actor is an actual Central user account, define an explicit FK to `auth.Users(UserId)`, with restrictive delete behavior:

| Table | Actor column | Nullability | FK |
|---|---|---:|---|
| `org.Branches` | CreatedByUserId | No | `auth.Users(UserId)` |
| `org.Branches` | UpdatedByUserId | Yes | `auth.Users(UserId)` when populated |
| `org.Employees` | CreatedByUserId | No | `auth.Users(UserId)` |
| `org.Employees` | UpdatedByUserId | Yes | `auth.Users(UserId)` when populated |
| `auth.UserRoles` | AssignedByUserId | No | `auth.Users(UserId)` |
| `org.EmployeeBranchAssignments` | AssignedByUserId | No | `auth.Users(UserId)` |
| `org.RolePermissions` | GrantedByUserId | No | `auth.Users(UserId)` |
| `org.EmployeePermissionGrants` | GrantedByUserId | No | `auth.Users(UserId)` |
| `org.RegisteredDevices` | RevokedByUserId | Yes | `auth.Users(UserId)` when populated |
| `org.EmployeeSessions` | RevokedByUserId | Yes | `auth.Users(UserId)` when populated |
| `org.RuntimePolicies` | PublishedByUserId | No | `auth.Users(UserId)` |

The four Branches/Employees actor FKs above close the actor-reference gap retained from TD-15. Their existing nullability is unchanged: CreatedByUserId is required and UpdatedByUserId is nullable. All listed FKs use restrictive/no-action delete behavior; actor history must not be cascaded away.

#### Optional System/Service actors

Only the two nullable revocation actor columns, `org.RegisteredDevices.RevokedByUserId` and `org.EmployeeSessions.RevokedByUserId`, may represent a non-user actor. Required human-actor columns in this section remain NOT NULL and must reference a real `auth.Users` row; they cannot be substituted by System or Service actors. The nullable Branches/Employees UpdatedByUserId columns remain either a real user reference or NULL when no updater is recorded; they do not implicitly authorize a System/Service actor.

For each of the two revocation tables, add the following nullable metadata columns alongside the existing nullable UserId FK:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RevokedByActorKind | tinyint | Yes | 1=User; 2=System; 3=Service |
| RevokedByActorReference | nvarchar(128) | Yes | Stable, non-secret identifier for System/Service actor; required for those kinds |

Apply the same representation contract independently to each table, with table-specific named checks:

- `org.RegisteredDevices`: `CK_RegisteredDevices_RevokedByActor_Representation`.
- `org.EmployeeSessions`: `CK_EmployeeSessions_RevokedByActor_Representation`.

Each CHECK must enforce exactly these mutually exclusive states:

1. No actor recorded: `RevokedByUserId IS NULL`, `RevokedByActorKind IS NULL`, and `RevokedByActorReference IS NULL`.
2. User actor: `RevokedByUserId IS NOT NULL`, `RevokedByActorKind = 1`, and `RevokedByActorReference IS NULL`. The UserId must satisfy the restrictive FK to `auth.Users(UserId)`.
3. System actor: `RevokedByUserId IS NULL`, `RevokedByActorKind = 2`, and `RevokedByActorReference` is non-null and non-empty/non-whitespace.
4. Service actor: `RevokedByUserId IS NULL`, `RevokedByActorKind = 3`, and `RevokedByActorReference` is non-null and non-empty/non-whitespace.

Reject unknown ActorKind values, partial combinations, and any fabricated UserId used to represent System/Service. ActorReference is an operational identity such as a stable system operation or service name; it must never contain a credential, token, secret, or free-form sensitive payload. Its exact naming convention is owned by the calling workflow and must be stable enough for audit attribution.

This is a table-local actor representation, not a new global actor registry and not a change to the generic audit actor contract in TD-32J. TD-32J `audit.AuditEntries.ActorId` remains nullable and generic, with `ActorType` identifying the namespace; it must not receive a universal FK to `auth.Users` because Service/System actors are valid there. Where audit entries record one of these revocation actions, the audit actor must describe the same real user or explicit System/Service identity.

### 14.5 Approval and implementation boundary

These refinements supersede any less-specific wording in TD-15 or earlier TD-32A sections. They close the owner-approved mapping questions in this section, but do not approve the complete Central physical schema package. SQL Server integration tests must later verify the 30-minute idle boundary, composite device/branch FK positive and negative cases, Identity Name/NormalizedName length and uniqueness behavior, restrictive actor FK integrity, and all valid/invalid actor-kind/reference combinations. All implementation and migration work remains gated on approval of the complete Central and Branch schema packages.


### 14.6 Explicit local FK delete behavior — Central Identity and Organization

The TD-26 default is now made explicit for every local FK in this package: ON DELETE NO ACTION (EF Core: configure DeleteBehavior.NoAction; Restrict is acceptable only where provider semantics are verified to produce SQL Server NO ACTION). Do not rely on EF Core required-relationship cascade conventions.

| Principal | Dependent | Dependent FK column(s) | Delete action |
|---|---|---|---|
| auth.Users | org.Employees | UserId | NO ACTION |
| auth.Users | auth.UserRoles | UserId | NO ACTION |
| auth.Users | auth.LoginAttempts | UserId (nullable) | NO ACTION |
| auth.Users | auth.CustomerSessions | UserId | NO ACTION |
| org.Roles | auth.UserRoles | RoleId | NO ACTION |
| org.Employees | org.EmployeeBranchAssignments | EmployeeId | NO ACTION |
| org.Branches | org.EmployeeBranchAssignments | BranchId | NO ACTION |
| org.Roles | org.RolePermissions | RoleId | NO ACTION |
| org.Permissions | org.RolePermissions | PermissionId | NO ACTION |
| org.Employees | org.EmployeePermissionGrants | EmployeeId | NO ACTION |
| org.Permissions | org.EmployeePermissionGrants | PermissionId | NO ACTION |
| org.Branches | org.RegisteredDevices | BranchId | NO ACTION |
| org.Employees | org.EmployeeSessions | EmployeeId and composite employee/user relationship | NO ACTION |
| auth.Users | org.EmployeeSessions | IdentityUserId | NO ACTION |
| org.Branches | org.EmployeeSessions | ActiveBranchId | NO ACTION |
| org.RegisteredDevices | org.EmployeeSessions | (DeviceId, ActiveBranchId) to (DeviceId, BranchId) | NO ACTION |
| org.RegisteredDevices | auth.LoginAttempts | DeviceId (nullable) | NO ACTION |

The actor FKs listed in §14.4 also use NO ACTION: Branches/Employees creator and updater references, UserRoles.AssignedByUserId, EmployeeBranchAssignments.AssignedByUserId, RolePermissions.GrantedByUserId, EmployeePermissionGrants.GrantedByUserId, RegisteredDevices/EmployeeSessions.RevokedByUserId when populated, and RuntimePolicies.PublishedByUserId.

This policy preserves Identity, employee, branch, device, session, login-attempt and authorization history. Deactivate accounts/branches/devices and revoke sessions instead of physically deleting referenced principals. Nullable actor/device/user FKs remain nullable; NO ACTION does not make them required. All relationships remain Central-local; no cross-database FK is introduced.
