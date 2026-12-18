"""Compare private ledgers without modifying translations or approving version drift."""
import argparse
from collections import defaultdict
import json
from pathlib import Path

from extract import read


def index(rows, fields):
    groups = defaultdict(list)
    for row in rows:
        groups[tuple(row.get(k) for k in fields)].append(row)
    return groups


def compare(old, new):
    result = []
    for name in sorted(old.get("files", {}).keys() | new.get("files", {}).keys()):
        if name.endswith(".dll") and old.get("files", {}).get(name) != new.get("files", {}).get(name):
            result.append({"state": "hook-drift", "file": name})
    left, right = old["rows"], new["rows"]
    for fields, default in [(("context", "key"), "unchanged"),
                            (("context", "entity", "source_sha256"), "moved"),
                            (("context", "entity"), "changed")]:
        a, b = index(left, fields), index(right, fields)
        left, right = [], []
        for key in sorted(a.keys() | b.keys(), key=str):
            prev, curr = a[key], b[key]
            if len(prev) > 1 or len(curr) > 1:
                result.append({"state": "collision", "before": [r["key"] for r in prev],
                               "after": [r["key"] for r in curr]})
            elif not prev or not curr or None in key:
                left.extend(prev)
                right.extend(curr)
            else:
                p, c = prev[0], curr[0]
                state = default
                if p["source_sha256"] != c["source_sha256"]:
                    state = "changed"
                elif p.get("file") != c.get("file") or p["key"] != c["key"]:
                    state = "moved"
                if p.get("conflict") != c.get("conflict"):
                    state = "collision"
                result.append({"state": state, "before": p["key"], "after": c["key"],
                               "status": "keep" if state in ("unchanged", "moved") else "stale"})
    result.extend({"state": "removed", "before": row["key"]} for row in left)
    result.extend({"state": "added", "after": row["key"]} for row in right)
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("old", type=Path)
    parser.add_argument("new", type=Path)
    args = parser.parse_args()
    print(json.dumps(compare(read(args.old), read(args.new)), indent=2, ensure_ascii=False))
