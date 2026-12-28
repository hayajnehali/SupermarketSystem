| Requirement | Before this decision | Added |# TD-58 — Employee, Role and Branch Administration

**Status:** Owner-approved decision (2026-12-27); all three stages are implemented
**Depends on:** TD-29, TD-54, TD-55, TD-56 (stage 2) and TD-57
**Scope:** Central administration of branches, employees, their access and their sessions, through Central.Api. Branch snapshots and synchronization are not covered.

## Requirements

| Requirement | Today | Missing |
|---|---|---|
| BRS-ORG-001 to 005, branches | Domain and mapping | Use cases and API |
| BRS-ORG-006 to 010, employees and accounts | Domain, mapping and the first administrator only | Use cases, API and ending stored sessions |
| BRS-ORG-011 to 013, assignment and transfer | Dated assignments in Domain | Overlap rule, transfer and API |
| BRS-ORG-015 to 018, roles and extra permissions | Applied on every request | Administration API |
| BRS-ORG-019, no branch authority | Only Central Admin has permissions | Nothing |
| BRS-ORG-020, last administrator | Not protected | Rule and protection against a race |
| BRS-ORG-022 and 023, sessions | Stored | List and revoke |
| BRS-ORG-014, account requests from a branch | Nothing | Left for the Branch API |

## API

| Resource | Operations | Permissions |
|---|---|---|
| `Branches` | Search, get, create, update, suspend, reactivate | `central.branches.view`, `create`, `update`, `suspend` |
| `Employees` | Search, get, create, update profile | `central.employees.view`, `create`, `update` |
| `Employees/{id}` status | Suspend, reactivate, end employment | `central.employees.suspend`, `end-employment` |
| `Employees/{id}` branches | Assign, end an assignment, transfer | `central.employees.assign-branches` |
| `Employees/{id}` access | Set the core role, grant or withdraw a permission, end that decision | `central.employees.manage-access` |
| `Employees/{id}` password | Reset | `central.employees.reset-password` |
| `EmployeeSessions` and `Employees/{id}/revoke-sessions` | List, revoke one, revoke all of an employee | `central.employee-sessions.view`, `revoke` |
| `Roles` | List, get, change the permissions of a role | `central.roles.view`, `update` |
| `Permissions` | List | `central.roles.view` |

Only the Central Admin role receives these permissions. New roles cannot be created, because BRS-ORG-015 approves five.

## Rules

### Branches

- The branch code never changes.
- A suspended branch cannot be edited until it is reactivated, as Domain requires today. Sessions that work in it end at their next request.

### Employees and accounts

- Creating an employee creates the account, the profile, the core role and, except for a Central Admin, the first branch assignment in one save.
- The employee number and the user name never change.
- Suspending an employee revokes the stored sessions in the same save, so reactivation does not bring an old session back.
- Ending employment also ends the open assignments and permission decisions and revokes the sessions. The end date is today or earlier. An ended employee is not reactivated; a return needs a new record.
- Administrators cannot suspend themselves, end their own employment or change their own role.
- An administrator who receives another role needs a branch assignment before the next sign-in.

### Assignments and transfer

- Two assignments of one employee to the same branch cannot overlap. The period of a new assignment starts now or later and has no end.
- A transfer names the old assignment, the new branch and the effective time. The old assignment ends and the new one starts at that time, in one save.
- A session in the old branch ends at its first request after the transfer. The employee then signs in to the new branch.

### Access

- An employee has exactly one core role (BRS-ORG-016 and 017).
- A new decision about a permission ends the open decision about the same permission. Each decision needs a reason, as Domain requires today.
- A decision applies from now on, and names a stored, active permission.

### Last administrator

An active administrator is an active employee with the Central Admin role. The system refuses to suspend, end or change the role of the last one.

- The permissions of the Central Admin role cannot be reduced, and no permission can be withdrawn from a Central Admin individually. Withdrawals that an employee already has end when the employee becomes a Central Admin. No administrator can therefore lose an essential permission.
- Two administrators could remove each other at the same moment. Every operation that removes an administrator also updates the Central Admin role row, so the second one gets a conflict (409).

### Passwords

- The system generates a temporary password when an account is created or reset, and shows it once in the response. It is not logged or stored in plain text.
- The employee must replace it. Until then, the session allows only reading itself, changing the password and signing out.
- A reset revokes the employee's sessions and ends a temporary lock.
- The new password must differ from the temporary one. An administrator changes their own password as any employee does; a reset of the own account is refused.

## New permissions after deployment

The `setup` command stores the permissions that exist when it runs. Permissions from later releases, including the ones above, would never reach the database. A second command adds what is missing and grants it to Central Admin:

```powershell
dotnet run --project src/Central/Central.Api -- sync-permissions
```

It can run repeatedly, changes no other role, and runs with every deployment. Its records name a fixed service identity as their creator, because no user is signed in.

## Changes to the model

| Change | Reason |
|---|---|
| `MustChangePassword` on `User` | Temporary passwords |
| One role for each account, enforced by a unique index | One core role. It replaces the index on user and role from TD-29 |
| Domain rules for assignment overlap, transfer, repeated permission decisions and ending employment | The rules above |
| Codes for the Domain rejections of these aggregates | TD-57 |

No table and no package is added. No migration exists yet, so these changes need no data conversion.

## History

- Assignments and permission decisions keep who decided, when and why, and revoked sessions keep who, when and why.
- For branches, profiles, status, roles and role permissions, only the creator and the last change are kept. Previous values and earlier changes are lost.
- BRS-ORG-027 to 029 therefore stay unmet, because the owner decided not to have an audit log.

## Implementation notes

- `AdministratorGuard` is the only place that checks the last administrator. Every operation that removes the access or the role of an employee calls it.
- Changing an assignment, a decision, the role or the password also changes the employee row. Two parallel changes of one employee therefore conflict instead of both being stored.
- `UserStore` replaces the update method of the ASP.NET Core Identity store. The original forgets the stored concurrency stamp when an account is updated twice before one save.
- An action without its own permission uses the `own-password` policy when a temporary password must block it.
- Checked through the real API on a temporary database: every rule above, both languages, 403 without the permission, six parallel assignments, and eight rounds of two administrators suspending each other.
- Known gap: a sign-in that is saved at the same instant as a suspension leaves a stored session. It is refused while the employee is suspended, and works again only if the employee is reactivated within the 12-hour life of the session.

## Not covered

- Account requests from a branch, and sending access data to branches.
- Sending passwords by email or SMS, which needs a provider.
- Device registration and MFA.
