# Dependency license and security audit

## Scope

The CI audit enumerates direct and transitive NuGet package versions for every project under `src/` and `tests/` after restoring `SupermarketSystem.sln`. It reads the package's SPDX license expression from the official NuGet package metadata. Packages that publish only a license file are held for explicit manual review.

The current allowlist is intentionally limited to permissive open-source licenses:
- MIT
- Apache-2.0
- BSD-2-Clause
- BSD-3-Clause
- ISC
- 0BSD
- CC0-1.0
- Unlicense
- Zlib

An unknown license, a license-file-only package without a reviewed classification, or a proprietary license fails the audit unless a specific, documented exception is explicitly approved. Exceptions are not treated as open source and must remain minimal, justified, and visible in CI.

## Manually reviewed package licenses

- `xunit.abstractions`: Apache-2.0, verified against the upstream project's license file: https://github.com/xunit/abstractions.xunit/blob/main/license.txt
- `Microsoft.Data.SqlClient.SNI.runtime`: Microsoft's proprietary Software License Terms, not an OSI-approved open-source license. NuGet's published terms allow distribution of object code under Microsoft's conditions but do not grant open-source rights: https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.2/License. **Approved as the sole narrow exception** because it is part of the native transport runtime for the selected SQL Server provider. It is explicitly reported as `EXCEPTION`, never `APPROVED` or open source. Redistribution must follow Microsoft's terms. Reassess if the provider or deployment targets change.
- `Microsoft.Identity.Client.NativeInterop`: NuGet publishes only a license file, not an SPDX expression. The package contains broker binaries for public-client desktop applications. Its license file has not yet been independently reviewed, so it remains blocked as unverified rather than being treated as open source: https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6. It is not granted an exception because its necessity for this server-side solution has not been established.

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

The current SQL Server provider dependency chain includes `Microsoft.Data.SqlClient.SNI.runtime`, which is not open source under its published Microsoft license terms. The project owner has approved a narrow exception for this single runtime component to preserve the already-selected SQL Server architecture. This is a licensing exception, not a claim that the component is open source. No general exception applies to other proprietary packages.

## Latest verified CI result

Commit `89436b204c6abd9661a2025f28df6811b41f6a50`:
- .NET 10 Release build and all configured tests: passed (workflow run `46158985600`).
- Architecture tests: passed (workflow run `46158985600`).
- Restore with NU1901–NU1904 promoted to errors: passed; no NuGet vulnerability warnings were emitted.
- License inventory before the exception: 79 unique package versions; 77 approved and 2 blocked (workflow run `46158985615`). The SNI package is now a documented exception; NativeInterop remains blocked pending license verification.

The license job is expected to fail while the two blocked packages remain. This is intentional enforcement, not a build/test failure.
