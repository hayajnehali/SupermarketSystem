#!/usr/bin/env python3
"""Audit direct and transitive NuGet package licenses against an explicit allowlist."""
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
# SNI is a narrowly accepted proprietary exception because it is part of the selected
# Microsoft SQL Server provider's native transport runtime. It is not classified as OSS.
# NativeInterop remains blocked until its actual license terms are independently verified.
MANUAL_LICENSE_OVERRIDES = {
    "xunit.abstractions": {
        "license": "Apache-2.0",
        "evidence": "https://github.com/xunit/abstractions.xunit/blob/main/license.txt",
    },
    "microsoft.data.sqlclient.sni.runtime": {
        "license": "LicenseRef-Microsoft-Proprietary",
        "disposition": "EXCEPTION",
        "reason": "Narrow runtime exception for the selected SQL Server provider; redistribution remains subject to Microsoft's license terms.",
        "evidence": "https://www.nuget.org/packages/Microsoft.Data.SqlClient.SNI.runtime/6.0.2/License",
    },
}

def packages_from_json(value, found):
    if isinstance(value, dict):
        package_id = value.get("id") or value.get("name")
        version = value.get("resolvedVersion") or value.get("version")
        if package_id and version and isinstance(package_id, str) and isinstance(version, str):
            # Ignore framework/project metadata; package entries have a version and package identity.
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
    # Only accept expressions made exclusively from explicitly approved SPDX identifiers
    # and SPDX AND/OR/WITH operators. Parentheses are allowed.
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
        elif expression_is_allowed(license_expression):
            status = "APPROVED"
        else:
            status = "REVIEW/REJECT"
        evidence = manual.get("evidence")
        reason = manual.get("reason")
        details = "; ".join(part for part in (reason, f"evidence: {evidence}" if evidence else None) if part)
        suffix = f" ({details})" if details else ""
        print(f"{status}: {package_id} {version} — {license_expression}{suffix}")
        if status == "REVIEW/REJECT":
            failures.append((package_id, version, license_expression))

    if failures:
        print(f"\nFAILED: {len(failures)} package(s) have an unapproved or unverifiable license.")
        print("Update the approved SPDX allowlist only after explicit license review.")
        return 1
    exception_count = sum(1 for package_id, _ in ordered_packages
                          if MANUAL_LICENSE_OVERRIDES.get(package_id.lower(), {}).get("disposition") == "EXCEPTION")
    print(f"\nPASS: all discovered NuGet package versions are approved or explicitly excepted ({exception_count} narrow exception(s)).")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
