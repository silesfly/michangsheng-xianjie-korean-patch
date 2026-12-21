"""Apply KOPATCH rerun-next PASS results to labels, workbatches and glossary.

Reassembles segments from the saved kopatch_input mappings (including glyph
reinsertion), verifies PASS/check_pair, preserves outer whitespace from the
raw source, updates ``KopatchLabels.cs`` for the untranslated row, replaces
repolish ``ko`` values in workbatches and records the new glossary terms.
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
from kopatch_input import convert_entry  # noqa: E402
from validate import check_pair  # noqa: E402

GLOSSARY_ADDITIONS = {
    "交付宗务": "보고",
    "主线酬谢": "주선 보상",
    "诸宗共守": "제종 공수",
    "升任": "승진",
    "提升为": "승진",
}


def read_queue(path):
    return [json.loads(line) for line in Path(path).read_text(encoding="utf-8").splitlines()
            if line.strip()]


def keep_outer_space(raw, rebuilt):
    lead = raw[:len(raw) - len(raw.lstrip())]
    trail = raw[len(raw.rstrip()):]
    if lead and not rebuilt.startswith(lead):
        rebuilt = lead + rebuilt.lstrip()
    if trail and not rebuilt.endswith(trail):
        rebuilt = rebuilt.rstrip() + trail
    return rebuilt


def build_entries(qdir, wb_rows):
    entries = []
    for item in read_queue(qdir / "rerun-next.jsonl"):
        raw_id = item["raw_id"]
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
            wb_rows[row["key"]] = row
            row_locations[row["key"]] = (name, row)

    entries = build_entries(qdir, wb_rows)
    mappings = {}
    for entry in entries:
        rows, mapping = convert_entry(entry)
        expected_ids = [r["id"] for r in rows]
        mappings[entry["id"]] = (entry, mapping, expected_ids)

    with result_path.open(newline="", encoding="utf-8") as stream:
        results = list(csv.DictReader(stream, delimiter="\t", quotechar='"'))
    segrows = {}
    seen = set()
    for result in results:
        if result["qa_status"] != "PASS":
            raise ValueError(f"rerun-next row not PASS: {result['row_id']}")
        rid, idx = result["raw_id"], int(result["segment_index"])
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

    labels_path = root / "src/XianJie.Korean/KopatchLabels.cs"
    blocks = parse_labels(labels_path)
    applied = []
    untranslated_added = 0
    repolish_updated = 0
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
        rebuilt = keep_outer_space(raw, rebuilt)
        applied_record = {"raw_id": rid, "group": entry["_group"], "key": entry["key"],
                          "source": raw, "translation": rebuilt}
        if entry["_group"] == "untranslated":
            check_pair(raw, rebuilt)
            h = sha(raw)
            if h in blocks["Korean"] and blocks["Korean"][h] != rebuilt:
                raise ValueError(f"conflicting existing translation for {rid}")
            blocks["Korean"][h] = rebuilt
            untranslated_added += len(expected_ids)
        else:
            name, row = row_locations.get(entry["key"], (None, None))
            if row is None:
                raise ValueError(f"repolish key not in workbatches: {entry['key']}")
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

    glossary_path = root / "localization/glossary.json"
    glossary = json.loads(glossary_path.read_text(encoding="utf-8"))
    terms = glossary.setdefault("terms", {})
    for key, target in GLOSSARY_ADDITIONS.items():
        if key in terms and terms[key] != target:
            raise ValueError(f"conflicting glossary term {key}: {terms[key]} != {target}")
        terms[key] = target
    glossary_path.write_text(json.dumps(glossary, ensure_ascii=False, indent=2) + "\n",
                            encoding="utf-8")

    (qdir / "rerun-next-applied.jsonl").write_text(
        "\n".join(json.dumps(r, ensure_ascii=False) for r in applied) + "\n", encoding="utf-8")
    print(json.dumps({"untranslated_added": untranslated_added,
                      "korean_hashes": len(blocks["Korean"]),
                      "repolish_updated": repolish_updated,
                      "total_applied": len(applied),
                      "glossary_added": len(GLOSSARY_ADDITIONS)}, ensure_ascii=False))


if __name__ == "__main__":
    main()
