# TD-65 — Offline Sign-in at the Branch

**Status:** Owner-approved decisions (2026-12-31); the backend is implemented and turned on. The decision about the TPM is postponed (BRC-37)
**Depends on:** TD-29, TD-30.1, TD-41, TD-56 and TD-61
**Scope:** How an employee signs in at the branch while Central cannot be reached. The reasons and the comparison of the choices are in the [security review](reviews/2026-12-31-offline-sign-in-implementation-review.md).

## Owner decisions

1. **The branch makes the data for checking the password itself**, right after Central accepted the password. Nothing is published or signed by Central. This replaces sections 3.2 and 4 of the [threat model](reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md).
2. **Library:** Argon2id from `BouncyCastle.Cryptography` 2.7.0 (TD-34).
3. **Wrong attempts:** five lock the employee for 15 minutes, as in Central.
4. **The 24 hours stay** (OFF-003), counted from the last check by Central.
5. **It works now, with keys that Windows keeps.** The TPM stays possible with one setting, and the owner decides about it at the end of the work.

## What the employee sees

| Case, without internet | Result |
|---|---|
| Signed in at this branch yesterday at 15:00, now 08:00 | Signs in. The session ends at 15:00 at the latest |
| Did not sign in at this branch in the last 24 hours | Refused |
| Wrong password, unknown name, locked, suspended or changed password | Refused, with the same message for all |
| Device not active | Refused, as with internet |

`GET api/EmployeeSessions/current` has the new field `signedInOffline`. The address and the request for signing in did not change.

## How it works

**With internet.** Central accepts the password, the session opens, and then the branch stores one protected record for the employee. A failure to store it does not stop the sign-in.

**Without internet.** The way opens only when Central gives **no answer**: no connection, no answer in time, or a server error. A refusal by Central, a rejected branch key or too many attempts never open it. Then these are checked in order:

1. The device is active.
2. The clock is trusted.
3. The record exists, is younger than 24 hours, is not locked, and is not older than the last password change.
4. The active access snapshot is valid and contains the employee and the device.
5. The attempt is counted and saved.
6. The password matches.

- Step 5 comes before step 6, so parallel attempts cannot escape the count. This needs **two saves in one use case**, which is an exception to the rule of one commit in `AGENTS.md`.
- The session carries the time of the check by Central. `BranchEmployeeSession` already limits it to 24 hours after that time.
- An unknown name costs the same work as a wrong password.

## Protection

| Part | Value |
|---|---|
| Calculation | Argon2id, 46 MiB, 2 passes, 1 lane, random salt of 16 bytes. The settings are stored with each record |
| Encryption | AES-256-GCM with a new key for each record, encrypted by an RSA key of 2048 bits |
| Signature | ECDSA P-256 with a second key |
| Place of the two keys | Windows (now) or the TPM, by a setting |
| Bound to | Branch, employee, user name and both times of the check |

- **Why a signature too.** Anyone who knows the public key could encrypt a record of their own. Only this computer can sign it. The security review planned one common data key, and this form replaces it.
- A record that was changed, copied to another employee or made younger is refused, and the log names the employee without any data.
- **The program never changes the place by itself.** If the chosen place cannot be used, offline sign-in stays closed and the log says why. Sign-in with internet keeps working.
- On a new computer, or after a change of the place, the old records cannot be read. Each employee signs in once with internet. If the old keys can no longer be opened, the log says so, and they must be deleted by hand.

### The two places for the keys

| | Windows (now) | TPM |
|---|---|---|
| Extra hardware | None | The TPM chip |
| Someone copies the database | Cannot read or change the records | The same |
| Someone steals the disk | BitLocker must protect it. Without BitLocker, the keys are only as safe as the Windows account that runs the program | The keys are not on the disk |
| Someone has administrator rights on the running computer | Can take the keys away and guess passwords elsewhere | Can use the keys only on this computer |

Argon2id slows guessing down in every case. A weak password is still the weakest point.

## The clock

- `Branch.Worker` records the time every minute, also without Central.
- Offline sign-in needs a clock that is at most five minutes away from the last recorded time. A clock that went back fails, and so does one that nobody watched because the worker is stopped.
- An answer of Central with a matching time repairs it.

## Password change

Central stores when a password last changed and sends it with the access of the branch (content schema version 3). A record that Central checked before that time is refused. Both times come from the clock of Central, so a difference between the clocks does not matter. The branch does not receive the security stamp.

## Settings

| Setting of Branch.Api | Default | Meaning |
|---|---|---|
| `OfflineSignIn:Enabled` | `true` | While it is off, nothing is stored and no key is made |
| `OfflineSignIn:KeyStorage` | `Windows` | `Windows` or `Tpm`. After a change every employee signs in once with internet |
| `OfflineSignIn:KeyName` | `Supermarket.Branch.OfflineSignIn` | Name of the keys on the computer. It is not a secret |

## Before the first real sale

**Postponed by the owner (2026-12-31, BRC-37 and BRC-38):** the encryption of the sign-in data and the place of its keys, including the TPM, are discussed again at the end of the work. Until then nothing about them changes, offline sign-in works with keys that Windows keeps, no branch computer is bought because of the TPM, and the other stages continue. The decision is needed before the first real sale. The questions for that discussion:

- Do the keys move to the TPM, or do they stay with Windows? The table above shows the difference.
- Is BitLocker used with the TPM, or with a password at every start of the computer?
- Is a second internet line enough for the first branches?

These conditions must hold on the real branch computer:

1. If the TPM is chosen, `Get-Tpm` shows that it is present and ready.
2. The keys can be made and used under the Windows account that runs Branch.Api. This was tried only with an ordinary user account, and the account needs a Windows profile.
3. One calculation stays below about half a second.
4. The checks of section 11 of the security review pass.
5. The branch key and the keys that encrypt the cookies are protected on this computer. **This is not built yet** (known gap of TD-56 and TD-61).
6. The rules of section 9 of the security review are in place: BitLocker, no administrator rights for employees, and a closed network.

## Changes to the model

- **Branch:** `OfflineCredential` and `BranchClock` are new. A session records `SignedInOffline`, and an employee of the access snapshot records `PasswordChangedAtUtc`.
- **Central:** the account records `PasswordChangedAtUtc`. It is empty for older accounts until their next password change, and an empty time refuses nothing.
- `AuditFields` keeps the user that Domain recorded when no user is signed in, because attempts are saved before anybody is.

## Known limits

- Until the branch knows that the connection is gone, a sign-in waits for the timeout of the connection to Central, 20 seconds by default.
- A password change or a suspension that has not reached the branch does not stop an offline sign-in. This is the risk of 24 hours that the owner accepted in TD-61.
- Central does not see offline sign-ins or the lock in the branch.
- A lock ends early only when the employee signs in with internet.
- Central and the branches must be deployed together, because the access content has a new version.
- No migration and no user interface.
