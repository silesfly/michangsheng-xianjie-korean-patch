"""Apply KOPATCH PASS results using the saved input mapping.

This tool never writes new Korean. It only:
- verifies reassembly from mapping pieces + stage2 segment results;
- replaces PASS repolish rows in the reviewed workbatches (local private data);
- emits the reviewed untranslated PASS dictionary as a tracked C# source file;
- writes quarantined rows to rerun-4.jsonl and local contract rejections separately.
"""
from hashlib import sha256
import glob
import json
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))
from validate import check_pair  # noqa: E402


def unescape(value):
    return re.sub(r"\\([ntr\\])", lambda m: {"n": "\n", "t": "\t", "r": "\r", "\\": "\\"}[m.group(1)], value)


def load_tsv(path):
    lines = Path(path).read_text().splitlines()
    header = lines[0].split("\t")
    rows = []
    for line in lines[1:]:
        if not line.strip():
            continue
        values = line.split("\t")
        if len(values) != len(header):
            raise ValueError(f"TSV column mismatch in {path}: {len(values)} != {len(header)}")
        rows.append(dict(zip(header, values)))
    return rows


def load_jsonl(path):
    return [json.loads(line) for line in Path(path).read_text().splitlines() if line.strip()]


def sha(value):
    return sha256(value.encode("utf-8")).hexdigest()


def cs_string(value):
    return json.dumps(value, ensure_ascii=False)


# Chapter captions came back in the short dictionary form this tool's own naming uses
# ("지선·선로장명·제1장·명부 무명", "선계·제6장·수궐구사"), so the list cell and the story window
# disagreed on the same chapter: workbatches 05/07 carry the reviewed titles (명부에서 사라진 이름,
# 잊힌 맹약, 수궐의 옛일, 영계에 첫발을 딛다, 현황에서 흔적을 찾다, 종문을 골라 도를 묻다). The
# composed caption keeps the reviewed title and the catalog's " · " separator; the chapter marker
# follows the source (第一章 → 제일장, 第1章 → 제1장). Rows are keyed by the unchanged source hash.
CHAPTER_CAPTIONS = {
    "支线·仙路长明·第一章·名册无名": "지선 · 선로장명 · 제일장 · 명부에서 사라진 이름",
    "支线·仙路长明·第二章·择门问道": "지선 · 선로장명 · 제이장 · 종문을 골라 도를 묻다",
    "支线·仙路长明·第三章·被遗忘的旧约": "지선 · 선로장명 · 제삼장 · 잊힌 맹약",
    "支线·仙路长明·第六章·守阙旧事": "지선 · 선로장명 · 제육장 · 수궐의 옛일",
    "支线·仙路长明·第八章·仙路长明": "지선 · 선로장명 · 제팔장 · 선로장명",
    "支线·第一章·名册无名": "지선 · 제일장 · 명부에서 사라진 이름",
    "支线·第六章·守阙旧事": "지선 · 제육장 · 수궐의 옛일",
    "灵界·第1章·初入灵界": "영계 · 제1장 · 영계에 첫발을 딛다",
    "灵界·第2章·择门问道": "영계 · 제2장 · 종문을 골라 도를 묻다",
    "灵界·第4章·玄荒寻踪": "영계 · 제4장 · 현황에서 흔적을 찾다",
    "仙界·第1章·名册无名": "선계 · 제1장 · 명부에서 사라진 이름",
    "仙界·第6章·守阙旧事": "선계 · 제6장 · 수궐의 옛일",
}


def apply_chapter_captions(universal, contexts):
    """Replace the short KOPATCH form of the reviewed chapter captions."""
    fixed = {sha(source): ko for source, ko in CHAPTER_CAPTIONS.items()}
    for h, ko in fixed.items():
        if h not in universal:
            raise ValueError(f"reviewed chapter caption not in PASS rows: {h}")
        universal[h] = ko
        for key in contexts:
            if key.endswith(":" + h):
                contexts[key] = ko
    return len(fixed)


def lookup_context(route, context):
    if route == "registered-display":
        return "__kopatch"
    if route == "msg":
        return "panel"
    if route in ("sect-info", "action-info", "campaign"):
        return "story.info"
    if route == "journal-body":
        return "journal.body"
    return context or route


def reverse_slots(template):
    return re.sub(r"\{\d+\}", "@", template)


def reconstruct_from_mapping(mapping, segrows):
    """Rebuild source/translation from mapping pieces and PASS segments."""
    src_parts, dst_parts = [], []
    for piece in mapping["pieces"]:
        if piece["kind"] == "glyph":
            src_parts.append(piece["glyph"])
            dst_parts.append(piece["glyph"])
            continue
        idx = piece["segment_index"]
        seg = segrows.get((mapping["raw_id"], str(idx)))
        if seg is None or seg["qa_status"] != "PASS":
            raise ValueError(f"missing PASS segment {mapping['raw_id']}#{idx}")
        template = mapping["segments"][idx]["template_source"]
        src_parts.append(template)
        dst_parts.append(unescape(seg["kopatch_final"]))
    return "".join(src_parts), "".join(dst_parts)


