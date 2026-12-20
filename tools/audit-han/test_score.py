"""Negative checks for the audit gate. Run with unittest discover -s tools/audit-han."""
import hashlib
import unittest

from score import contract_status, check_consumer, fingerprint, ADDRESSED, TITLE, reviewed_pattern, verdict


class AuditChecks(unittest.TestCase):
    def test_no_display_exemption(self):
        entry = {'consumer': 'panel', 'lines': {'a': '', 'b': ''}}
        for checks in ({}, {'a': 'complete'}, {'a': 'complete', 'b': 'excluded'}):
            with self.assertRaises(ValueError):
                contract_status(entry, checks)
        for status in ('unchanged', 'mixed', 'anomaly', 'complete'):
            self.assertEqual(contract_status(entry, {'a': 'complete', 'b': status}), status)
        entry['consumer'] = 'config/identifier/predicate'
        with self.assertRaises(ValueError):
            contract_status(entry, {'a': 'complete'})
        self.assertEqual(contract_status(entry, {}), 'excluded')

    def test_route_not_just_text_is_pinned(self):
        site = ['HeTi:14021']
        choice = [(site, 'story.choice', '初入仙域（交付）')]
        self.assertNotEqual(fingerprint(choice), fingerprint([(site, 'panel', choice[0][2])]))
        self.assertNotEqual(fingerprint(choice), fingerprint([(['HeTi:14031'], *choice[0][1:])]))

    def test_sinks_override_diagnostic_evidence(self):
        check_consumer('log', 'diagnostic', 'System.String::Concat>UnityEngine.Debug::LogError')
        for call in ('UIPopTip::Pop', 'UnityEngine.UI.Text::set_text', 'TMPro.TMP_Text::SetText',
                     'USelectBox::Show', 'Unknown::Consume', 'ret'):
            with self.assertRaises(ValueError):
                check_consumer('same literal', 'diagnostic', 'System.String::Concat>' + call)

    def test_title_requires_verified_context_and_count(self):
        for context in ADDRESSED:
            self.assertEqual(verdict(context, TITLE + "好", TITLE + " 안녕"), "complete")
            for bad in ("안녕", TITLE * 2, "{이름} 안녕", TITLE + " 안녕 {0}"):
                self.assertEqual(verdict(context, TITLE + "好", bad), "anomaly")
            self.assertEqual(verdict(context, TITLE + "好", TITLE + " 好안녕"), "mixed")
        self.assertEqual(verdict("panel", TITLE + "好", TITLE + " 안녕"), "anomaly")
        self.assertEqual(verdict("dll.literal", TITLE, TITLE), "unchanged")

    def test_other_braces_and_supplementary_characters_remain_visible(self):
        self.assertEqual(verdict("story.dialogue", "{别名}好", "{别名} 안녕"), "mixed")
        self.assertEqual(verdict("panel", "示例", "예시𠀀"), "mixed")
        self.assertEqual(verdict("panel", "{0}天", "{1}일"), "anomaly")

    def test_pattern_requires_entire_source_and_il_chain(self):
        source = "Key12天"
        key = hashlib.sha256(source.encode()).hexdigest()
        policy = {key: {"reason": "object key", "lines": {"Core:7": "digest"}}}
        lines = {"Core:7": ["digest", "core.dll", ["天"]]}
        il = {("core.dll", "天"): "complete"}
        def check(refs, origins, components):
            return reviewed_pattern(source, refs, policy, origins, components)
        self.assertEqual(check(["Core:7"], lines, il)[2], {"complete": 1})
        self.assertIsNone(reviewed_pattern(source + "!", ["Core:7"], policy, lines, il))
        with self.assertRaises(ValueError):
            check(["Core:7", "Core:8"], lines, il)
        with self.assertRaises(ValueError):
            check(["Core:7"], {"Core:7": ["stale", "core.dll", ["天"]]}, il)
        for state in ("mixed", "unchanged", "anomaly", None):
            with self.assertRaises(ValueError):
                check(["Core:7"], lines, {("core.dll", "天"): state})
