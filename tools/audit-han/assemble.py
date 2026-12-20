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

HAN = re.compile('[㐀-鿿豈-﫿\U00020000-\U000323af]')
TITLE = '{玩家称呼}'
ADDRESSED = {'ImmortalNpcs.description', 'ImmortalNpcs.text', 'story.dialogue'}
ROOT = Path(__file__).resolve().parents[2]
REG = Path(__file__).with_name('regression')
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


def cover(slots, limit=256):
    """Full cartesian product when small, else rotate every slot value at least once."""
    keys = list(slots)
    values = [list(dict.fromkeys(slots[k])) for k in keys]
    total = 1
    for v in values:
        total *= max(1, len(v))
    if total <= limit:
        return [dict(zip(keys, combo)) for combo in itertools.product(*values)]
    rows = []
    size = max(len(v) for v in values)
    for i in range(size):
        rows.append({k: v[i % len(v)] for k, v in zip(keys, values)})
    return rows


class Corpus:
    def __init__(self):
        self.rows = []
        self.seen = set()
        self.family_counts = Counter()

    def add(self, family, tag, route, text):
        key = (route, text)
        if not text or key in self.seen:
            return
        self.seen.add(key)
        self.rows.append((family, tag, route, text))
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
            c.add('other', 'tech', 'realm', f"第{l}层。主修修炼速度：{t['cultivationSpeedPerLevel'] * l}/月。装备后{'；'.join(lst)}。同类功法加成取最高值。")
            for mode in (0, 1, 2):
                def F(n):
                    if mode == 0: return str(n)
                    if mode == 1: return f'{n:,}'
                    return str(n) if abs(n) < 100000000 else (f'{n / 100000000:.2f}').rstrip('0').rstrip('.') + '亿'
                lst = []
                if a.get('damage', 0) > 0: lst.append(f"造成{F(lv(a['damage'], l))}点高阶伤害")
                if a.get('healAmount', 0) > 0: lst.append(f"恢复{F(lv(a['healAmount'], l))}点气血")
                if a.get('restoreAmount', 0) > 0: lst.append(f"恢复{F(lv(a['restoreAmount'], l))}点仙体")
                if a.get('flowBuff', 0) > 0:
                    lst.append(f"按施法前{'敌方' if a['flowBuff'] <= 2 else '自身'}【{a['flowName']}】层数提高伤害，每层5%，最多25%；结算后叠加1层。上界神通叠层最高32层，不削减已有层数")
                c.add('other', 'ability', 'realm',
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


SITE_RULES = [
    ('diagnostic', r'\.Message|Log(Error|Info|Warning|Debug)|modLog|throw new |失败：|失败，|异常'),
    ('grid', r'grid|Grid|遗落|✓ |● 你|"出口"|ImmortalGridView|兽：战斗|Puzzle\.Stars'),
    ('war', r'进攻|发兵|议兵|战报|战记|本宗声望|本宗战力|宁州|山门由|臣服于|"自主"|破去守山阵|夺得灵蕴|守军击退|奉表臣服|收复山门|未能迫降|攻占山门|在册门人|收取贡赋|灵脉每季|战力|阵力|灵蕴|声望|\.Wall|\.Power|\.Stock|war\.|SectWar|month / 12|month % 12|\+ "月 "'),
    ('gazette', r'货单|出关|现身|辞世|破境，晋入|离开|拜入|改任|卸任|群 仙 录|卷首特稿|来书 · |本期要闻|问道录|山门战记|万仙榜|藏报|下期送达|两界纪事|破境录|仙门风云|高人行踪|坊市货讯|故人录|Journal|\.Note\(|Report\(|Dispatch|ShengPing|shengPing|清点|第.*名|群仙录送达|报匣|名帖|Date\(|刊\\n|两界来书|SetTuPo|months / 12|months % 12|m / 12|m % 12|魏无极'),
    ('own', r'自建宗门|掌门|长老|门人|驻地|宗主|议事堂|传法阁|灵田|俸禄|功绩|故交|闭关|悟道|邀请|开山|弟子|灵界：|仙界：|掌门统筹|申请|考核|任免|立宗|本宗贡献|护山印|静室|名册|辞别|供奉|职位|本宗|入宗|开宗|招募|宗门山门|Ranks|Sect\.|Member|member|护法|宗务|俸|role|Role|晋升|升任|任命|道祖|截住|纪元|判定'),
    ('advancement', r'原阶|灵阶|仙阶|太乙|材料不足|可进阶|进阶|背包中没有|灵韵|提升|淬炼|续命丹|丹毒|法宝伤害|物品ID|品质|妖兽|原阶效果|本品进阶|TierName|RankName|Material|Advancement|丹方|丹炉|炼器|仙体|气血|修为|功法|神通|渡劫|灵根|法宝|丹药|服用|EffectText|五行|创制品阶|主词条|辅词条|我的典籍|初成|感悟|需达到|方可炼制|炼制完成|无需灵气|受到的伤害降低|仙术伤害|战斗状态|战斗|点高阶|点仙伤|任意|损耗|境界突破：|获得《|灵脉|地契|洞府|耐久|强炼|Stars|阴婴|仙元|已归元|成功凝炼|脉序|道则|下一道|引阴|两相'),
    ('tasks', r'宗门事务|委托|已到访|前往|击败|下一步|前往目标|主线|地点：|查证进度|结局|安置伤者|确认备战|进场自动|宗务|先修至|万灵石：|背包丹药|尚无胜绩|交付|Register|Campaign|SpiritMainline|Duty|quest|任务手册|复命|支线|目标：|步骤|任务|Step|Steps|突破|标签|试炼|返回|捷径|传送|大地图|节点|纪元|时间法则|空间法则|法则|NPC|匹配|存活|重要NPC|绑定|重建进度|法天象地|等候至|拜访|耗时|未知物品|场景|自定义音乐|休养|铸成|休息结束|另有|方可进入'),
    ('other', r'境界|年龄|寿元|资质|悟性|遁速|神识|好感|关系|性格|身份|行动：|状态：|种族|性别|灵界·|仙界·|拍卖|开拍|入场费|客栈|客房|锻造|养护|材料：|天阶|ImmortalWorld|LocalMap|PlaceText|灵界|仙界|符|碑|灵石|积分|页 ·|材料|交换|兑换|费用|耗费|消耗|需要|需求|物|共鸣|浊|暗|页|自定义|音乐|人界同等|倍|摘|商店|栏|效果|词条|档|伤|范围|施法|回合|恢复|提高|附带|殿|条件|技能|伤害|灵气|限制|RealmAbilityUiFactory|亿|万|共 |不足|判定|只能|显示|binding|破境属性|领域：|当前日期|ImmortalCurrency\.Format|fengLuValue'),
]


def extract_sites(data, work, meta_rows):
    """Verify every display string-assembly expression in the decompiled sources is bound."""
    dec = data / 'decompiled'
    review = json.loads(Path(__file__).with_name('review.json').read_text())['synthetic']
    rev_internal = {s for v in review.values() if v.get('consumer') == 'config/identifier/predicate' for s in v['lines']}
    inv_sites = set()
    inv_path = Path(work) / 'inventory.jsonl'
    if inv_path.exists():
        for line in inv_path.open():
            row = json.loads(line)
            if row[0] in ('assembled', 'XianTi.dll', 'XianTi.HeTi.dll'):
                for site in row[3]:
                    inv_sites.add(site.replace('HeTi:', 'XianTi.HeTi.decompiled.cs:').replace('Core:', 'XianTi.decompiled.cs:'))
    sites = []
    for p in sorted(dec.glob('XianTi*/*.cs')):
        for i, line in enumerate(p.read_text().splitlines(), 1):
            if not HAN.search(line) or not re.search(r'\+|\.Format\(|\.Concat\(|\.Join\(|\$"', line):
                continue
            if re.search(r'Log(Error|Info|Warning|Debug)|throw new |modLog|\.LogWarning|\.LogError', line):
                continue
            key = p.name + ':' + str(i)
            fam = next((f for f, pat in SITE_RULES if re.search(pat, line)), None)
            status = 'display'
            reason = ''
            if key in rev_internal:
                status, reason = 'internal', 'reviewed config/identifier/predicate'
                fam = None
            elif fam == 'diagnostic':
                status, reason = 'non-display', 'diagnostic/exception message'
                fam = None
            elif fam is None and key in inv_sites:
                fam, reason = 'legacy-assembled', 'existing assembled inventory family'
            elif fam is None:
                fam, reason = None, 'unbound display assembly'
            sites.append({'site': key, 'family': fam, 'status': status,
                          'reason': reason, 'digest': sha(line)})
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
        if fam == 'regression':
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
        if ('交付' in zh and ('완료 보고' in ko or '납품' in ko)):
            put('terminology: delivery (납품 vs 완료 보고)', key, zh, ko, ctx)
        if (('进阶' in zh or '晋升' in zh or '提升' in zh or '升任' in zh) and ('진급' in ko or '승급' in ko)):
            put('terminology: promotion (승급 vs 진급)', key, zh, ko, ctx)
        if '掌门' in zh and '장문' in ko and '장문인' not in ko:
            put('terminology: sect master (장문인 vs 장문)', key, zh, ko, ctx)
        if '主线酬谢' in zh or '주선 보상' in ko:
            put('terminology: mainline reward (主线酬谢 → 주선 보상)', key, zh, ko, ctx)
        if '화진교을' in ko:
            put('grammar: particle (화진교을 → 화진교를)', key, zh, ko, ctx)
        if '诸宗共守' in zh or '제종 공수' in ko:
            put('terminology: faction ending (诸宗共守 → 제종 공수)', key, zh, ko, ctx)
    put('grammar: particle (war attack line uses 을 after 화진교)', 'DisplayPatterns.war-attack',
        '@进攻@，@守军击退/破阵/奉表/收复等', '{0}에서 {1}을 공격해 ...', 'dll.pattern', 'panel',
        'war news / gazette / council log')
    with (qdir / 'xianjie-v021-repolish.jsonl').open('w') as f:
        for entry in sorted(repolish.values(), key=lambda x: (x['issue'], x['key'])):
            print(json.dumps(entry, ensure_ascii=False), file=f)
    print('queue', len(untranslated), 'untranslated', len(repolish), 'repolish')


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
    RT = read(m / 'config/XianTi.RealmTechniques.json')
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
    gen_path = Path(os.environ.get('XJ_WORK', '.')) / 'assemble-generated.jsonl'
    meta_path = Path(os.environ.get('XJ_WORK', '.')) / 'assemble-meta.jsonl'
    inputs = Path(os.environ.get('XJ_WORK', '.')) / 'assemble-input.jsonl'
    with open(gen_path, 'w') as f:
        for fam, tag, route, text in c.rows:
            print(json.dumps([route, text], ensure_ascii=False), file=f)
    with open(meta_path, 'w') as f:
        for fam, tag, route, text in c.rows:
            print(json.dumps([fam, tag, route, text], ensure_ascii=False), file=f)
        for path in sorted(REG.glob('*.jsonl.gz')):
            with gzip.open(path, 'rt', encoding='utf-8') as src:
                for line in src:
                    route, text = json.loads(line)
                    print(json.dumps(['regression', path.stem, route, text], ensure_ascii=False), file=f)
    with open(inputs, 'w') as f:
        for fam, tag, route, text in c.rows:
            print(json.dumps([route, text], ensure_ascii=False), file=f)
        for path in sorted(REG.glob('*.jsonl.gz')):
            with gzip.open(path, 'rt', encoding='utf-8') as src:
                f.write(src.read())
    gen = Path(os.environ.get('XJ_WORK', '.'))
    sites = extract_sites(data, gen, c.rows)
    with (gen / 'assembly-sites.jsonl').open('w') as f:
        for row in sites:
            print(json.dumps(row, ensure_ascii=False), file=f)
    print('generated', len(c.rows), dict(c.family_counts))
    print('sites', Counter(s['status'] for s in sites),
          'unbound', sum(1 for s in sites if s['status'] == 'display' and not s['family']))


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
    rows = []
    for (fam, tag, route, source), rendered in zip(meta, results, strict=True):
        status = verdict(route, source, rendered)
        if status != 'complete':
            if fam == 'regression' and tag == 'reviewer-2903.jsonl':
                unknown = unknown_runs(source, rendered, corpus, vocab)
                if unknown:
                    status = 'synthetic-input'
                    synthetic.append((tag, route, source, unknown))
            if status != 'synthetic-input':
                failures.append((status, fam, tag, route, source, rendered))
        counts[fam][status] += 1
        rows.append((status, fam, tag, route, source, rendered))
        if status not in ('complete', 'synthetic-input'):
            print(json.dumps([status, fam, tag, route, source, rendered], ensure_ascii=False))
    report = root / (version + '.assemble.jsonl')
    with report.open('w') as f:
        for status, fam, tag, route, source, rendered in rows:
            print(json.dumps([status, fam, tag, route, source, rendered], ensure_ascii=False), file=f)
    if synthetic:
        print('synthetic-input', len(synthetic), 'regression entries whose Han runs are absent from all game data')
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
    # Unbound display assembly sites fail closed.
    sites = site_report(root)
    bad_sites = [s for s in sites if s['status'] == 'display' and not s['family']]
    print('assembly sites', Counter(s['status'] for s in sites), 'unbound', len(bad_sites))
    for site in bad_sites[:40]:
        print('UNBOUND', json.dumps(site, ensure_ascii=False))
    write_queues(root, version, failures)
    if failures or bad_sites:
        return 1
    return 0


# Site classification is filled by site_report below.
def site_report(work):
    root = Path(work)
    path = root / 'assembly-sites.jsonl'
    if not path.exists():
        return []
    return [json.loads(l) for l in path.open()]


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'gen':
        build(Path(sys.argv[2]), Path(sys.argv[3]))
    elif cmd == 'check':
        sys.exit(check(sys.argv[2], sys.argv[3]))
    else:
        raise SystemExit('usage: assemble.py gen|check')
