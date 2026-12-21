"""Offline checks for the exhaustive display-assembly gate."""
import unittest

import sitegen
from assemble import (cover, coverage_for, coverage_gate, fragments_of,
                      unknown_runs, verdict)
from unittest.mock import patch
import kopatch_input


class AssemblyChecks(unittest.TestCase):
    def test_cover_uses_full_product_when_small_and_every_value_otherwise(self):
        slots = {'a': ['1', '2'], 'b': ['x', 'y']}
        rows = cover(slots)
        self.assertEqual(4, len(rows))
        self.assertEqual({('1', 'x'), ('1', 'y'), ('2', 'x'), ('2', 'y')},
                         {(r['a'], r['b']) for r in rows})
        big = {'a': [str(i) for i in range(30)], 'b': list('abcdefg'), 'c': ['x', 'y', 'z']}
        rows = cover(big)
        self.assertLess(len(rows), 200)
        for key in big:
            self.assertTrue(set(big[key]) <= {r[key] for r in rows})
        self.assertTrue(all(set(r) == set(big) for r in rows))

    def test_verdict_requires_actual_translation(self):
        self.assertEqual('complete', verdict('panel', '五行：金', '오행: 금'))
        self.assertEqual('unchanged', verdict('panel', '五行：金', '五行：金'))
        self.assertEqual('mixed', verdict('panel', '五行：金', '오행: 金'))
        self.assertEqual('anomaly', verdict('panel', 'a', ''))
        self.assertEqual('anomaly', verdict('panel', 'a', 'b\\n'))
        self.assertEqual('mixed', verdict('panel', '{玩家称呼}好', '{玩家称呼} 안녕'))

    def test_fragments_keep_only_untranslated_rows(self):
        source = '原阶效果：生命值上限+3\n本品进阶：\n丹毒：原值的50%'
        rendered = '原阶效果：生命值上限+3\n승급 효과:\n단독: 원래 수치의 50%'
        self.assertEqual(['原阶效果：生命值上限+3'], fragments_of(source, rendered))
        self.assertEqual([source], fragments_of(source, source))

    def test_display_site_without_generated_input_fails(self):
        line = 'Label("五行：" + "金木水火土"[_draft.Element], 1);'
        segs, missing, coverage = coverage_for(line, 'display', [])
        self.assertEqual('uncovered', coverage)
        self.assertEqual(segs, missing)
        gate = coverage_gate([{'status': 'display', 'coverage': coverage}])
        self.assertEqual(1, len(gate))
        _, missing, partial = coverage_for(line, 'display', ['五行：金'])
        self.assertEqual('uncovered', partial)
        self.assertTrue(missing)
        _, missing, complete = coverage_for(line, 'display', ['五行：金木水火土'])
        self.assertEqual('covered', complete)
        self.assertFalse(missing)

    def test_expand_uses_cover_and_real_numeric_units(self):
        self.assertEqual('1.2亿', sitegen.compact(120000000))
        self.assertEqual('1.5万', sitegen.compact(15000))
        pools = {'num': ['1', '9', '120000000', '150000000'], 'generic': ['3'],
                 'stage': ['炼虚初期'], 'beast': ['x'], 'node': ['y'], 'item': ['z'],
                 'npc': ['n'], 'sect': ['s'], 'map': ['m']}
        with patch('sitegen.cover', wraps=sitegen.cover) as spy:
            rows = sitegen.expand_site('"第" + level + "层。";', pools)
            self.assertTrue(spy.called)
            self.assertTrue(any('第1层' in r[0] or '第9层' in r[0] for r in rows))
        self.assertEqual('1.2亿', sitegen.compact(120000000))
        self.assertEqual('1.5亿', sitegen.compact(150000000))
        pools2 = dict(pools, pair=['1.2亿/1.5亿', '9000/1.2万'])
        rows = sitegen.expand_site('"仙体 " + xianTiPair + "\\n气血 " + hp + "/" + hpMaximum;', pools2)
        self.assertTrue(any('1.2亿/1.5亿' in r[0] for r in rows))

    def test_kopatch_slot_template_and_glyph_split_preserve_raw(self):
        rows, mapping = kopatch_input.convert_entry({
            'id': 'x1', 'source': '@进攻@，守军击退。', 'key': 'k'})
        self.assertEqual('{0}进攻{1}，守军击退。', rows[0]['source'])
        self.assertEqual('@进攻@，守军击退。', rows[0]['raw_source'])
        self.assertEqual('@进攻@，守军击退。', mapping['raw_source'])
        self.assertEqual(2, mapping['slot_count'])
        self.assertEqual(['{0}', '{1}'], [s['placeholder'] for s in mapping['slots']])
        self.assertEqual([0, 3], [s['raw_offset'] for s in mapping['slots']])
        rows, mapping = kopatch_input.convert_entry({'id': 'x2', 'source': '】交付核对'})
        self.assertEqual('交付核对', rows[0]['source'])
        self.assertEqual('】交付核对', rows[0]['raw_source'])
        self.assertEqual(1, mapping['glyph_count'])
        self.assertEqual('】', mapping['glyphs'][0]['glyph'])
        self.assertEqual(0, mapping['glyphs'][0]['raw_offset'])
        rows, mapping = kopatch_input.convert_entry({'id': 'x3', 'source': '仙界来书｜正文'})
        self.assertEqual(2, len(rows))
        self.assertEqual(['仙界来书', '正文'], [r['source'] for r in rows])
        self.assertEqual(['x3#0', 'x3#1'], [r['id'] for r in rows])
        self.assertEqual(['仙界来书', '正文'], [s['template_source'] for s in mapping['segments']])
        self.assertEqual([{'kind': 'text', 'segment_index': 0, 'raw_start': 0},
                          {'kind': 'glyph', 'glyph': '｜', 'raw_offset': 4},
                          {'kind': 'text', 'segment_index': 1, 'raw_start': 5}], mapping['pieces'])
        rows, mapping = kopatch_input.convert_entry({'id': 'x4', 'source': '功法·鸿始·废丹（已领悟）'})
        self.assertEqual(['功法·鸿始·废丹', '已领悟'], [r['source'] for r in rows])
        self.assertEqual(['（', '）'], [g['glyph'] for g in mapping['glyphs']])
        self.assertEqual('功法·鸿始·废丹（已领悟）', mapping['raw_source'])

    def test_unknown_runs_separate_synthetic_names(self):
        corpus = '金虹剑派进攻竹山宗。 是否发兵？\n妖兽的骨，可用于炼器。'
        self.assertEqual(['劫掠灵蕴'], unknown_runs('金虹剑派 · 劫掠灵蕴，是否发兵？',
                                                    '金虹剑派 · 劫掠灵蕴，是否发兵？', corpus))
        self.assertEqual([], unknown_runs('妖兽的骨，可用于炼器。', '妖兽的骨，可用于炼器。', corpus))


if __name__ == '__main__':
    unittest.main()
