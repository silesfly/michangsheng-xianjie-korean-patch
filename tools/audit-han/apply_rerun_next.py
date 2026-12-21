"""Apply KOPATCH rerun-next PASS results to labels, workbatches and glossary.

Reassembles segments from the saved kopatch_input mappings (including glyph
reinsertion), verifies PASS/check_pair, preserves outer whitespace from the
raw source, updates ``KopatchLabels.cs`` for the untranslated row, replaces
cleans duplicate sentence punctuation introduced at glyph seams, updates
``KopatchLabels.cs`` for the untranslated row, replaces repolish ``ko`` values
in workbatches and records the new glossary terms.  Duplicate ids and glossary
term conflicts fail before any file is written.
"""
import csv
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
from apply_kopatch import reconstruct_from_mapping  # noqa: E402
from apply_rerun4 import parse_labels, write_labels, sha  # noqa: E402
from assemble import SYNTHETIC_REGRESSION  # noqa: E402
from kopatch_input import convert_entry  # noqa: E402
from validate import check_pair  # noqa: E402

GLOSSARY_ADDITIONS = {
    "交付宗务": "보고",
    "主线酬谢": "주선 보상",
    "诸宗共守": "제종 공수",
    "升任": "승진",
    "提升为": "상승",
}

# Explicit synthetic-input quarantine: sitegen-invented craft item bound to
# RealmArtInfo.Name is not a display obligation and must never reach labels.
SYNTHETIC_QUARANTINE = {
    sha(source + "|" + route)[:16]: source
    for route, source in SYNTHETIC_REGRESSION
}


def read_queue(path):
    return [json.loads(line) for line in Path(path).read_text(encoding="utf-8").splitlines()
            if line.strip()]


def quarantine_synthetic(item):
    """Mark synthetic-input rows in place and fail closed on mismatches."""
    raw_id = item.get("raw_id")
    if raw_id in SYNTHETIC_QUARANTINE:
        if item.get("source") != SYNTHETIC_QUARANTINE[raw_id]:
            raise ValueError(f"synthetic quarantine source mismatch: {raw_id}")
        item["quarantined"] = True
        item["quarantine_reason"] = "synthetic-input"
        return True
    if item.get("quarantined"):
        raise ValueError(f"unknown quarantined queue row: {raw_id}")
    return False


def mark_queue_quarantine(path):
    path = Path(path)
    items = read_queue(path)
    changed = False
    for item in items:
        if quarantine_synthetic(item):
            changed = True
    if changed:
        path.write_text("\n".join(json.dumps(item, ensure_ascii=False) for item in items) + "\n",
                        encoding="utf-8")


def keep_outer_space(raw, rebuilt):
    lead = raw[:len(raw) - len(raw.lstrip())]
    trail = raw[len(raw.rstrip()):]
    if lead and not rebuilt.startswith(lead):
        rebuilt = lead + rebuilt.lstrip()
    if trail and not rebuilt.endswith(trail):
        rebuilt = rebuilt.rstrip() + trail
    return rebuilt


def clean_punctuation(text):
    return text.replace('.；', '. ').replace('。；', '。 ')


def build_entries(qdir, wb_rows):
    entries = []
    seen_ids = set()
    for item in read_queue(qdir / "rerun-next.jsonl"):
        raw_id = item["raw_id"]
        if not raw_id:
            raise ValueError("empty queue raw_id")
        if raw_id in seen_ids:
            raise ValueError(f"duplicate queue raw_id: {raw_id}")
        seen_ids.add(raw_id)
        quarantined = quarantine_synthetic(item)
        if item.get("group") == "repolish_local_contract":
            row = wb_rows[item["key"]]
            entry = {
                "id": raw_id, "key": item["key"], "source": row["zh"],
                "current_ko": row["ko"], "issue": item.get("reason", ""),
                "context": row.get("context", "dll.literal"),
                "route": row.get("route", "panel"),
                "consumer": row.get("consumer", "display string"),
                "family": row.get("family", ""),
                "_group": "repolish_local_contract",
                "_quarantined": quarantined,
            }
        else:
            entry = dict(item)
            entry["id"] = raw_id
            entry["source"] = item["source"]
            entry["current_ko"] = item.get("current_ko", "")
            parts = [x for x in (item.get("issue"), item.get("reason")) if x]
            entry["issue"] = " | ".join(dict.fromkeys(parts))
            entry["consumer"] = item.get("consumer", "display string")
            entry["family"] = item.get("family", "")
            entry["_group"] = item.get("group", "")
            entry["_quarantined"] = quarantined
        entries.append(entry)
    return entries


