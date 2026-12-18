"""Offline tests. Requires the approved, read-only source snapshot and generated private ledger."""
import copy
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from compare import compare
from extract import DEFAULT_DATA, EXPECTED, LEDGER, LOC, digest, extract, read, strings
from generate import BATCHES, apply_rule, factor, fingerprint, save_new, skeleton
import package
from validate import CJK, check_pair, check_record, check_tree, context_splits, unique, validate


class Inventory(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ledger = read(LEDGER)
        cls.batches, cls.rules, cls.preview = factor(cls.ledger, DEFAULT_DATA)

    def test_extraction_reproducible(self):
        self.assertEqual(EXPECTED, self.ledger["stats"])
        self.assertEqual(self.ledger, extract(DEFAULT_DATA))

    def test_exact_partition(self):
        general = sum(self.batches, [])
        self.assertEqual((7203, 1146, 12412), (len(general), len(self.rules), len(self.preview)))
        self.assertEqual({r["source_sha256"] for r in general + self.preview},
                         {r["source_sha256"] for r in self.ledger["rows"]})
        unique(general + self.preview)

    def test_template_reproducibility(self):
        self.assertEqual(self.preview, read(LOC / "templates/preview.local.json"))
        self.assertEqual(self.rules, read(LOC / "templates/skeletons.local.json"))
        self.assertEqual(len(BATCHES), len(self.batches))

    def test_public_rules_are_hash_only_and_corrected(self):
        path = LOC / "templates/rules.json"
        self.assertIsNone(CJK.search(path.read_text(encoding="utf-8")))
        rules = read(path)
        self.assertEqual(set(rules["numeric"]), {digest(row["zh"]) for row in self.rules})
        self.assertEqual(rules["reviewedSourcesSha256"], fingerprint(self.ledger))
        self.assertTrue(all(r["status"] == "reviewed" for r in self.preview))
        self.assertFalse(any("흡수량가" in r["ko"] for r in self.preview))
        self.assertEqual(10, sum("흡수량이" in r["ko"] for r in self.preview))

    def test_local_review_cannot_override_missing_approval(self):
        # Change ONLY the approval receipt: old previews still have identical text and "reviewed".
        path = LOC / "templates/rules.json"
        rules = read(path)
        for name in ("reviewedRulesSha256", "reviewedSourcesSha256", "reviewedDraftSha256"):
            def missing(file):
                return {k: v for k, v in rules.items() if k != name} if file == path else read(file)
            with self.subTest(name=name), patch("generate.read", side_effect=missing), \
                    patch("validate.extract", return_value=self.ledger), self.assertRaisesRegex(ValueError, "approval"):
                validate(self.ledger)

    def test_reapproval_required_on_changed_ledger_or_rules(self):
        # A changed provenance file can yield the same Korean draft. It still needs review.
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
                self.assertEqual(4, len(package.build(out, None, [row], [])))
            data = read(out / "plugins/XianJie.Korean/catalog.ko.json")
            self.assertEqual({"source_sha256", "context", "ko"}, data[0].keys())
            (out / "raw.lua").write_text("ignored", encoding="utf-8")
            with self.assertRaises(ValueError):
                check_tree(out)

    def test_foreign_dll(self):
        with self.assertRaises(ValueError):
            package.plugin_bytes(DEFAULT_DATA / "raw_mod/plugins/XianTi.dll")
        if os.getenv("XJ_DLL"):
            self.assertGreater(len(package.plugin_bytes(Path(os.environ["XJ_DLL"]))), 1000)


if __name__ == "__main__":
    unittest.main()