def qa_reasons(raw_qa):
    text = raw_qa.replace('""', '"')
    codes = re.findall(r'"rule_code"\s*:\s*"([^"]+)"', text)
    msgs = re.findall(r'"message":"(.*?)"(?=\s*\}\s*(?:,|\]))', text)
    out = []
    for code, msg in zip(codes, msgs):
        out.append(code + ": " + re.sub(r'\\+"', '"', msg))
    # dedupe adjacent repeats
    deduped = []
    for item in out:
        if item not in deduped:
            deduped.append(item)
    return deduped


def main():
    if len(sys.argv) != 3:
        raise SystemExit("usage: apply_kopatch.py <queue_dir> <worktree_root>")
    qdir = Path(sys.argv[1])
    root = Path(sys.argv[2])
    raw_entries = load_jsonl(qdir / "xianjie-v021-untranslated.jsonl")
    rep_entries = load_jsonl(qdir / "xianjie-v021-repolish.jsonl")
    raw_by = {r["id"]: r for r in raw_entries}
    mapping = load_jsonl(qdir / "xianjie-v021-kopatch-mapping.jsonl")
    map_by = {m["raw_id"]: m for m in mapping}
    s1 = load_tsv(qdir / "untranslated-result.tsv")
    s2 = load_tsv(qdir / "stage2-result.tsv")
    assembled = load_jsonl(qdir / "stage2-assembled.jsonl")
    s2_by = {(r["raw_id"], r["segment_index"]): r for r in s2}
    asm_by = {a["raw_id"]: a for a in assembled}

    # 1. Verify KOPATCH reassembly and slot reverse mapping against every mapping record.
    slot_reverse_checked = 0
    for m in mapping:
        src_parts = []
        for p in m["pieces"]:
            src_parts.append(p["glyph"] if p["kind"] == "glyph" else
                             m["segments"][p["segment_index"]]["template_source"])
        template_src = "".join(src_parts)
        raw_source = m["raw_source"]
        if m["slot_count"]:
            if reverse_slots(template_src) != raw_source:
                raise ValueError(f"slot reverse mismatch: {m['raw_id']}")
            slot_reverse_checked += m["slot_count"]
        elif template_src != raw_source:
            raise ValueError(f"source mapping mismatch: {m['raw_id']}")

    # Verify every PASS assembled translation equals mapping reassembly exactly.
    pass_verified = 0
    for a in assembled:
        if a["kopatch_qa_status"] != "PASS":
            continue
        m = map_by[a["raw_id"]]
        _, rebuilt = reconstruct_from_mapping(m, s2_by)
        if rebuilt != a["translation"]:
            raise ValueError(f"reassembly differs from stage2-assembled: {a['raw_id']}")
        for g in m["glyphs"]:
            if g["glyph"] not in rebuilt:
                raise ValueError(f"glyph missing after reassembly: {a['raw_id']} {g['glyph']}")
        pass_verified += 1

    # 2. Update repolish PASS translations in workbatches.
    files = sorted((root / "localization/workbatches").glob("*.json"))
    batches = {f.name: json.loads(f.read_text(encoding="utf-8")) for f in files}
    rows_by_key = {row["key"]: (name, row) for name, rows in batches.items() for row in rows}
    repolish_updated, repolish_rejected = 0, []
    for a in assembled:
        if a["group"] != "repolish" or a["kopatch_qa_status"] != "PASS":
            continue
        if a["key"] not in rows_by_key:
            raise ValueError(f"repolish key not in workbatches: {a['key']}")
        _, row = rows_by_key[a["key"]]
        if unescape(a["raw_source"]) != row["zh"]:
            raise ValueError(f"repolish source mismatch: {a['key']}")
        translation = unescape(a["translation"])
        try:
            check_pair(row["zh"], translation)
        except ValueError as exc:
            repolish_rejected.append({
                "raw_id": a["raw_id"], "key": a["key"], "source": row["zh"],
                "translation": translation, "reason": str(exc), "group": "repolish",
                "status": "local_contract_rejected",
            })
            continue
        row["ko"] = translation
        repolish_updated += 1
    # write changed batches with existing formatting style
    for f in files:
        rows = batches[f.name]
        f.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    # 3. Select PASS untranslated translations: stage2 overrides stage1 for same raw id.
    selected = {}
    for r in s1:
        if r["qa_status"] != "PASS":
            continue
        rid = r["queue_id"]
        if rid not in raw_by:
            raise ValueError(f"stage1 unknown raw id {rid}")
        selected[rid] = {"source": raw_by[rid]["source"], "translation": unescape(r["kopatch_final"]),
                         "route": r["route"], "context": r["context"], "from": "stage1"}
    for a in assembled:
        if a["group"] not in ("untranslated_new", "untranslated_rereview") or a["kopatch_qa_status"] != "PASS":
            continue
        rid = a["raw_id"]
        if rid not in raw_by:
            raise ValueError(f"stage2 unknown raw id {rid}")
        if raw_by[rid]["source"] != a["raw_source"]:
            raise ValueError(f"raw source drift {rid}")
        selected[rid] = {"source": a["raw_source"], "translation": unescape(a["translation"]),
                         "route": a["route"], "context": a["context"], "from": "stage2"}

    # 4. Dedup source hashes; keep context overrides for conflicting pass translations.
    by_hash = {}
    for rid, item in sorted(selected.items()):
        h = sha(item["source"])
        by_hash.setdefault(h, []).append((rid, item))
    universal = {}
    contexts = {}
    conflicts = []
    for h, items in sorted(by_hash.items()):
        translations = []
        for rid, item in items:
            if item["translation"] not in translations:
                translations.append(item["translation"])
        if len(translations) == 1:
            universal[h] = translations[0]
            continue
        # Prefer story.choice wording for universal fallback; register every route context.
        preferred = next((it for _, it in items if it["route"] == "story.choice"), items[0][1])
        universal[h] = preferred["translation"]
        conflicts.append({"hash": h, "source": items[0][1]["source"],
                          "translations": [it["translation"] for _, it in items]})
        for rid, item in items:
            key = lookup_context(item["route"], item["context"]) + ":" + h
            contexts[key] = item["translation"]

    chapter_captions = apply_chapter_captions(universal, contexts)

    # 5. Emit tracked KopatchLabels.cs (hash-only dictionary, same guard style as PanelLabels).
    out_cs = root / "src/XianJie.Korean/KopatchLabels.cs"
    lines = [
        "using System.Collections.Generic;",
        "",
        "namespace XianJie.Korean",
        "{",
        "    // KOPATCH-reviewed untranslated PASS rows, keyed by original UTF-8 SHA-256.",
        "    // Generated by tools/audit-han/apply_kopatch.py from its mapping and TSV results.",
        "    internal static class KopatchLabels",
        "    {",
        "        internal static readonly Dictionary<string,string> Korean = new Dictionary<string,string>",
        "        {",
    ]
    for h in sorted(universal):
        lines.append("            { " + cs_string(h) + ", " + cs_string(universal[h]) + " },")
    lines += [
        "        };",
        "",
        "        internal static readonly Dictionary<string,string> Contexts = new Dictionary<string,string>",
        "        {",
    ]
    for key in sorted(contexts):
        lines.append("            { " + cs_string(key) + ", " + cs_string(contexts[key]) + " },")
    lines += ["        };", "    }", "}", ""]
    out_cs.write_text("\n".join(lines), encoding="utf-8")

    # 6. Write rerun-4.jsonl (stage2 quarantined rows) with full mapping and reasons.
    rerun = []
    for a in assembled:
        if a["kopatch_qa_status"] == "PASS":
            continue
        rid = a["raw_id"]
        m = map_by.get(rid, {})
        qrows = [r for r in s2 if r["raw_id"] == rid and r["qa_status"] != "PASS"]
        reason = []
        for r in qrows:
            for item in qa_reasons(r["qa_issues"]):
                if item not in reason:
                    reason.append(item)
        if a.get("key") == "DisplayPatterns.war-attack" or "{1}을" in a.get("translation", ""):
            note = "slot grammar: {1}을 particle after 화진교"
            if note not in reason:
                reason.append(note)
        if not reason:
            reason = ["stage2 quarantined"]
        rerun.append({
            "raw_id": rid, "group": a["group"], "key": a["key"],
            "source": a.get("source", m.get("raw_source", "")),
            "raw_source": m.get("raw_source", a.get("raw_source", "")),
            "translation_draft": a.get("translation", ""),
            "segments": m.get("segments", []), "slots": m.get("slots", []),
            "glyphs": m.get("glyphs", []), "pieces": m.get("pieces", []),
            "slot_mapping": m.get("slots", []), "glyph_mapping": m.get("glyphs", []),
            "route": a.get("route"), "context": a.get("context"),
            "consumer": a.get("consumer"), "family": a.get("family"),
            "qa_status": "quarantined", "reason": reason,
            "qa_issues": [r["qa_issues"] for r in qrows],
            "stage2_entry_ids": [int(r["entry_id"]) for r in qrows],
        })
    (qdir / "rerun-4.jsonl").write_text("\n".join(json.dumps(r, ensure_ascii=False) for r in rerun) + "\n", encoding="utf-8")

    # 7. Record repolish PASS rows rejected by local workbatch validation.
    contract_path = qdir / "rerun-local-contract.jsonl"
    contract_path.write_text("\n".join(json.dumps(r, ensure_ascii=False) for r in repolish_rejected) + "\n"
                             if repolish_rejected else "", encoding="utf-8")

    summary = {
        "pass_verified": pass_verified,
        "slot_reverse_checked": slot_reverse_checked,
        "repolish_updated": repolish_updated,
        "repolish_rejected": len(repolish_rejected),
        "raw_selected": len(selected),
        "raw_hashes": len(universal),
        "context_overrides": len(contexts),
        "source_hash_conflicts": len(conflicts),
        "chapter_captions": chapter_captions,
        "rerun_rows": len(rerun),
        "rerun_ids": [r["raw_id"] for r in rerun],
    }
    print(json.dumps(summary, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
