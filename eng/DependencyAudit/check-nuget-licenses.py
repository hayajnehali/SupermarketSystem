#!/usr/bin/env python3
"""Audit direct and transitive NuGet package licenses using reviewed license classifications."""
import json
import re
import subprocess
import sys
import urllib.error
import urllib.request
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

ALLOWED = {
    "MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "ISC",
    "0BSD", "CC0-1.0", "Unlicense", "Zlib",
}
ROOT = Path(__file__).resolve().parents[2]
PROJECTS = sorted([*ROOT.glob("src/**/*.csproj"), *ROOT.glob("tests/**/*.csproj")])
CACHE = {}

# Manual reviews are package-ID based and include evidence and explicit disposition.
# Open-source licensing is preferred, not mandatory. A reviewed proprietary component
# may be accepted as a narrowly scoped EXCEPTION with its terms and rationale documented.
MANUAL_LICENSE_OVERRIDES = {
    "xunit.abstractions": {
        "license": "Apache-2.0",
        "evidence": "https://github.com/xunit/abstractions.xunit/blob/main/license.txt",
    },
    "microsoft.data.sqlclient.sni.runtime": {
        "license": "LicenseRef-Microsoft-Proprietary",
        "disposition": "EXCEPTION",
        "reason": "Narrow runtime exception for the selected SQL Server provider; redistribution remains subject to Microsoft's license terms.",
        "evidence": "https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.3/License",
    },
    "microsoft.identity.client.nativeinterop": {
        "license": "MIT",
        "reason": "The package is part of Microsoft's MSAL for .NET project; the upstream project publishes an MIT license. NuGet's package metadata exposes only a license-file link.",
        "evidence": "https://github.com/AzureAD/microsoft-authentication-library-for-dotnet/blob/main/LICENSE",
    },
}

def packages_from_json(value, found):
    if isinstance(value, dict):
        package_id = value.get("id") or value.get("name")
        version = value.get("resolvedVersion") or value.get("version")
        if package_id and version and isinstance(package_id, str) and isinstance(version, str):
            if re.fullmatch(r"[A-Za-z0-9_.-]+", package_id):
                found.add((package_id, version))
        for child in value.values():
            packages_from_json(child, found)
    elif isinstance(value, list):
        for child in value:
            packages_from_json(child, found)

def get_license(package_id, version):
    key = (package_id.lower(), version.lower())
    if key in CACHE:
        return CACHE[key]
    manual = MANUAL_LICENSE_OVERRIDES.get(key[0])
    if manual:
        CACHE[key] = manual["license"]
        return manual["license"]
    url = f"https://api.nuget.org/v3-flatcontainer/{key[0]}/{key[1]}/{key[0]}.nuspec"
    request = urllib.request.Request(url, headers={"User-Agent": "SupermarketSystem-LicenseAudit/1.0"})
    try:
        with urllib.request.urlopen(request, timeout=20) as response:
            root = ET.fromstring(response.read())
        license_node = next((node for node in root.iter() if node.tag.endswith("}license") or node.tag == "license"), None)
        if license_node is not None and license_node.attrib.get("type") == "expression":
            result = (license_node.text or "").strip()
        elif license_node is not None:
            result = "LicenseRef: license-file (manual review required)"
        else:
            result = "UNKNOWN (no SPDX license expression in package metadata)"
    except (urllib.error.URLError, ET.ParseError, TimeoutError) as exc:
        result = f"UNKNOWN (metadata lookup failed: {exc})"
    CACHE[key] = result
    return result

def expression_is_allowed(expression):
    # Automatically approve only the explicitly reviewed permissive SPDX set.
    # Other license types require a documented manual override; they are not rejected
    # merely because they are proprietary or not open source.
    tokens = re.findall(r"[A-Za-z0-9.+-]+|[()]", expression)
    if not tokens or "".join(tokens) != re.sub(r"\s+", "", expression):
        return False
    identifiers = [t for t in tokens if t not in {"AND", "OR", "WITH", "(", ")"}]
    return bool(identifiers) and all(identifier in ALLOWED for identifier in identifiers)

def main():
    all_packages = set()
    for project in PROJECTS:
        command = ["dotnet", "list", str(project.relative_to(ROOT)), "package", "--include-transitive", "--format", "json"]
        result = subprocess.run(command, cwd=ROOT, text=True, capture_output=True)
        if result.returncode:
            print(f"ERROR: unable to enumerate packages for {project.relative_to(ROOT)}\n{result.stderr}", file=sys.stderr)
            return 2
        try:
            data = json.loads(result.stdout)
        except json.JSONDecodeError:
            print(f"ERROR: dotnet returned invalid JSON for {project.relative_to(ROOT)}", file=sys.stderr)
            return 2
        packages_from_json(data, all_packages)

    if not all_packages:
        print("ERROR: no NuGet packages were discovered; refusing to pass an empty audit.")
        return 2

    failures = []
    ordered_packages = sorted(all_packages, key=lambda item: (item[0].lower(), item[1]))
    print(f"Auditing {len(ordered_packages)} unique direct/transitive NuGet package versions.")
    with ThreadPoolExecutor(max_workers=8) as executor:
        futures = {executor.submit(get_license, package_id, version): (package_id, version)
                   for package_id, version in ordered_packages}
        results = {}
        for future in as_completed(futures):
            package_id, version = futures[future]
            results[(package_id, version)] = future.result()

    for package_id, version in ordered_packages:
        license_expression = results[(package_id, version)]
        manual = MANUAL_LICENSE_OVERRIDES.get(package_id.lower(), {})
        if manual.get("disposition") == "EXCEPTION":
            status = "EXCEPTION"
        elif manual:
            status = "APPROVED (MANUAL REVIEW)"
        elif expression_is_allowed(license_expression):
            status = "APPROVED (PERMISSIVE OSS)"
        else:
            status = "REVIEW REQUIRED"
        evidence = manual.get("evidence")
        reason = manual.get("reason")
        details = "; ".join(part for part in (reason, f"evidence: {evidence}" if evidence else None) if part)
        suffix = f" ({details})" if details else ""
        print(f"{status}: {package_id} {version} — {license_expression}{suffix}")
        if status == "REVIEW REQUIRED":
            failures.append((package_id, version, license_expression))

    if failures:
        print(f"\nFAILED: {len(failures)} package(s) need an explicit license review.")
        print("Review the actual license terms and add a documented package-specific decision; do not assume the package must be open source.")
        return 1
    exception_count = sum(1 for package_id, _ in ordered_packages
                          if MANUAL_LICENSE_OVERRIDES.get(package_id.lower(), {}).get("disposition") == "EXCEPTION")
    manual_count = sum(1 for package_id, _ in ordered_packages
                       if package_id.lower() in MANUAL_LICENSE_OVERRIDES)
    print(f"\nPASS: all discovered NuGet package versions have an approved license classification ({manual_count} manual decision(s), {exception_count} proprietary exception(s)).")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
