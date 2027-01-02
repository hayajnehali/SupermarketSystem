# TD-34 — Free-to-Use Dependency Policy

**Status:** Approved by owner (2026-11-28); policy clarified by owner (2026-11-28)  
**Scope:** All project dependencies and bundled third-party assets across backend, frontend, tests, build, CI/CD and deployment.

## 1. Mandatory policy

Every third-party dependency must be free of mandatory charges for the project's intended commercial use. It does **not** have to be open source. Proprietary/closed-source dependencies are acceptable when their license and supplemental terms grant the rights required by this project.

Two independent questions must be answered for every dependency:

1. **Cost:** Can we develop, test, deploy, and distribute the project using this exact dependency/version without paying a purchase price, subscription, mandatory paid tier, per-seat/per-server fee, royalty, or other required charge?
2. **Permission:** Do the applicable license, EULA, and supplemental terms permit our intended commercial use, production deployment, hosting, and (where applicable) redistribution/bundling?

A zero-price download does not prove commercial-use permission. An open-source license does not, by itself, prove that all package assets or supplemental components have the same license.

## 2. Accepted dependency types

- Open-source dependencies are acceptable when their license permits the intended commercial use and the project can satisfy all obligations.
- Proprietary/closed-source dependencies are also acceptable when they are free for the intended use and the applicable terms grant the required rights.
- A free tier is acceptable only if its documented limits cover the project's expected use without requiring an upgrade. Limits must be recorded.
- A dependency requiring payment, subscription, paid tier, royalty, or mandatory per-user/per-server fee for our intended use is not acceptable.
- Copyleft, network-copyleft, source-available, custom, and other restrictive terms are evaluated by their actual obligations, not rejected merely by label. Material source-disclosure, linking, network-service, or distribution obligations require the owner's explicit written approval before adoption.
- Unknown, ambiguous, conflicting, or unverified terms are blocked until reviewed.

## 3. Required review before adoption or upgrade

For every new or upgraded direct or transitive dependency, the PR must record:

1. Package/library name and exact version, purpose, and direct/transitive status.
2. License classification and authoritative license/EULA/terms URL for that exact version.
3. Cost basis: no-cost source, any free-tier conditions, and confirmation that no mandatory paid tier/fee is needed for our intended use.
4. Commercial-use and production-use permission.
5. Hosting/SaaS, user/device/seat/server/environment, territory, duration, and other usage limits.
6. Redistribution/bundling rights and conditions, including end-user terms or distributor obligations.
7. Required attribution, notices, license texts, indemnity, source-disclosure, and other obligations.
8. Manual-review decision and rationale whenever the terms are proprietary, custom, missing SPDX metadata, or otherwise not fully captured by automated checks.

Review the exact version being adopted, not merely the project's current default-branch license. Re-check when upgrading versions, adding integrations/assets, or changing distribution/deployment models.

The complete dependency graph for the affected ecosystem (NuGet, npm, etc.) must be reviewed. If tooling cannot reliably identify a transitive package's license or terms, mark it unverified and do not silently approve it. Use lock files or equivalent reproducible dependency inventories where supported and appropriate.

## 4. NuGet dependency baseline (2026-12-28, updated 2026-12-31)

This table replaces the baseline of 2026-11-28. Versions come from `Directory.Packages.props` and the restored graph (`dotnet list package --include-transitive`), and each license is the one declared in the package's own metadata for that exact version. None of these packages requires a purchase, subscription or paid tier according to that metadata.

| Package | Version | Role | License in package metadata |
|---|---:|---|---|
| Microsoft.EntityFrameworkCore | 10.0.16 | Direct | MIT |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.16 | Direct | MIT |
| Microsoft.EntityFrameworkCore.Design | 10.0.16 | Direct | MIT |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.16 | Direct | MIT |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | Direct | MIT |
| BouncyCastle.Cryptography | 2.7.0 | Direct | MIT |
| dotnet-ef (tool of the repository, not part of the product) | 10.0.16 | Development only | MIT |
| FluentValidation | 12.2.0 | Direct | Apache-2.0 |
| Microsoft.Data.SqlClient | 6.1.8 | Transitive, pinned | MIT |
| System.Security.Cryptography.Pkcs | 10.0.16 | Transitive, pinned | MIT |

