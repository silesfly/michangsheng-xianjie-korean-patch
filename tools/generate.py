"""Factor exact display candidates; never infer a translation from a partial match."""
from collections import defaultdict
import json
import re

from extract import LEDGER, LOC, data_parser, digest, dump, parse_base, protect_input, read, sizes

BATCHES = (
    "01_realms_ui_upperdao", "02_world_maps_sects", "03_items_alchemy_craft", "04_npcs_residents",
    "05_mainline_spirit", "06_mainline_immortal", "07_sideline_storypacks", "08_dll_ui_misc",
    "09_v020_missing_ui",
)
FAMILIES = ("ImmortalLegacy", "NativeSkillGrowth", "NativeTechniqueGrowth")
PLACEHOLDER = r"\{\{[^{}]+\}\}|\{[^{}]*\}|（[a-zA-Z_]+\）|％[ds]|%(?:\d+\$)?[dsf]|\$\w+"
TAG = r"<[/a-zA-Z][^<>]*>|#c[0-9a-fA-F]{6}|#[0-9a-fA-F]{6}|#n|\[(?:[0-9a-fA-F]{6}|-)\]"
PROTECTED = re.compile(PLACEHOLDER + "|" + TAG)
SPLIT = re.compile(PROTECTED.pattern + r"|(?P<num>[0-9]+(?:\.[0-9]+)?)")


def skeleton(value):
    numbers = []

    def replace(m):
        if m.lastgroup != "num":
            return m[0]
        numbers.append(m[0])
        return "@"

    return SPLIT.sub(replace, value), numbers


def apply_rule(pattern, numbers):
    if pattern.count("@") != len(numbers):
        raise ValueError("Numeric slot count mismatch")
    it = iter(numbers)
    return re.sub("@", lambda _: next(it), pattern)


def batch(domain):
    if domain == "HeTi":
        return 7
    if domain.startswith("story."):
        if domain.startswith("story.Spirit"):
            return 4
        return 5 if "ImmortalMainlineNew" in domain else 6
    if domain in ("ImmortalWorld", "ImmortalLocalMaps"):
        return 1
    if domain in ("ImmortalNpcs", "ImmortalResidents", "ImmortalResidences"):
        return 3
    if domain in ("ImmortalLegacy", "ImmortalCrafting", "ImmortalItems", "ImmortalProduction"):
        return 2
    return 0


def batch_index(row):
    override = row.get("batch")
    if override is not None:
        index = int(override) - 1
        if not 0 <= index < len(BATCHES):
            raise ValueError("Unknown workbatch override: " + str(override))
        return index
    return batch(row["domain"])


def workitem(row):
    notes = []
    if row["conflict"]:
        notes.append("기존 번역 충돌: glossary.exceptions 문맥 확인")
    if row.get("origin") == "restored":
        notes.append(f"v0.2.0 오제외 복원: {row.get('category', '')}")
        notes.append("표시 호출점 근거: " + str(row.get("callsite", "")))
        notes.append(f"출처: {row.get('file', '')} ({row['key'].split('.')[1]})")
    elif row.get("origin") == "dynamic":
        notes.append("v0.2.0 DLL 동적 표시 조각 추가 추출 (기존 기반 사전 단독 커버)")
        notes.append(f"출처: {row.get('file', '')} ({row['key'].split('.')[1]})")
        notes.append("표시 호출점 근거: " + row["callsite"])
    elif row["group"] == "dll":
        notes.append("진단·로그: 배포 금지" if row["context"] == "dll.diagnostic" else "표시 호출점 검증 전 배포 금지")
    if row["field"] == "button":
        notes.append("결말 버튼 표시 전용, 원문 키 불변")
    if row["aliases"]:
        notes.append(f"동일 원문 추가 위치 {len(row['aliases'])}곳: ledger.aliases 확인")
    return {k: row[k] for k in ("key", "source_sha256", "context", "zh")} | {
        "ko": "", "tokens": PROTECTED.findall(row["zh"]), "notes": notes,
    }


def families(row):
    for key in [row["key"], *(k for k, _ in row["aliases"])]:
        domain = key.split(".", 1)[0]
        if domain in FAMILIES:
            yield domain


