# Dependency license and security audit

## Scope and policy

The CI audit enumerates direct and transitive NuGet package versions for every project under `src/` and `tests/` after restoring `SupermarketSystem.sln`. It reads each package's SPDX license expression from official NuGet package metadata. Packages that publish only a license file are held for explicit manual review.

**Open source is preferred, but it is not a mandatory condition for using a dependency.** A free or commercial/proprietary dependency may be accepted when its license terms permit the project's intended use, deployment, and redistribution (where applicable), and the decision is documented. Cost, licensing rights, attribution, redistribution obligations, seat/server limits, and vendor terms must be considered separately.

Permissive open-source SPDX expressions automatically accepted by the audit:
- MIT
- Apache-2.0
- BSD-2-Clause
- BSD-3-Clause
- ISC
- 0BSD
- CC0-1.0
- Unlicense
- Zlib

Other license types are not automatically rejected for being proprietary or non-open-source. They require a package-specific manual decision with the license classification, evidence, rationale, and any usage/redistribution restrictions. Unknown or unverified license terms remain blocked until reviewed. The audit reports manual decisions distinctly from automatically accepted permissive OSS licenses.

## Manually reviewed package licenses

- `xunit.abstractions`: Apache-2.0, verified against the upstream project's license file: https://github.com/xunit/abstractions.xunit/blob/main/license.txt
- `Microsoft.Data.SqlClient.SNI.runtime`: Microsoft's proprietary Software License Terms, not an OSI-approved open-source license. NuGet's published terms allow distribution of object code under Microsoft's conditions but do not grant open-source rights: https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.2/License. **Approved as a narrow proprietary exception** because it is part of the native transport runtime for the selected SQL Server provider. It is explicitly reported as `EXCEPTION`, never as an open-source approval. Redistribution must follow Microsoft's terms. Reassess if the provider or deployment targets change.
- `Microsoft.Identity.Client.NativeInterop`: NuGet's package metadata publishes a license-file link rather than an SPDX expression. The package is part of Microsoft's MSAL for .NET project, whose upstream repository publishes the MIT License: https://github.com/AzureAD/microsoft-authentication-library-for-dotnet/blob/main/LICENSE. The package is described as containing broker binaries for public-client desktop applications: https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6. **Manually classified as MIT** based on the upstream project license; the audit records the evidence and reason rather than treating missing NuGet SPDX metadata as proof of an unknown or proprietary license.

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

This check covers NuGet packages only. It does not yet inventory the .NET SDK/runtime shared framework, GitHub Actions, runner images, container images, or external tools. Those need separate inventories and license/security review.

The audit's automatic allowlist is intentionally conservative. A dependency outside that list can still be approved after review; proprietary status alone is not a rejection reason. The SNI runtime remains a documented proprietary exception, not an open-source component.

## Latest verified CI result

Latest verified run before this policy update was for commit `4557e0c0fc66797f835e9a39230f1009270dfe0c`:
- .NET 10 Release build, configured tests, and architecture tests: passed (workflow run `46159196301`).
- Restore with NU1901–NU1904 promoted to errors: passed; no NuGet vulnerability warnings were emitted (workflow run `46159196319`).
- The previous license inventory reported 79 unique package versions: 78 permissive OSS classifications, 1 documented SNI proprietary exception, and 1 NativeInterop package requiring manual review at that time.
- This policy update adds a documented MIT classification for NativeInterop based on the upstream MSAL license. **The revised audit has not yet been run in CI**, so do not treat the prior failing license-audit result as a pass for the updated commit.
