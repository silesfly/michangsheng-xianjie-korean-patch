"""Build the private, reproducible A1 inventory. Never writes into the source tree."""
import argparse
from collections import Counter, defaultdict
from hashlib import sha256
import json
import os
from pathlib import Path
import re

import dnfile

ROOT = Path(__file__).resolve().parents[1]
LOC = ROOT / "localization"
DEFAULT_DATA = Path(os.getenv("XJ_DATA", ROOT.parent / "무협위키/.local/graph/michangsheng-xianjie-data"))
LOCK = ROOT / "manifests/supported-versions.json"
LEDGER = ROOT / ".local/ledger.json"
HAN = re.compile(r"[\u4e00-\u9fff]")
STORIES = (
    "SpiritMainline/mainline.json", "SpiritMainline/continuation.draft.json",
    "SpiritMainline/ui.json", "ImmortalMainlineNew/mainline.draft.json",
    "ImmortalMainline/mainline.json", "混沌道祖原版剧情差分/manifest.json",
)
EMBEDDED = ("UpperDao", "NativeAlchemyRecipes", "NativeSkillGrowth", "NativeTechniqueGrowth")
EXPECTED = {
    "base": [53949, 4565, 2446, 56068],
    "active": [23153, 424398], "active_missing": [19629, 402145],
    "display": [22838, 423039], "display_missing": [19601, 401884],
    "config": [9713, 219105], "story": [1818, 37604],
    "embedded": [6039, 122723], "dll": [2031, 22452],
    "conflicts": [14, 85], "review": [19824, 402375],
    "story_counts": [19, 79, 103, 14, 76, 8, 23, 14, 2, 7, 23],
}


def data_parser():
    parser = argparse.ArgumentParser()
    parser.add_argument("--data", type=Path, default=DEFAULT_DATA)
    return parser


def protect_input(source, output):
    if output.resolve().is_relative_to(source.resolve()):
        raise ValueError("Input tree is read-only")


def read(file):
    return json.loads(file.read_text(encoding="utf-8-sig"))


