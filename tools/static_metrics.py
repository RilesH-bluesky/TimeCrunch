#!/usr/bin/env python3
"""Static (NOT measured) project metrics: test counts, code size, public-member reach.
Real line/branch coverage must come from run-tests.sh. Usage: python3 tools/static_metrics.py"""
import re, pathlib, json
root = pathlib.Path(__file__).resolve().parent.parent
def loc(p):
    n = 0
    for l in p.read_text(encoding="utf-8").splitlines():
        s = l.strip()
        if s and not s.startswith("//") and not s.startswith("//"): n += 1
    return n
src_dirs = ["Models", "Services", "Data"]
src = {d: sorted((root/d).glob("*.cs")) for d in src_dirs}
tests = sorted((root/"TimeCrunch.Tests").rglob("*.cs"))
tests = [t for t in tests if "/obj/" not in str(t) and "/bin/" not in str(t)]
test_files = [t for t in tests if t.parent.name in ("Unit","Integration")]
per = {}
for t in test_files:
    s = t.read_text(encoding="utf-8")
    plain = len(re.findall(r"^\s*\[Test\]", s, re.M))
    cases = len(re.findall(r"^\s*\[TestCase", s, re.M))
    # methods carrying only [TestCase] still count once per case
    per[f"{t.parent.name}/{t.name}"] = {"tests": plain + cases, "loc": loc(t)}
total_tests = sum(v["tests"] for v in per.values())
by_kind = {}
for k, v in per.items():
    kind = k.split("/")[0]; by_kind[kind] = by_kind.get(kind, 0) + v["tests"]
# public members of the in-scope classes and whether any test file mentions them
test_text = "\n".join(t.read_text(encoding="utf-8") for t in test_files + [root/"TimeCrunch.Tests/Helpers/InMemoryDbContextFactory.cs"])
reach = {}
pat = re.compile(r"^\s*public\s+(?:static\s+|async\s+|override\s+|sealed\s+)*(?:\([^)]*\)|[\w<>\[\]?,\s\.])+?\s+(\w+)\s*\(", re.M)
for d in ("Models", "Services"):
    for f in src[d]:
        names = set(pat.findall(f.read_text(encoding="utf-8"))) - {"get","set","if","for","foreach","while","return","new"}
        names -= {f.stem}
        if not names: continue
        hit = sorted(n for n in names if re.search(r"\b"+re.escape(n)+r"\b", test_text))
        reach[f"{d}/{f.name}"] = {"public_methods": len(names), "named_in_tests": len(hit), "unreferenced": sorted(names-set(hit))}
out = {
  "NOTE": "Static estimate. Not code coverage. Record real coverage from run-tests.sh.",
  "source_loc": {d: sum(loc(f) for f in fs) for d, fs in src.items()},
  "source_files": {d: len(fs) for d, fs in src.items()},
  "razor_loc": sum(len([l for l in p.read_text(encoding='utf-8').splitlines() if l.strip()]) for p in (root/"Components").rglob("*.razor")),
  "test_loc": sum(v["loc"] for v in per.values()) + loc(root/"TimeCrunch.Tests/Helpers/InMemoryDbContextFactory.cs"),
  "test_cases_total": total_tests,
  "test_cases_by_kind": by_kind,
  "per_file": per,
  "public_method_reach": reach,
}
(root/"tools/static_metrics.json").write_text(json.dumps(out, indent=2))
print(json.dumps(out, indent=2))