def main():
    if len(sys.argv) not in (3, 4):
        raise SystemExit("usage: apply_rerun_next.py <queue_dir> <worktree_root> [result.tsv]")
    qdir = Path(sys.argv[1])
    root = Path(sys.argv[2])
    result_path = Path(sys.argv[3]) if len(sys.argv) == 4 else qdir / "rerun-next-result.tsv"

    files = sorted((root / "localization/workbatches").glob("*.json"))
    batches = {f.name: json.loads(f.read_text(encoding="utf-8")) for f in files}
    wb_rows = {}
    row_locations = {}
    for name, rows in batches.items():
        for row in rows:
            key = row["key"]
            if key in wb_rows:
                other = row_locations[key][0]
                raise ValueError(f"duplicate workbatch key: {key} ({other}, {name})")
            wb_rows[key] = row
            row_locations[key] = (name, row)

    entries = build_entries(qdir, wb_rows)
    mappings = {}
    quarantined = []
    seen_expected = set()
    for entry in entries:
        if entry.get("_quarantined"):
            quarantined.append({"raw_id": entry["id"], "group": entry["_group"],
                                "key": entry["key"], "source": entry["source"],
                                "reason": "synthetic-input"})
            continue
        if entry["id"] in mappings:
            raise ValueError(f"duplicate entry id: {entry['id']}")
        rows, mapping = convert_entry(entry)
        expected_ids = [r["id"] for r in rows]
        for expected_id in expected_ids:
            if expected_id in seen_expected:
                raise ValueError(f"duplicate segment id: {expected_id}")
            seen_expected.add(expected_id)
        mappings[entry["id"]] = (entry, mapping, expected_ids)

    quarantined_ids = {item["raw_id"] for item in quarantined}
    with result_path.open(newline="", encoding="utf-8") as stream:
        results = list(csv.DictReader(stream, delimiter="\t", quotechar='"'))
    segrows = {}
    seen = set()
    seen_rows = set()
    ignored_quarantined_rows = 0
    for result in results:
        if result["row_id"] in seen_rows:
            raise ValueError(f"duplicate result row_id: {result['row_id']}")
        seen_rows.add(result["row_id"])
        rid, idx = result["raw_id"], int(result["segment_index"])
        if rid in quarantined_ids:
            ignored_quarantined_rows += 1
            continue
        if result["qa_status"] != "PASS":
            raise ValueError(f"rerun-next row not PASS: {result['row_id']}")
        key = (rid, idx)
        if key in seen:
            raise ValueError(f"duplicate result row: {rid}#{idx}")
        if rid not in mappings:
            raise ValueError(f"unknown raw id: {rid}")
        _, mapping, _ = mappings[rid]
        if idx >= len(mapping["segments"]):
            raise ValueError(f"segment out of range: {rid}#{idx}")
        if result["source"] != mapping["segments"][idx]["template_source"]:
            raise ValueError(f"segment source mismatch: {rid}#{idx}")
        if not result["translation"]:
            raise ValueError(f"empty translation: {rid}#{idx}")
        segrows[(rid, str(idx))] = {"qa_status": result["qa_status"],
                                    "kopatch_final": result["translation"]}
        seen.add(key)

    glossary_path = root / "localization/glossary.json"
    glossary = json.loads(glossary_path.read_text(encoding="utf-8"))
    terms = glossary.setdefault("terms", {})
    for key, target in GLOSSARY_ADDITIONS.items():
        if key in terms and terms[key] != target:
            raise ValueError(f"conflicting glossary term {key}: {terms[key]} != {target}")

    labels_path = root / "src/XianJie.Korean/KopatchLabels.cs"
    blocks = parse_labels(labels_path)
    for source in SYNTHETIC_QUARANTINE.values():
        h = sha(source)
        if h in blocks["Korean"]:
            raise ValueError(f"synthetic input already in KopatchLabels: {source} ({h})")
    applied = []
    untranslated_added = 0
    repolish_updated = 0
    written_hashes = set()
    written_keys = set()
    for rid, (entry, mapping, expected_ids) in mappings.items():
        for idx in range(len(mapping["segments"])):
            if (rid, str(idx)) not in segrows:
                raise ValueError(f"missing PASS result for {rid}#{idx}")
        src_rebuilt, rebuilt = reconstruct_from_mapping(mapping, segrows)
        raw = mapping["raw_source"]
        if src_rebuilt != raw:
            raise ValueError(f"mapping source reassembly mismatch: {rid}")
        for glyph in mapping["glyphs"]:
            if glyph["glyph"] not in rebuilt:
                raise ValueError(f"glyph missing after reassembly: {rid} {glyph['glyph']}")
        rebuilt = clean_punctuation(keep_outer_space(raw, rebuilt))
        applied_record = {"raw_id": rid, "group": entry["_group"], "key": entry["key"],
                          "source": raw, "translation": rebuilt}
        if entry["_group"] == "untranslated":
            check_pair(raw, rebuilt)
            h = sha(raw)
            if h in written_hashes:
                raise ValueError(f"duplicate label hash in run: {rid}")
            written_hashes.add(h)
            if h in blocks["Korean"] and blocks["Korean"][h] != rebuilt:
                raise ValueError(f"conflicting existing translation for {rid}")
            blocks["Korean"][h] = rebuilt
            untranslated_added += len(expected_ids)
        else:
            name, row = row_locations.get(entry["key"], (None, None))
            if row is None:
                raise ValueError(f"repolish key not in workbatches: {entry['key']}")
            if entry["key"] in written_keys:
                raise ValueError(f"duplicate repolish key in run: {entry['key']}")
            written_keys.add(entry["key"])
            if row["zh"] != raw:
                raise ValueError(f"repolish source mismatch: {entry['key']}")
            check_pair(raw, rebuilt)
            row["ko"] = rebuilt
            repolish_updated += 1
        applied.append(applied_record)

    for name in batches:
        (root / "localization/workbatches" / name).write_text(
            json.dumps(batches[name], ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    write_labels(root / "src/XianJie.Korean/KopatchLabels.cs", blocks)

    for key, target in GLOSSARY_ADDITIONS.items():
        terms[key] = target
    glossary_path.write_text(json.dumps(glossary, ensure_ascii=False, indent=2) + "\n",
                            encoding="utf-8")

    (qdir / "rerun-next-applied.jsonl").write_text(
        "\n".join(json.dumps(r, ensure_ascii=False) for r in applied) + ("\n" if applied else ""),
        encoding="utf-8")
    if quarantined:
        (qdir / "rerun-next-quarantined.jsonl").write_text(
            "\n".join(json.dumps(r, ensure_ascii=False) for r in quarantined) + "\n",
            encoding="utf-8")
    mark_queue_quarantine(qdir / "rerun-next.jsonl")
    print(json.dumps({"untranslated_added": untranslated_added,
                      "korean_hashes": len(blocks["Korean"]),
                      "repolish_updated": repolish_updated,
                      "quarantined": len(quarantined),
                      "ignored_quarantined_rows": ignored_quarantined_rows,
                      "total_applied": len(applied),
                      "glossary_added": len(GLOSSARY_ADDITIONS)}, ensure_ascii=False))


if __name__ == "__main__":
    main()
