"""Offline checks for the exhaustive display-assembly gate."""
import unittest

import sitegen
from assemble import (SYNTHETIC_REGRESSION, classify_row, cover, coverage_for, coverage_gate,
                      family_sites, impossible_reviews, real_site, extract_sites, ui_requirements,
                      fragments_of, synthetic_label_leaks, unknown_runs, verdict)
from unittest.mock import patch
import json
import os
from pathlib import Path
import sys
import tempfile
import kopatch_input
import apply_rerun_next
from apply_rerun4 import parse_labels, sha, write_labels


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

    def test_missing_ui_link_blocks_even_translated_fixture(self):
        row = {'status': 'display', 'coverage': 'covered'}
        for state in ('unbound', 'drift', 'unreviewed', None):
            self.assertTrue(coverage_gate([dict(row, ui=state)]))
        self.assertFalse(coverage_gate([dict(row, ui='bound')]))

    def test_family_binding_requires_matching_producer_and_route(self):
        self.assertEqual(['XianTi.HeTi.decompiled.cs:30392'], family_sites('war-confirm', 'msg', ''))
        self.assertEqual([], family_sites('war-confirm', 'task', ''))
        self.assertEqual([], family_sites('card', 'npc.card', '未知：1'))
        meta = {'site': 'X:1641', 'route': 'msg', 'text': 'input'}
        self.assertEqual('XianTi.decompiled.cs:1641', real_site(meta, 'msg', 'input'))
        self.assertEqual('', real_site(dict(meta, site='X:15492'), 'msg', 'input'))
        with self.assertRaises(ValueError):
            real_site(meta, 'msg', 'different')

    def test_user_created_sect_never_uses_npc_pool(self):
        pools = {'user': ['도우'], 'npc': ['陆衡']}
        self.assertEqual(('user', pools['user']), sitegen.pool_for('chosen', pools, 'chosen + "已立宗。山门位于"'))

    def test_indexed_school_requires_every_displayed_alternative(self):
        line = 'string text = ((d.PassiveElement < 0) ? "任意" : ("金木水火土剑"[d.PassiveElement] + "系"));'
        cases = ['任意'] + [e + '系' for e in '金木水火土剑']
        self.assertEqual('covered', coverage_for(line, 'display', cases)[2])
        self.assertEqual(['剑系'], coverage_for(line, 'display', cases[:-1])[1])

    def test_journal_predicate_requires_both_printed_branches(self):
        line = 'Note(m, "两界纪事", name + "拜入" + school + ((title == "无") ? "" : ("，任" + title)) + "。");'
        rows = ['217年3月刊    ·    两界纪事', '217年3月   홍길동拜入青莲仙宗，任长老。']
        self.assertEqual(['拜入青莲仙宗。'], coverage_for(line, 'display', rows)[1])
        rows.append('217年3月   홍길동拜入青莲仙宗。')
        self.assertEqual('covered', coverage_for(line, 'display', rows)[2])
        self.assertIn('无', coverage_for(line + ' ', 'display', rows)[1])

    def test_drift_revokes_impossible_review_exclusions(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / 'decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs'
            path.parent.mkdir(parents=True)
            path.write_text('changed')
            self.assertFalse(impossible_reviews(Path(tmp), ['金虹剑派']))

    def test_sect_slot_never_hides_untranslated_suffix(self):
        row = ['regression', 'fixture', 'msg', '青云门门人名册', '', '青云门']
        self.assertEqual('synthetic-input', classify_row(row, '青云门 문인 명부')[0])
        self.assertEqual('mixed', classify_row(row, '青云门 문인 名册')[0])
        self.assertEqual('unchanged', classify_row(row, row[3])[0])

    def test_all_discussion_topics_and_rendered_dates(self):
        names = [e + '之道' for e in '金木水火土神'] + [e + '道' for e in '体剑气阵']
        names += ['时间之道', '空间之道', '轮回之道']
        pools = {'wudao': names, 'npc': ['林沐心'], 'date': ['0001年1月1日']}
        title = 'string text2 = "对" + text + "的感悟";'
        body = ('string text3 = "在" + time.ToString("yyyy年M月d日") + '
                '"你与" + npcName + "论道时，对" + text + "产生了感悟";')
        for source, pattern in [(title, '对{}的感悟'), (body, '在0001年1月1日你与林沐心论道时，对{}产生了感悟')]:
            values = [v for v, _, _ in sitegen.expand_site(source, pools)]
            self.assertEqual({pattern.format(n) for n in names}, set(values))
            self.assertEqual('covered', coverage_for(source, 'display', values)[2])

    def test_row_requires_its_real_handler_and_complete_label(self):
        key = 'XianTi.HeTi.decompiled.cs:32486'
        line = 'return "大地图节点" + nodeId;'
        hook = 'PanelHooks.AbilityButton:CreateButton'
        wrong = 'WorldUiHooks.LawStatus:SetStatus'
        label = '12　홍길동　[大地图] 大地图节点1'
        shown = '12　홍길동　[대지도] 대지도 노드1'
        self.assertEqual((sha(line), hook), ui_requirements()[key])
        with patch.dict(os.environ, XJ_UI_BINDINGS='mock'), patch('assemble.read', return_value=[hook, wrong]), \
                patch('assemble.discover_sites', return_value=[(key, line, 'display')]):
            def gate(route, source, result):
                return coverage_gate(extract_sites(None, [['runtime', key, route, source, key]], [result]))
            self.assertFalse(gate('ability-row', label, shown))
            self.assertTrue(gate('msg', label, shown))
            self.assertTrue(gate('ability-row', label, label))
            self.assertTrue(gate('ability-row', '大地图节点1', '대지도 노드1'))
            self.assertTrue(gate('ability-row', label, '대지도 노드1'))
            with patch('assemble.ui_requirements', return_value={key: (sha(line), wrong)}):
                with self.assertRaisesRegex(ValueError, 'Wrong Row consumer'):
                    gate('msg', label, shown)

    def test_reviewed_edge_swap_even_between_installed_handlers_fails(self):
        with Path(__file__).with_name('ui-sites.json').open() as source:
            groups = json.load(source)
        key = 'XianTi.decompiled.cs:20915'
        groups['WorldUiHooks.Auction:GetContent'][key] = groups['WorldUiHooks.BodyLoss:BodyText'].pop(key)
        with patch.object(Path, 'read_text', return_value=json.dumps(groups)):
            with self.assertRaisesRegex(ValueError, 'mapping drift'):
                ui_requirements()

    def test_loss_cases_are_equal_only_after_compaction(self):
        rows = sitegen.expand_site('return text + "（损耗" + Compact(maximum - current) + "）";', {})
        self.assertGreater(len(rows), 2)
        for text, _, _ in rows:
            left, right = text.split('（损耗')[0].split('/')
            self.assertEqual(left, right)
            self.assertNotIn('（损耗0）', text)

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

    def test_realm_art_sites_bind_only_technique_and_ability_names(self):
        pools = {
            'item': ['鸿始·废丹'], 'realm_technique': ['虚天炼神诀'],
            'realm_ability': ['三花聚顶'], 'realm_art_name': ['虚天炼神诀', '三花聚顶'],
            'realm_art_desc': ['装备后，获得【凝神】。'], 'stage': ['炼虚初期'], 'cur': ['1灵石'],
        }
        choice = ('list.Add(new Choice((item.IsTechnique ? "功法·" : "神通·") + '
                  'item.Name + (item.Learned ? "（已领悟）" : ""), (UnityAction)delegate')
        texts = {r[0] for r in sitegen.expand_site(choice, pools)}
        self.assertEqual({'功法·虚天炼神诀', '功法·虚天炼神诀（已领悟）',
                          '神通·三花聚顶', '神通·三花聚顶（已领悟）'}, texts)
        learned = 'message = (flag ? ("领悟《" + item.Name + "》，可在功法/神通界面装备。") : "领悟失败，请稍后重试。");'
        self.assertEqual({'领悟《虚天炼神诀》，可在功法/神通界面装备。',
                          '领悟《三花聚顶》，可在功法/神通界面装备。',
                          '领悟失败，请稍后重试。'},
                         {r[0] for r in sitegen.expand_site(learned, pools)})
        detail = ('string text = captured.Name + "\n" + captured.Description + '
                  '"\n所需境界：" + PostHuaShenRealmApi.GetStageDisplayName(captured.RequiredStage) + '
                  '"\n消耗：" + ImmortalCurrency.Format(price) + "。是否领悟？";')
        detail_texts = {r[0] for r in sitegen.expand_site(detail, pools)}
        self.assertIn('虚天炼神诀\n装备后，获得【凝神】。\n所需境界：炼虚初期\n消耗：1灵石。是否领悟？',
                      detail_texts)
        self.assertFalse(any('废丹' in text for text in texts | detail_texts))

    def test_synthetic_regression_is_never_complete_or_untranslated(self):
        entry = ['regression', 'synthetic-impossible', 'story.choice',
                 '功法·鸿始·废丹（已领悟）', '', '', 'synthetic']
        for rendered in ('功法·鸿始·废丹（已领悟）', '공법·홍시·폐단（깨달음 완료）'):
            status, slot = classify_row(entry, rendered)
            self.assertEqual('synthetic', status)
            self.assertIsNone(slot)
        self.assertEqual('complete', classify_row(['war', 'war-line', 'msg', '五行：金', ''], '오행: 금')[0])
        self.assertEqual('unchanged', classify_row(['war', 'war-line', 'msg', '五行：金', ''], '五行：金')[0])

    def test_assemble_rejects_synthetic_input_in_labels_dictionary(self):
        route, source = SYNTHETIC_REGRESSION[0]
        with tempfile.TemporaryDirectory() as td:
            path = Path(td) / 'KopatchLabels.cs'
            write_labels(path, {'Korean': {}, 'Contexts': {}})
            self.assertEqual([], synthetic_label_leaks(path))
            write_labels(path, {'Korean': {sha(source): '공법·홍시·폐단（깨달음 완료）'},
                                 'Contexts': {}})
            self.assertEqual([(route, source, sha(source))], synthetic_label_leaks(path))

    def test_apply_rerun_next_quarantines_synthetic_saved_results(self):
        synthetic_id, synthetic_source = next(iter(apply_rerun_next.SYNTHETIC_QUARANTINE.items()))
        with tempfile.TemporaryDirectory() as td:
            qdir = Path(td) / 'q'
            root = Path(td) / 'root'
            qdir.mkdir()
            (root / 'localization/workbatches').mkdir(parents=True)
            (root / 'src/XianJie.Korean').mkdir(parents=True)
            (root / 'localization/workbatches/00_test.json').write_text('[]', encoding='utf-8')
            (root / 'localization/glossary.json').write_text('{"terms": {}}', encoding='utf-8')
            labels_path = root / 'src/XianJie.Korean/KopatchLabels.cs'
            write_labels(labels_path, {'Korean': {sha('既有条目'): '기존 항목'}, 'Contexts': {}})
            queue_rows = [
                {'action': 'KOPATCH_RERUN', 'raw_id': synthetic_id, 'key': 'k-syn',
                 'group': 'untranslated', 'source': synthetic_source},
                {'action': 'KOPATCH_RERUN', 'raw_id': 'real1', 'key': 'k-real',
                 'group': 'untranslated', 'source': '测试'},
            ]
            (qdir / 'rerun-next.jsonl').write_text(
                '\n'.join(json.dumps(row, ensure_ascii=False) for row in queue_rows) + '\n',
                encoding='utf-8')
            (qdir / 'rerun-next-result.tsv').write_text(
                'row_id\traw_id\tsegment_index\tsource\ttranslation\tqa_status\n'
                f'{synthetic_id}#0\t{synthetic_id}\t0\t功法·鸿始·废丹\t공법·홍시·폐단\tPASS\n'
                f'{synthetic_id}#1\t{synthetic_id}\t1\t已领悟\t깨달음 완료\tPASS\n'
                'real1\treal1\t0\t测试\t시험\tPASS\n', encoding='utf-8')
            argv = [sys.argv[0], str(qdir), str(root), str(qdir / 'rerun-next-result.tsv')]
            for _ in range(2):
                with patch.object(sys, 'argv', argv):
                    apply_rerun_next.main()
                blocks = parse_labels(labels_path)
                self.assertNotIn(sha(synthetic_source), blocks['Korean'])
                self.assertEqual('기존 항목', blocks['Korean'][sha('既有条目')])
                self.assertEqual('시험', blocks['Korean'][sha('测试')])
            marked = json.loads((qdir / 'rerun-next.jsonl').read_text(encoding='utf-8').splitlines()[0])
            self.assertTrue(marked.get('quarantined'))
            self.assertEqual('synthetic-input', marked.get('quarantine_reason'))
            applied = [json.loads(line) for line in
                       (qdir / 'rerun-next-applied.jsonl').read_text(encoding='utf-8').splitlines()
                       if line.strip()]
            self.assertEqual(['real1'], [row['raw_id'] for row in applied])
            quarantined = [json.loads(line) for line in
                           (qdir / 'rerun-next-quarantined.jsonl').read_text(encoding='utf-8').splitlines()
                           if line.strip()]
            self.assertEqual([synthetic_id], [row['raw_id'] for row in quarantined])

    def test_apply_rerun_next_rejects_duplicate_ids_and_checks_glossary_first(self):
        self.assertEqual('확인했다. 서로', apply_rerun_next.clean_punctuation('확인했다.；서로'))
        with tempfile.TemporaryDirectory() as td:
            qdir = Path(td) / 'q'
            root = Path(td) / 'root'
            qdir.mkdir()
            (root / 'localization/workbatches').mkdir(parents=True)
            (root / 'src/XianJie.Korean').mkdir(parents=True)
            (root / 'localization/workbatches/00_test.json').write_text('[]', encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'duplicate queue raw_id'):
                (qdir / 'rerun-next.jsonl').write_text(
                    '{"raw_id":"dup","source":"测试","group":"untranslated"}\n'
                    '{"raw_id":"dup","source":"测试","group":"untranslated"}\n', encoding='utf-8')
                apply_rerun_next.build_entries(qdir, {})
            (qdir / 'rerun-next.jsonl').write_text(
                '{"raw_id":"ok","source":"测试","group":"untranslated"}\n', encoding='utf-8')
            (root / 'localization/glossary.json').write_text(
                json.dumps({'terms': {'交付宗务': '잘못'}}, ensure_ascii=False), encoding='utf-8')
            labels_path = root / 'src/XianJie.Korean/KopatchLabels.cs'
            write_labels(labels_path, {'Korean': {}, 'Contexts': {}})
            labels_before = labels_path.read_text(encoding='utf-8')
            glossary_before = (root / 'localization/glossary.json').read_text(encoding='utf-8')
            (qdir / 'rerun-next-result.tsv').write_text(
                'row_id\traw_id\tsegment_index\tsource\ttranslation\tqa_status\n'
                'ok#0\tok\t0\t测试\t시험\tPASS\n', encoding='utf-8')
            argv = [sys.argv[0], str(qdir), str(root), str(qdir / 'rerun-next-result.tsv')]
            with patch.object(sys, 'argv', argv):
                with self.assertRaisesRegex(ValueError, 'conflicting glossary term 交付宗务'):
                    apply_rerun_next.main()
            self.assertEqual(labels_before, labels_path.read_text(encoding='utf-8'))
            self.assertEqual(glossary_before, (root / 'localization/glossary.json').read_text(encoding='utf-8'))
            self.assertEqual([], json.loads((root / 'localization/workbatches/00_test.json').read_text(encoding='utf-8')))
            self.assertFalse((qdir / 'rerun-next-applied.jsonl').exists())


if __name__ == '__main__':
    unittest.main()
