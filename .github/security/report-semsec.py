import json
import re
import sys
from pathlib import Path


def npm_integrity_match(finding, path):
    if finding["check_id"] != "robusta-secrets-pagerduty-api-key" or path.name != "package-lock.json":
        return False
    if finding["start"]["line"] != finding["end"]["line"]:
        return False
    line = path.read_text(encoding="utf-8").splitlines()[finding["start"]["line"] - 1]
    integrity = re.fullmatch(r'\s*"integrity":\s*"sha(?:1|256|384|512)-[A-Za-z0-9+/=]+"\s*,?\s*', line)
    return integrity is not None


report_path, scan_status, source = sys.argv[1:]
try:
    with open(report_path, encoding="utf-8-sig") as report_file:
        report = json.load(report_file)
    findings = [
        finding for finding in report["results"]
        if not npm_integrity_match(finding, Path(source) / finding["path"].removeprefix("/input/"))
    ]
except (KeyError, OSError, ValueError, IndexError):
    raise SystemExit(f"SemSec did not produce a usable report (scanner exit {scan_status}).")

errors = report["errors"]
suppressed = len(report["results"]) - len(findings)
print(f"Semgrep {report['version']}: {len(findings)} findings, {len(errors)} scanner diagnostics, {suppressed} npm integrity matches ignored.")
for result in findings:
    path = json.dumps(result["path"].removeprefix("/input/"))
    print(f"{result['check_id']} at {path}:{result['start']['line']}")
for error in errors:
    kind = error.get("type", "unknown")
    if isinstance(kind, list):
        kind = kind[0]
    print(f"Scanner diagnostic: {kind}, code {error.get('code', '?')}")
if findings or errors or (scan_status != "0" and not (scan_status == "1" and suppressed)):
    raise SystemExit(1)
