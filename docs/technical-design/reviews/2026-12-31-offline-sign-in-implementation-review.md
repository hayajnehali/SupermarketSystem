# Offline Sign-in — Implementation Security Review

**Date:** 2026-12-31
**Status:** The owner approved all four recommendations on 2026-12-31. They are implemented (TD-65). The owner then postponed the TPM: until that decision, Windows keeps the keys, and offline sign-in is turned on. Where this review requires the TPM, TD-65 applies.
**Changed while building:** each record has its own data key and a signature by a second key, instead of one common data key (section 5). The worker records the time every minute, and sign-ins do not (section 6).
**Depends on:** the [threat model of 2026-12-13](2026-12-13-offline-credential-verifier-threat-model-proposal.md), TD-08 sections 15 to 17, TD-30.1, TD-41 and TD-61
**Scope:** What the threat model left open: the library and its settings, the protection of the key on the branch computer, a changed clock, and wrong attempts.

## 1. The goal

A cashier can sign in at the branch while Central cannot be reached. The approved limits stay:

- At most 24 hours after Central last checked the password of this employee (OFF-003).
- A session ends after 30 idle minutes.
- The password, the Central password hash and Central tokens are never stored in the branch.

## 2. Decisions, approved on 2026-12-31

| # | Question | Recommendation |
|---|---|---|
| 1 | Where is the data for checking the password made? | In the branch, right after Central accepted the password (section 3) |
| 2 | Which library calculates it? | Argon2id from `BouncyCastle.Cryptography` 2.7.0, a new free package (section 5) |
| 3 | What happens after wrong passwords without Central? | The Central rule: five wrong attempts lock the employee for 15 minutes (section 7) |
| 4 | Do the 24 hours stay? | Yes (section 8) |

The licence of Windows 11 is a separate open condition (TD-08, section 17). It does not change this review.

## 3. Decision 1: where the verifier is made

A **verifier** is the result of a slow calculation on the password. It can check a password, but the password cannot be read from it.

| | A. Central makes it (approved on 2026-12-15) | B. The branch makes it (recommended) |
|---|---|---|
| How it works | Central calculates it when the password is entered, signs it, encrypts it for the branch and sends it | The branch calculates it after Central accepted the password, and encrypts it for itself |
| Keys | A signing key in Central, a key pair for each branch, and their exchange and replacement | One key in the TPM of the branch computer |
| Who can sign in offline | Employees that Central checked in the last 24 hours, also in another place | Employees who signed in **at this branch** with internet in the last 24 hours |
| Leaves the building | The encrypted verifier | Nothing |
| Backup of keys | Needs a protected recovery procedure | Not needed. A lost key only means that employees sign in once with internet |

**Why B is as safe here.** The design of 2026-12-13 did not know how branch sign-in would work. Since TD-61, the password already passes through the branch server on its way to Central. Whoever controls that server can read passwords in both designs, so A does not protect against more. B has fewer keys, and therefore fewer mistakes to make.

**What B changes in approved documents.** The owner agreed to these changes:

- Sections 3.2 and 4 of the threat model: no publication, signature or recipient key pair from Central.
- The verifier belongs to the branch server and not to one device. The device is still checked on every sign-in, and an employee can move to another cash register.
- TD-08, section 16: the key is found by its name in the TPM, not by a certificate thumbprint.

## 4. How it works with B

**With internet**, nothing changes for the employee:

1. Central accepts the password.
2. The branch calculates the verifier with a new random salt.
3. It stores one encrypted record for each employee and replaces the earlier one. The record holds the user name, the salt, the settings, the result and the time of the Central check.

A temporary password never gets a record, because Central refuses it at the branch.

**Without internet**, all of these must be true:

1. Central did not answer: no connection, no answer in time, or a server error. **A refusal by Central never leads to an offline sign-in.**
2. The device is active.
3. The active access snapshot is still valid and contains the employee.
4. The record is less than 24 hours old, and Central has not reported a later password change.
5. The clock is trusted (section 6), and the employee is not locked (section 7).
6. The password matches.

The session then keeps the time of the **last Central check**, not the time of the offline sign-in. `BranchEmployeeSession` already refuses a session that would last longer than 24 hours after that time, so this limit needs no new rule.

**Password change.** The access content gets the time of the last password change of each employee, as a new schema version. The branch deletes records that are older. It never receives the Central security stamp.

## 5. Decision 2: the calculation and the key

### Library

.NET 10 has no Argon2id of its own that this review could find. These packages were compared on nuget.org on 2026-12-31:

| Package | Version and date | Licence | Notes |
|---|---|---|---|
| `BouncyCastle.Cryptography` | 2.7.0, July 2026 | MIT | Managed code, no dependencies, widely used and maintained. **Recommended** |
| `Konscious.Security.Cryptography.Argon2` | 1.3.1, June 2024 | MIT | Small, but needs a second package and had no release for two and a half years |
| `NSec.Cryptography` | 26.4.0, April 2026 | MIT | Good interface, but installs a native library |
| None: PBKDF2 in .NET | — | — | No package. The approved design allows it only where FIPS rules forbid Argon2id |