def fingerprint(value):
    return digest(json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")))


def factor(ledger, data, loc=LOC):
    if ledger["candidate"]:
        raise ValueError("Candidate ledger must not be packaged")
    glossary = read(loc / "glossary.json")
    rules = read(loc / "templates/rules.json")
    approval = {name: rules.pop(name, None) for name in
                ("reviewedRulesSha256", "reviewedSourcesSha256", "reviewedDraftSha256")}
    if rules.get("version") != 2 or any(not re.fullmatch("[0-9a-f]{64}", k) for k in rules["numeric"]):
        raise ValueError("Use SHA-256 keys only; raw skeletons belong in the private inventory")
    for key, expected in (("legacyName", ["{base}", "{prefix}"]),
                          ("legacyDescription", ["{description}", "{name}", "{stage}"])):
        if sorted(PROTECTED.findall(rules[key])) != expected:
            raise ValueError("Composition slot drift: " + key)
    src = data / "raw_mod/config/XianTi.ImmortalLegacy.json"
    legacy = read(src)
    base, counts = parse_base(data / "raw_koreapatch")
    if counts != ledger["stats"]["base"]:
        raise ValueError("Base dictionary changed")
    stages = {v["stage"]: v for v in glossary["stages"]}
    compositions = {}
    for item in legacy["items"]:
        name, zh, desc = item["name"], item["sourceName"], item["description"]
        prefix, sep, suffix = name.partition("·")
        stage = stages[item["minimumStage"]]
        full = legacy["tables"]["item"][str(item["id"])]["desc2"]
        if not sep or suffix != zh or zh not in base or full != f"仙界重炼的{name}。{desc}\n需要境界：{stage['zh']}。":
            raise ValueError(f"Legacy composition drift at {item['id']}")
        # A literal override is authored by this project. Never copy a third-party base value.
        base_slot = glossary["sourceId"].get(str(item["sourceId"]), "{base}")
        n = rules["legacyName"].format(prefix=glossary["prefixes"][prefix], base=base_slot)
        d = rules["legacyDescription"].replace("{stage}", stage["ko"])
        for source, pattern, kind in [(name, n, "name"), (full, d, "desc2")]:
            if compositions.setdefault(source, (pattern, kind)) != (pattern, kind):
                raise ValueError("Ambiguous legacy composition")
    if len(legacy["items"]) != 2186 or len(compositions) != 4142:
        raise ValueError("Legacy count changed")

    groups = {f: defaultdict(dict) for f in FAMILIES}
    pending = {}
    for row in ledger["rows"]:
        zh = row["zh"]
        if zh in compositions or row["conflict"]:
            continue
        signature, numbers = skeleton(zh)
        for family in set(families(row)):
            groups[family][signature][zh] = numbers

    generated = {zh: (ko, kind, "composition") for zh, (ko, kind) in compositions.items()}
    candidates, counts, used = [], [], set()
    for family, group in groups.items():
        repeated = {k: v for k, v in group.items() if len(v) >= 2}
        counts.append(len(repeated))
        for signature, variants in sorted(repeated.items()):
            # Public rules contain only full hashes and our Korean patterns.
            signature_hash = digest(signature)
            key = family + ":" + signature_hash[:16]
            pattern = rules["numeric"].get(signature_hash)
            if pattern:
                used.add(signature_hash)
            candidates.append(dict(key=key, zh=signature, ko=pattern or "", count=len(variants)))
            for zh, numbers in variants.items():
                ko = apply_rule(pattern, numbers) if pattern else ""
                if zh in generated and generated[zh][0] != ko:
                    raise ValueError("Ambiguous template")
                generated.setdefault(zh, (ko, key, "numeric"))
    if set(rules["numeric"]) - used:
        raise ValueError(f"Unmatched rule: {sorted(set(rules['numeric']) - used)}")
    if counts != [501, 413, 232] or sizes(generated) != [12412, 278391]:
        raise ValueError(f"A1-5 drift: {counts}, {sizes(generated)}")

    batches, preview = [[] for _ in BATCHES], []
    for row in ledger["rows"]:
        zh = row["zh"]
        if zh not in generated:
            if row.get("origin") == "nonDisplay":
                pending[zh] = row["key"]
                continue
            batches[batch_index(row)].append(workitem(row))
            pending[zh] = row["key"]
            continue
        ko, rule, kind = generated[zh]
        preview.append(dict(source_sha256=row["source_sha256"], context=row["context"], ko=ko,
                            rule=rule, kind=kind, status="draft" if ko else "pending-rule"))
    if sizes(pending) != [7412, 123984] or len(preview) != len(generated):
        raise ValueError("Incomplete partition")
    # Approval is bound to the entire checked draft, including source hashes, contexts
    # and composition output. Never carry it across a changed rule, term or inventory.
    if (fingerprint(rules) == approval["reviewedRulesSha256"] and
            fingerprint(ledger) == approval["reviewedSourcesSha256"] and
            fingerprint(preview) == approval["reviewedDraftSha256"] and all(r["ko"] for r in preview)):
        for row in preview:
            row["status"] = "reviewed"
    return batches, candidates, preview


def save_new(path, rows):
    # Regeneration is idempotent but never destroys translator edits or silently carries stale text.
    if path.exists():
        old = read(path)
        if old == rows:
            return
        raise FileExistsError(f"{path} differs; use --out with a fresh directory and compare first")
    dump(path, rows)


def generate(ledger, data, out=LOC):
    batches, candidates, preview = factor(ledger, data)
    for name, batch_rows in zip(BATCHES, batches):
        save_new(out / "workbatches" / (name + ".json"), batch_rows)
        print(name, sizes([r["zh"] for r in batch_rows]), sum(len(r["zh"]) for r in batch_rows))
    save_new(out / "templates/skeletons.local.json", candidates)
    save_new(out / "templates/preview.local.json", preview)
    print("template candidates", len(preview), "non-empty patterns", sum(bool(x["ko"]) for x in preview))


if __name__ == "__main__":
    from pathlib import Path
    parser = data_parser()
    parser.add_argument("--out", type=Path, default=LOC)
    args = parser.parse_args()
    protect_input(args.data, args.out)
    generate(read(LEDGER), args.data, args.out)