def dump(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")


def digest(value):
    return sha256(value.encode("utf-8")).hexdigest()


def sizes(values):
    return [len(values), sum(len(HAN.findall(s)) for s in values)]


def unescape(value):
    return re.sub(r"\\([=nrt\\])", lambda m: {"n": "\n", "t": "\t", "r": "\r"}.get(m[1], m[1]), value)


def parse_base(root):
    maps = defaultdict(set), defaultdict(set)
    for i, directory in enumerate(("plugins/Translations", "Translation/en/Text")):
        for path in sorted((root / directory).glob("*.txt")):
            if path.stem.lower() in ("resizer", "_postprocessors", "_preprocessors", "_substitutions"):
                continue
            for line in path.read_text(encoding="utf-8-sig").splitlines():
                if line.lstrip().startswith(("//", "r:", "sr:")):
                    continue
                if i:
                    sep = re.match(r"((?:[^\\=]|\\.)*)=(.*)", line)
                    if not sep:
                        continue
                    source, ko = map(unescape, sep.groups())
                else:
                    source, _, ko = line.partition("¤")
                if ko and HAN.search(source):
                    maps[i][source].add(ko)
    a, b = maps
    counts = [len(a), len(b), len(a.keys() & b.keys()), len(a.keys() | b.keys())]
    for source, options in b.items():
        a[source].update(options)
    return a, counts


def assembly(path):
    """Read the ECMA-335 #US heap, not ILSpy's escaped C# or #Strings."""
    pe = dnfile.dnPE(str(path), clr_lazy_load=True)
    try:
        mvid = str(pe.net.mdtables.Module.rows[0].Mvid)
        heap = pe.net.metadata.streams[b"#US"]
        raw = heap.get_data_at_offset(0, heap.sizeof())
        offset, strings = 1, []
        while offset < len(raw):
            start = offset
            size = raw[offset]
            offset += 1
            if size & 128:
                if size >= 224:
                    raise ValueError(f"Invalid #US size in {path.name}")
                extra = 1 if size < 192 else 3
                size = ((size & (63 if extra == 1 else 31)) << (extra * 8)) | int.from_bytes(
                    raw[offset:offset + extra], "big")
                offset += extra
            if not size:
                continue
            if offset + size > len(raw) or size % 2 != 1:
                raise ValueError(f"Truncated #US in {path.name}")
            text = raw[offset:offset + size - 1].decode("utf-16-le")
            if HAN.search(text):
                strings.append((start, text))
            offset += size
        return mvid, strings
    finally:
        pe.close()


def story_counts(docs):
    def steps(data):
        return data.get("steps") or [s for c in data["chapters"] for s in c["steps"]]
    main = [docs[STORIES[n]] for n in (0, 1, 3)]
    rows = [s for doc in main for s in steps(doc)]
    side = docs[STORIES[4]]
    patches = [p for p in docs[STORIES[5]]["Patches"] if p["Enabled"]]
    return [
        sum(len(x["chapters"]) for x in main), len(rows),
        sum(len(x["choices"]) for x in rows), sum(isinstance(x.get("battle"), dict) for x in rows),
        len(docs[STORIES[2]]), len(side["chapters"]), len(steps(side)),
        sum(len(x.get("investigations", [])) for x in steps(side)),
        sum(len(x["endings"]) for x in steps(side)), len(patches),
        sum("Text" in op for p in patches for op in p["Operations"]),
    ]


def identity(row, index):
    if isinstance(row, dict):
        if isinstance(row.get("technique"), dict) and "id" in row["technique"]:
            return "technique=" + str(row["technique"]["id"])
        for k in ("id", "Id", "ItemID", "CommandItemId", "Stage", "realm", "phase", "node", "minimumStage"):
            if k in row and isinstance(row[k], (str, int)):
                return f"{k}={row[k]}"
        return f"{row.get('kind', 'row')}:{index}"
    return str(index)


def strings(doc, skip, path=(), visible=True):
    if isinstance(doc, list):
        for index, row in enumerate(doc):
            yield from strings(row, skip, path + (identity(row, index),), visible)
    elif isinstance(doc, dict):
        for name, value in doc.items():
            display = visible and name.casefold() not in skip
            if name == "Description" and "Blocks" in path:
                display = False
            if name == "Name" and "Patches" in doc:
                display = False
            if "Patches" in path and not doc.get("Enabled", True):
                display = False
            yield from strings(value, skip, path + (name,), display)
    elif isinstance(doc, str) and HAN.search(doc):
        yield path, doc, visible


def context_for(domain, field):
    if domain.startswith("story."):
        if field in ("button", "label", "choice"):
            return "story.choice"
        if field == "speaker":
            return "story.speaker"
        if domain.endswith(".ui"):
            return "story.ui"
        if domain.endswith(".chaos"):
            return "story.patch"
        return "story.dialogue" if field == "text" else "story.info"
    if domain == "ImmortalLegacy" and field == "sourceName":
        return "legacy.base"
    if field.isdecimal():
        field = "description"
    return domain + "." + field


def extract(data, *, candidate=False):
    mod = data / "raw_mod"
    lock, policy = read(LOCK), read(LOC / "exclusions.json")
    release = read(mod / lock["manifest"]["file"])
    if not candidate and any(release[k] != lock[k] for k in ("coreVersion", "worldVersion", "edition")):
        raise ValueError("Unsupported release")
    base, base_counts = parse_base(data / "raw_koreapatch")
    restored, retained = policy.get("restored", {}), policy.get("retained", {})
    skip = {k.casefold() for k in policy["metadata"] + policy["forbidden"]}
    docs = {key: read(mod / "StoryPacks" / key) for key in STORIES}
    if not docs[STORIES[-1]]["Enabled"]:
        raise ValueError("Chaos StoryPack disabled")
    groups = {
        "config": sorted((mod / "config").glob("XianTi.*.json")),
        "story": [mod / "StoryPacks" / s for s in STORIES],
        "embedded": [mod / "embedded_resources" / (s + ".json") for s in EMBEDDED],
        "dll": [mod / lock[k]["file"] for k in ("core", "world")],
    }
    if len(groups["config"]) != 14 and not candidate:
        raise ValueError("Changed config set")
    files, rows, active, displayed = {}, {}, set(), set()
    non_display = policy["nonDisplay"]
    dynamic = policy["dynamicCallsites"]
    if (set(non_display) & (set(restored) | set(retained) | set(dynamic) |
                            set(policy["verifiedCallsites"]) | set(policy["uiCallsites"]))):
        raise ValueError("Non-display DLL site approved")
    seen_restored, seen_retained = {}, {}
    seen_excluded, seen_dynamic = set(), set()
    stats = {"base": base_counts, "story_counts": story_counts(docs)}
    pins = {lock[k]["file"]: lock[k] for k in ("manifest", "core", "world")}

    def register(file):
        rel = file.relative_to(mod).as_posix()
        info = {"sha256": sha256(file.read_bytes()).hexdigest(), "size": file.stat().st_size}
        files[rel] = info
        if not candidate:
            expected = pins[rel]["sha256"] if rel in pins else release["files"].get(rel)
            if rel.startswith("embedded_resources/"):
                expected = lock["embedded"][file.name]
            if expected != info["sha256"]:
                raise ValueError("Fingerprint mismatch: " + rel)
        return rel

    register(mod / "release-manifest.json")
    for group, fileset in groups.items():
        new = set()
        for file in fileset:
            rel = register(file)
            domain = file.stem.removeprefix("XianTi.")
            if group == "dll":
                mvid, heap = assembly(file)
                files[rel]["mvid"] = mvid
                if not candidate and mvid != pins[rel]["mvid"]:
                    raise ValueError("MVID mismatch: " + rel)
                iterator = (((f"us_{n:x}",), zh, True) for n, zh in heap)
            else:
                if group == "story":
                    story = rel.split("/", 1)[1]
                    domain = "story." + ("chaos" if story == STORIES[-1] else story[:-5].replace("/", "."))
                    doc = docs[story]
                else:
                    doc = read(file)
                iterator = strings(doc, skip)
                if group == "story" and story == STORIES[4]:
                    endings = next(s["endings"] for ch in doc["chapters"] for s in ch["steps"]
                                   if s["id"] == "dawn_choice")
                    if sorted(endings) != sorted(policy["displayButtons"]):
                        raise ValueError("Ending logic changed")
                    iterator = [*iterator, *((("dawn_choice", str(i), "button"), k, True)
                                              for i, k in enumerate(endings))]
            for path, zh, visible in iterator:
                if path[-1] != "button" or group != "story":
                    active.add(zh)
                if not visible:
                    continue
                if zh not in base and zh not in displayed:
                    new.add(zh)
                displayed.add(zh)
                if zh in base and len(base[zh]) == 1 and group != "dll":
                    continue
                h = digest(zh)
                field = path[-1]
                if group == "dll":
                    if h in restored:
                        context = restored[h]["context"]
                    elif zh in base and len(base[zh]) == 1:
                        context = "dll.dynamic"
                    elif re.search(policy["diagnosticPattern"], zh) or any(k in zh for k in policy["save"]):
                        context = "dll.diagnostic"
                    else:
                        context = "dll.literal"
                else:
                    context = context_for(domain, field)
                entity = ".".join((domain, *path))
                key = entity + ("." + h[:12] if any(":" in p for p in path) or group == "dll" else "")
                row = rows.setdefault(zh, dict(key=key, entity=entity, context=context, source_sha256=h,
                    zh=zh, group=group, domain=domain, field=field, file=rel,
                    conflict=len(base.get(zh, ())) > 1, aliases=[]))
                if row["key"] != key:
                    row["aliases"].append([key, context])
                # Comparison needs actual heap keys and contexts, not approval metadata
                # (offsets, callsites and exclusion reasons) pinned to the shipped DLLs.
                if group == "dll" and not candidate:
                    if h in restored:
                        if row["group"] != "dll" or context != restored[h]["context"]:
                            raise ValueError("Restored DLL context drift: " + rel + " " + h)
                        row.update(context=context, origin="restored", batch=9,
                                   category=restored[h]["category"], callsite=restored[h]["callsite"])
                        seen_restored[h] = row
                    elif h in non_display:
                        entry = non_display[h]
                        if row["key"] != entry["key"] or context != entry["context"] or not entry["reason"]:
                            raise ValueError("Non-display DLL drift: " + h)
                        row.update(origin="nonDisplay", category=entry["reason"])
                        seen_excluded.add(h)
                    elif context == "dll.dynamic":
                        row.update(origin="dynamic", batch=9, category="dynamic", callsite=dynamic[h][0])
                        seen_dynamic.add(h)
                    elif h in retained:
                        if row["group"] != "dll" or context != retained[h]["context"]:
                            raise ValueError("Retained DLL context drift: " + rel + " " + h)
                        row.update(context=context, origin="retained", category=retained[h]["reason"])
                        seen_retained[h] = row
                    elif context == "dll.diagnostic":
                        raise ValueError("Unclassified DLL diagnostic: " + rel + " " + h)
        stats[group] = sizes(new)
    stats.update(active=sizes(active), active_missing=sizes(active - base.keys()),
                 display=sizes(displayed), display_missing=sizes(displayed - base.keys()),
                 conflicts=sizes([s for s, r in rows.items() if r["conflict"]]), review=sizes(rows))
    if not candidate:
        problems = {k: (v, EXPECTED[k]) for k, v in stats.items() if v != EXPECTED[k]}
        if problems:
            raise ValueError(f"A1 mismatch (actual, expected): {problems}")
        if {s for s, r in rows.items() if r["conflict"]} != set(read(LOC / "glossary.json")["exceptions"]):
            raise ValueError("Base dictionary conflicts changed")
        if seen_excluded != set(non_display) or seen_dynamic != set(dynamic):
            raise ValueError("DLL site inventory drift")
        if set(seen_restored) != set(restored):
            raise ValueError("Restored DLL exclusions drift")
        if set(seen_retained) != set(retained):
            raise ValueError("Retained DLL exclusions drift")
    return {"candidate": candidate, "files": files, "stats": stats, "rows": list(rows.values())}


if __name__ == "__main__":
    parser = data_parser()
    parser.add_argument("--output", type=Path)
    parser.add_argument("--candidate", action="store_true", help="diff only, never a release input")
    args = parser.parse_args()
    ledger = extract(args.data, candidate=args.candidate)
    output = args.output or (LEDGER.with_name("candidate.json") if args.candidate else LEDGER)
    protect_input(args.data, output)
    dump(output, ledger)
    print(json.dumps(ledger["stats"]))
