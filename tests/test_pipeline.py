"""Offline tests. Requires the approved, read-only source snapshot and generated private ledger."""
from collections import Counter
import copy
import os
from pathlib import Path
import sys
import tempfile
import unittest
import zlib
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from compare import compare
from extract import DEFAULT_DATA, EXPECTED, LEDGER, LOC, assembly, digest, dump, extract, parse_base, read, strings
from generate import BATCHES, apply_rule, factor, fingerprint, generate, save_new, skeleton
import package
from validate import (CJK, LOCAL_MAP_NAMES, check_local_maps, check_pair, check_record,
                      check_tree, context_splits, local_map_dir, png_size, unique, validate)

WORKBATCHES = LOC / "workbatches"


class Inventory(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ledger = read(LEDGER)
        cls.policy = read(LOC / "exclusions.json")
        cls.audit = read(LEDGER.parent / "dll-audit.json")
        cls.batches, cls.rules, cls.preview = factor(cls.ledger, DEFAULT_DATA)

    def test_extraction_reproducible(self):
        self.assertEqual(EXPECTED, self.ledger["stats"])
        self.assertEqual(self.ledger, extract(DEFAULT_DATA))
        origins = Counter(row.get("origin") for row in self.ledger["rows"])
        self.assertEqual({None: 18957, "restored": 130, "retained": 420, "dynamic": 141, "nonDisplay": 176}, origins)
        self.assertEqual(2244, len(self.audit))

    def test_candidate_heap_drift_is_comparable_not_approved(self):
        old = next(row for row in self.ledger["rows"] if row.get("origin") == "nonDisplay")
        base, _ = parse_base(DEFAULT_DATA / "raw_koreapatch")
        known = {row["zh"] for row in self.ledger["rows"]}
        dynamic = next(zh for zh, translations in base.items() if len(translations) == 1 and zh not in known)
        diagnostic = "调试：候选版本新增日志"

        def changed_heap(path):
            mvid, heap = assembly(path)
            if path.name == Path(old["file"]).name:
                heap = [(n + 1 if zh == old["zh"] else n, zh) for n, zh in heap]
                heap.extend([(0xf00000, dynamic), (0xf00100, diagnostic)])
            return mvid, heap

        with patch("extract.assembly", side_effect=changed_heap), tempfile.TemporaryDirectory() as tmp:
            output = Path(tmp) / "candidate.json"
            dump(output, extract(DEFAULT_DATA, candidate=True))
            candidate = read(output)
            with self.assertRaisesRegex(ValueError, "Non-display DLL drift"):
                extract(DEFAULT_DATA)
        self.assertTrue(candidate["candidate"])
        rows = {row["zh"]: row for row in candidate["rows"]}
        self.assertNotEqual(old["key"], rows[old["zh"]]["key"])
        self.assertEqual("dll.dynamic", rows[dynamic]["context"])
        self.assertEqual("dll.diagnostic", rows[diagnostic]["context"])
        self.assertNotIn("callsite", rows[dynamic])
        added = {r["after"] for r in compare(self.ledger, candidate) if r["state"] == "added"}
        self.assertIn(rows[diagnostic]["key"], added)

    def test_exact_partition(self):
        general = sum(self.batches, [])
        self.assertEqual((7236, 1146, 12412), (len(general), len(self.rules), len(self.preview)))
        self.assertEqual({r["source_sha256"] for r in general + self.preview} | set(self.policy["nonDisplay"]),
                         {r["source_sha256"] for r in self.ledger["rows"]})
        unique(general + self.preview)
        self.assertEqual(len(BATCHES), len(self.batches))
        self.assertEqual(9, len(self.batches))
        self.assertEqual((90, 11, 29, 141), (
            sum(r["context"] == "dll.literal" for r in self.batches[8]),
            sum(r["context"] == "dll.ui" for r in self.batches[8]),
            sum(r["context"] == "dll.message" for r in self.batches[8]),
            sum(r["context"] == "dll.dynamic" for r in self.batches[8])))

    def test_template_reproducibility(self):
        self.assertEqual(self.preview, read(LOC / "templates/preview.local.json"))
        self.assertEqual(self.rules, read(LOC / "templates/skeletons.local.json"))
        self.assertEqual(len(BATCHES), len(self.batches))
        self.assertTrue(all(row["status"] == "reviewed" for row in self.preview))

    def test_public_rules_are_hash_only_and_corrected(self):
        path = LOC / "templates/rules.json"
        self.assertIsNone(CJK.search(path.read_text(encoding="utf-8")))
        rules = read(path)
        self.assertEqual(set(rules["numeric"]), {digest(row["zh"]) for row in self.rules})
        approval = {k: rules[k] for k in
                    ("reviewedRulesSha256", "reviewedSourcesSha256", "reviewedDraftSha256")}
        unsigned = {k: v for k, v in rules.items() if k not in approval}
        self.assertEqual(approval["reviewedRulesSha256"], fingerprint(unsigned))
        self.assertEqual(approval["reviewedSourcesSha256"], fingerprint(self.ledger))
        draft = [r | {"status": "draft"} for r in self.preview]
        self.assertEqual(approval["reviewedDraftSha256"], fingerprint(draft))
        self.assertFalse(any("흡수량가" in r["ko"] for r in self.preview))
        self.assertEqual(10, sum("흡수량이" in r["ko"] for r in self.preview))

    def test_local_review_cannot_override_missing_approval(self):
        path = LOC / "templates/rules.json"
        rules = read(path)
        for name in ("reviewedRulesSha256", "reviewedSourcesSha256", "reviewedDraftSha256"):
            def missing(file):
                return {k: v for k, v in rules.items() if k != name} if file == path else read(file)
            with self.subTest(name=name), patch("generate.read", side_effect=missing):
                self.assertTrue(all(r["status"] == "draft"
                                    for r in factor(self.ledger, DEFAULT_DATA)[2]))

    def test_strict_matches_structural(self):
        with patch("validate.extract", return_value=self.ledger):
            catalog, templates = validate(self.ledger)
            self.assertEqual((6816, 12412), (len(catalog), len(templates)))
            self.assertEqual((catalog, templates), validate(self.ledger, structural=True))

    def test_reapproval_required_on_changed_ledger_or_rules(self):
        altered = self.ledger | {"files": self.ledger["files"] | {"new": {"sha256": "0" * 64}}}
        self.assertTrue(all(r["status"] == "draft" for r in factor(altered, DEFAULT_DATA)[2]))
        path = LOC / "templates/rules.json"
        rules = read(path)
        rules["legacyDescription"] += "!"
        with patch("generate.read", side_effect=lambda p: dict(rules) if p == path else read(p)):
            self.assertTrue(all(r["status"] == "draft" for r in factor(self.ledger, DEFAULT_DATA)[2]))

    def test_legacy_overrides_and_no_dictionary_copy(self):
        sources = {x["source_sha256"]: x["zh"] for x in self.ledger["rows"]}
        names = [r for r in self.preview if r["rule"] == "name"]
        self.assertEqual(2069, len(names))
        self.assertTrue(any("신비한 철검" in r["ko"] for r in names))
        self.assertTrue(all("{base}" in r["ko"] or sources[r["source_sha256"]].split("·")[1]
                            in ("神秘铁剑", "浑天环", "暮雨", "凤血珠") for r in names))
        self.assertEqual(2073, sum("{description}" in r["ko"] for r in self.preview))

    def test_all_generated_numeric_pairs(self):
        sources = {r["source_sha256"]: r["zh"] for r in self.ledger["rows"]}
        found = set()
        for row in self.preview:
            if row["kind"] == "numeric" and row["ko"]:
                source = sources[row["source_sha256"]]
                self.assertTrue(skeleton(source)[1], row["rule"])
                check_pair(source, row["ko"])
                found.add(row["rule"].partition(":")[0])
        self.assertEqual({"ImmortalLegacy", "NativeTechniqueGrowth", "NativeSkillGrowth"}, found)

    def test_source_conflicts(self):
        found = {r["zh"] for r in self.ledger["rows"] if r["conflict"]}
        self.assertEqual(14, len(found))
        self.assertCountEqual(read(LOC / "glossary.json")["exceptions"], found)

    def test_ending_buttons_not_keys(self):
        ending = {r["zh"] for r in self.ledger["rows"] if r["field"] == "button"}
        self.assertEqual({"诸宗共守", "仙路共行"}, ending)
        self.assertNotIn("kind", {r["field"] for r in self.ledger["rows"]})

    def test_no_overwrite(self):
        with tempfile.TemporaryDirectory() as tmp:
            file = Path(tmp) / "batch.json"
            save_new(file, [{"ko": "완료"}])
            with self.assertRaises(FileExistsError):
                save_new(file, [{"ko": ""}])
            self.assertEqual("완료", read(file)[0]["ko"])

    def test_v020_exclusions_reclassification(self):
        restored, retained = self.policy["restored"], self.policy["retained"]
        self.assertEqual(130, len(restored))
        self.assertEqual(420, len(retained))
        self.assertFalse(set(restored) & set(retained))
        self.assertEqual(550, len(restored) + len(retained))
        self.assertEqual({"dll.literal": 90, "dll.ui": 11, "dll.message": 29},
                         dict(Counter(v["context"] for v in restored.values())))
        self.assertEqual({"other": 90, "direct-ui": 11, "message": 29},
                         dict(Counter(v["category"] for v in restored.values())))
        self.assertEqual({"dll.literal": 387, "dll.diagnostic": 33},
                         dict(Counter(v["context"] for v in retained.values())))
        self.assertEqual({"log": 190, "exception": 230},
                         dict(Counter(v["reason"] for v in retained.values())))
        hidden = self.policy["nonDisplay"]
        self.assertEqual(176, len(hidden))
        self.assertTrue({44, 60, 61, 113, 114, 212, 433} <= {x["originalIndex"] for x in hidden.values()})
        for h, row in hidden.items():
            self.assertEqual(row["reason"], self.audit[h]["reason"])
            self.assertTrue(row["sourceOccurrences"] and self.audit[h]["ilReferences"])
            for rule in ("verifiedCallsites", "uiCallsites", "dynamicCallsites"):
                self.assertNotIn(h, self.policy[rule])
        # callsite evidence retained for every restored item
        self.assertTrue(all(v.get("callsite") for v in restored.values()))
        self.assertTrue(all(v.get("key") and v.get("sourceOccurrences") for v in restored.values()))
        self.assertTrue(all(v.get("key") and v.get("sourceOccurrences") for v in retained.values()))

    def test_v020_workbatch09_linked_and_reviewed(self):
        by_name = {name: read(WORKBATCHES / (name + ".json")) for name in BATCHES}
        self.assertEqual(9, len(by_name))
        batch09 = by_name["09_v020_missing_ui"]
        earlier = {r["key"] for name in BATCHES[:-1] for r in by_name[name]}
        keys09 = {r["key"] for r in batch09}
        self.assertEqual(271, len(batch09))
        self.assertEqual(271, len(keys09))
        self.assertTrue(all(r["status"] == "reviewed" and r["ko"] for r in batch09))
        self.assertTrue(all(r["source_sha256"] == digest(r["zh"]) for r in batch09))
        self.assertTrue(all(any("v0.2.0" in n for n in r["notes"]) for r in batch09))
        self.assertEqual(271, sum("callsite" in r for r in batch09))
        unique(batch09)
        for sha, v in self.policy["restored"].items():
            self.assertIn(v["key"], keys09)
            self.assertNotIn(v["key"], earlier)
        for sha, v in self.policy["retained"].items():
            self.assertIn(v["key"], earlier)
            self.assertNotIn(v["key"], keys09)
        # every 09 row matches the generated factor inventory
        expected09 = {r["key"]: r for r in self.batches[8]}
        self.assertEqual(set(expected09), keys09)
        for row in batch09:
            ref = expected09[row["key"]]
            audit = self.audit[row["source_sha256"]]
            self.assertEqual(row["callsite"], audit["primary"])
            self.assertIn(row["callsite"], audit["ilReferences"])
            self.assertEqual(row["context"], audit["context"])
            self.assertEqual((ref["source_sha256"], ref["context"], ref["zh"], ref["tokens"]),
                             (row["source_sha256"], row["context"], row["zh"], row["tokens"]))

    def test_v020_named_dynamic_labels_extracted(self):
        dynamic = {r["zh"] for r in self.batches[8] if r["context"] == "dll.dynamic"}
        self.assertEqual(141, len(dynamic))
        for zh in ("境界：", "年龄：", "资质：", "遁速：", "年", "相识", "散修"):
            self.assertIn(zh, dynamic)
        for zh in ("气血上限：", "上限：", "    状态：", "    关系：", "    性格：", "    标签：",
                   "    悟性：", "    神识：", "行动：", "好感：", "身份：", "不限时",
                   "返回宁州", "界环阵槽", "静修处"):
            self.assertNotIn(zh, dynamic)  # already reviewed in 01~08 or base dictionary (气血上限 etc.)

    def test_v020_unchecked_raw_json_audit(self):
        mod = DEFAULT_DATA / "raw_mod"
        pairs = ("ImmortalCrafting", "ImmortalItems", "ImmortalLegacy", "RealmAbilities",
                 "RealmBonuses", "RealmStories", "RealmTechniques")
        for name in pairs:
            self.assertEqual((mod / "config/XianTi.{}.json".format(name)).read_bytes(),
                             (mod / "embedded_resources/{}.default.json".format(name)).read_bytes())
        self.assertFalse(read(mod / "StoryPacks/示例剧情包/manifest.json")["Enabled"])
        ledger_files = set(self.ledger["files"])
        for rel in ("StoryPacks/MainlineLua/fallback.snapshot.json",
                    "StoryPacks/StoryPack.schema.json", "StoryPacks/MainlineDraft.schema.json",
                    "StoryPacks/示例剧情包/manifest.json",
                    "StoryPacks/示例剧情包/stories/welcome.json",
                    "embedded_resources/manifest.json"):
            self.assertNotIn(rel, ledger_files)

    def test_generate_emits_batch09_to_fresh_folder(self):
        with tempfile.TemporaryDirectory() as tmp:
            generate(self.ledger, DEFAULT_DATA, Path(tmp))
            self.assertEqual(set(BATCHES), {p.stem for p in (Path(tmp) / "workbatches").glob("*.json")})
            generated09 = read(Path(tmp) / "workbatches/09_v020_missing_ui.json")
            self.assertEqual(271, len(generated09))
            self.assertEqual(read(LOC / "templates/preview.local.json"),
                             read(Path(tmp) / "templates/preview.local.json"))


class Gates(unittest.TestCase):
    def test_token_parity(self):
        check_pair("{玩家称呼} {0} （attack）", "{0} {玩家称呼} （attack）")
        for ko in ("", "한글", "{0}{0}", "{0}漢", "{0}カ", "{0}あ"):
            with self.subTest(ko=ko), self.assertRaises(ValueError):
                check_pair("{0}", ko)

    def test_protected_link_slots(self):
        zh = "#c449491【<hy t=连击 l=2_101_5_71 fhc=#e86524 ul=1>】#n+12.5%"
        sig, numbers = skeleton(zh)
        self.assertEqual(["12.5"], numbers)
        ko = apply_rule(sig.replace("连击", "연격"), numbers)
        check_pair(zh, ko)
        for bad in (ko.replace("101", "102"), ko.replace("e86524", "e86523"), ko.removesuffix("%")):
            with self.assertRaises(ValueError):
                check_pair(zh, bad)
        with self.assertRaises(ValueError):
            apply_rule("@", ["1", "2"])

    def test_tag_balance(self):
        check_pair("<color=#0011dd>战</color>", "<color=#0011dd>전투</color>")
        for bad in ("<b>전투", "<b><i>전투</b></i>", "#c123456전투"):
            with self.assertRaises(ValueError):
                check_pair(bad, bad)

    def test_numbers_and_units(self):
        check_pair("+2.5% 3亿 4年 5~7", "+2.5% 3억 4년 5~7")
        with self.assertRaises(ValueError):
            check_pair("5~7", "5 7")
        for ko in ("-2.5% 3억", "+2.5 3억", "+2.5% 3만", "+2.5% 2억"):
            with self.assertRaises(ValueError):
                check_pair("+2.5% 3亿", ko)

    def test_forbidden_and_unreviewed(self):
        policy = read(LOC / "exclusions.json")
        item = dict(zh="开", ko="", context="story.choice", key="step.label", source_sha256=digest("开"))
        self.assertFalse(check_record(item, item, policy, True))
        for changes in ({}, {"ko": "열기"}, {"key": "step.id"}, {"source_sha256": "0" * 64},
                        {"ko": "열기", "status": "reviewed", "scene": "edit"}):
            with self.assertRaises(ValueError):
                check_record(item | changes, item, policy, False)
        for key in ("step.scene", "step.id", "step.GuanXianLuNews1", "step.branch"):
            row = item | {"key": key}
            with self.assertRaises(ValueError):
                check_record(row, row, policy, True)
        visible = [s for _, s, allowed in strings({"id": "一", "text": "二"}, {"id"}) if allowed]
        self.assertEqual(["二"], visible)

    def test_new_display_contexts_need_verified_callsite(self):
        policy = read(LOC / "exclusions.json")
        sha = digest("挑战")
        for context, extra in (("dll.ui", {"callsite": "HeTi:1"}), ("dll.message", {}),
                               ("dll.dynamic", {})):
            reference = dict(key="HeTi.us_1.x", zh="挑战", context=context, source_sha256=sha)
            row = reference | {"ko": "도전", "status": "reviewed"} | extra
            with self.subTest(context=context), self.assertRaises(ValueError):
                check_record(row, reference, policy, False)
        for sha2, value in policy["restored"].items():
            if value["context"] in ("dll.ui", "dll.message"):
                self.assertIn(value["callsite"], policy["uiCallsites"][sha2])
        for sha2, callsites in policy["uiCallsites"].items():
            self.assertTrue(callsites)
            self.assertIn(sha2, policy["restored"])

    def test_context_overrides_require_known_alias(self):
        policy = read(LOC / "exclusions.json")
        source = dict(zh="开", key="primary", context="heading", group="story", source_sha256=digest("开"),
                      aliases=[["secondary", "button"]])
        ledger = {"rows": [source]}
        for key in ("secondary", "foreign"):
            with tempfile.TemporaryDirectory() as temp:
                item = dict(zh="开", ko="열기", key=key, context="button", source_sha256=digest("开"),
                            status="reviewed")
                save_new(Path(temp) / "translated/contexts.json", [item])
                if key == "secondary":
                    self.assertEqual([item], context_splits(Path(temp), ledger, policy, False))
                else:
                    with self.assertRaises(ValueError):
                        context_splits(Path(temp), ledger, policy, True)

    def test_duplicate_context(self):
        r = {"context": "a", "key": "k", "source_sha256": digest("源")}
        unique([r, r | {"context": "b", "key": "k2"}])
        for changes in ({"key": "k2"}, {"source_sha256": digest("变")}):
            with self.assertRaises(ValueError):
                unique([r, r | changes])

    def test_all_update_states(self):
        def record(k):
            return dict(key=k, source_sha256=digest(k), context="text", entity=k)
        old = {"rows": [record(k) for k in "abcde"], "files": {"x.dll": {"mvid": "1"}}}
        new = {"rows": [record("a"), record("b") | {"source_sha256": digest("new")},
                        record("c") | {"key": "moved"}, record("e"), record("e"), record("f")],
               "files": {"x.dll": {"mvid": "2"}}}
        before = copy.deepcopy(old)
        self.assertEqual({"unchanged", "added", "changed", "moved", "removed", "collision", "hook-drift"},
                         {r["state"] for r in compare(old, new)})
        self.assertEqual(before, old)

    def test_package_purity(self):
        with tempfile.TemporaryDirectory() as temp:
            out = Path(temp) / "clean"
            row = dict(context="test", source_sha256=digest("{玩家称呼}原"), zh="{玩家称呼}原",
                       ko="{玩家称呼}원", key="internal")
            with patch.object(package, "plugin_bytes", return_value=b"synthetic"):
                self.assertEqual(7, len(package.build(out, None, [row], [])))
            data = read(out / "plugins/XianJie.Korean/catalog.ko.json")
            self.assertEqual({"source_sha256", "context", "ko"}, data[0].keys())
            for name in LOCAL_MAP_NAMES:
                pkg = out / "plugins/XianJie.Korean/assets/local-maps" / name
                self.assertEqual((local_map_dir() / name).read_bytes(), pkg.read_bytes())
                self.assertEqual((1280, 720), png_size(pkg.read_bytes(), name))
            (out / "raw.lua").write_text("ignored", encoding="utf-8")
            with self.assertRaises(ValueError):
                check_tree(out)
            (out / "raw.lua").unlink()
            map_path = out / "plugins/XianJie.Korean/assets/local-maps" / LOCAL_MAP_NAMES[0]
            original = map_path.read_bytes()
            map_path.write_bytes(original[:-1] + bytes([original[-1] ^ 1]))
            with self.assertRaises(ValueError):
                check_tree(out)
            map_path.unlink()
            with self.assertRaises(ValueError):
                check_tree(out)
            map_path.write_bytes(original)

    def test_local_map_assets_and_png_validation(self):
        check_local_maps()
        for name in LOCAL_MAP_NAMES:
            path = local_map_dir() / name
            self.assertTrue(path.is_file())
            self.assertGreater(path.stat().st_size, 0)
            self.assertEqual((1280, 720), png_size(path.read_bytes(), name))

        def png(width, height, signature=b"\x89PNG\r\n\x1a\n"):
            return (signature + (13).to_bytes(4, "big") + b"IHDR" +
                    width.to_bytes(4, "big") + height.to_bytes(4, "big") + b"\x08\x02\x00\x00\x00" + b"\x00" * 8)

        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for name in LOCAL_MAP_NAMES:
                (root / name).write_bytes((local_map_dir() / name).read_bytes())
            check_local_maps(root)
            (root / LOCAL_MAP_NAMES[0]).write_bytes(b"")
            with self.assertRaisesRegex(ValueError, "empty"):
                check_local_maps(root)
            (root / LOCAL_MAP_NAMES[0]).write_bytes(png(1280, 720, b"NOTPNG00"))
            with self.assertRaisesRegex(ValueError, "signature"):
                check_local_maps(root)
            (root / LOCAL_MAP_NAMES[0]).write_bytes(png(1280, 721))
            with self.assertRaisesRegex(ValueError, "size"):
                check_local_maps(root)
            (root / LOCAL_MAP_NAMES[0]).unlink()
            with self.assertRaisesRegex(ValueError, "missing"):
                check_local_maps(root)

    def test_png_valid_header_corrupt_data(self):
        original = (local_map_dir() / LOCAL_MAP_NAMES[0]).read_bytes()
        header, end = original[:33], original[-12:]
        damaged = bytearray(original)
        damaged[original.index(b"IDAT") + 4] ^= 1
        for bad in (header, damaged, original[:-1]):
            with self.assertRaises(ValueError):
                png_size(bad)
        # Recalculate the CRC so bad zlib streams, lengths and filters reach the decoder.
        for payload in (b"fake", zlib.compress(b"short"), zlib.compress(b"\x05" + bytes(3841 * 720 - 1))):
            chunk = b"IDAT" + payload
            with self.assertRaisesRegex(ValueError, "IDAT|scanlines"):
                png_size(header + len(payload).to_bytes(4, "big") + chunk + zlib.crc32(chunk).to_bytes(4, "big") + end)

    def test_foreign_dll(self):
        with self.assertRaises(ValueError):
            package.plugin_bytes(DEFAULT_DATA / "raw_mod/plugins/XianTi.dll")
        if os.getenv("XJ_DLL"):
            self.assertGreater(len(package.plugin_bytes(Path(os.environ["XJ_DLL"]))), 1000)


if __name__ == "__main__":
    unittest.main()
