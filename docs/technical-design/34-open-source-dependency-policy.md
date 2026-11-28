# TD-34 — Free and Open-Source Dependency Policy

**Status:** Approved by owner (2026-11-28)  
**Scope:** All project dependencies and bundled third-party assets across backend, frontend, tests, build, CI/CD and deployment.

## 1. Mandatory policy

Every third-party library, package, SDK, tool, font, icon set, template, or reusable asset introduced into the project must be both free to use and genuinely open source under a clearly identified license.

A package being downloadable at no cost, source-available, free for evaluation, or popular is not sufficient evidence.

## 2. License acceptance

- Prefer permissive OSI-approved licenses compatible with commercial use, including MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause and ISC.
- Preserve all applicable copyright, attribution, notice and license-text obligations.
- Proprietary, paid, subscription-only, evaluation-only, source-available and non-commercial-only dependencies are not allowed.
- Copyleft and network-copyleft licenses (including GPL, AGPL and LGPL), SSPL, Commons Clause, custom licenses, and other terms that may impose source-disclosure, linking, network-service or distribution obligations require the owner's explicit written approval before adoption.
- Missing, ambiguous or unverifiable licenses are not approved. Stop and ask the owner; never infer a license from the publisher or package popularity.

## 3. Required review before adoption or upgrade

For every new or upgraded dependency, the PR must record:
1. Package/library name and exact version.
2. Purpose and why existing platform capabilities or approved dependencies are insufficient.
3. Exact SPDX license identifier.
4. Authoritative license URL and official source repository/package metadata.
5. Whether it is direct or transitive.
6. Attribution, notice, redistribution and other license obligations.
7. Review of relevant transitive dependencies and any license exceptions.

Review the exact version being adopted, not merely the project's current default branch license. Re-check when upgrading versions, adding integrations/assets, or changing distribution/deployment models.

The review must cover the complete dependency graph for the affected ecosystem (NuGet, npm, etc.). If tooling cannot reliably identify a transitive package's license, mark it unverified and do not silently approve it. Use lock files or equivalent reproducible dependency inventories where supported and appropriate.

## 4. Existing dependency baseline audit (2026-11-28)

The current repository's direct NuGet PackageReferences were inspected from the project files and central package version file:

| Package | Pinned version | License |
|---|---:|---|
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.0 | MIT |
| Microsoft.EntityFrameworkCore.Design | 10.0.0 | MIT |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.0 | MIT |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.0 | MIT |
| Microsoft.NET.Test.Sdk | 17.14.1 | MIT |
| xunit | 2.9.3 | Apache-2.0 |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 |

The listed direct package licenses were checked against their NuGet package pages. This is a direct-dependency license spot-check, not a complete software bill of materials (SBOM) or transitive dependency clearance.

**Outstanding audit limitation:** The repository currently has no NuGet lock files. The full restored transitive dependency graph and every transitive package license have not yet been inventoried and cleared. In particular, transitive dependencies must be checked before declaring the repository's entire dependency tree fully compliant. Existing NuGet vulnerability warnings are a separate security issue and must also be triaged; a permissive license does not mean a package is secure.

A centrally declared version that has no corresponding PackageReference is not, by itself, an installed dependency. For example, Microsoft.Extensions.Hosting is currently listed in Directory.Packages.props but was not found as a direct PackageReference in the inspected project files.

## 5. Ongoing enforcement

- Apply TD-34 together with AGENTS.md before proposing any dependency addition or upgrade.
- Include license review in PR review and dependency/security maintenance.
- Do not merge a dependency change while a required license remains unknown or unapproved.
- Prefer built-in .NET/ASP.NET Core functionality and already-approved packages where sufficient.
- This policy does not authorize new packages, architecture changes, or changes to approved business decisions.
