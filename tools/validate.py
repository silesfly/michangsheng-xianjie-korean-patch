"""A7 fail-closed QA. Structural mode is for writers, never a release switch."""
from collections import Counter
import re

from extract import DEFAULT_DATA, LEDGER, LOC, LOCK, data_parser, digest, extract, read
from generate import BATCHES, PROTECTED, factor

CJK = re.compile(r"[\u3400-\u9fff\uf900-\ufaff\u3040-\u30ff\u31f0-\u31ff\uff66-\uff9f\U00020000-\U000323af]")
UNITS = {"亿": "억", "万": "만", "年": "년", "月": "월", "日": "일", "天": "일",
         "回合": "회합", "次": "회", "层": "층", "个": "개", "枚": "개", "岁": "세", "秒": "초",
         "段": "단", "份": "개", "种": "종", "千": "천", "兆": "조", "京": "경"}
UNIT_PATTERN = "|".join(sorted(UNITS.keys() | set(UNITS.values()), key=lambda x: (-len(x), x)))
NUMBER = re.compile(r"(?P<value>[+\-−*×÷±]?\d+(?:[.,]\d+)*[%％‰]?)(?P<unit>" + UNIT_PATTERN + r")?")
RANGE = re.compile(r"(?<=\d)(?:~|～|–|—|至|到|\.\.)(?=\d)")
RICH = re.compile(r"<(/?)([A-Za-z][\w-]*)(?:[ =][^<>]*)?>")
LINK_LABEL = re.compile(r"(?<=<hy t=)[^\s>]+(?= l=)")
PACKAGE_FILES = {"plugins/XianJie.Korean.dll",
                 *("plugins/XianJie.Korean/" + x for x in ("catalog.ko.json", "templates.ko.json", "compatibility.json"))}


def tokens(value):
    return [LINK_LABEL.sub("_", m[0]) for m in PROTECTED.finditer(value)]


def balanced(value):
    stack = []
    for token in tokens(value):
        m = RICH.fullmatch(token)
        if m and m[2] not in ("hy", "br", "sprite", "quad") and not token.endswith("/>"):
            if m[1]:
                if not stack or stack.pop() != m[2]:
                    return False
            else:
                stack.append(m[2])
        elif token.startswith("#c") and len(token) == 8:
            stack.append("color")
        elif token == "#n":
            if not stack or stack.pop() != "color":
                return False
        elif token.startswith("[") and token != "[-]":
            stack.append("ngui")
        elif token == "[-]":
            if not stack or stack.pop() != "ngui":
                return False
    return not stack


def numbers(value):
    return [(m["value"], UNITS.get(m["unit"], m["unit"])) for m in NUMBER.finditer(PROTECTED.sub(" ", value))]


def check_pair(zh, ko):
    if not isinstance(ko, str) or not ko.strip():
        raise ValueError("empty translation")
    if CJK.search(re.sub(r"\{[^{}]*\}", "", ko)):
        raise ValueError("CJK/Kana leakage")
    if Counter(tokens(zh)) != Counter(tokens(ko)):
        raise ValueError("token or tag drift")
    tag_order = lambda s: [k for k in tokens(s) if k.startswith(("<", "#", "["))]
    if tag_order(zh) != tag_order(ko) or not balanced(ko):
        raise ValueError("unbalanced or reordered markup")
    if numbers(zh) != numbers(ko) or len(RANGE.findall(zh)) != len(RANGE.findall(ko)):
        raise ValueError("number, sign or unit drift")


def unique(records):
    keys, lookups = set(), set()
    for row in records:
        pair = (row["context"], row["source_sha256"])
        if row.get("key") in keys or pair in lookups:
            raise ValueError("duplicate key or lookup: " + str(row.get("key")))
        if "key" in row:
            keys.add(row["key"])
        lookups.add(pair)


def check_record(row, expected, policy, structural):
    for k, v in expected.items():
        if k not in ("ko", "notes") and row.get(k) != v:
            raise ValueError(f"mutated {k}: {expected['key']}")
    if set(row) - expected.keys() - {"status", "callsite"}:
        raise ValueError("untrusted field")
    key, ko = row["key"], row["ko"]
    if digest(row["zh"]) != row["source_sha256"]:
        raise ValueError("source hash mismatch")
    if any(piece.casefold() in {x.casefold() for x in policy["forbidden"]} for piece in key.split(".")):
        raise ValueError("non-display field")
    if any(x in key for x in policy["save"]):
        raise ValueError("save identifier")
    if row["context"] == "dll.diagnostic" or row.get("status") == "excluded":
        if ko or not row["context"].startswith("dll."):
            raise ValueError("non-display translation")
        return False
    if structural and ko == "":
        return False
    check_pair(row["zh"], ko)
    if not structural:
        if row.get("status") != "reviewed":
            raise ValueError("unreviewed")
        if row["context"] == "dll.literal" and row.get("callsite") not in policy.get("verifiedCallsites", {}).get(row["source_sha256"], []):
            raise ValueError("unverified DLL display site")
    return True


