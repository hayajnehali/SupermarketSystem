# TD-56 — Central Employee Sign-in and Sessions

**Status:** Owner-approved decision (2026-12-27); stage 1 implemented, and stage 2 is TD-58
**Depends on:** TD-06, TD-29, TD-54, TD-55 and BRS-ORG-006 to BRS-ORG-029
**Scope:** Employees who use Central.Api. Customer sign-in, Branch and Offline sign-in, devices and service identities are not covered.

## Decisions

| Subject | Decision |
|---|---|
| Session transport | A protected cookie that holds only the session identifier. `EmployeeSession` in the database is the authority. JWT is not used for these employees. |
| Role permissions | `RolePermission` is a child entity of `Role`, so the database enforces the link to `Permission`. |
| Permission assignment | Central Admin holds every implemented permission. The other core roles hold none until the owner assigns them. |
| Limits | 12 hours absolute, 30 minutes idle, and a 15 minute lock after 5 failed passwords. The lock is temporary, because NFR-SEC-003 forbids automatic suspension. |
| Order of work | Identity comes before Procurement in the roadmap. |

JWT was rejected because suspension must end active sessions (BRS-ORG-009), so every request needs a database check anyway. A cookie also avoids a signing key, a refresh token store and a token that scripts can read.

## How a request is authenticated

1. The cookie is decrypted and gives the session identifier. It carries no user, branch or permission.
2. `IEmployeeSessionReadService.GetSessionAccessAsync`, implemented in Infrastructure, runs one query, because it runs with every request. The query loads the session, checks that the employee is active, the active branch is active and the assignment is current, or that a session without a branch belongs to a Central Admin, and returns the effective permissions.
3. `EmployeeSession.EnsureValidAt` applies the revocation, expiry and idle rules to the loaded session.
4. The request principal is built from that result: `sub`, `employee_id`, `branch_id`, `session_id` and one `permission` claim for each permission.

A suspension, a revoked permission or an ended assignment therefore applies to the next request. Effective permissions are the active permissions of active roles plus the employee's current grants, minus the current revocations. A revocation wins over a grant.

Activity is stored at most once a minute. It runs in its own scope, so two parallel requests that both store it cannot disturb the request itself.

## API

| Endpoint | Purpose |
|---|---|
| `POST api/EmployeeSessions` | Sign in with a user name, a password and an optional branch |
| `GET api/EmployeeSessions/current` | Employee, active branch, available branches and permissions |
| `PUT api/EmployeeSessions/current/active-branch` | Change the active branch |
| `DELETE api/EmployeeSessions/current` | Sign out |
| `PUT api/EmployeeAccounts/current/password` | Change the own password; the employee's other sessions end |

- A Central Admin belongs to no branch: the session opens without one, and the permissions apply centrally. The administrator can still select a branch they are assigned to.
- Every other employee works in exactly one active branch (BRS-ORG-024) and needs a current assignment to sign in. Without a requested branch, the first available one by branch code is used.
- A session without a branch ends as soon as the employee no longer holds the Central Admin role.
- A rejected user name, a wrong password and a locked account get the same answer. The reason is written to the log only.

## Protection

- The cookie is `__Host-central-session`: HttpOnly, Secure, SameSite=Strict and not persistent.
- `SessionCookie` in `Supermarket.Infrastructure.Shared` holds the cookie mechanics. Central.Api and Branch.Api use it, and each supplies only its own session check (TD-61).
- `CrossOriginProtection` rejects a state-changing request that a browser sends from any other origin. The Angular application must reach Central.Api through its own origin, for example a proxy. A separate origin needs an approved allowlist first.
- Sign-in accepts 20 attempts a minute from one address, then returns 429.
- Passwords need 12 to 128 characters, without composition rules. ASP.NET Core Identity hashes them.

## Persistence

- `User` and `UserRole` live in `Central.Infrastructure/Identity`, because the Domain has no dependency on ASP.NET Core Identity. No unused Identity tables are created.
- The Identity store does not save by itself. The use case commits through the Unit of Work.
- Table names follow TD-54 conventions. The `auth` and `org` schema names in TD-29 are not applied.
- `RolePermission`, `EmployeeBranchAssignment` and `EmployeePermissionGrant` hold the identity of their owner, so EF Core needs no shadow foreign key.
- Revoking a role permission deletes its link row (TD-55). EF Core deletes it; the database relationship stays `NO ACTION`.
- No migration exists. The tables are created only when the owner approves one.

## First administrator

The command runs once, after the database exists. It asks for the employee and the password, creates no branch, and saves nothing when any account already exists:

```powershell
dotnet run --project src/Central/Central.Api -- setup
```

It also stores the five core roles (BRS-ORG-015) and the implemented permissions.

## Known gaps

- **Audit:** sign-in, sign-out, password and branch-change events go to the application log through `ISecurityEventLog`. This does not satisfy BRS-ORG-026 to BRS-ORG-029 or NFR-SEC-002. The owner decided not to have an audit log for now.
- **New permissions:** run `sync-permissions` with every deployment (TD-58).
- **Parallel failures:** failed passwords sent at the same instant can count as one. The address limit bounds this.
- **Deployment:** the Data Protection keys that encrypt the cookie need protected, shared storage. Behind a reverse proxy, forwarded headers must be configured, or every user shares one address limit.
- **MFA:** the policy must be decided before production (TD-06, section 13).

## Stage 2

TD-58 covers employee, role and branch administration, sessions, password reset and the last administrator.