The remaining transitive packages declare MIT, except the two listed under "Manually reviewed package terms", whose metadata points to a license file.

These versions are declared in `Directory.Packages.props`, but no project uses them, so they are not installed: `Microsoft.Extensions.Hosting` 10.0.16, `System.Security.Cryptography.Xml` 10.0.16, `Microsoft.NET.Test.Sdk` 17.14.1, `xunit` 2.9.3 and `xunit.runner.visualstudio` 3.1.5. Review their terms before a project references them.

These license identifiers are not, on their own, a complete cost/terms review or software bill of materials. The full restored transitive dependency graph must be checked, including any package whose NuGet metadata exposes only a license file or points to supplemental terms.

### Manually reviewed package terms

- `BouncyCastle.Cryptography 2.7.0`, direct dependency of Branch.Infrastructure, used for Argon2id (TD-65). The package metadata declares MIT and no dependencies for the .NET versions in use. It is published by the Legion of the Bouncy Castle Inc. No purchase, subscription or usage limit applies; commercial use, hosting and redistribution are permitted, and redistribution must include the copyright and license notice. The library also contains a modified BZIP2 part under Apache-2.0, which this project does not use. `dotnet list package --vulnerable` reported nothing on 2026-12-31. Evidence: [package](https://www.nuget.org/packages/BouncyCastle.Cryptography/2.7.0) and [license](https://www.bouncycastle.org/about/license/).
- `FluentValidation 12.2.0`, direct dependency of Central.Application, used for Request validation. The package metadata declares Apache-2.0 and no dependencies. No purchase, subscription or usage limit applies; commercial use, hosting and redistribution are permitted, and redistribution must include the license text and keep existing notices. Evidence: [package metadata](https://api.nuget.org/v3-flatcontainer/fluentvalidation/12.2.0/fluentvalidation.nuspec) and [Apache-2.0](https://licenses.nuget.org/Apache-2.0).
- `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`: proprietary Microsoft .NET Library terms, not an open-source license. The package is available from NuGet without a package purchase/subscription. Microsoft's official SqlClient notice grants installation/use for development and testing and permits object-code redistribution as part of applications, subject to conditions: use only as part of the application (not standalone), pass through protective terms to distributors/end users, and indemnify Microsoft for distribution/use claims (subject to the stated exception). This is a documented proprietary approval for the current dependency role, **not** an open-source approval. Reassess if the package version, deployment model, or use changes. Evidence: [official SqlClient NOTICE.txt](https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt) and [NuGet package page](https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.3).
- `Microsoft.Identity.Client.NativeInterop 0.20.6`: NuGet metadata exposes a license-file link rather than an SPDX expression. The package is part of Microsoft's MSAL for .NET project, whose upstream repository publishes the MIT License. It is manually classified as MIT based on that upstream evidence; the exact package terms and bundled broker binaries must be rechecked if the package/version changes. Evidence: [MSAL LICENSE](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet/blob/main/LICENSE) and [NuGet package page](https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6).

The previous `xunit.abstractions` manual classification has been removed from the script so each version is evaluated from its own package metadata unless a version-specific review is added.

**Outstanding audit limitation:** The repository has no NuGet lock files. The full restored transitive graph and all package-specific cost/usage/redistribution terms have not yet been exhaustively inventoried. A successful SPDX-expression check is not a complete commercial-use or cost clearance. NuGet vulnerability warnings are a separate security issue and must also be triaged.

A centrally declared version with no corresponding PackageReference is not, by itself, an installed dependency.

## 5. Ongoing enforcement

- Apply TD-34 together with AGENTS.md before proposing any dependency addition or upgrade.
- The CI script automatically accepts only a small set of known permissive SPDX expressions. This is a license-classification shortcut, not proof of zero cost or complete permission.
- Proprietary/non-open-source or non-standard packages require an exact-version manual decision. They must not be rejected merely because they are proprietary, and must not be approved merely because they are free to download.
- Keep manual decisions version-scoped and include authoritative evidence, cost basis, permitted use, and restrictions.
- Missing or ambiguous terms fail the audit until resolved.
- Keep security/vulnerability auditing separate from license and cost review.
- This policy does not authorize new packages, architecture changes, or changes to approved business decisions.