def context_splits(loc, ledger, policy, structural):
    """A single exact source may need different names, choices and narration."""
    path = loc / "translated/contexts.json"
    if not path.exists():
        return []
    overrides = read(path)
    unique(overrides)
    allowed = {(key, context): r for r in ledger["rows"] for key, context in r["aliases"]
               if context != r["context"] and r["group"] != "dll" and not context.startswith("dll.")}
    result = []
    for item in overrides:
        original = allowed.get((item["key"], item["context"]))
        if not original:
            raise ValueError("unknown alias or primary context")
        reference = {k: item[k] for k in ("key", "context")} | {
            "source_sha256": original["source_sha256"], "zh": original["zh"], "ko": ""}
        if check_record(item, reference, policy, structural):
            result.append(item)
    return result


def validate(ledger, *, structural=False, loc=LOC, data=DEFAULT_DATA):
    if ledger != extract(data):
        raise ValueError("ledger differs from pinned source")
    policy = read(loc / "exclusions.json")
    expected, skeletons, generated = factor(ledger, data, loc)
    directory = loc / "workbatches"
    if sorted(x.stem for x in directory.glob("*.json")) != list(BATCHES):
        raise ValueError("unexpected or missing workbatch")
    catalog, templates, seen = [], [], []
    for name, expected_rows in zip(BATCHES, expected):
        batch = read(directory / (name + ".json"))
        unique(batch)
        by_key = {r["key"]: r for r in batch}
        if by_key.keys() != {r["key"] for r in expected_rows}:
            raise ValueError("workbatch inventory changed: " + name)
        for reference in expected_rows:
            row = by_key[reference["key"]]
            try:
                if check_record(row, reference, policy, structural):
                    catalog.append(row)
            except ValueError as e:
                raise ValueError(f"{row['key']}: {e}") from e
            seen.append(row)
    preview = read(loc / "templates/preview.local.json")
    if read(loc / "templates/skeletons.local.json") != skeletons or len(preview) != len(generated):
        raise ValueError("stale template inventory")
    sources = {r["source_sha256"]: r["zh"] for r in ledger["rows"]}
    for row, reference in zip(preview, generated):
        # A local 'reviewed' flag must not supersede a failed source/rule/draft fingerprint.
        if row != reference:
            raise ValueError("template or approval not reproduced from rules and sources")
        if not structural and (not reference["ko"] or reference["status"] != "reviewed"):
            raise ValueError("pending or unreviewed template")
        if row["ko"]:
            if row["kind"] == "numeric":
                check_pair(sources[row["source_sha256"]], row["ko"])
            elif CJK.search(row["ko"]) or not balanced(row["ko"]):
                raise ValueError("invalid composition")
            templates.append(row)
    split = context_splits(loc, ledger, policy, structural)
    unique(seen + preview + split)
    return catalog + split, templates


def check_tree(root):
    all_paths = list(root.rglob("*"))
    if root.is_symlink() or any(p.is_symlink() for p in all_paths):
        raise ValueError("symlink in package")
    actual = {p.relative_to(root).as_posix() for p in all_paths if not p.is_dir()}
    if actual != PACKAGE_FILES:
        raise ValueError("foreign or missing package file")
    if read(root / "plugins/XianJie.Korean/compatibility.json") != read(LOCK):
        raise ValueError("compatibility manifest drift")
    for file in PACKAGE_FILES:
        if file.endswith(".ko.json"):
            entries = read(root / file)
            unique(entries)
            for row in entries:
                if set(row) != {"source_sha256", "context", "ko"} or not re.fullmatch(
                    "[a-f0-9]{64}", row["source_sha256"]) or not row["ko"].strip() or CJK.search(
                        re.sub(r"\{[^{}]*\}", "", row["ko"])) or not balanced(row["ko"]):
                    raise ValueError("non-distributable catalog data")


if __name__ == "__main__":
    parser = data_parser()
    parser.add_argument("--structural", action="store_true")
    args = parser.parse_args()
    a, b = validate(read(LEDGER), structural=args.structural, data=args.data)
    print("PASS", "STRUCTURAL ONLY" if args.structural else "CONTENT", len(a), len(b))