- Versions 2.2.1 and 2.3.0 of BouncyCastle are marked on nuget.org with a vulnerability of moderate severity. Version 2.7.0 is not marked there.
- The full licence review of TD-34 is done in the pull request that adds the package.

### Settings

- Start: 19 MiB of memory, 2 passes and 1 lane, the minimum that OWASP recommends for Argon2id.
- Raise them on the real branch computer, as long as one calculation stays below about half a second.
- The settings are stored with each record, so they can be raised later.

### Key

- A random 256-bit data key encrypts the records with AES-GCM. Branch, employee and time are bound to each record, so a record cannot be moved to another employee or made younger.
- An RSA key of 2048 bits in the TPM encrypts the data key. The TPM never gives this key out. A stolen disk or a copied database is therefore useless without the computer.
- **No TPM, no offline sign-in.** There is no fallback to a file. Sign-in with internet keeps working.
- After a new mainboard or a cleared TPM, the branch makes a new key and deletes the records.

**Tried on the development computer on 2026-12-31** with a temporary key that was deleted afterwards:

| Check | Result |
|---|---|
| Create the key in the TPM from .NET 10 | Works, 2.2 seconds, once for each computer |
| Encrypt and decrypt 32 bytes with RSA-OAEP-SHA256 | Works, about 0.1 seconds |
| Read the private key | Refused |
| PBKDF2 with 600,000 rounds, for comparison | 0.17 seconds |

**Not tried yet:** the same under a Windows service account, on the real branch computer, and the speed of Argon2id.

## 6. A changed clock

The limits are useless if somebody sets the clock back.

- The branch stores the latest time it has seen, every minute and at every sign-in.
- If the clock is more than five minutes behind that time, offline sign-in stops until Central answers. Five minutes is the difference that TD-61 already accepts.
- A clock that runs ahead only shortens the limits.
- A restart changes nothing, because the time is in the database.
- Only a Windows administrator may change the time.

## 7. Decision 3: wrong attempts

- Five wrong passwords lock the employee for 15 minutes, as in Central. The count is in the database, so a restart does not clear it.
- The existing limit of ten attempts in a minute for each address stays.
- An unknown user name takes the same time and gets the same message.
- A sign-in that Central accepts clears the count.

## 8. Decision 4: what 24 hours means in practice

| Case | Can the employee sign in without internet? |
|---|---|
| Signed in yesterday at 15:00 with internet, opens today at 08:00 | Yes, until 15:00 |
| Did not work yesterday | No |
| New employee who has never signed in at this branch | No |
| Changed the password in Central, and the branch has already received this | No, not before a new sign-in with internet |

A longer limit would help the second case, but a suspended employee could then work longer without anybody noticing. A second internet line over 4G is the better answer, and TD-61 already recommends it.

## 9. What the branch computer needs

- BitLocker on the disk.
- The program runs under its own Windows account without administrator rights. Employees have no administrator rights either.
- SQL Server accepts no connections from the network. Only the HTTPS port of the program is open to the cash registers.
- Remote Desktop is off, or limited to Central support.
- The branch key and the keys that encrypt the cookies are protected on this computer too. Both are known gaps (TD-56 and TD-61) and must be closed in the same stage.

## 10. Risks that remain

| Risk | Why it remains |
|---|---|
| Someone with administrator rights on the branch computer | Can read passwords while they are typed, with or without this feature. Only the rules in section 9 help |
| An administrator restores an old database and sets the clock back | Both together look like the past. It needs the same rights as above |
| A suspended employee works up to 24 hours | Accepted by the owner in TD-61 |
| Someone cuts the internet on purpose to avoid a check by Central | Bounded by the same 24 hours |

## 11. Tests before it is turned on

- A right and a wrong password without Central, and every row of section 8.
- A refusal by Central never opens an offline sign-in.
- A changed, copied or older record is refused.
- The clock is set back and ahead, also with a restart.
- Five wrong attempts, also with a restart and with parallel requests.
- Password change, suspended employee, revoked device and expired snapshot.
- No password, verifier, salt or key in logs, backups in readable form, or messages.
- The key works under the real service account on the real computer, and a computer without a TPM stays closed.

## 12. Sources

Read on 2026-12-31:

- OWASP Password Storage Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html
- How Windows uses the TPM: https://learn.microsoft.com/en-us/windows/security/hardware-security/tpm/how-windows-uses-the-tpm
- TPM keys in .NET: https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cngprovider.microsoftplatformcryptoprovider?view=net-10.0
- Protecting cookie keys in ASP.NET Core: https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview
- https://www.nuget.org/packages/BouncyCastle.Cryptography, https://www.nuget.org/packages/Konscious.Security.Cryptography.Argon2 and https://www.nuget.org/packages/NSec.Cryptography
