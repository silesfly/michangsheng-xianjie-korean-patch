"""Offline checks for the exhaustive display-assembly gate."""
import unittest

from assemble import cover, fragments_of, unknown_runs, verdict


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

    def test_unknown_runs_separate_synthetic_names(self):
        corpus = '金虹剑派进攻竹山宗。 是否发兵？\n妖兽的骨，可用于炼器。'
        self.assertEqual(['劫掠灵蕴'], unknown_runs('金虹剑派 · 劫掠灵蕴，是否发兵？',
                                                    '金虹剑派 · 劫掠灵蕴，是否发兵？', corpus))
        self.assertEqual([], unknown_runs('妖兽的骨，可用于炼器。', '妖兽的骨，可用于炼器。', corpus))


if __name__ == '__main__':
    unittest.main()
