"""Exhaustive display-assembly audit.

Finds every string-assembly expression in the decompiled DLC sources that can
reach a display sink and checks that a generator family is bound to it.  Families
enumerate branches explicitly and derive slot values from the game's JSON data;
when a cartesian product is too large, a covering array still uses every value
of every slot at least once.  Generated inputs plus the independent reviewer
regression corpus are executed through the packaged DLL display runner.
"""
from collections import Counter, defaultdict
import gzip
import hashlib
import itertools
import json
import os
from pathlib import Path
import re
import sys

import sitegen
from sitegen import cover
from apply_rerun4 import parse_labels

HAN = re.compile('[㐀-鿿豈-﫿\U00020000-\U000323af]')
TITLE = '{玩家称呼}'
ADDRESSED = {'ImmortalNpcs.description', 'ImmortalNpcs.text', 'story.dialogue'}
ROOT = Path(__file__).resolve().parents[2]
REG = Path(__file__).with_name('regression')
# A sitegen-invented input from binding crafting pills to RealmArtInfo.Name.
# Keep it isolated as a synthetic regression row so it is never counted as a
# real display translation or as an untranslated obligation.
SYNTHETIC_REGRESSION = [
    ('story.choice', '功法·鸿始·废丹（已领悟）'),
]
STAGES = ["化神后期"] + [r + s for r in ('炼虚', '合体', '大乘', '真仙', '金仙', '太乙', '大罗', '道祖', '混沌道祖')
                       for s in ('初期', '中期', '后期')]
GRADES = ['下品', '中品', '上品', '极品', '天品']
TIERS = ['原阶', '灵阶', '仙阶', '太乙阶', '大罗阶', '道阶', '混沌阶', '天阶']
RANKS = ['外门弟子', '内门弟子', '亲传弟子', '长老', '太上长老']
NING = ['金虹剑派', '竹山宗', '离火门', '星河剑派', '化尘教']
AIMS = ['夺取灵蕴', '攻占山门', '迫其臣服', '起兵自立']


def read(path):
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def sha(value):
    return hashlib.sha256(value.encode()).hexdigest()


def synthetic_label_leaks(labels_path=None):
    """Report synthetic-regression inputs that leaked into KopatchLabels.cs."""
    path = Path(labels_path) if labels_path is not None else ROOT / 'src/XianJie.Korean/KopatchLabels.cs'
    if not path.exists():
        return []
    labels = parse_labels(path)['Korean']
    return [(route, source, sha(source)) for route, source in SYNTHETIC_REGRESSION
            if sha(source) in labels]


# Independently assembled inputs bypass sitegen's expression parser. Pin the producer
# and the DLL runner route; never infer attribution from shared Han fragments.
CORE_INPUTS = {
    ('adv-cost-long', 'panel'): 9969, ('adv-desc-pill', 'registered-display'): 11271,
    ('adv-desc-gear', 'registered-display'): 11296, ('tech', 'realm'): 20548,
    ('ability', 'realm'): 20575,
}
WORLD_INPUTS = {
    ('dir-step-future', 'task'): 17837, ('own-sect', 'sect-info'): 20444,
    ('war-confirm', 'msg'): 30392, ('war-line', 'action-info'): 30461,
    ('war-revenue', 'story.choice'): 30683, ('dir-stage', 'task'): 35390,
    ('dir', 'task'): 35396, ('dir-pop', 'msg'): 35410,
    ('gz-feature', 'journal-body'): 39040, ('war-feature', 'journal-body'): 39045,
    ('gz-wendao', 'journal-body'): 39050, ('gz-yaowen', 'journal-body'): 39055,
    ('gz-shengping', 'journal-body'): 39366, ('gz-header', 'panel'): 39982,
    ('gz-break-out', 'journal-body'): 40631, ('gz-seen', 'journal-body'): 40638,
    ('gz-stock', 'journal-body'): 40660,
}


def family_sites(tag, route, text):
    key = tag, route
    if key in CORE_INPUTS:
        sites = ['XianTi.decompiled.cs:' + str(CORE_INPUTS[key])]
        if route == 'realm':
            # X:20534-73 append clauses to the same level description.
            clauses = {20534: '受到的伤害降低', 20538: '高阶神通伤害提高', 20542: '高阶神通气血与仙体回复提高',
                       20561: '点高阶伤害', 20565: '点气血', 20569: '点仙体', 20573: '按施法前'}
            sites.extend('XianTi.decompiled.cs:' + str(n) for n, part in clauses.items() if part in text)
        if key == ('tech', 'realm') and '施展有灵气消耗的' in text:
            sites.extend(['XianTi.decompiled.cs:20605', 'XianTi.decompiled.cs:20606'])
        return sites
    lines = []
    if key in WORLD_INPUTS:
        lines = [WORLD_INPUTS[key]]
        if tag == 'dir-step-future' and '地点：所择宗门' in text:
            lines.append(17836)
    elif key == ('card', 'npc.card'):
        for prefix, targets in {
            '气血：': [6447], '遁速：': [6454, 19771], '种族：': [6455, 6462, 19782, 19789], '灵根：': [6463, 19790],
            '境界：': [6446, 19767], '年龄：': [19768], '气血上限：': [19769], '资质：': [19770],
            '好感：': [19773], '身份：': [19774],
        }.items():
            if text.startswith(prefix):
                lines = targets
                break
    elif key == ('gz-fixed', 'panel'):
        if text.startswith('道友的名帖还在册上。'):
            lines = [39618]
        elif text.startswith('下期送达  '):
            lines = [40072]
    return ['XianTi.HeTi.decompiled.cs:' + str(n) for n in lines]


class Corpus:
    def __init__(self):
        self.rows = []
        self.seen = set()
        self.family_counts = Counter()
        self.realm_rows = {}

    def add_level(self, tag, art, level, text):
        key = art['id'] if level == 1 else art['id'] * 10 + level
        self.realm_rows[text] = [tag, str(key), art['name']]
        self.add('other', tag, 'realm', text)

    def add(self, family, tag, route, text):
        key = (route, text)
        if not text or key in self.seen:
            return
        self.seen.add(key)
        sites = family_sites(tag, route, text)
        if sites:
            for site in sites:
                self.add_site(family, site, route, text, tag)
        else:
            self.rows.append((family, tag, route, text, ''))
            self.family_counts[family] += 1

    def add_site(self, family, site, route, text, tag):
        key = (site, route, text)
        if not text or key in self.seen:
            return
        self.seen.add(key)
        self.rows.append((family, tag, route, text, site))
        self.family_counts[family] += 1


def family_war(c, W, LM, node, Node, beast_names):
    names = NING + [node[s['node']]['name'] for s in LM['sects']]
    titles_ning = ['外门弟子', '内门弟子', '亲传弟子', '长老', '大长老', '掌门', '执事']
    outcomes = ['遭守军击退。', '攻占山门。', '未能迫降。', '夺得灵蕴{num}缕。',
                '破去守山阵一重，阵力余{wall}。', '{loser}奉表臣服，每季纳贡。', '{attacker}收复山门，自立门户。']
    years = [1, 31, 1024, 1755]
    months = list(range(1, 13))
    # Every attack line branch with every participating house at least once.
    pairs = [(a, b) for a in names for b in names if a != b and ((a in NING) == (b in NING))]
    for i, out in enumerate(outcomes):
        for j, (a, b) in enumerate(pairs):
            o = out.format(num=(j % 90) + 1, wall=j % 8, loser=b, attacker=a)
            war = f'{a}进攻{b}，{o}'
            news = f'{years[(i + j) % len(years)]}年{months[(i + 2 * j) % 12]}月 {war}'
            c.add('war', 'war-line', 'action-info', war)
            c.add('war', 'war-news', 'action-info', news)
            if a not in NING and j == len(NING) * (len(NING) - 1):
                for line in ((30465, 30491, 30519, 30477, 30495, 30508, 30515)[i], 30532):
                    c.add_site('war', f'XianTi.HeTi.decompiled.cs:{line}', 'journal-body',
                               news.replace('月 ', '月   '), 'war-outcome')
            c.add('war', 'war-gazette-line', 'journal-body',
                  f'{years[(i + j) % len(years)]}年{months[(i + 3 * j) % 12]}月   {war}')
            c.add('war', 'war-feature', 'journal-body',
                  '山门战记　阵破之后\n　　' + war +
                  '山下散修最先问的，往往是往来山门的旧符还能不能用。护山大阵一换阵主，昨日可行的生门，明日便可能成了死地。近来要借道的道友，宁可在山外多等一道回符。')
    # Every selectable house label branch.
    for a in names:
        for sfx in ('', ' · 本宗', ' · 失守', ' · 附庸'):
            c.add('war', 'war-choice', 'story.choice', a + sfx)
        for year in years[:2]:
            for month in months[:2]:
                c.add('war', 'war-log', 'action-info',
                      '灵脉每季凝聚三十缕灵蕴，发兵耗二十缕。长闭关最多推演十二季。\n' +
                      f'{year}年{month}月 {a}进攻{names[0] if a != names[0] else names[1]}，遭守军击退。')
    for aim in AIMS:
        for a in names:
            for cost in (0, 100):
                for tail in ('', '。'):
                    if tail:
                        continue
                    extra = '、门派声望100点' if cost else ''
                    c.add('war', 'war-confirm', 'msg',
                          f'{a} · {aim}，耗二十缕灵蕴{extra}。是否发兵？')
    # Attack declaration confirmation by every upper-realm pair at least once.
    upper = [node[s['node']]['name'] for s in LM['sects']]
    for i, a in enumerate(upper):
        b = upper[(i + 1) % len(upper)]
        for cost in (0, 100):
            c.add('war', 'war-confirm-upper', 'msg',
                  f'{a}向{b}发兵，耗二十缕灵蕴' + (f'、本宗声望{cost}' if cost else '') + '。是否发兵？')
    # Ning inspector: every title and every mutually exclusive branch combination.
    tails = ['须晋升长老，方可议兵。', '本季已议兵，下季再议。', '本宗灵蕴不足二十缕。',
             '尚缺本宗声望 63 点。', '选定目标后发兵，耗二十缕灵蕴，免耗声望。',
             '选定目标后发兵，耗二十缕灵蕴，耗本宗声望一百。']
    for a in NING:
        war_line = f'1755年8月 {a}进攻{NING[(NING.index(a) + 1) % 5]}，破去守山阵一重，阵力余14。'
        for title in titles_ning:
            for idx, tail in enumerate(tails):
                for news in (True, False):
                    body = (f'{a} · {title}　声望 {487 + idx}　灵蕴 {80 if idx != 2 else 12} 缕\n{tail}' +
                            (f'\n{news and war_line or ""}' if news else ''))
                    c.add('war', 'war-ning', 'action-info', body)
        c.add('war', 'war-none', 'action-info', '拜入宁州五宗并晋升长老，可提议发兵。')
        c.add('war', 'war-choice', 'story.choice', '返回宁州战报')
        c.add('war', 'war-choice', 'story.choice', '返回议兵')
        c.add('war', 'war-choice', 'story.choice', '返回宗门事务')
        c.add('war', 'war-choice', 'story.choice', '收取贡赋 · 1234灵石')
    # War council panel: all 2x2 rank/proposed branches with and without a log.
    for rank4 in (True, False):
        for proposed in (True, False):
            first = '太上长老议兵免耗声望。' if rank4 else '每次发兵耗本宗声望一百，完成宗务可积累声望。'
            second = '本季已出兵。' if proposed else '每季可提议一次，需二十缕灵蕴。'
            log = '1755年8月 竹山宗进攻星河剑派，未能迫降。'
            for news in (True, False):
                c.add('war', 'war-council', 'action-info',
                      f'本宗声望 {678 if rank4 else 670}　灵蕴 {40 if proposed else 23} 缕　战力 57\n' +
                      first + second + (f'\n{log}' if news else ''))
            c.add('war', 'war-council-ning', 'action-info',
                  f'本宗声望 678　灵蕴 40 缕　战力 57\n{first}{second}\n竹山宗 · 长老　声望 12　灵蕴 40 缕\n{log}')
    # Front panels: independent / occupied / vassal with both spacing variants and optional own stats.
    occupiers = [names[0], names[-1]]
    for gap in ('', ' '):
        for status, text in [
            ('自主', '自主'),
            ('occupied', '山门由{who}占领'),
            ('vassal', '臣服于{who}'),
        ]:
            for who in occupiers:
                st = text.format(who=who)
                for power, wall, stock in ((20, 3, 20), (85, 0, 99)):
                    stats = f'　战力{gap}{power}　阵力{gap}{wall}　灵蕴 {stock} 缕'
                    c.add('war', 'war-front', 'action-info', st + stats)
            for tail in ('', '\n本宗战力30　灵蕴 40 缕。占山每季收二十缕，臣服后改纳十缕。'):
                c.add('war', 'war-front', 'action-info',
                      ('自主' if status == '自主' else (('山门由' + occupiers[0] + '占领')
                                                        if status == 'occupied' else ('臣服于' + occupiers[0]))) +
                      f'　战力{gap}20　阵力{gap}3　灵蕴 20 缕' + tail)
    # War log panels (upper realm and Ningzhou board).
    for a in upper:
        b = upper[(upper.index(a) + 1) % len(upper)]
        lines = [f'1024年3月 {a}进攻{b}，遭守军击退。', f'1024年4月 {b}进攻{a}，未能迫降。']
        c.add('war', 'war-log', 'action-info',
              '灵脉每季凝聚三十缕灵蕴，发兵耗二十缕。长闭关最多推演十二季。\n' + '\n'.join(lines))
    for a in NING:
        b = NING[(NING.index(a) + 1) % 5]
        war = f'1024年3月 {a}进攻{b}，遭守军击退。'
        for title in titles_ning[:4]:
            for tail in tails:
                c.add('war', 'war-ning-board', 'action-info',
                      f'{a} · {title}　声望 487　灵蕴 80 缕\n{tail}\n{war}')
    for line in ['夺得灵蕴37缕。', '破去守山阵一重，阵力余14。', '攻占山门。', '未能迫降。', '遭守军击退。']:
        c.add('war', 'war-outcome', 'action-info', line)
    for i, a in enumerate(upper):
        b = upper[(i + 1) % len(upper)]
        for inc, n in (('增', 2), ('减', 3)):
            c.add('gazette', 'gz-count', 'journal-body',
                  f'31年5月   {a}在册门人较上次清点{inc}{n}人，现有{17 + n}人。')
        c.add('war', 'war-revenue', 'story.choice', f'收取贡赋 · {1000 * (i + 1)}灵石')


