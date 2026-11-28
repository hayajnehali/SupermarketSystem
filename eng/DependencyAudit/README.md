# NuGet dependency cost, license, and terms audit

## Scope and policy

The CI audit enumerates direct and transitive NuGet package versions for every project under `src/` and `tests/` after restoring `SupermarketSystem.sln`. It reads each package's SPDX license expression from official NuGet package metadata. Packages that publish only a license file are held for explicit manual review.

**The project requires dependencies to be free for the intended commercial use, not necessarily open source.** Proprietary/closed-source packages may be accepted when they have no mandatory purchase, subscription, paid tier, royalty, or per-seat/per-server charge for our intended use and their license/EULA permits the required commercial use, production deployment, and redistribution (where applicable).

Cost and permission are separate checks:
- Free download does not automatically grant commercial-use or redistribution rights.
- An OSS SPDX identifier does not automatically prove there are no paid add-ons, supplemental terms, or restrictions on included assets.
- A free tier is acceptable only when its documented limits cover our expected usage without requiring an upgrade.

The script's automatic allowlist is a convenience for familiar permissive SPDX expressions only. It cannot determine package pricing, commercial-use permission, hosting restrictions, redistribution conditions, or supplemental EULA terms. These must be checked and documented by a human reviewer.

Automatically recognized permissive SPDX expressions:
- MIT
- Apache-2.0
- BSD-2-Clause
- BSD-3-Clause
- ISC
- 0BSD
- CC0-1.0
- Unlicense
- Zlib

Other license expressions are not automatically rejected because they are proprietary or non-open-source. They require an exact-version manual decision with authoritative evidence, cost basis, allowed use, redistribution conditions, and restrictions. Unknown or unverified terms remain blocked.

## Manually reviewed package terms

- `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`: proprietary Microsoft .NET Library terms; not OSI-approved open source. NuGet provides the package without a package purchase/subscription. Microsoft's official SqlClient notice permits development/testing use and object-code redistribution as part of applications, subject to conditions: not standalone distribution, pass-through protective terms for distributors/end users, and an indemnity obligation. Approved for its current SQL Server native transport runtime role as a documented proprietary approval, not as OSS. Reassess on version or deployment-model changes. Evidence: https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt and https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.3.
- `Microsoft.Identity.Client.NativeInterop 0.20.6`: NuGet metadata exposes a license-file link rather than an SPDX expression. The package is part of Microsoft's MSAL for .NET project, whose upstream repository publishes an MIT License. Manually classified as MIT based on the upstream license evidence; recheck package-specific bundled broker binaries and terms on version changes. Evidence: https://github.com/AzureAD/microsoft-authentication-library-for-dotnet/blob/main/LICENSE and https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6.

The former package-ID-wide manual override for `xunit.abstractions` has been removed. Versions without a version-specific manual decision are evaluated using their own NuGet metadata and held for review if that metadata is insufficient.

## Security servicing

The first dependency inventory identified vulnerable transitive versions:
- `System.Security.Cryptography.Pkcs 9.0.4`
- `System.Security.Cryptography.Xml 9.0.0`

The branch adds Central Package Management transitive pins for:
- `Microsoft.Data.SqlClient 6.1.8` (LTS line)
- `System.Security.Cryptography.Pkcs 9.0.23`
- `System.Security.Cryptography.Xml 9.0.23`

The .NET 10 solution restore/build and vulnerability audit must pass before considering these remediations complete. CI restore treats NU1901–NU1904 as errors. Keep this file updated with the exact CI run and results; do not infer success from the version declarations alone.

## Explicit limitations

This check covers NuGet packages only. It does not yet inventory the .NET SDK/runtime shared framework, GitHub Actions, runner images, container images, or external tools. Those need separate cost/license/terms and security inventories.

The audit's automatic allowlist is intentionally conservative. A dependency outside that list can still be approved after exact-version review; proprietary status alone is not a rejection reason. A successful script run does not replace the required human cost and commercial-terms review.

## Latest verified CI result before this policy update

The previous verified run was for commit `4557e0c0fc66797f835e9a39230f1009270dfe0c`:
- .NET 10 Release build, configured tests, and architecture tests: passed (workflow run `46159196301`).
- Restore with NU1901–NU1904 promoted to errors: passed; no NuGet vulnerability warnings were emitted (workflow run `46159196319`).
- The previous license inventory reported 79 unique package versions: 78 permissive OSS classifications, 1 documented SNI proprietary exception, and 1 NativeInterop package requiring manual review at that time.
- These historical results do not validate this policy update. The revised audit must run in CI for the PR commit before merge.