def family_gazette(c, W, LM, NP, node, items, game, beast_names):
    text = (Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs').read_text()
    block = text.split('private static readonly string[] Reports')[1].split('};')[0]
    reports = re.findall(r'"([^"]*｜[^"]*)"', block)
    names = [n['name'] for n in NP['npcs']]
    places = [m.get('name') or node.get(m.get('node'), {}).get('name', '') for m in LM['maps']]
    places = [p for p in places if p]
    # Every report branch: dated dispatch, feature and multi-line body.
    for i, r in enumerate(reports):
        article = ('灵界来书 · ' if i < 9 else '仙界来书 · ') + r.replace('｜', '\n　　')
        for year, month in ((12 + i, i % 12 + 1), (217, (i * 5) % 12 + 1)):
            c.add('gazette', 'gz-report', 'journal-body', f'{year}年{month}月   {article}')
            c.add('gazette', 'gz-feature', 'journal-body', '卷首特稿　' + article)
    # Breakthrough, appearance, death and entry/leave journals for every NPC.
    for i, name in enumerate(names):
        stage = STAGES[10 + i % 18]
        place = places[i % len(places)]
        for year, month in ((13 + i, i % 12 + 1), (217, (i * 7) % 12 + 1)):
            c.add('gazette', 'gz-break', 'journal-body', f'{year}年{month}月   {name}破境，晋入{stage}。')
            c.add('gazette', 'gz-leave', 'journal-body', f'{year}年{month}月   {name}离开太玄剑宗。')
            c.add('gazette', 'gz-join', 'journal-body', f'{year}年{month}月   {name}拜入太玄剑宗，任外门弟子。')
            c.add('gazette', 'gz-appoint', 'journal-body', f'{year}年{month}月   {name}改任太玄剑宗长老。')
            c.add('gazette', 'gz-remove', 'journal-body', f'{year}年{month}月   {name}卸任太玄剑宗长老。')
            c.add('gazette', 'gz-seen', 'journal-body', f'{year}年{month}月   {name}现身{place}。')
            c.add('gazette', 'gz-dead', 'journal-body', f'{year}年{month}月   {name}（{stage}）辞世。')
            c.add('gazette', 'gz-break-out', 'journal-body', f'{year}年{month}月   {name}出关，已入{stage}。')
            c.add('gazette', 'gz-title-dead', 'journal-body',
                  f'{year}年{month}月   接引仙使 {name}（{stage}）辞世。')
        c.add('gazette', 'gz-wendao', 'journal-body',
              f'问道录　出关的日子\n　　{name}出关，已入{stage}。本卷收得破境消息共{i + 1}则。'
              '有人问本报，何以只记出关，不记入定？前者尚有贺客为证，后者连同门也未必知道。一炉香烧尽，山外已换了几代守门人。')
        c.add('gazette', 'gz-yaowen', 'journal-body',
              f'本期要闻　飞书所载\n　　{name}现身{place}。\n　　传音符传得快，诸家所述却时有出入。'
              '本报先录可考的一笔，至于前因，待后来者携信相证。')
    # Names and stages are also covered with every stage at least once.
    for i, stage in enumerate(STAGES):
        name = names[(i * 5) % len(names)]
        c.add('gazette', 'gz-dead', 'journal-body', f'217年{i % 12 + 1}月   {name}（{stage}）辞世。')
        c.add('gazette', 'gz-break', 'journal-body', f'217年{i % 12 + 1}月   {name}破境，晋入{stage}。')
    # Every market stock list: full list, every single item and a cover over people.
    shops = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalResidents.json')['shops']
    lists = []
    for shop in shops:
        stock = [items[str(s['itemId'])]['name'] for s in shop['stock'] if str(s['itemId']) in items]
        if not stock:
            continue
        lists.append('、'.join(stock))
        if len(stock) > 1:
            lists.append('、'.join(stock[:2]))
            lists.append('、'.join(stock[len(stock) // 2:len(stock) // 2 + 3]))
        for name in stock:
            lists.append(name)
    for i, stock in enumerate(lists):
        person = names[i % len(names)]
        c.add('gazette', 'gz-stock', 'journal-body', f'217年{i % 12 + 1}月   {person}的货单载有{stock}。')
    for i, name in enumerate(names):
        stock = lists[i % len(lists)]
        c.add('gazette', 'gz-stock', 'journal-body', f'217年{i % 12 + 1}月   {name}的货单载有{stock}。')
    # ShengPing rows as the game renders them ({name} replaced with the owner name).
    sp = game / 'd_ShengPing.py.shengping.json'
    if sp.exists():
        rows = read(sp)
        values = list(rows.values()) if isinstance(rows, dict) else rows
        for i, row in enumerate(values):
            descr = (row.get('descr') or '').replace('{name}', '도우')
            if not descr:
                continue
            c.add('gazette', 'gz-shengping', 'journal-body', f'217年{i % 12 + 1}月   도우 · {descr}')
    # Headers, fixed panels and labels.
    for year, month in ((217, 11), (222, 12)):
        for sec in ('两界纪事', '破境录', '仙门风云', '高人行踪', '坊市货讯', '故人录', '万仙榜'):
            c.add('gazette', 'gz-header', 'panel', f'{year}年{month}月刊    ·    {sec}')
        c.add('gazette', 'gz-header-raw', 'journal-body', f'群 仙 录    ·    {year}年{month}月刊\n')
        c.add('gazette', 'gz-header-raw', 'panel', f'群 仙 录    ·    {year}年{month}月刊\n')
        c.add('gazette', 'gz-date', 'panel', f'{year}年{month}月')
    for s in ['万仙榜    ·    三界在世修士', '五载一卷', '依境界、生命、神识与遁速推算',
              f'下期送达  222年11月', '藏报  15  卷', '这卷道友已经取过了。若嫌往来麻烦，留张名帖，往后让灵鹤送去便是。',
              '哪家山门换了主人，哪位前辈破境出关，都记在这卷《群仙录》里。道友要捎一份么？',
              '道友的名帖还在册上。下回送报是217年11月，便是闭关百年，也少不了一卷。',
              '报匣尚空。可向客栈的报使闻星辞购报。', '群仙录送达 3 期，已收入旧卷。']:
        c.add('gazette', 'gz-fixed', 'panel', s)
    for i in range(1, 20):
        c.add('gazette', 'journal-rank', 'journal.rank', f'도우 · 第{i}名')
    c.add('gazette', 'gz-fixed', 'panel', '万仙榜    ·    三界在世修士')
    c.add('gazette', 'gz-shengping-panel', 'panel', '你的境界突破至筑基初期。')


def family_tasks(c, W, LM, NP, node, Node, Loc, items, beasts):
    # Duty title/body branches for every sect, every material and every beast.
    beast_names = [b['name'] for b in beasts]
    for sect in LM['sects']:
        nm = node[sect['node']]['name']
        deliver = f'\n交付：{Node(sect["node"])} → 宗门执事 → 宗门任务'
        c.add('tasks', 'duty-title', 'task', '宗门事务·' + nm)
        c.add('tasks', 'duty-desc', 'task', sect['doctrine'])
        mat = items[str(sect['material'])]['name']
        supply = f'交付 {mat} ×3，所得120贡献、120千灵石与12万灵石。'
        c.add('tasks', 'duty-supply', 'task', supply + deliver)
        c.add('tasks', 'duty-supply', 'action-info', supply)
        for b in beast_names:
            for done in ('', '已'):
                body = f'{done}击败：{b}，所得180贡献、180千灵石与18万灵石。'
                c.add('tasks', 'duty-hunt', 'task', body + deliver)
                c.add('tasks', 'duty-hunt', 'action-info', body)
        visits = [Node(n) for n in sect['patrol']]
        n = len(visits)
        patterns = [tuple(True if (mask >> j) & 1 else False for j in range(n)) for mask in range(1 << n)]
        for marks in patterns:
            pat = '\n'.join(('✓ ' if d else '· ') + v for d, v in zip(marks, visits))
            body = f'领取后到访：\n{pat}\n所得150贡献、150千灵石与15万灵石。'
            c.add('tasks', 'duty-patrol', 'task', body + deliver)
            c.add('tasks', 'duty-patrol', 'action-info', body)
        c.add('tasks', 'duty-finished', 'task', '本次宗务已交付。下个月可另领一项。')
        c.add('tasks', 'duty-finished', 'action-info', '本次宗务已交付。下个月可另领一项。')
        c.add('tasks', 'duty-idle', 'task',
              '每月可从采办、除患、巡守中领取一项。任务不限时，完成后回本宗执事处交付；旧胜绩和接取前的到访不计入。')
        c.add('tasks', 'duty-idle', 'action-info',
              '每月可从采办、除患、巡守中领取一项。任务不限时，完成后回本宗执事处交付；旧胜绩和接取前的到访不计入。')
        c.add('tasks', 'duty-ended', 'task', '本宗事务已结束或放弃。')
    # Quests: every row, both visit states, all real delivery targets.
    quests = W['quests'] + NP['quests']
    npc_by_node = defaultdict(list)
    for n in NP['npcs']:
        npc_by_node[n.get('homeNode')].append(n['name'])
    for q in quests:
        rows = []
        for v in q.get('visit', []):
            for prefix in ('前往：', '已到访：'):
                row = prefix + Node(v)
                rows.append(row)
                c.add('tasks', 'q-row', 'task', row)
                c.add('tasks', 'q-row', 'action-info', row)
            c.add('tasks', 'q-node', 'action-info', '已到访：' + node[v]['name'])
            c.add('tasks', 'q-node', 'action-info', '尚未到访：' + node[v]['name'])
        for bst in q.get('defeat', []):
            bn = next((b['name'] for b in beasts if b['id'] == bst), next((b['name'] for b in beasts if b['id'] == bst), str(bst)))
            for prefix in ('击败：', '已击败：'):
                rows.append(prefix + bn)
                c.add('tasks', 'q-row', 'task', prefix + bn)
                c.add('tasks', 'q-beast', 'action-info', prefix + bn)
            c.add('tasks', 'q-beast', 'action-info', '尚无胜绩：' + bn)
        if q.get('requiredHerbs', 0) > 0:
            for have in (0, 3, q['requiredHerbs']):
                row = f'万灵石：{have} / {q["requiredHerbs"]}'
                rows.append(row)
                c.add('tasks', 'q-row', 'task', row)
        if q.get('requiredItemId', 0) > 0:
            nm = items[str(q['requiredItemId'])]['name']
            for have in (0, 1, q['requiredItemCount']):
                row = f'交付丹药：{nm} {have} / {q["requiredItemCount"]}'
                rows.append(row)
                c.add('tasks', 'q-row', 'task', row)
                c.add('tasks', 'q-item', 'action-info', f'背包丹药：{nm} {have} / {q["requiredItemCount"]}')
        giver = q.get('giver')
        who = npc_by_node.get(giver) or ['当地道友']
        for person in who:
            rows.append(f'交付：{Node(giver)} → {person}')
            c.add('tasks', 'q-done', 'action-info', f'{node[giver]["name"]}·{person}：完成【{q["name"]}】。')
        for row in rows:
            pass
        giver_path = f'交付：{Node(giver)} → {who[0]}'
        c.add('tasks', 'q-row', 'task', giver_path)
        c.add('tasks', 'q-title', 'task', '仙界委托·' + q['name'])
        c.add('tasks', 'q-task', 'task', '\n'.join(rows))
        c.add('tasks', 'q-task', 'action-info', '\n'.join(rows))
        for suffix in ('（已完成）', '（交付）', '（接取）'):
            c.add('tasks', 'q-choice', 'story.choice', q['name'] + suffix)
        c.add('tasks', 'q-confirm', 'msg', f'{q["name"]}\n{q["description"]}\n奖励：{q["rewardMerit"]}千灵石')
        if q.get('requiredItemId', 0) > 0:
            nm = items[str(q['requiredItemId'])]['name']
            c.add('tasks', 'q-deliver', 'msg', f'交付{nm}×{q["requiredItemCount"]}完成此委托？')
            c.add('tasks', 'q-deliver', 'msg', f'【{q["name"]}】交付核对')
        for stage in (STAGES[0], STAGES[10], STAGES[20]):
            c.add('tasks', 'q-accept', 'msg', f'接取【{q["name"]}】？目标见任务手册。')
    if (Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/StoryPacks/SpiritMainline/mainline.json').exists():
        SM = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/StoryPacks/SpiritMainline/mainline.json')
        tail = '\n进场自动触发，取消后重进或点告示续办。'
        for st in SM['steps']:
            loc = Loc(st['scene']) if not st['scene'].startswith('$') else None
            hint = st['hint']
            if st.get('battle'):
                hint = '确认备战，击败' + st['battle']['name'] + '。'
            if loc:
                c.add('tasks', 'dir', 'task', loc + '\n' + hint + tail)
                c.add('tasks', 'dir-step', 'task', st['title'] + '\n' + loc + '\n' + hint + tail)
                c.add('tasks', 'dir-step-future', 'task', st['title'] + '\n地点：' + loc + '\n' + st['hint'])
                c.add('tasks', 'dir-pop', 'msg', '下一步：' + loc)
                c.add('tasks', 'dir-pop', 'journal.reward', '下一步：' + loc)
                c.add('tasks', 'dir-alone', 'task', loc)
                ms = st.get('minimumStage', 0)
                if ms > 0:
                    c.add('tasks', 'dir-stage', 'task', loc + '\n先修至' + STAGES[ms] + '。' + hint + tail)
            else:
                c.add('tasks', 'dir-step-future', 'task', st['title'] + '\n地点：所择宗门\n' + st['hint'])
        for h in ('返回山门核验入门记录。', '返回山门向执事复命。', '确认备战，守住东门。', '回城向沈青禾复命。'):
            c.add('tasks', 'dir-fixed', 'task', '青岚灵域 → 青岚城\n' + h + tail)
        for n in (0, 1, 2):
            c.add('tasks', 'rescue', 'task', f'青岚灵域 → 青岚城\n安置伤者（{n}/2），每处一日。' + tail)
            c.add('tasks', 'rescue-line', 'task', f'安置伤者（{n}/2），每处一日。')
        for ch in SM['chapters']:
            c.add('tasks', 'chapter', 'task', '主线·' + ch['title'])
        for b in beast_names:
            c.add('tasks', 'battle-hint', 'task', '确认备战，击败' + b + '。')
    # Campaign steps, investigations, endings and choices.
    ML = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/StoryPacks/ImmortalMainline/mainline.json')
    intro = ML['introduction']
    for ch in ML['chapters']:
        for st in ch['steps']:
            loc = Loc(st['scene'])
            if not loc:
                continue
            base = f"{intro}\n\n当前目标：{st['title']}\n地点：{loc}\n所需境界：{STAGES[st.get('minimumStage', 10)]}"
            if st.get('costHerbs', 0) > 0:
                base += f"\n需交付万灵石：{st['costHerbs']}"
            inv = st.get('investigations') or []
            if inv:
                variants = [inv]
                c.add('tasks', 'campaign', 'campaign', base + f'\n查证进度 0/{len(inv)}\n' + '\n'.join('· ' + x['label'] for x in inv))
                c.add('tasks', 'campaign', 'campaign', base + f'\n查证进度 {len(inv)}/{len(inv)}\n' +
                      '\n'.join(('✓ ' if True else '· ') + x['label'] + '：' + x.get('finding', '') for x in inv))
                for k in range(1, len(inv) + 1):
                    rows = []
                    for j, x in enumerate(inv):
                        if j < k:
                            rows.append('✓ ' + x['label'] + '：' + x.get('finding', ''))
                        else:
                            rows.append('· ' + x['label'])
                    c.add('tasks', 'campaign-inv', 'campaign', base + f'\n查证进度 {k}/{len(inv)}\n' + '\n'.join(rows))
                for x in inv:
                    c.add('tasks', 'inv-choice', 'story.choice', '查证 · ' + x['label'])
                    c.add('tasks', 'inv-choice', 'story.choice', '回看 · ' + x['label'])
            else:
                c.add('tasks', 'campaign', 'campaign', base)
            c.add('tasks', 'campaign-goto', 'story.choice', '前往目标·' + st['title'])
            for rl in st.get('realmLines') or []:
                if rl.get('choice'):
                    c.add('tasks', 'inv-commit', 'story.choice', '汇齐凭据 · ' + rl['choice'])
    endings = {str(v) for ch in ML['chapters'] for st in ch['steps'] for v in (st.get('endings') or {}).values()}
    for e in sorted(endings | {''}):
        c.add('tasks', 'campaign-end', 'campaign', f"{intro}\n\n{ML['epilogue']}\n结局：{e}")
    # Continuation drafts / chapter titles.
    for f, dn in (('SpiritMainline/continuation.draft.json', '灵界'), ('ImmortalMainlineNew/mainline.draft.json', '仙界')):
        p = Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/StoryPacks' / f
        if not p.exists():
            continue
        dr = read(p)
        for ch in dr['chapters']:
            c.add('tasks', 'chapter-draft', 'task', f"主线·{dn}·第{ch['number']}章·{ch['title']}")
            for st in ch['steps']:
                if st.get('hint'):
                    c.add('tasks', 'draft-hint', 'task', st['hint'])


def family_own(c, W, LM, NP, node, items):
    names = [n['name'] for n in NP['npcs']]
    roles = ['弟子', '长老', '掌门']
    # Sect panel: every master, settlement, building and fund branch covered.
    for home in [node[s['node']]['name'] for s in LM['sects']]:
        for master in ['暂缺'] + names[:8]:
            for settled in ('', '\n本次已结算 7 个月。'):
                for members, elders, levels, funds in ((23, 2, (3, 2, 4), 3021), (50, 5, (1, 1, 1), 30)):
                    body = ('무명\n驻地：' + home + ' → 무명\n宗主：도우\u3000门人：' + str(members) + ' / 50\n'
                            f'议事堂 {levels[0]}级\u3000传法阁 {levels[1]}级\u3000灵田 {levels[2]}级\n'
                            f'掌门：{master}\u3000长老：{elders}人\n'
                            '每月净得千灵石 135、万灵石 8。按月自动结算，跨月至多补结12个月。\n'
                            '每十年补充10名炼气、筑基弟子，总人数上限50；距离下次开山尚有 0个月。'
                            f'{settled}\n千灵石：{funds}\u3000万灵石：77')
                    c.add('own', 'own-sect', 'sect-info', body)
    for nm in names:
        for role in roles:
            info = (f'{nm} · {role}\n掌门统筹宗务，每月增加20千灵石；每位长老每月增加5千灵石，'
                    '并提高宗内静修所得2%，传法加成最多计5位长老。玩家保留宗主权柄，可随时任免。')
            c.add('own', 'own-member-info', 'action-info', info)
            c.add('own', 'own-member-dead', 'story.choice', nm + '（已离世）')
    for i, nm in enumerate(names):
        for role in roles:
            for stage in (STAGES[10 + (i + len(role)) % 18], STAGES[(i * 3) % len(STAGES)]):
                c.add('own', 'own-member', 'story.choice', f'{nm} · {role} · {stage}')
    for rank in RANKS:
        c.add('own', 'own-member-dead', 'story.choice', f'외부 · {rank}')
    # Affiliations from both realms and player-founded sect branches.
    sects = [node[s['node']]['name'] for s in LM['sects']]
    for i, sect in enumerate(sects):
        for rank in RANKS:
            c.add('own', 'own-affil', 'action-info',
                  f'灵界：{sect} · {rank}\n本宗贡献 {i * 31}\n\n仙界：未加入\n\n自建宗门：未建立\n\n'
                  '灵界、仙界各可加入一个宗门；自建宗门独立保留。职位、俸禄、宗务与贡献分别计算。')
            c.add('own', 'own-affil', 'action-info',
                  f'灵界：未加入\n\n仙界：{sect} · {rank}\n本宗贡献 {i * 31}\n\n自建宗门：未建立\n\n'
                  '灵界、仙界各可加入一个宗门；自建宗门独立保留。职位、俸禄、宗务与贡献分别计算。')
    for owned in ('未建立', '무명'):
        c.add('own', 'own-affil-own', 'action-info',
              f'灵界：未加入\n\n仙界：未加入\n\n自建宗门：{owned}\n\n'
              '灵界、仙界各可加入一个宗门；自建宗门独立保留。职位、俸禄、宗务与贡献分别计算。')
    for s in ('邀请故交\n好感达到140（信赖）的普通NPC可免费入宗。剧情人物、受邀同行及任务锁定者不在此列。\n'
              '当前没有符合条件的故交。也可赠礼增进好感后，在原版人物交互面板点击“邀请入宗”。',
              '闭关三十日，依当前主修功法与传法阁，预计获得修为 1,234,567,890。',
              '将所有悟道类别的经验补足至当前游戏设定的上限。已学悟道天赋与加点保持原样，经验已满时不再增加。\n首次参悟的100悟道点已领取。'):
        c.add('own', 'own-fixed', 'action-info', s)
    for s in ('各类悟道经验已臻圆满。', '各类悟道经验已满。', '各类悟道经验已满。悟道点 +100。'):
        c.add('own', 'own-fixed', 'msg', s)


def family_advancement(c, W, LM, NP, items, craft, legacy, imm_items, node, monsters):
    names = [x['name'] for x in legacy['items']][:80] + [x['name'] for x in craft['recipes']][:40]
    names = list(dict.fromkeys(names))
    # Item advancement panel / confirmation with real names and size branches.
    for target in ('灵阶', '仙阶', '原阶'):
        for st in ('可进阶', '需达到真仙初期。'):
            for k in (1, 2, 3, 7, 9, 12):
                for start in (0, 13, 37):
                    parts = [f'{names[(start + j * 7) % len(names)]} ×{(j * 3) % 9 + 1}' for j in range(k)]
                    full = '、'.join(parts)
                    cut = full if len(full) <= 75 else full[:75] + '…（确认时查看完整清单）'
                    c.add('advancement', 'adv-cost-long', 'panel', st + '\n' + cut)
                    c.add('advancement', 'adv-confirm-list', 'msg',
                          f'将「续命丹」×{k} 提升为{target}，消耗{full}？')
                    if len(full) <= 75:
                        c.add('advancement', 'adv-cost-short', 'panel', st + '\n' + full)
    for a, b in itertools.product(('原阶', '灵阶', '仙阶'), repeat=2):
        c.add('advancement', 'adv-rank', 'panel', a + '  →  ' + b)
    for status in ('材料不足', '可进阶', '需达到真仙初期。'):
        for req in ('七品以上妖兽材料 · 灵韵2', '十品以上妖兽材料 · 灵韵32'):
            for qty in (1, 3, 9):
                c.add('advancement', 'adv-cost', 'panel', status + f'\n{req} ×{qty}份')
            c.add('advancement', 'adv-confirm', 'msg', f'将「续命丹」×3 提升为仙阶，消耗{req} ×3份？')
    for rank in ('灵阶', '仙阶'):
        for filt in ('可进阶', '全部'):
            c.add('advancement', 'adv-materials', 'panel',
                  f'目标：{rank}\u3000筛选：{filt}\n可用灵韵：灵阶 12（每件2）\u3000仙阶 64（每件32）；优先消耗低品材料')
    c.add('advancement', 'adv-empty', 'panel', '背包中没有可进阶的原版丹药。')
    c.add('advancement', 'adv-empty', 'panel', '背包中没有可进阶的原版法宝。')
    for g, e in zip(["七品", "八品", "九品", "十品", "十一品", "十二品", "十三品", "十四品", "十五品"],
                    [2, 4, 8, 16, 32, 64, 128, 256, 512]):
        for n in (1, 3, 12):
            c.add('advancement', 'adv-grade', 'panel', f'{g}材料：{n}份，每份灵韵{e}')
    c.add('advancement', 'adv-overview', 'msg',
          '可用灵韵：灵阶 12（每件2）\u3000仙阶 64（每件32）；优先消耗低品材料\n' +
          '\n'.join(f'{g}材料：3份，每份灵韵{e}' for g, e in zip(
              ["七品", "八品", "九品", "十品", "十一品", "十二品", "十三品", "十四品", "十五品"],
              [2, 4, 8, 16, 32, 64, 128, 256, 512])))
    for q in (1, 3, 12):
        c.add('advancement', 'adv-qty', 'panel', f'进阶数量：{q} / 背包 12')
    # Tiers and quality branches.
    for t in TIERS:
        for g in ('', '下品', '中品', '上品'):
            c.add('advancement', 'quality', 'registered-display', t + g)
    # Existing item/legacy descriptions as displayed by the add-on.
    for row in items.values():
        if row.get('desc') and row.get('type') in (0, 1, 2, 5, 6, 8):
            if row['type'] in (6, 8):
                c.add('advancement', 'temper', 'registered-display',
                      row['desc'] + '\n仙界淬炼至六品药力／材料能量，保留原有属性。')
            elif row['type'] == 5:
                c.add('advancement', 'adv-desc-pill', 'registered-display',
                      '原阶效果：' + row['desc'] + '\n本品进阶：\n丹毒：原值的50%')
            else:
                c.add('advancement', 'adv-desc-gear', 'registered-display',
                      '原阶效果：' + row['desc'] + '\n本品进阶：\n法宝伤害：120 → 240')
    for p in legacy['items']:
        if p['type'] == 5 and p.get('description'):
            c.add('advancement', 'legacy-pill', 'msg', '服用' + p['name'] + '：' + p['description'])
    for row in imm_items['items']:
        if row.get('kind') in ('cultivation', 'restore', 'detox'):
            amt = row.get('amount', 0)


def family_other(c, W, LM, NP, items, node, Node, Loc):
    maps = LM['maps']
    # Grid cells from every map event.
    for m in maps:
        grid = m.get('grid') or {}
        for ev in grid.get('events', []):
            kind = {'battle': '兽', 'treasure': '宝', 'rest': '憩'}.get(ev.get('kind'), '碑')
            for prefix in (kind + '\n', '✓ ', ''):
                c.add('grid', 'grid-cell', 'panel', prefix + ev['name'])
                c.add('grid', 'grid-cell-msg', 'msg', prefix + ev['name'])
        for s in ('● 你', '？', '出口', '·'):
            c.add('grid', 'grid-mark', 'panel', s)
    for m in maps:
        nm = m.get('name') or node.get(m.get('node'), {}).get('name', '')
        n = node.get(m.get('node'), {})
        dom = next((d for d in W['domains'] if d['id'] == n.get('domain')), {})
        if nm:
            c.add('other', 'place', 'panel', ('灵界·' if dom.get('kind') == 'spirit' else '仙界·') + nm)
    # NPC cards.
    for nm in ('气血', '灵体', '仙体', '大道本源'):
        for v in ('123456789012', '15万'):
            c.add('other', 'card', 'npc.card', f'{nm}上限：{v}')
            c.add('other', 'card', 'npc.card', f'{nm}：{v}')
    for race in ('鬼', '魔', '妖', '人', '未知'):
        c.add('other', 'card', 'npc.card', f'种族：{race}    性别：女')
        c.add('other', 'card', 'npc.card', f'种族：{race}族    性别：男' if race != '未知' else '种族：未知    性别：男')
    for rel in ('道侣', '师父', '徒弟', '结义', '相识'):
        for xg in ('正道', '邪道'):
            c.add('other', 'card', 'npc.card', f'好感：120    关系：{rel}    性格：{xg}')
    for idt in ['驻地道友', '散修'] + RANKS + ['掌门', '弟子']:
        c.add('other', 'card', 'npc.card', f'身份：{idt}    标签：修士')
    titles = sorted({n.get('title', '') for n in NP['npcs'] if n.get('title')})[:25]
    for act in ['引路与城中联络', '主持拍卖', '照看商铺'] + titles:
        c.add('other', 'card', 'npc.card', f'行动：{act}    状态：正常')
    for st in STAGES[1:]:
        c.add('other', 'card', 'npc.card', '境界：' + st)
    c.add('other', 'card', 'npc.card', '年龄：312年    寿元：5000年')
    c.add('other', 'card', 'npc.card', '资质：88    悟性：91')
    c.add('other', 'card', 'npc.card', '遁速：1.2万    神识：3400')
    c.add('other', 'card', 'npc.card', '灵根：金10  木15  水30  火20  土25')
    c.add('other', 'card', 'npc.card', '灵根：未知')
    # Auctions.
    for a in LM['auctions']:
        sch = '每年' if a['intervalYears'] == 1 else f'每隔{a["intervalYears"]}年'
        for tail in ('本届已结束，可等候下一届。', '本届正在开拍。', '尚未到开拍日期。'):
            c.add('other', 'auction', 'action-info',
                  f'{sch}，于{a["month"]}月1日至28日开拍，每届可参加一次。\n入场费{a["fee"] * 1000}灵石，可寄卖3件拍品。\n按原版灵石竞价与结算。\n{tail}')
        c.add('other', 'auction-wait', 'story.choice', '等候开拍 · 12日')
    # Production catalogue.
    prod = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalProduction.json')
    II = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalItems.json')
    tiers = {t['id']: t['name'] for t in II['tiers']}
    craft = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalCrafting.json')
    legacy = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalLegacy.json')
    defs = {}
    for group in (craft['items'], craft['furnaces'], craft['recipes'], II['items'], legacy['items']):
        for x in group:
            if isinstance(x, dict) and 'id' in x and 'name' in x:
                defs[x['id']] = x
    def mat(i):
        return defs[i]['name'] if i in defs else items[str(i)]['name'] if str(i) in items else str(i)
    for src in prod['sources']:
        live = [i for i in src['items'] if i not in (9903901, 9903902)]
        caption = f"{src['label']} · {len(live)}种"
        c.add('other', 'prod-source', 'story.choice', caption)
        c.add('other', 'prod-source-cd', 'story.choice', caption + f"（尚需{src['cooldownDays']}日）")
        c.add('other', 'prod-info', 'action-info',
              src['label'] + '\n材料与秘籍直接放入背包。每次可选择一种；同一地点、同类活动共享冷却。')
        for tier in sorted({defs.get(i, {}).get('tier', 4) for i in live}):
            n = sum(1 for i in live if defs.get(i, {}).get('tier', 4) == tier)
            c.add('other', 'prod-tier', 'story.choice', f"{tiers.get(tier, '天阶')} · {n}种")
        for i in live:
            nm = mat(i)
            stage = STAGES[defs.get(i, {}).get('minimumStage', 10)]
            c.add('other', 'prod-item', 'story.choice', f'{nm} ×{src["count"]}')
            c.add('other', 'prod-item-need', 'story.choice', f'{nm} ×{src["count"]}（需{stage}）')
            c.add('other', 'prod-confirm', 'msg',
                  f"取得{nm}×{src['count']}\n耗时{src['days']}日，千灵石{src['merit']}；此项活动完成后休养{src['cooldownDays']}日。")
            c.add('other', 'prod-done', 'msg', f'已取得{nm}×{src["count"]}。')
    c.add('other', 'prod-open', 'action-info', '此处可按目录收取仙材、誊录秘籍。各项活动分别休养，冷却保存在存档中。')
    for furnace in craft['furnaces']:
        name = furnace['name']
        c.add('other', 'forge-choice', 'story.choice', '锻造' + name)
        c.add('other', 'forge-care', 'story.choice', f'养护{name} · 耐久37')
        ing = '、'.join(f'{mat(i)}×{n}' for i, n in zip(furnace['ingredients'], furnace['counts']))
        c.add('other', 'forge-confirm', 'msg',
              f"{name} · {tiers[furnace['tier']]}\n容量{furnace['capacity']}，耐久100。\n{ing}，另需{furnace['merit']}千灵石；耗时7日。")
    # Residences.
    res = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.ImmortalResidences.json')
    for inn in res['inns']:
        c.add('other', 'inn', 'story.choice', inn['name'] + '·租房与休憩')
        c.add('other', 'inn', 'story.choice', inn['name'] + '·租房与休憩')
        for days in (1, 29, 30):
            c.add('other', 'inn-room', 'action-info',
                  f'{inn["name"]}\n客房每月{inn["monthlyPrice"]}灵石；余下{days}日。\n'
                  '租住后可休息、闭关修炼、参悟功法神通与突破。租期随世界时间流逝，离店后仍计时；可按月续租。')
    for cave in res['caves']:
        wild = bool(cave.get('guard'))
        c.add('other', 'cave-choice', 'story.choice', cave['name'] + ('·探访洞府' if wild else '·洞府地契'))
        c.add('other', 'cave-confirm', 'msg',
              f'开辟{cave["name"]}并立下洞府地契？' if wild else f'支付{cave["price"]}灵石，购置{cave["name"]}？')
        c.add('other', 'cave-open', 'msg', '开辟洞府（需勘察并击败守兽）')
    # Techniques.
    RT = read(Path(os.environ['XJ_DATA_FOR_ASSEMBLY']) / 'raw_mod/config/XianTi.RealmTechniques.json')
    defs_t = [(x['technique'], x['ability']) for x in RT['realms'] + RT['additional']]
    def lv(mx, l):
        return mx * l * 20 // 100
    for t, a in defs_t:
        for l in range(1, 6):
            lst = []
            if t.get('incomingDamageReductionPercent', 0) > 0:
                lst.append(f"受到的伤害降低{lv(t['incomingDamageReductionPercent'], l)}%")
            if t.get('outgoingDamageBonusPercent', 0) > 0:
                lst.append(f"高阶神通伤害提高{lv(t['outgoingDamageBonusPercent'], l)}%")
            if t.get('recoveryBonusPercent', 0) > 0:
                lst.append(f"高阶神通气血与仙体回复提高{lv(t['recoveryBonusPercent'], l)}%")
            if t.get('passiveBuff', 0) > 0:
                pe = t.get('passiveElement', -1)
                el = '任意' if pe < 0 else '金木水火土剑'[pe] + '系'
                pb = t['passiveBuff']
                who = '敌方' if pb in (1, 2, 9) else '自身'
                lst.append(f"施展有灵气消耗的{el}神通后，{who}获得【{t['passiveName']}】×{(l + 1) // 2}（本功法最多补至{3 if pb == 15 else 32}层；同状态功法取最高值；原版神通同样生效）")
            c.add_level('tech', t, l, f"第{l}层。主修修炼速度：{t['cultivationSpeedPerLevel'] * l}/月。装备后{'；'.join(lst)}。同类功法加成取最高值。")
            for mode in (0, 1, 2):
                def F(n):
                    if mode == 0: return str(n)
                    if mode == 1: return f'{n:,}'
                    return str(n) if abs(n) < 100000000 else (f'{n / 100000000:.2f}').rstrip('0').rstrip('.') + '亿'
                lst = []
                if a.get('damage', 0) > 0: lst.append(f"造成{F(lv(a['damage'], l))}点高阶伤害")
                if a.get('healAmount', 0) > 0: lst.append(f"恢复{F(lv(a['healAmount'], l))}点气血")
                if a.get('restoreXianTiAmount', 0) > 0: lst.append(f"恢复{F(lv(a['restoreXianTiAmount'], l))}点仙体")
                if a.get('flowBuff', 0) > 0:
                    lst.append(f"按施法前{'敌方' if a['flowBuff'] <= 2 else '自身'}【{a['flowName']}】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数")
                c.add_level('ability', a, l,
                      f"第{l}层。{'；'.join(lst)}。消耗{a.get('auraCost', 0)}点{'金木水火土'[a.get('auraElement', 0)]}灵气。" + ('每回合限用一次。' if a.get('oncePerTurn') else ''))
        c.add('other', 'inherit', 'story.choice', '功法·' + t['name'])
        c.add('other', 'inherit', 'story.choice', '功法·' + t['name'] + '（已领悟）')
        c.add('other', 'inherit', 'story.choice', '神通·' + a['name'])
        c.add('other', 'inherit', 'story.choice', '神通·' + a['name'] + '（已领悟）')
        c.add('other', 'learn', 'msg', '领悟《' + t['name'] + '》，可在功法/神通界面装备。')
        c.add('other', 'learn', 'msg', '领悟《' + a['name'] + '》，可在功法/神通界面装备。')
    # Misc strings from the display paths.
    for s in ('已完成：领取俸禄。', '确认领取俸禄', '收入 12000灵石', '支付 3000灵石', '交易数量过大',
              '点击修缮 · 12,000 灵石', '点击进入', '仙体 1.2亿/1.5亿\n气血 12000/15000',
              '1 / 3　共 30 项', '120 积分', '丹药　品质 5　物品ID 5502', '点击修缮 · 12,000 灵石',
              '已将剧情判定境界设为炼气初期。真实修为、属性与战斗能力没有改变；重新进入剧情后生效。',
              '已恢复真实境界判定。重新进入剧情后生效。', '自定义音乐：开', '自定义音乐：关',
              '纪元NPC重建进度：3/40', '1 / 3　共 30 项', '下一道：金　　已接引 2 / 5　　误引 0 / 3',
              '灵气供给 <color=#99d0d1>75(50+25)</color>/月', '灵气供给 <color=#99d0d1>50</color>/月',
              '剩3年4月', '剩7月', '气血+250、修炼速度+16%\n战斗初始灵气数+1',
              '气血+270、修炼速度+18%\n战斗初始灵气数+2'):
        route = 'panel'
        if s.startswith('已完成') or s.startswith('确认'):
            route = 'msg' if s.startswith('已完成') else 'story.choice'
        c.add('other', 'misc', route, s)
        if route == 'panel':
            c.add('other', 'misc-panel', 'panel', s)


def ui_requirements():
    groups = json.loads(Path(__file__).with_name('ui-sites.json').read_text())
    sites = {}
    for hooks, entries in groups.items():
        for site, digest in entries.items():
            if site in sites:
                raise ValueError('Duplicate UI review: ' + site)
            sites[site] = (digest, hooks)
    # Seal the reviewed producer -> consumer edges independently of line SHA.
    # Changing even one site to another *installed* hook requires a new review.
    edges = '\n'.join(sorted(f'{k} {h}' for k, (_, h) in sites.items()))
    if sha(edges) != 'b49f793b3205f2fd861a8bfad8e06d80358a3a35a7bd515858b54003c065adbb':
        raise ValueError('UI producer/consumer mapping drift')
    return sites


def ui_contract():
    return ui_requirements(), set(read(Path(os.environ['XJ_UI_BINDINGS'])))


def display_route(site, hooks, route, bindings):
    """Renderer selected at the consumer, not by the nearest source literal."""
    hook = hooks.split()[0]
    line = int(site.split(':')[1])
    if hook.startswith(('CoreSites:', 'WorldSites:')):
        choices = [r for r in ('msg', 'panel') if hook + '/' + r in bindings]
        if not choices:
            raise ValueError('Missing sink renderer: ' + hook)
        return route if route in choices else choices[0]
    if site in {'XianTi.HeTi.decompiled.cs:' + str(n) for n in (32089, 32486, 33915, 34019)}:
        if hook != 'PanelHooks.AbilityButton:CreateButton':
            raise ValueError('Wrong Row consumer: ' + site)
        return 'ability-row'
    if hook.startswith('WorldUiHooks.ArtLabel:'):
        return 'msg' if line in (1227, 1297) else 'panel'
    if hook.startswith('WorldUiHooks.PressLabel:'):
        return 'journal.rank' if line == 40024 else 'panel'
    if hook.startswith('SaveDisplayHooks.Draw:'):
        return 'panel' if 'WorldUiHooks.PressLabel:Label' in hooks and route == 'panel' else 'journal-body'
    if hook.startswith('StoryHooks.BeforePages:'):
        return route if route in ('sect-info', 'campaign') else 'action-info'
    if hook.startswith('StoryHooks.Choice:'):
        return 'story.choice'
    if hook.startswith('TaskHooks.'):
        return 'task'
    if hook.startswith('WorldUiHooks.BattleName:'):
        return 'battle-tip' if line == 6172 else 'battle-caption'
    if hook.startswith(('ToolTipsMag:', 'YSGame.TuJian.')):
        return 'registered-display'
    if hook.startswith('GUIPackage.'):
        return 'realm'
    if hook.startswith('PanelFragments:'):
        return 'panel'
    return {
        'PanelHooks.AbilityLabel': 'panel',
        'PanelHooks.Label': 'panel', 'PanelHooks.BeastLabel': 'panel',
        'PanelHooks.EntryState': 'panel', 'WorldUiHooks.LawStatus': 'msg',
        'WorldUiHooks.BodyLoss': 'msg', 'WorldUiHooks.Auction': 'msg',
        'WorldUiHooks.Card': 'npc.card',
        'WorldUiHooks.Thought': 'insight', 'WorldUiHooks.ThoughtDetail': 'insight',
        'WorldUiHooks.RetreatTime': 'insight', 'WorldUiHooks.Site': 'ImmortalLocalMaps.name',
        'StoryHooks.Speech': 'honorific', 'PresentationHooks.PuzzleLabel': 'panel',
        'RegistrationHooks.Condition': 'panel', 'XianTiMod.XianTiUi': 'panel',
    }[hook.split(':')[0]]


def discover_sites(data):
    """Every Han string-assembly line in the decompiled DLC sources.

    Only the reviewed config/identifier/predicate evidence is exempt; every other
    line is a display obligation and cannot be exempted by a keyword.
    """
    dec = data / 'decompiled'
    review = json.loads(Path(__file__).with_name('review.json').read_text())['synthetic']
    rev_internal = {s for v in review.values() if v.get('consumer') == 'config/identifier/predicate'
                    for s in v['lines']}
    reviewed = ui_requirements()
    out = []
    modules = {p: p.read_text() for p in sorted(dec.glob('XianTi*/*.cs'))}
    for p, source in modules.items():
        lines = source.splitlines()
        for i, line in enumerate(lines, 1):
            # Include the two non-concatenating selectors behind dynamic widgets.
            selector = p.name == 'XianTi.HeTi.decompiled.cs' and i in (6172, 33915)
            if not selector and (not HAN.search(line) or not re.search(r'\+|\.Format\(|\.Concat\(|\.Join\(|\$"', line)):
                continue
            if re.search(r'Log(Error|Info|Warning|Debug)|throw new |modLog|\.LogWarning|\.LogError', line):
                continue
            key = p.name + ':' + str(i)
            digest, hooks = reviewed.get(key, (None, ''))
            internal = key in rev_internal or (hooks.startswith('internal:') and sha(line.strip()) == digest)
            if internal and hooks == 'internal:craft-api':
                # Two public overloads and one forwarding call, no in-scope consumer.
                internal = (sum(s.count('TryCraft') for s in modules.values()) == 3 and
                            lines[6686].strip() == 'public static bool TryCraft(Avatar player, int recipeId, out string message)' and
                            lines[6689].strip() == 'return TryCraft(player, recipeId, immortalRecipe != null && immortalRecipe.MinimumStage >= 16, out message);' and
                            lines[6692].strip() == 'public static bool TryCraft(Avatar player, int recipeId, bool immortalRealm, out string message)')
            if internal and hooks == 'internal:teleport-success':
                # H:33920 only calls SetStatus on failure. The success-only
                # destination is not the NPC destination list (H:32089).
                # H:33859 also closes without displaying TryTeleport success.
                flow = '\n'.join(lines[32108:32282] + lines[32368:32418] +
                                 lines[33852:33868] + lines[33916:33930])
                internal = (sha(flow) == 'e103942d11343df361e1815db0ebb63b7a7243b44a45793ab19b4668ed4d9b38'
                            and sum(s.count('TryTeleport(') for s in modules.values()) == 3
                            and sum(s.count('TryTeleportToNpc') for s in modules.values()) == 2
                            and sum(s.count('TryFindNpcDestination') for s in modules.values()) == 3)
            if internal and hooks == 'internal:journal-preamble':
                # Print persists the header, Draw selects only the section body.
                flow = '\n'.join(lines[39120:39149] + lines[39979:40012] + lines[40507:40512])
                internal = (sha(flow) == '17b7f17baa1fd6d32067ab7f2d7ee50b31479b5b6070cfebae2a7935680c3a81'
                            and source.count('book.Print(') == source.count('book.Books.TryGetValue(') == 1)
            if internal and hooks.startswith('internal:unused-private:'):
                token = hooks.split(':')[-1]
                declaration = {'PillDescription': (2007, 'private const string PillDescription = '),
                               'FormatNumber': (5973, 'private static string FormatNumber(long value)')}.get(token)
                internal = bool(declaration and len(lines) >= declaration[0] and
                                lines[declaration[0]-1].strip().startswith(declaration[1]) and
                                sum(len(re.findall(r'\b' + re.escape(token) + r'\b', s))
                                    for s in modules.values()) == 1)
            out.append((key, line.strip(), 'internal' if internal else 'display'))
    return out


def coverage_for(line, status, texts):
    segs = sitegen.segments(line)
    # PassiveText indexes one element, never the whole alphabet (X:20605).
    # Demand the actual displayed branches, including the unrestricted case.
    if line == 'string text = ((d.PassiveElement < 0) ? "任意" : ("金木水火土剑"[d.PassiveElement] + "系"));':
        segs = ['任意'] + [element + '系' for element in '金木水火土剑']
    # Journal.Observe compares title to 无; it never prints the sentinel.
    # Pin both full expressions and require evidence of BOTH outcomes, plus
    # the separately rendered section title. Never suppress 无 globally.
    journal = {
        '5a6b9f5683df2ded2eee2312c1fd1b3e3548e058d9f1e128522637498930ed72': ['拜入青莲仙宗。', '拜入青莲仙宗，任长老。'],
        '6d1dc2a87f55c48f90524504c68614aa73efb28471d05d7f1f045024072c728b': ['卸任青莲仙宗长老。', '改任青莲仙宗掌门。'],
    }
    if sha(line) in journal:
        segs = ['两界纪事', *journal[sha(line)]]
    missing = [seg for seg in segs if not any(seg in text for text in texts)]
    if status == 'internal':
        coverage = 'internal'
    elif not texts or missing:
        coverage = 'uncovered'
    else:
        coverage = 'covered'
    return segs, missing, coverage


def coverage_gate(sites):
    return [s for s in sites if s.get('status') == 'display' and
            (s.get('coverage') != 'covered' or s.get('ui') != 'bound')]


def extract_sites(data, meta_rows, results):
    """A display site is covered only by generated inputs attributed to that site
    whose texts contain every literal branch of the source expression."""
    by_site = defaultdict(list)
    requirements, bindings = ui_contract()
    routes = defaultdict(set)
    for row, rendered in zip(meta_rows, results, strict=True):
        if len(row) < 5 or not row[4]:
            continue
        key = row[4]
        hooks = requirements.get(key, ('', ''))[1]
        if not hooks or hooks.startswith('internal:'):
            continue
        if row[2] != display_route(key, hooks, row[2], bindings):
            continue
        if row[2] == 'ability-row':
            # A bare location or suffix can pass a generic formatter, but the
            # actual prefix sees only the full CreateButton("Row", label).
            marker = '　绑定 ' if key.endswith(':34019') else '　['
            prefix, sep, _ = row[3].partition(marker)
            if not sep or not re.fullmatch(r'[0-9]+　.+', prefix) or not isinstance(rendered, str) or not rendered.startswith(prefix):
                continue
        if classify_row(row, rendered)[0] == 'complete':
            by_site[key].append(row[3])
            routes[key].add(row[2])
    sites = []
    for key, line, status in discover_sites(data):
        texts = by_site.get(key, [])
        segs, missing, coverage = coverage_for(line, status, texts)
        digest, hooks = requirements.get(key, (None, ''))
        required = hooks.split()
        ui = ('internal' if status == 'internal' else 'unreviewed' if not required else
              'drift' if digest != sha(line) else 'unbound' if set(required) - bindings or not texts else 'bound')
        if 'SaveDisplayHooks.Draw:Draw WorldUiHooks.PressLabel:Label' == hooks and routes[key] != {'panel', 'journal-body'}:
            ui = 'unbound'
        sites.append({'site': key, 'status': status, 'digest': sha(line),
                      'ui': ui, 'required_hooks': required, 'replayed': sorted(routes[key]),
                      'segments': segs, 'generated_inputs': len(texts),
                      'missing_literals': missing, 'coverage': coverage})
    return sites


def fragments_of(source, rendered):
    if not rendered or rendered == source:
        return [source]
    parts = []
    for line in source.split('\n'):
        row = line.strip()
        if not row or not HAN.search(row):
            continue
        if row in rendered:
            parts.append(row)
            continue
        chars = set(HAN.findall(row))
        if chars and sum(1 for c in chars if c in rendered) >= max(1, (len(chars) * 2 + 2) // 3):
            parts.append(row)
    return parts or [source]


def write_queues(work, version, failures):
    root = ROOT
    qdir = Path(os.environ.get('XJ_QUEUE_DIR', str(root / '.local/kopatch-queue')))
    qdir.mkdir(parents=True, exist_ok=True)
    consumer = {'panel': 'Text/TMP label or panel', 'action-info': 'story information page',
                'sect-info': 'sect information page', 'campaign': 'campaign journal',
                'msg': 'UIPopTip / NativeConfirmation', 'story.choice': 'USelectBox choice',
                'task': 'task hook / task panel', 'journal-body': 'QunXianLu Press / Books journal',
                'journal.reward': 'UIPopTip message', 'journal.rank': 'QunXianLu Press rank',
                'registered-display': 'registered item/technique display', 'npc.card': 'NPC card rows',
                'realm': 'realm technique display', 'finished': 'finished result text',
                'item-error': 'item error message'}
    untranslated = {}
    for status, fam, tag, route, source, rendered in failures:
        if fam == 'regression' and not str(tag).startswith('real2:'):
            continue
        for frag in fragments_of(source, rendered):
            if not HAN.search(frag):
                continue
            key = tag + '#' + sha(source)[:12]
            entry = {
                'id': sha(frag + '|' + route)[:16],
                'source': frag,
                'key': key,
                'route': route,
                'consumer': consumer.get(route, route),
                'context': route,
                'family': fam,
                'source_sha256': sha(frag),
                'input_sha256': sha(source),
                'status': status,
            }
            untranslated.setdefault(entry['id'], entry)
    with (qdir / 'xianjie-v021-untranslated.jsonl').open('w') as f:
        for entry in sorted(untranslated.values(), key=lambda x: (x['family'], x['source'])):
            print(json.dumps(entry, ensure_ascii=False), file=f)
    # Terminology repolish queue from reviewed workbatches and emitted pattern text.
    repolish = {}
    wb = root / 'localization/workbatches'
    rows = []
    if wb.exists():
        for path in sorted(wb.glob('*.json')):
            rows.extend(read(path))
    def put(issue, key, zh, ko, context, route='panel', consumer_text='display string'):
        if not zh or not ko:
            return
        ident = sha(issue + '|' + key)[:16]
        repolish[ident] = {'id': ident, 'key': key, 'source': zh,
                           'source_sha256': sha(zh), 'current_ko': ko,
                           'issue': issue, 'context': context, 'route': route,
                           'consumer': consumer_text}
    for r in rows:
        zh, ko, key, ctx = r.get('zh', ''), r.get('ko', ''), r.get('key', ''), r.get('context', '')
        # Glossary: 交付 item -> 납품, 宗务/task -> 보고; 进阶 -> 진급, 晋升 -> 승급; 掌门 -> 장문.
        is_sect = bool(re.search(r'宗务|任务|委托', zh))
        is_goods = (not is_sect) and bool(re.search(r'丹药|灵石|材料|药资|仙元|药材|物资|核对|条件|交付[:：]|交付 ', zh))
        if (is_goods and '완료 보고' in ko) or (is_sect and '납품' in ko and '보고' not in ko):
            put('terminology: delivery (납품 vs 완료 보고)', key, zh, ko, ctx)
        bad_promotion = (('进阶' in zh and '진급' not in ko and '승급' in ko) or
                         ('晋升' in zh and '승급' not in ko and '진급' in ko) or
                         (('提升' in zh or '升任' in zh) and ('진급' in ko or '승급' in ko)))
        if bad_promotion:
            put('terminology: promotion (승급 vs 진급)', key, zh, ko, ctx)
        if '掌门' in zh and '장문인' in ko:
            put('terminology: sect master (장문인 vs 장문)', key, zh, ko, ctx)
        if '主线酬谢' in zh and '주선 보상' not in ko:
            put('terminology: mainline reward (主线酬谢 → 주선 보상)', key, zh, ko, ctx)
        if '화진교을' in ko:
            put('grammar: particle (화진교을 → 화진교를)', key, zh, ko, ctx)
        if '诸宗共守' in zh and '제종 공수' not in ko:
            put('terminology: faction ending (诸宗共守 → 제종 공수)', key, zh, ko, ctx)
    with (qdir / 'xianjie-v021-repolish.jsonl').open('w') as f:
        for entry in sorted(repolish.values(), key=lambda x: (x['issue'], x['key'])):
            print(json.dumps(entry, ensure_ascii=False), file=f)
    from kopatch_input import export_queues
    converted = export_queues(qdir, 'xianjie-v021')
    print('queue', len(untranslated), 'untranslated', len(repolish), 'repolish',
          'kopatch', converted)


# real2.py's tags are not uniformly valid (X:15492 also includes 万).
# Only admit reviewed producer/route pairs; verify the parallel input files.
REAL_SITES = {
    ('X:1641', 'msg'), ('X:13905', 'panel'), ('H:544', 'msg'), ('H:591', 'msg'),
    ('H:605', 'msg'), ('H:610', 'msg'), ('H:9603', 'panel'), ('H:20353', 'action-info'),
    ('H:32089', 'panel'),
}


def real_site(meta, route, text):
    if (meta['route'], meta['text']) != (route, text):
        raise ValueError('real2 input/metadata drift')
    tag = meta['site']
    if (tag, route) not in REAL_SITES:
        return ''
    module, line = tag.split(':')
    return ('XianTi' if module == 'X' else 'XianTi.HeTi') + '.decompiled.cs:' + line


def runtime_cases(c, data):
    # HookProbe examples, numeric branches and opaque slots; no saved user data.
    def sample(line, route, text, core=False):
        site = ('XianTi' if core else 'XianTi.HeTi') + '.decompiled.cs:' + str(line)
        c.add_site('runtime', site, route, text, site)

    world_lines = (data / 'decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs').read_text().splitlines()
    flow = '\n'.join(world_lines[32055:32105] + world_lines[32481:32498] + world_lines[33843:33859] +
                     world_lines[33910:33919] + world_lines[34316:34323] + world_lines[34382:34386])
    if sha(flow) != 'e90da9c0f4c154433aac84e7d824c83008967779d6a4946578649ea1ada653b1':
        raise ValueError('Destination Row call path drift')
    for tip in sitegen.segments(world_lines[6171]):
        sample(6172, 'battle-tip', tip)
    for kind, place in [('大地图', '大地图节点12'), ('大地图', '宁州'), ('场景', '宁州'), ('副本', '宁州 · 节点12')]:
        row = f'1024　홍길동 · 도우　[{kind}] {place}'
        sample(33915, 'ability-row', row)
        if kind == '副本':
            sample(32089, 'ability-row', row)
        if place.startswith('大地图节点'):
            sample(32486, 'ability-row', row)
    for marker in ('完整快照', '旧记录'):
        sample(34019, 'ability-row', f'1024　홍길동　도우　绑定 12　[{marker}]')
    sample(39153, 'panel', '217年3月刊    ·    两界纪事')
    sample(30420, 'journal-body', '217年3月   홍길동拜入青莲仙宗，列为外门弟子。')
    for race, sex in (('妖族', '公'), ('妖族', '母')):
        sample(6462, 'npc.card', f'种族：{race}    性别：{sex}')
    sample(39153, 'journal-body', '217年3月   홍길동拜入青莲仙宗。')
    # X:8161 calls Bag/MiJiItem.cs:227–235 for the three valid PinJie values.
    tiers = read(data / 'raw_mod/config/XianTi.ImmortalItems.json')['tiers']
    for tier, grade in itertools.product([t['name'] for t in tiers] + ['天阶'], '下中上'):
        for n in (7951, 8161, 8175, 8576, 19670):
            if n != 19670 or grade != '中':
                sample(n, 'registered-display', tier + grade + '品', True)
    # H:840–864 joins the selected domain, buff and level-one skill by ID.
    game = data.parent / 'michangsheng-data/Res/Effect/json'
    buffs = read(game / 'd_buff.py.datas.json')
    skills = {s['Skill_ID']: s for s in read(game / 'd_skills.py.datas.json').values() if s['Skill_Lv'] == 1}
    for value in read(game / 'd_staticSkill.py.HuaShenData.json').values():
        sample(864, 'panel', value['Name'] + '\n破境属性：' + buffs[str(value['Buff'])]['descr'] +
               '\n领域：' + skills[value['Skill']]['descr'])
    for line, events in ((39077, ('拜入青莲仙宗。', '拜入青莲仙宗，任长老。')),
                         (39082, ('卸任青莲仙宗长老。', '改任青莲仙宗掌门。'))):
        sample(line, 'panel', '217年3月刊    ·    两界纪事')
        for event in events:
            sample(line, 'journal-body', '217年3月   홍길동' + event)
    # CreatedArtRecipe.Build (X:1905–1967): tier 0, one attack effect,
    # 25,000,000 maximum, 4 aura, once per turn (unlike the JSON abilities).
    # X:1914,1941 tier zero, recovery only, level five (absent from stock technique JSON).
    items = read(data / 'raw_mod/config/XianTi.ImmortalItems.json')
    for item in items['items']:
        desc = item['description'] + '\n需要境界：' + STAGES[item['minimumStage']] + '。'
        sample(7565, 'registered-display', desc, True)
        if item['kind'] == 'cultivation':
            sample(21976, 'registered-display', desc, True)
    arts = read(data / 'raw_mod/config/XianTi.RealmTechniques.json')
    for group in arts['realms'] + arts['additional']:
        for art in (group['technique'], group['ability']):
            if art['enabled']:
                desc = art['description'] + '\n需要境界：' + STAGES[group['requiredStage']]
                sample(19568, 'registered-display', desc, True)
    recovery = '第5层。主修修炼速度：10800/月。装备后高阶神通气血与仙体回复提高20%。同类功法加成取最高值。'
    c.realm_rows[recovery] = ['personal-tech', '8500005', '青岚城']
    sample(20542, 'realm', recovery, True)
    for serial, element in enumerate('金木水火土', 1):
        levels = [f'第{level}层。造成{level*5000000}点高阶伤害。消耗4点{element}灵气。每回合限用一次。'
                  for level in (1, 5)]
        for level, text in zip((1, 5), levels):
            root = 860000 + serial
            c.realm_rows[text] = ['personal-ability', str(root if level == 1 else root * 10 + level), '青岚城']
            sample(20575, 'realm', text, True)
        sample(1996, 'msg', '初成\n' + levels[0] + '\n\n圆满\n' + levels[1], True)
    for rank, ready in itertools.product(('灵阶', '仙阶'), ('可进阶', '全部')):
        sample(9920, 'panel', f'目标：{rank}　筛选：{ready}\n可用灵韵：灵阶 0（每件2）　仙阶 0（每件32）；优先消耗低品材料', True)
    for preview in ('保留原有特殊机制', '此物特殊机制保持原有效果'):
        sample(9965, 'panel', preview + '\n触发条件、消耗与特殊机制保持原值', True)
    sample(12789, 'honorific', '도우道祖')
    sample(7845, 'msg', '服用青霄蕴元丹：修为 +1亿；需自行突破，不增加丹毒。', True)
    sample(835, 'panel', '金源金丹（九品）\n气血上限 +270　修炼速度 +18%\n战斗开始时，额外吸收两点金系灵气。')
    sample(20701, 'action-info', '청운문门人名册（共12人）')
    sample(20866, 'msg', '청운문十年开山，已有10名炼气、筑基弟子入门（22/50）。')
    sample(32570, 'msg', '没有找到姓名或称号匹配“도우”的 NPC。')
    sample(32690, 'msg', '找不到NPC 20001 的存档数据。')
    sample(21106, 'msg', '将도우任命为掌门？原掌门将卸任为弟子。宗主可随时再次任免。')
    sample(21030, 'msg', '邀请도우加入“청운문”？入宗后迁居山门，保留原有境界、背包和关系；原有门派身份将解除。')
    sample(32731, 'msg', '道祖敕命已生效：NPC 20001 的境界、寿元、战斗属性与悟道已更新。')
    sample(32573, 'msg', '找到多个匹配 NPC，请输入数字 ID：20001 도우；20002 도인')
    sample(32589, 'msg', '找到多个匹配 NPC，请输入数字 ID：' +
           '；'.join(f'{i} 도우' for i in range(20001, 20007)) + '；另有1名')
    for months in (7, 12, 40):
        sample(13822, 'insight', f'{months // 12}年{months % 12}月', True)
    sample(365, 'msg', '消耗1点仙灵力：金木水火土灵气各增加1点。')  # GetAuraPerElement:470
    sample(4499, 'msg', '法天象地已激活：本回合所有技能伤害×2，受到伤害降低50%！')  # 4516–4532
    for money in (0, 12000, 120000000):
        sample(9613, 'panel', f'{money}灵石')
    for building, level in itertools.product(('议事堂', '传法阁', '灵田'), range(1, 6)):
        sample(20532, 'story.choice', f'{building}（{level}/5） · {200*(level+1)}千灵石 / {10*(level+1)}万灵石')
    for title in ('掌门', '长老', '弟子'):
        sample(21106, 'msg', f'将도우任命为{title}？宗主可随时再次任免。')
    sample(32731, 'msg', '道祖敕命已生效：NPC 20001 的境界、寿元、战斗属性与悟道已更新。 当前为炼虚初期。')
    for line in sitegen.segments(world_lines[38979]):
        sample(38984, 'msg', '魏无极：' + line)


def impossible_reviews(data, house_names):
    # Source changes invalidate the exclusion, not the reviewer corpus. Each key
    # is an exact (fixture archive, route, source) tuple, never a substring rule.
    path = data / 'decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs'
    lines = path.read_text().splitlines()
    excluded = set()
    if sha('\n'.join(lines[30384:30392])) == '5ba8ea2a60ee046982afa967d8c373baf3ee71abc89ee80e8abc6b0691f74a75':
        for house, aim, cost in itertools.product(house_names, ('劫掠灵蕴', '破其山阵'), ('', '、门派声望100点')):
            excluded.add(('reviewer-2903.jsonl', 'msg', f'{house} · {aim}，耗二十缕灵蕴{cost}。是否发兵？'))
    if sha('\n'.join(lines[32572:32592])) == 'e93760eb8429635cfe8e18dd6281e2cdbe978cbbad9f3ce6f67768f5430ba8ae':
        for route in ('msg', 'panel', 'journal.reward'):
            excluded.add(('reviewer-verified.jsonl', route, '找到多个匹配 NPC，请输入数字 ID：홍길동(20001)、김철수(20002)'))
    return excluded


def build(data, qa):
    global XJ_DATA_FOR_ASSEMBLY
    os.environ['XJ_DATA_FOR_ASSEMBLY'] = str(data)
    m = data / 'raw_mod'
    game = (data.parent / 'michangsheng-data/Res/Effect/json')
    W = read(m / 'config/XianTi.ImmortalWorld.json')
    LM = read(m / 'config/XianTi.ImmortalLocalMaps.json')
    NP = read(m / 'config/XianTi.ImmortalNpcs.json')
    B = read(m / 'config/XianTi.HighRealmBeasts.json')
    items = read(game / 'd_items.py.datas.json')
    RT = read(data / 'raw_mod/config/XianTi.RealmTechniques.json')
    node = {n['id']: n for n in W['nodes']}
    dom = {x['id']: x for x in W['domains']}
    def Node(i):
        n = node[i]
        dn = dom.get(n.get('domain'), {}).get('name')
        return (dn + ' → ' + n['name']) if dn else n['name']
    maps = {(x.get('id') or x.get('node')): x for x in LM['maps']}
    def Loc(scene):
        x = maps.get(scene)
        if x is None:
            return Node(scene) if scene in node else None
        chain = []
        cur = x
        while cur is not None and cur.get('name'):
            chain.append(cur['name'])
            cur = maps.get(cur.get('parent')) if cur.get('parent') else None
        base = Node(x['node']) if x.get('node') in node else ''
        return ' → '.join([base] + chain[::-1]) if chain else base
    beast_names = [b['name'] for b in B['beasts']]
    c = Corpus()
    family_war(c, W, LM, node, Node, beast_names)
    family_gazette(c, W, LM, NP, node, items, game, beast_names)
    family_tasks(c, W, LM, NP, node, Node, Loc, items, B['beasts'])
    family_own(c, W, LM, NP, node, items)
    family_advancement(c, W, LM, NP, items, read(m / 'config/XianTi.ImmortalCrafting.json'),
                       read(m / 'config/XianTi.ImmortalLegacy.json'),
                       read(m / 'config/XianTi.ImmortalItems.json'), node, B['beasts'])
    family_other(c, W, LM, NP, items, node, Node, Loc)
    runtime_cases(c, data)
    # Per-site expression expansion: every display site gets attributed inputs
    # built only from bound real config field pools through cover().
    pools = sitegen.load_pools(data)
    requirements, bindings = ui_contract()
    for key, line, status in discover_sites(data):
        if status != 'display':
            continue
        fname, ln = key.rsplit(':', 1)
        folder = 'XianTi.HeTi' if 'HeTi' in fname else 'XianTi'
        # Complete consumer rows above replace isolated operands, never both.
        if (folder == 'XianTi' and int(ln) in (7565, 7951, 8161, 8175, 8576, 19568, 19670, 21976, 20534, 20538,
                                               20542, 20548, 20561, 20565, 20569, 20573, 20575, 20605, 20606) or
                folder == 'XianTi.HeTi' and int(ln) in (
                    6172, 6446, 6455, 6462, 17836, 19782, 19789, 30465, 30491, 30519,
                    32089, 32486, 32589, 33915, 34019, 39153)):
            continue
        routes = sitegen.site_routes(data / 'decompiled' / folder / fname, int(ln), line)
        for text, expr, alt in sitegen.expand_site(line, pools):
            for route in routes:
                if ('WorldUiHooks.PressLabel:Label' in requirements[key][1] and
                        text in ('两界纪事', '破境录', '仙门风云', '高人行踪', '坊市货讯', '故人录')):
                    # H:39127 stores a section key, not a body paragraph.
                    c.add_site('site-expansion', key, 'panel', '217年3月刊    ·    ' + text, key)
                    continue
                if folder == 'XianTi' and int(ln) in (11107, 11113, 11117, 11160):
                    # Describe returns individual lines to GetDesc1; only the
                    # complete preview passes RegistrationHooks.ItemDescription.
                    tag = 'adv-desc-gear' if int(ln) == 11160 else 'adv-desc-pill'
                    base = next(r[3].split('\n本品进阶：')[0] for r in c.rows if r[1] == tag)
                    text = base + '\n本品进阶：\n' + text
                if folder == 'XianTi.HeTi' and int(ln) in (24808, 38575):
                    text += ' · 炼虚初期'
                c.add_site('site-expansion', key, route, text, key)
    for i, (fam, tag, route, text, site) in enumerate(c.rows):
        if site and site in requirements and not requirements[site][1].startswith('internal:'):
            actual = display_route(site, requirements[site][1], route, bindings)
            c.rows[i] = (fam, tag, actual, text, site)
    meta_rows = list(c.rows)
    impossible = impossible_reviews(data, NING + [node[s['node']]['name'] for s in LM['sects']])
    generated = {row[3] for row in c.rows}
    # Only these specific reviewer fixtures carry a user-created sect name.
    # classify_row still requires every other Han character to be translated.
    user_sect = {
        '为“青云门”选择驻地。确认后扣除500千灵石和20枚万灵石，并启用当地的宗门山门。',
        '青云门门人名册（共12人）', '青云门十年开山，已有10名炼气、筑基弟子入门（22/50）。',
        '홍길동已加入青云门，列为弟子。',
        *(f'青云门已立宗。山门位于{place}。 ' for place in ('凌霄剑宗', '青莲仙宗', '天衍道宗')),
    }
    # gen4.py:253–261 used a literal absent from both random given-name tables.
    # Rebuild only the pinned 21 inputs with randomName() components observed
    # on the QA save. The base localization translates the tables before joining.
    base = read(qa / 'base.json')
    surname, male, female = [read(game / f'd_randomName.py.{part}.json')
                             for part in ('firstName', 'lastName', 'WomanLastName')]
    if any(x['Name'] == '青云' for t in (male, female) for x in t.values()):
        raise ValueError('Recheck random NPC name provenance')
    names = [base[surname[f]['Name']] + base[t[g]['Name']]
             for f, t, g in [('1', female, '162'), ('324', male, '672'), ('10', male, '866')]]
    replaced = []
    for path in sorted(REG.glob('*.jsonl.gz')):
        with gzip.open(path, 'rt', encoding='utf-8') as src:
            for line in src:
                route, text = json.loads(line)
                if path.stem == 'reviewer-2903.jsonl' and '李青云' in text:
                    replaced.append((route, text))
                    text = text.replace('李青云', names[(len(replaced) - 1) % len(names)])
                row = ['regression', path.stem, route, text, '', '']
                if path.stem in ('reviewer-2903.jsonl', 'reviewer-verified.jsonl') and (
                        text in user_sect or (route == 'action-info' and text.startswith(
                            '灵界：未加入\n\n仙界：未加入\n\n自建宗门：青云门\n\n'))):
                    row[5] = '青云门'
                if (path.stem, route, text) in impossible and text not in generated:
                    row.append('synthetic')
                meta_rows.append(row)
    if sha(json.dumps(replaced, ensure_ascii=False)) != 'e2fe386ae332a8f992320eb381f39b146b5a19a83fa35c46b1a33d53ced6bc05':
        raise ValueError('Recheck reviewer NPC fixtures')
    for route, text in SYNTHETIC_REGRESSION:
        meta_rows.append(['regression', 'synthetic-impossible', route, text, '', '', 'synthetic'])
    gen = Path(os.environ.get('XJ_WORK', '.'))
    gen.mkdir(parents=True, exist_ok=True)
    # Reviewer-owned generator is copied verbatim under regression/ and run as-is.
    import subprocess
    real2 = REG / 'real2.py'
    if real2.exists():
        subprocess.run([sys.executable, str(real2), str(gen), str(data)], check=True,
                       stdout=subprocess.DEVNULL)
        r2meta = gen / 'r2-meta.jsonl'
        r2inputs = gen / 'r2-input.jsonl'
        r2m = [json.loads(l) for l in r2meta.open()] if r2meta.exists() else []
        r2i = [json.loads(l) for l in r2inputs.open()] if r2inputs.exists() else []
        for m, (route, text) in zip(r2m, r2i, strict=True):
            meta_rows.append(['regression', 'real2:' + str(m['site']), route, text, real_site(m, route, text),
                              m.get('note', '')])
    with (gen / 'assemble-generated.jsonl').open('w') as f:
        for fam, tag, route, text, site in c.rows:
            print(json.dumps([route, text], ensure_ascii=False), file=f)
    with (gen / 'assemble-meta.jsonl').open('w') as f:
        for row in meta_rows:
            print(json.dumps(row, ensure_ascii=False), file=f)
    with (gen / 'assemble-input.jsonl').open('w') as f:
        for row in meta_rows:
            args = []
            if row[4] and row[2] == 'realm':
                args = c.realm_rows[row[3]]  # no bare formatter for attributed sites
            elif row[4] and row[2] == 'registered-display':
                args = [row[4].split(':')[-1]]
            print(json.dumps([row[2], row[3], *args], ensure_ascii=False), file=f)
    print('generated', len(c.rows), dict(c.family_counts))
    print('regression', len(meta_rows) - len(c.rows), 'total', len(meta_rows))



def verdict(route, source, rendered):
    if not isinstance(rendered, str) or not rendered.strip() or '\\n' in rendered:
        return 'anomaly'
    if source.count(TITLE) != rendered.count(TITLE):
        return 'anomaly'
    shown = rendered.replace(TITLE, '도우') if route in ADDRESSED else rendered
    if not HAN.search(shown):
        return 'complete'
    return 'unchanged' if source == rendered else 'mixed'


CORPUS_CACHE = {}


def data_corpus(data):
    """Concatenate every reviewed/config/base source string to separate real
    translation obligations from reviewer-invented placeholder values."""
    if data in CORPUS_CACHE:
        return CORPUS_CACHE[data][0]
    parts = []
    for pattern in ('raw_mod/**/*.json', 'raw_mod/**/*.lua', 'decompiled/XianTi*/*.cs'):
        for path in glob_files(data, pattern):
            try:
                parts.append(path.read_text(encoding='utf-8-sig'))
            except (UnicodeDecodeError, OSError):
                continue
    game = data.parent / 'michangsheng-data/Res/Effect/json'
    for name in ('d_items.py.datas.json', 'd_staticSkill.py.datas.json',
                 'd_staticSkill.py.JieDanData.json', 'd_ShengPing.py.shengping.json'):
        path = game / name
        if not path.exists():
            continue
        obj = read(path)
        for value in (obj.values() if isinstance(obj, dict) else obj):
            if isinstance(value, dict):
                for field in ('name', 'desc', 'descr', 'description', 'text', 'name1'):
                    if isinstance(value.get(field), str):
                        parts.append(value[field])
    wb = ROOT / 'localization/workbatches'
    if wb.exists():
        for path in sorted(wb.glob('*.json')):
            for row in read(path):
                parts.extend([row.get('zh', ''), row.get('ko', '')])
    ledger = ROOT / '.local/ledger.json'
    if ledger.exists():
        for row in read(ledger)['rows']:
            parts.append(row.get('zh', ''))
    base = Path(os.environ.get('XJ_BASE_MAP', '')) if os.environ.get('XJ_BASE_MAP') else None
    if base and base.exists():
        obj = read(base)
        parts.extend(obj.keys())
        parts.extend(obj.values())
    text = '\n'.join(parts)
    vocab = set(re.findall(r'[\u3400-\u9fff]+', text))
    CORPUS_CACHE[data] = (text, vocab)
    return text


def glob_files(root, pattern):
    import glob
    return [Path(p) for p in glob.glob(str(root / pattern), recursive=True)]


def unknown_runs(source, rendered, corpus, vocab=None):
    text = rendered if isinstance(rendered, str) else source
    runs = re.findall(r'[\u3400-\u9fff]{2,}', text)
    if vocab is None:
        vocab = set(re.findall(r'[\u3400-\u9fff]+', corpus))
    glue = set('需向的较减上点载有在册人次清冲发兵门')
    def decomposable(run):
        n = len(run)
        ok = [False] * (n + 1)
        ok[0] = True
        for i in range(n):
            if not ok[i]:
                continue
            for j in range(i + 2, n + 1):
                if run[i:j] in vocab:
                    ok[j] = True
            if run[i] in glue:
                ok[i + 1] = True
        return ok[n]
    return sorted({run for run in runs
                   if run not in corpus and not decomposable(run)})


def classify_row(entry, rendered):
    fam, tag, route, source = entry[:4]
    status = verdict(route, source, rendered)
    if len(entry) > 6 and entry[6] == 'synthetic':
        return 'synthetic', None
    if status != 'complete' and len(entry) > 5 and entry[5]:
        slot = entry[5]
        if isinstance(slot, str) and HAN.search(slot) and slot in source and slot in rendered:
            rest = rendered.replace(slot, '')
            if rendered != source and HAN.search(source.replace(slot, '')) and not HAN.search(rest):
                return 'synthetic-input', (tag, route, source, slot)
    return status, None


def check(version, work):
    root = Path(work)
    meta = [json.loads(l) for l in (root / 'assemble-meta.jsonl').open()]
    results = [json.loads(l) for l in (root / 'assemble-result').open()]
    if len(meta) != len(results):
        raise ValueError('assemble result count mismatch')
    data = Path(os.environ.get('XJ_DATA', '/home/jiyoung/workspace/무협위키/.local/graph/'
                               'michangsheng-xianjie-data'))
    if data not in CORPUS_CACHE:
        data_corpus(data)
    corpus, vocab = CORPUS_CACHE[data]
    counts = defaultdict(lambda: Counter())
    failures = []
    synthetic = []
    synthetic_regression = []
    allowed = ('complete', 'synthetic-input', 'synthetic')
    rows = []
    for entry, rendered in zip(meta, results, strict=True):
        fam, tag, route, source = entry[:4]
        status, slot = classify_row(entry, rendered)
        if status == 'synthetic':
            synthetic_regression.append((tag, route, source))
        elif status == 'synthetic-input':
            synthetic.append(slot)
        if status not in allowed:
            failures.append((status, fam, tag, route, source, rendered))
        counts[fam][status] += 1
        rows.append((status, fam, tag, route, source, rendered))
        if status not in allowed:
            print(json.dumps([status, fam, tag, route, source, rendered], ensure_ascii=False))
    report = root / (version + '.assemble.jsonl')
    with report.open('w') as f:
        for status, fam, tag, route, source, rendered in rows:
            print(json.dumps([status, fam, tag, route, source, rendered], ensure_ascii=False), file=f)
    if synthetic:
        print('synthetic-input', len(synthetic), 'rows whose only remaining Han is an explicit user-name slot')
    if synthetic_regression:
        print('synthetic', len(synthetic_regression), 'isolated synthetic regression rows (not display obligations)')
    (root / (version + '.assemble.counts.json')).write_text(
        json.dumps({k: dict(v) for k, v in counts.items()}, ensure_ascii=False, indent=2))
    total = Counter()
    for v in counts.values():
        total.update(v)
    generated = Counter()
    for fam, v in counts.items():
        if fam != 'regression':
            generated.update(v)
    print(version, 'assemble', dict(total), 'generated', dict(generated),
          {k: sum(v.values()) for k, v in counts.items()})
    # Join successful handler replay to the exact input, site and registered consumer.
    sites = extract_sites(data, meta, results)
    with (root / 'assembly-sites.jsonl').open('w') as f:
        for site in sites:
            print(json.dumps(site, ensure_ascii=False), file=f)
    display = [s for s in sites if s['status'] == 'display']
    cov = Counter(s.get('coverage', 'uncovered') for s in display)
    if not display:
        raise ValueError('Missing assembly site report')
    print('UI bindings', dict(Counter(s.get('ui', 'unknown') for s in display)))
    not_covered = coverage_gate(sites)
    label_leaks = synthetic_label_leaks()
    labels = parse_labels(ROOT / 'src/XianJie.Korean/KopatchLabels.cs')['Korean']
    label_leaks.extend((route, source, sha(source)) for tag, route, source in synthetic_regression
                       if tag != 'synthetic-impossible' and sha(source) in labels)
    for route, source, digest in label_leaks:
        print('SYNTHETIC_LABEL_LEAK', json.dumps([route, source, digest], ensure_ascii=False))
    real2_rows = [(entry, status) for entry, status in
                  zip(meta, [r[0] for r in rows], strict=True) if str(entry[1]).startswith('real2:')]
    real2_raw = sum(1 for entry, _ in real2_rows for rendered in [results[meta.index(entry)]]
                    if not isinstance(rendered, str) or HAN.search(rendered))
    real2_leaks = sum(1 for entry, status in real2_rows if status not in ('complete', 'synthetic-input'))
    real2_user = sum(1 for entry, status in real2_rows if status == 'synthetic-input')
    print('real2 inputs', len(real2_rows), 'real2 leaks', real2_leaks,
          'real2 user-slot', real2_user, 'real2 raw-han', real2_raw)
    print('assembly sites', len(sites), 'display', len(display),
          'internal', sum(1 for s in sites if s['status'] == 'internal'),
          'covered', cov.get('covered', 0), 'uncovered', cov.get('uncovered', 0))
    for site in not_covered[:60]:
        print('NOT_COVERED', json.dumps(site, ensure_ascii=False))
    write_queues(root, version, failures)
    if failures or not_covered or label_leaks:
        return 1
    return 0




if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'gen':
        build(Path(sys.argv[2]), Path(sys.argv[3]))
    elif cmd == 'check':
        sys.exit(check(sys.argv[2], sys.argv[3]))
    else:
        raise SystemExit('usage: assemble.py gen|check')
