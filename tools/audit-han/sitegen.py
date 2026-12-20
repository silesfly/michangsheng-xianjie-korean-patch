"""Per-site display assembly expansion.

Parses each decompiled display expression into literal/hole sequences (including
ternary branches), fills holes from reviewed game config pools and combines
values with cover().  Every emitted input carries its source site key so the
audit can prove literal-branch coverage by provenance rather than keywords.
"""
from collections import defaultdict
import itertools
import json
import math
from pathlib import Path
import re

HAN = re.compile('[\u3400-\u9fff\uf900-\ufaff]')
STR = re.compile(r'\$?@?"((?:[^"\\]|\\.)*)"')
OPEN = '([{'
CLOSE = ')]}'
ROUTES = ['msg', 'panel', 'story.choice', 'action-info', 'task', 'journal-body',
          'registered-display', 'journal.reward', 'realm', 'npc.card', 'sect-info', 'campaign']
STAGES = ["化神后期"] + [r + s for r in ('炼虚', '合体', '大乘', '真仙', '金仙', '太乙', '大罗', '道祖', '混沌道祖')
                       for s in ('初期', '中期', '后期')]
RANKS = ['外门弟子', '内门弟子', '亲传弟子', '长老', '太上长老']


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
    size = max(len(v) for v in values) if values else 0
    for i in range(size):
        rows.append({k: v[i % len(v)] for k, v in zip(keys, values)})
    return rows


def unescape(text):
    text = re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), text)
    try:
        return json.loads('"' + text.replace("\\'", "'") + '"')
    except Exception:
        return (text.replace('\\n', '\n').replace('\\t', '\t')
                .replace('\\"', '"').replace('\\\\', '\\'))


def segments(line):
    """Literal segments of a display assembly source line (same rule as review)."""
    out = []
    for m in STR.finditer(line):
        lit = unescape(m.group(1))
        for part in re.split(r'\{[^{}]*\}', lit):
            for sub in part.split('\n'):
                sub = sub.strip('\u3000 \t')
                if HAN.search(sub):
                    out.append(sub)
    return out


def mask(line):
    spans = []
    i, n = 0, len(line)
    while i < n:
        c = line[i]
        if c == '"':
            j = i + 1
            while j < n and line[j] != '"':
                j += 2 if line[j] == '\\' else 1
            spans.append((i, j))
            i = j + 1
            continue
        if c == "'" and i + 2 < n:
            j = i + 1
            while j < n and line[j] != "'":
                j += 2 if line[j] == '\\' else 1
            i = j + 1
            continue
        i += 1
    return spans


def instr(spans, i):
    return any(a <= i <= b for a, b in spans)


def split_top(expr, seps):
    spans = mask(expr)
    parts, found = [], []
    depth, last, i = 0, 0, 0
    n = len(expr)
    while i < n:
        if instr(spans, i):
            a, b = next((a, b) for a, b in spans if a <= i <= b)
            i = b + 1
            continue
        c = expr[i]
        if c in OPEN:
            depth += 1
        elif c in CLOSE:
            depth -= 1
        elif depth == 0 and c in seps:
            if c == '+' and (expr[i + 1:i + 2] in '+=' or expr[i - 1:i] == '+'):
                i += 1
                continue
            if c == '?' and (expr[i + 1:i + 2] in '.?[' or expr[i - 1:i] == '?'):
                i += 1
                continue
            if c == ':' and expr[i + 1:i + 2] == ':':
                i += 2
                continue
            parts.append(expr[last:i])
            found.append(c)
            last = i + 1
        i += 1
    parts.append(expr[last:])
    return parts, found


def strip_parens(expr):
    expr = expr.strip()
    while expr.startswith('(') and expr.endswith(')'):
        spans = mask(expr)
        depth, ok = 0, True
        for i, c in enumerate(expr):
            if instr(spans, i):
                continue
            if c == '(':
                depth += 1
            elif c == ')':
                depth -= 1
                if depth == 0 and i < len(expr) - 1:
                    ok = False
                    break
        if not ok:
            break
        expr = expr[1:-1].strip()
    return expr


def alternatives(expr, level=0):
    """List of alternative sequences: [('L', text) | ('H', code)]."""
    expr = strip_parens(expr)
    m = re.match(r'^(.*)\?\?\s*("(?:[^"\\]|\\.)*")$', expr, re.S)
    if m and level < 6:
        return alternatives(m.group(1), level + 1) + alternatives(m.group(2), level + 1)
    parts, _ = split_top(expr, '?')
    if len(parts) > 1 and level < 6:
        rest = '?'.join(parts[1:])
        spans = mask(rest)
        depth, q, pos, i = 0, 0, None, 0
        while i < len(rest):
            if instr(spans, i):
                a, b = next((a, b) for a, b in spans if a <= i <= b)
                i = b + 1
                continue
            c = rest[i]
            if c in OPEN:
                depth += 1
            elif c in CLOSE:
                depth -= 1
            elif depth == 0 and c == '?' and rest[i + 1:i + 2] not in '.?[':
                q += 1
            elif depth == 0 and c == ':' and rest[i + 1:i + 2] != ':' and rest[i - 1:i] != ':':
                if q == 0:
                    pos = i
                    break
                q -= 1
            i += 1
        if pos is not None:
            return alternatives(rest[:pos], level + 1) + alternatives(rest[pos + 1:], level + 1)
    parts, _ = split_top(expr, '+')
    if len(parts) == 1:
        part = parts[0].strip()
        if re.fullmatch(r'\$?@?"(?:[^"\\]|\\.)*"', part, re.S):
            return [[('L', unescape(part[part.index('"') + 1:-1]))]]
        if part in ('string.Empty', 'String.Empty'):
            return [[('L', '')]]
        return [[('H', part)]]
    result = [[]]
    for part in parts:
        sub = alternatives(part, level + 1)
        result = [a + b for a in result for b in sub][:32]
    return result


def regions(line):
    spans = mask(line)
    out, used = [], []
    for a, b in spans:
        if not HAN.search(line[a:b + 1]) or any(x <= a <= y for x, y in used):
            continue
        lo, hi = a, b
        while True:
            i = lo - 1
            depth = 0
            while i >= 0:
                if instr(spans, i):
                    x, y = next((x, y) for x, y in spans if x <= i <= y)
                    i = x - 1
                    continue
                c = line[i]
                if c in CLOSE:
                    depth += 1
                elif c in OPEN:
                    if depth == 0:
                        break
                    depth -= 1
                elif depth == 0 and (c in ',;' or (c == '=' and line[i - 1:i] not in '=!<>' and line[i + 1:i + 2] != '=') or (c == '>' and line[i - 1:i] == '=')):
                    break
                elif depth == 0 and line[max(0, i - 6):i + 1] == 'return ':
                    break
                i -= 1
            left = i
            j = hi + 1
            depth = 0
            while j < len(line):
                if instr(spans, j):
                    x, y = next((x, y) for x, y in spans if x <= j <= y)
                    j = y + 1
                    continue
                c = line[j]
                if c in OPEN:
                    depth += 1
                elif c in CLOSE:
                    if depth == 0:
                        break
                    depth -= 1
                elif depth == 0 and c in ',;':
                    break
                j += 1
            right = j
            if left >= 0 and line[left] == '(' and right < len(line) and line[right] == ')':
                k = left - 1
                while k >= 0 and line[k] == ' ':
                    k -= 1
                prev = line[k] if k >= 0 else ''
                if not (prev.isalnum() or prev in '_])>'):
                    lo, hi = left, right
                    continue
            break
        used.append((left + 1, right - 1))
        out.append(line[left + 1:right].strip())
    return out


def classify_sink(line, body='', class_name=''):
    if re.search(r'USelectBox\.Show|NativeConfirmation\.Show', line):
        return ['msg']
    if re.search(r'UIPopTip|\.Pop\(|\bPop\(|\bTip\(|ShowTip\(', line):
        return ['msg']
    if re.search(r'\bChoice\(', line) and not re.search(r'\bShow\(', line):
        return ['story.choice']
    if re.search(r'\bShow\(', line):
        if re.search(r'Instance\.Show\(\s*"宗门事务"', line):
            return ['sect-info']
        if re.search(r'\bShow\(', line) and not re.search(r'Instance\.Show\(', line):
            if class_name in ('ImmortalPlayerSect', 'ImmortalRealmSects'):
                return ['sect-info']
            if '仙路长明' in line or '灵界风云' in line:
                return ['campaign']
            return ['action-info']
        if '仙路长明' in line or '灵界风云' in line:
            return ['campaign']
        return ['action-info']
    if re.search(r'\bNote\(|\bReport\(|\bDispatch\(', line):
        return ['journal-body']
    if re.search(r'\bRegister\(', line):
        return ['task']
    if re.search(r'"desc2?"|\bdesc\s*=|Description\s*=', line):
        return ['registered-display']
    if re.search(r'\.text\s*\+?=|Label\(|Button\(|SetState\(|CreateListLabel\(|Sign\(|SetText\(', line):
        if re.search(r'· 第', line) and re.search(r'第"\s*\+.*名|名"', line):
            return ['journal.rank']
        if 'NpcInfoLayout' in class_name or 'NpcInformation' in class_name or 'UINPC' in class_name:
            return ['npc.card']
        return ['panel']
    # fall back to the enclosing method's sink.
    text = body
    if re.search(r'USelectBox\.Show|NativeConfirmation\.Show', text):
        return ['msg']
    if re.search(r'UIPopTip|\.Pop\(|\bPop\(|\bTip\(|ShowTip\(', text):
        return ['msg']
    if re.search(r'\.text\s*\+?=|Label\(|Button\(|SetState\(|CreateListLabel\(|Sign\(|SetText\(', text):
        if 'NpcInfoLayout' in class_name or 'NpcInformation' in class_name or 'UINPC' in class_name:
            return ['npc.card']
        return ['panel']
    if re.search(r'\bShow\(', text):
        if '宗门事务' in text or class_name in ('ImmortalPlayerSect', 'ImmortalRealmSects'):
            return ['sect-info']
        if '仙路长明' in text or '灵界风云' in text:
            return ['campaign']
        return ['action-info']
    if re.search(r'\bNote\(|\bReport\(|\bDispatch\(', text):
        return ['journal-body']
    if re.search(r'\bRegister\(', text):
        return ['task']
    if re.search(r'\bChoice\(', text):
        return ['story.choice']
    if re.search(r'^\s*message\s*=', line):
        return ['msg']
    return ['panel']


def file_method_map(path):
    lines = path.read_text().splitlines()
    methods = []
    class_name = ''
    for idx, raw in enumerate(lines):
        stripped = raw.strip()
        m = re.search(r'\b(?:class|struct)\s+(\w+)', stripped)
        if m:
            class_name = m.group(1)
        # A method header inside a class: has (..) and no '=' or ';' at end.
        if (re.match(r'^(?:\[(?:[^\]]*)\]\s*)*(?:public|private|internal|protected)\b', stripped)
                and '(' in stripped and ')' in stripped
                and not stripped.endswith(';') and ' class ' not in stripped and ' struct ' not in stripped
                and '=>' not in stripped and 'new ' not in stripped.split('(')[0]):
            # find the opening brace
            j = idx
            while j < len(lines) and '{' not in lines[j] and ';' not in lines[j]:
                j += 1
            if j >= len(lines) or ';' in lines[j]:
                continue
            depth = 0
            end = None
            for k in range(j, len(lines)):
                depth += lines[k].count('{') - lines[k].count('}')
                if depth == 0 and k >= j:
                    end = k
                    break
            if end is not None:
                methods.append((idx, end, class_name))
    return lines, methods


_CONTEXT_CACHE = {}


def site_routes(path, line_no, line):
    key = str(path)
    if key not in _CONTEXT_CACHE:
        _CONTEXT_CACHE[key] = file_method_map(path)
    lines, methods = _CONTEXT_CACHE[key]
    body = ''
    cls = ''
    method_end = line_no
    for start, end, class_name in methods:
        if start <= line_no - 1 <= end:
            body = '\n'.join(lines[start:end + 1])
            cls = class_name
            method_end = end
            break
    if not body:
        for start, end, class_name in methods:
            if start <= line_no - 1 <= end + 90:
                body = '\n'.join(lines[start:end + 1])
                cls = class_name
                method_end = end
                break
    routes = classify_sink(line, body, cls)
    # Helper methods returning a string: use the next visible sink in the file.
    direct = re.search(r'USelectBox\.Show|NativeConfirmation\.Show|UIPopTip|\.Pop\(|\bPop\(|\bTip\(|ShowTip\(|\bChoice\(|\bShow\(|\bNote\(|\bReport\(|\bDispatch\(|\.text\s*\+?=|\bLabel\(|\bButton\(|\bRegister\(|"desc', line)
    if routes == ['panel'] and not direct:
        choice_route = None
        for j in range(line_no, min(len(lines), method_end + 140)):
            probe = lines[j].strip()
            if re.search(r'USelectBox\.Show|NativeConfirmation\.Show|UIPopTip|\.Pop\(|\bPop\(|\bTip\(|ShowTip\(|\bShow\(|\bNote\(|\bReport\(|\bDispatch\(|\.text\s*\+?=|\bLabel\(|\bRegister\(', probe):
                alt = classify_sink(probe, '', cls)
                if alt != ['panel'] and alt != ['story.choice']:
                    return alt
            if choice_route is None and re.search(r'\bChoice\(', probe):
                choice_route = ['story.choice']
        if choice_route:
            return choice_route
    return routes


def compact(n):
    n = abs(n)
    for unit, name in ((10 ** 16, '京'), (10 ** 12, '兆'), (10 ** 8, '亿'), (10 ** 4, '万')):
        if n >= unit:
            text = f'{n / unit:.2f}'.rstrip('0').rstrip('.')
            return text + name
    return str(int(n))


def spread(values, cap=10):
    values = list(dict.fromkeys(values))
    if len(values) <= cap:
        return values
    step = (len(values) - 1) / (cap - 1)
    return [values[round(i * step)] for i in range(cap)]


def ints_of(obj, out):
    if isinstance(obj, dict):
        for v in obj.values():
            ints_of(v, out)
    elif isinstance(obj, list):
        for v in obj:
            ints_of(v, out)
    elif isinstance(obj, int) and not isinstance(obj, bool) and 0 < obj <= 10 ** 16:
        out.add(obj)


def load_pools(data):
    def rd(path):
        return json.loads(Path(path).read_text(encoding='utf-8-sig'))
    cfg = lambda n: rd(data / 'raw_mod/config' / ('XianTi.' + n + '.json'))
    Wd, LM, NP, B = cfg('ImmortalWorld'), cfg('ImmortalLocalMaps'), cfg('ImmortalNpcs'), cfg('HighRealmBeasts')
    CR, II, RS, PR = cfg('ImmortalCrafting'), cfg('ImmortalItems'), cfg('ImmortalResidences'), cfg('ImmortalProduction')
    LG, RT, RA = cfg('ImmortalLegacy'), cfg('RealmTechniques'), cfg('RealmAbilities')
    game = data.parent / 'michangsheng-data/Res/Effect/json'
    items = rd(game / 'd_items.py.datas.json')
    nums = set()
    for name in ('ImmortalWorld', 'ImmortalLocalMaps', 'ImmortalNpcs', 'ImmortalCrafting',
                 'ImmortalItems', 'ImmortalResidences', 'ImmortalProduction', 'ImmortalLegacy',
                 'HighRealmBeasts'):
        ints_of(cfg(name), nums)
    lvl = game / 'd_avatar.py.levelData.json'
    if lvl.exists():
        ints_of(rd(lvl), nums)
    favor_values = set()
    favor_path = game / 'd_AvatarAI.py.haogandu.json'
    if favor_path.exists():
        for row in rd(favor_path).values():
            for n in row.get('QuJian', []):
                if isinstance(n, int) and n >= 0:
                    favor_values.add(n)
    salary_values = sorted({str(s['salary']) + '灵石' for s in LM['sects'] if isinstance(s.get('salary'), int)})
    encounter_merit = sorted({str(e['merit']) for e in LM.get('encounters', []) if isinstance(e.get('merit'), int)})
    member_counts = set()
    for sect in LM['sects']:
        pop = sect.get('population', {})
        if isinstance(pop, dict):
            vals = [v for v in pop.values() if isinstance(v, int) and v >= 0]
            member_counts.update(vals)
            if vals:
                member_counts.add(sum(vals))
    item_qualities = set()
    item_ids = set()
    for item in II.get('items', []):
        if isinstance(item, dict):
            q = item.get('quality')
            if isinstance(q, int) and q > 0:
                item_qualities.add(q)
            iid = item.get('id')
            if isinstance(iid, int) and iid > 0:
                item_ids.add(iid)

    # Keep values covering every unit branch used by the game's compact formatter.
    chosen = []
    for lo, hi in ((1, 10), (10, 1000), (1000, 10 ** 5), (10 ** 5, 10 ** 7), (10 ** 7, 10 ** 9),
                   (10 ** 9, 10 ** 11), (10 ** 11, 10 ** 13), (10 ** 13, 10 ** 16)):
        bucket = sorted(v for v in nums if lo <= v < hi)
        if bucket:
            chosen.extend(spread(bucket, 2))
    for forced in (3000, 12000, 480000, 3600000, 120000000, 150000000, 194400000):
        chosen.append(forced)
    numbers = sorted(set(chosen))
    ML = rd(data / 'raw_mod/StoryPacks/ImmortalMainline/mainline.json')
    chapter_numbers = []
    chapter_titles = []
    for idx, ch in enumerate(ML.get('chapters', []), 1):
        chapter_numbers.append(str(idx))
        title = ch.get('title', '')
        chapter_titles.append(title.split('·')[-1] if title else '')
    step_titles = []
    for ch in ML.get('chapters', []):
        step_titles.append(ch['title'])
        for st in ch.get('steps', []):
            step_titles.append(st.get('title', ''))
    actions = []
    for n in Wd['nodes'] + LM['maps']:
        for action in n.get('actions', []):
            if action.get('label'):
                actions.append(action['label'])
    for n in NP['npcs']:
        for topic in n.get('topics', []):
            if topic.get('label'):
                actions.append(topic['label'])
    schedules = sorted({('每年' if a['intervalYears'] == 1 else f'每隔{a["intervalYears"]}年') +
                        f"，于{a['month']}月1日至28日开拍" for a in LM['auctions']})
    auction_names = sorted({a['name'] for a in LM['auctions'] if a.get('name')})
    auction_fees = sorted({str(a['fee'] * 1000) + '灵石' for a in LM['auctions'] if 'fee' in a})
    npc_by_id = {n['id']: n['name'] for n in NP['npcs']}
    map_by_key = {(m.get('id') or m.get('node')): m for m in LM['maps']}
    node_name = {n['id']: n['name'] for n in Wd['nodes']}
    def trail_of(key):
        place = map_by_key.get(key)
        out = []
        while place is not None and place.get('name'):
            out.append(place.get('name', ''))
            parent = place.get('parent')
            place = map_by_key.get(parent) if parent else None
        if key in map_by_key:
            x = map_by_key[key]
            base = node_name.get(x.get('node'), '')
            return '  ›  '.join([base] + out[::-1]) if base else '  ›  '.join(out[::-1])
        return node_name.get(key, '')
    auction_rows = []
    for a in LM['auctions']:
        key = next((k for k, m in map_by_key.items() if m.get('node') == a.get('node') and not m.get('parent')),
                   a.get('node'))
        sch = ('每年' if a['intervalYears'] == 1 else f'每隔{a["intervalYears"]}年') + \
            f'，于{a["month"]}月1日至28日开拍'
        auction_rows.append((a.get('name', ''), sch, trail_of(key),
                             npc_by_id.get(a.get('host'), a.get('host', '')),
                             str(a.get('fee', 0) * 1000) + '灵石'))
    nodes = [n['name'] for n in Wd['nodes']]
    node_paths = []
    for n in Wd['nodes']:
        dom = next((d['name'] for d in Wd['domains'] if d['id'] == n.get('domain')), '')
        node_paths.append((dom + ' → ' + n['name']) if dom else n['name'])
    sects = [next((n['name'] for n in Wd['nodes'] if n['id'] == s['node']), s['node']) for s in LM['sects']]
    point_name = None
    shop = B.get('shop')
    if isinstance(shop, dict):
        point_name = shop.get('pointsName')
    effects = []
    for key in ('effects', 'cards'):
        value = CR.get(key)
        if isinstance(value, list):
            for x in value:
                if isinstance(x, dict) and isinstance(x.get('name'), str):
                    effects.append(x['name'])
    enc = LM.get('encounters', [])
    pair_values = [compact(v) + '/' + compact(w) for v, w in zip(numbers, numbers[1:])]
    pair_values.extend(['1.2亿/1.5亿', '9000/1.2万', '1.5万/2万'])
    flow_names = []
    for group in (RT.get('realms', []), RT.get('additional', [])):
        for x in group:
            for part in (x.get('technique', {}), x.get('ability', {})):
                for key in ('flowName', 'passiveName', 'name'):
                    if isinstance(part.get(key), str) and part[key]:
                        flow_names.append(part[key])
    doctrines = [s['doctrine'] for s in LM['sects'] if s.get('doctrine')]
    quest_desc = [q.get('description', '') for q in Wd['quests'] + NP['quests'] if q.get('description')]
    first_sects = [next((n['name'] for n in Wd['nodes'] if n['id'] == s['node']), '') for s in LM['sects'][:2]]
    war_line = [f'{first_sects[0]}进攻{first_sects[1]}，遭守军击退。'] if len(first_sects) == 2 and all(first_sects) else ['金虹剑派进攻竹山宗，遭守军击退。']
    trails = []
    for m in LM['maps']:
        out = []
        seen = set()
        cur = m
        while cur is not None and id(cur) not in seen:
            seen.add(id(cur))
            if not cur.get('parent'):
                out.append(next((n['name'] for n in Wd['nodes'] if n['id'] == cur.get('node')), ''))
            else:
                out.append(cur.get('name', ''))
            parent = cur.get('parent')
            cur = next((x for x in LM['maps'] if (x.get('id') or x.get('node')) == parent), None) if parent else None
        t = '  ›  '.join(x for x in out[::-1] if x)
        if t and t not in trails:
            trails.append(t)
    first_sect = next((n['name'] for n in Wd['nodes'] if n['id'] == LM['sects'][0]['node']), '凌霄剑宗')
    reports = []
    dec_heiti = data / 'decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs'
    if dec_heiti.exists():
        txt = dec_heiti.read_text()
        if 'private static readonly string[] Reports' in txt:
            block = txt.split('private static readonly string[] Reports')[1].split('};')[0]
            reports = re.findall(r'"([^"]+)"', block)
    pools = {
        'trail': trails,
        'reports': reports or ['引灵台夜雨倒悬｜台下传出的叩声，竟与宁州修士所用的暗号相合。'],
        'pair': list(dict.fromkeys(pair_values)),
        'front_status': ['自主', '山门由' + first_sect + '占领', '臣服于' + first_sect],
        'grades': ['下品', '中品', '上品', '极品', '天品'],
        'grades9': ['七品', '八品', '九品', '十品', '十一品', '十二品', '十三品', '十四品', '十五品'],
        'buff_name': ['战斗状态'],
        'item_category': ['丹药', '法宝', '材料', '丹药材料'],
        'flow_name': spread(flow_names, 10),
        'doctrines': spread(doctrines, 10),
        'quest_desc': spread(quest_desc, 10),
        'war_line': war_line,
        'stage': STAGES,
        'ranks': RANKS,
        'elem': ['金', '木', '水', '火', '土'],
        'num': [str(v) for v in numbers],
        'n0': [f'{v:,}' for v in numbers],
        'xfmt': [fmt for v in numbers for fmt in (str(v), f'{v:,}', compact(v))],
        'compact': [compact(v) for v in numbers],
        'cur': spread([f'{v}灵石' for v in numbers], 12) + ['1,200灵石', '36000灵石'],
        'rank': ['灵阶', '仙阶', '原阶'],
        'req': ['七品以上妖兽材料 · 灵韵2', '十品以上妖兽材料 · 灵韵32'],
        'effect': spread(effects, 12) or ['无'],
        'points': [point_name] if point_name else ['兽渊积分'],
        'user': ['홍길동', '도우'],
        'beast': spread([b['name'] for b in B['beasts']], 12),
        'sect': spread(sects, 10),
        'node': spread(nodes, 10),
        'node_path': spread(node_paths, 10),
        'tiers': ['原阶', '灵阶', '仙阶', '太乙阶', '大罗阶', '道阶', '混沌阶', '天阶'],
        'domain': [d['name'] for d in Wd['domains']],
        'item': spread([x['name'] for x in II['items']] + [x['name'] for x in CR.get('items', {}).values()]
                       + [x['name'] for x in CR.get('recipes', [])], 12),
        'furnace': spread([x['name'] for x in CR['furnaces']], 12),
        'cave': spread([x['name'] for x in RS['caves']], 12),
        'inn': spread([x['name'] for x in RS['inns']], 12),
        'npc': spread([x['name'] for x in NP['npcs']], 12),
        'map': spread([m.get('name', '') for m in LM['maps'] if m.get('name')], 12),
        'quest': spread([q['name'] for q in Wd['quests'] + NP['quests']], 12),
        'enc_name': spread([e.get('name') for e in enc if e.get('name')], 12),
        'enc_help': spread([e.get('help') or e.get('name') for e in enc], 12),
        'enc_enemy': spread([e.get('enemy') for e in enc if e.get('enemy')], 12),
        'enc_aid': spread([e.get('aid') for e in enc if e.get('aid')], 12),
        'date': ['1024年3月5日', '217年11月12日'],
        'favor': [str(v) for v in sorted(favor_values)] or ['0'],
        'member_count': [str(v) for v in sorted(member_counts)] or ['1'],
        'item_quality': [str(v) for v in sorted(item_qualities)] or ['1'],
        'item_ids': [str(v) for v in sorted(item_ids)] or ['1'],
        'chapter_no': chapter_numbers or ['1'],
        'chapter_title': [t for t in chapter_titles if t] or ['名册无名'],
        'sect_titles': ['掌门', '长老', '弟子', '外门弟子', '内门弟子'],
        'sect_name': ['무명'],
        'schedule': schedules,
        'auction_name': auction_names,
        'auction_fee': auction_fees,
        'auction_rows': auction_rows,
        'salary_cur': salary_values or ['120000灵石'],
        'encounter_merit': encounter_merit or ['1'],
        'action_label': spread(actions, 10),
        'title': spread([t for t in step_titles if t], 10),
        'role': ['掌门', '长老', '弟子', '外门弟子', '内门弟子'],
        'player_title': ['外门弟子', '内门弟子', '亲传弟子', '长老', '大长老', '掌门', '执事'],
    }
    return pools


def W_node(Wd, node_id):
    node = next((n for n in Wd['nodes'] if n['id'] == node_id), None)
    if not node:
        return node_id
    dom = next((d for d in Wd['domains'] if d['id'] == node.get('domain')), None)
    return (dom['name'] + ' → ' + node['name']) if dom and dom.get('name') else node['name']


RULES = [
    (r'GetSelectedDisplayName', ('lit', ['真实境界', '筑基初期', '炼虚初期'])),
    (r'GetStageDisplayName|GetDisplayName|StageNames|RealmName|stageDisplayName|GetNativeLevelDisplayName', ('pool', 'stage')),
    (r'ImmortalCurrency\.Format', ('pool', 'cur')),
    (r'XianTiApi\.Format', ('pool', 'xfmt')),
    (r'Compact\(', ('pool', 'compact')),
    (r'ToString\("N0"\)', ('pool', 'n0')),
    (r'RankName\(', ('pool', 'rank')),
    (r'Requirement\(', ('pool', 'req')),
    (r'EffectName\(', ('pool', 'effect')),
    (r'PointsName', ('pool', 'points')),
    (r'Ranks\[', ('pool', 'ranks')),
    (r'Elements\[|"金木水火土"\[', ('pool', 'elem')),
    (r'NpcData\(|GetNpcDisplayName|recipe\.Name|art\.Name|sect\.Name|\bchosen\b|immortalWorldState\.Sect\.Name|val\.Name|LevelStr', ('pool', 'user')),
    (r'\.Enemy\b', ('pool', 'enc_enemy')),
    (r'\.Aid\b', ('pool', 'enc_aid')),
    (r'\.Help\b', ('pool', 'enc_help')),
    (r'[bB]east\w*\.Name|Beast\w*\.Name|highRealmBeastDefinition\.Name', ('pool', 'beast')),
    (r'cave\.Name|Cave\w*\.Name', ('pool', 'cave')),
    (r'\bf\.Name|[fF]urnace\w*\.Name', ('pool', 'furnace')),
    (r'inn\.Name', ('pool', 'inn')),
    (r'Domain\(.*\)\.Name', ('pool', 'domain')),
    (r'_map\.Name|\.LocationName', ('pool', 'map')),
    (r'\bi\.Name|front\.Name|immortalRealmSect\w*\.Name', ('pool', 'sect')),
    (r'Find\(.*\)\??\.Name|immortalNode\.Name|node\.NodeName|LuDianName|destination\.Name', ('pool', 'node')),
    (r'\b(?:value|value2|us|h|front|front2|item4|item2|item3|i)\.Name\b', ('pool', 'sect')),
    (r'DataDict\[.*\]\.name|item\w*\.Name\b|\bName\(', ('pool', 'item')),

    (r'immortalNpc\.Name|anon\.Npc\.Name', ('pool', 'npc')),
    (r'quest\.Name', ('pool', 'quest')),
    (r'\.Count\b|\.Count\(|\.Length\b|Merit|Herbs|Price\b|\bnum\d*\b|quantity|Turns|Progress|Mistakes|\bYin\b|\bYang\b|\b[a-zA-Z]*[iI]d\b|Level\b|Favor|\.Stock|\.Power|\.Wall|MoneyCost|Experience|SpiritStones|MaterialUnits|^\s*\(?\d+|Amount|Affinity|Days\(|\.Days\b|\.Tier\b|EXP\b|Math\.|CostCount|RewardCount|\.Count\(', ('pool', 'num')),
]


def pool_for(code, pools, line=''):
    # Contextual roles resolved from the source line before the general rules.
    if re.search(r'\.Message\b|\berror\b|ex\d*\.', code):
        return 'error', ['']
    if re.search(r'\bxianTiPair\b', code):
        return 'pair', pools['pair']
    if re.search(r'\b(?:hp|hpMaximum)\b', code):
        return 'num', pools['num']
    if 'o.CostItemId' in line and 'o.RewardItemId' in line:
        return None
    if '领得俸禄' in line and 'ImmortalCurrency.Format' in code:
        return 'salary_cur', pools['salary_cur']
    if '获得千灵石' in line and re.search(r'\bnum2\b', code):
        return 'encounter_merit', pools['encounter_merit']
    if re.search(r'\bDate\(', code) or re.search(r'values\.NpcId', code):
        return None
    if re.search(r'string\.Join|\.Select\(|Investigations', code):
        return None
    if re.search(r'\bsect\.Name\b', code):
        return None
    if re.search(r'\bsect\.Members\.Count\b', code):
        return 'member_count', pools['member_count']
    if re.search(r'ImmortalRealmSectState\.Ranks\[immortalRealmSectState\.Rank\]', code):
        return 'sect_titles', pools['sect_titles']
    if re.search(r'ImmortalCurrency\.Format\(ImmortalCurrency\.Price\(.*Salary', code):
        return 'cur', pools['cur']
    if re.search(r'\bval\.Name\b', code):
        return 'npc', pools['npc']
    if re.search(r'\bval\.LevelStr\b', code):
        return 'stage', pools['stage']
    if re.search(r'\bval\.Favor\b', code):
        return 'favor', pools['favor']
    if re.search(r'\bitem\.Quality\b', code):
        return 'item_quality', pools['item_quality']
    if re.search(r'\bitem\.ItemId\b', code):
        return 'item_ids', pools['item_ids']
    if re.search(r'\bfirst\b', code) and 'mainlineChapterRange' in line:
        return None
    if re.search(r'\bnum\b', code) and 'mainlineChapterRange' in line:
        return None
    if re.search(r'val2\[\(object\)"title"\]|val2\["title"\]', code):
        return 'chapter_title', pools['chapter_title']
    if re.search(r'\bsect\.(?:Capacity|Hall|Library|Garden|Elders\.Count|MonthlyMerit|IntakeMonth|Garden \* 2)', code):
        return 'num', pools['num']
    if re.search(r'PlayerEx\.GetMenPaiChengHao\(\)', code):
        return 'player_title', pools['player_title']
    if re.search(r'PlayerEx\.GetMenPaiShengWang\(\)|immortalRealmSectState\.(?:Prestige|Earned|Contribution|SalaryCredit)', code):
        return 'num', pools['num']
    if re.search(r'action\.(?:Label)', code) or re.search(r'\b(?:topic|s2|j)\.Label\b', code):
        return 'action_label', pools['action_label']
    if re.search(r'action\.(?:Days|Cost)', code):
        return 'num', pools['num']
    if re.search(r'\ba\.Schedule', code):
        return 'schedule', pools['schedule']
    if re.search(r'\b(?:IntervalYears|Month)\b', code):
        return 'num', pools['num']
    if re.search(r'\b(?:days|cost|level)\b', code):
        return 'num', pools['num']
    if re.search(r'\ba\.Name\b', code) and '.Schedule' in line:
        return 'auction_name', pools['auction_name']
    if re.search(r'\ba\.Schedule\b', code):
        return 'schedule', pools['schedule']
    if re.search(r'\bimmortalNpc\.Name\b', code):
        return 'npc', pools['npc']
    if re.search(r'ImmortalCurrency\.Format\(ImmortalCurrency\.Price\(a\.Fee\)\)', code):
        return 'auction_fee', pools['auction_fee']
    if re.search(r'\b(?:text|text2|text3|text4|text5)\b', code) and '"月 " + text' in line:
        return 'war_line', pools['war_line']
    if re.search(r'\.Trail\(|Trail\(', code):
        return 'trail', pools['trail']
    if re.search(r'\.Location\b|Location\(|Scene\(', code):
        return 'node_path', pools['node_path']
    if re.search(r'war\.Houses\[.*\]\.Name', code):
        return 'sect', pools['sect']
    if re.search(r'highRealmBeastDefinition\?\.Name', code):
        return 'beast', pools['beast']
    if re.search(r'\bf2\.Name\b', code):
        return 'furnace', pools['furnace']
    if re.search(r'\bvalue\.name\b', code):
        return 'item', pools['item']
    if re.search(r'immortalRealmSectDefinition\.Doctrine', code):
        return 'doctrines', pools['doctrines']
    if re.search(r'captured\.Description', code):
        return 'quest_desc', pools['quest_desc']
    if re.search(r'\bAction\(npc\)', code):
        return 'action_label', pools['action_label']
    if re.search(r'ImmortalLocalMap\.Instance\.Definition\.Name', code):
        return 'map', pools['map']
    if re.search(r'realmMembership\.Contribution|d\.AbilityCost|FlowStacks|PassiveCap', code):
        return 'num', pools['num']
    if re.search(r'AbilityElement|new string\[5\]', code):
        return 'elem', pools['elem']
    if re.search(r'd\.(?:FlowName|PassiveName)|flowName|passiveName', code):
        return 'flow_name', pools['flow_name']
    if re.search(r'(?i)(?:cooldown|requireditem|itemcount|selected\.itemcount|_page\b|_shoppage|_quantity|item2\.requireditemcount|\.quality\b|\.itemid\b|\.cooldowndays\b)', code):
        return 'num', pools['num']
    if re.search(r'\b(?:month|mine|m)\b|\.Year\b|\.Month\b|\.Day\b|\bYear\b|\bDay\b', code):
        return 'num', pools['num']
    if re.search(r'Reports\[', code):
        return 'reports', pools['reports']
    if re.search(r'RealmLife\.Name\(', code):
        return 'stage', pools['stage']
    if re.search(r'UpperVein\.ForNode\(', code):
        return 'num', pools['num']
    if re.search(r'GetDongFuName\(', code):
        return 'cave', pools['cave']
    if re.search(r'item\.Category', code):
        return 'item_category', pools['item_category']
    if re.search(r'\bactive\.Name\b', code):
        return 'beast', pools['beast']
    if re.search(r'\bactive\.Points\b', code):
        return 'num', pools['num']
    if re.search(r'GradeName\(', code):
        return 'grades9', pools['grades9']
    if re.search(r'Essence\(|\.I\b|\.Essence\b', code):
        return 'num', pools['num']
    if re.search(r'value3\.name', code):
        return 'buff_name', pools['buff_name']
    if re.search(r'\b(?:Essence|Impurity|Turns|Progress|Mistakes|Stars|Expected|Experience|RewardMerit|RewardHerbs)\b', code):
        return 'num', pools['num']
    if re.search(r'^\s*[ij]\s*$', code):
        return 'num', pools['num']
    if re.search(r'\bPlayerTitle\b|\bRank\b', code):
        return 'role', pools['role']
    if re.search(r'\bGrades\[', code):
        return 'grades', pools['grades']
    if re.search(r'\bcount\.Key\b', code):
        return 'sect', pools['sect']
    if re.search(r'war\.Houses\[.*\]\.Name', code):
        return 'sect', pools['sect']
    if re.search(r'\btext2\b', code) and '战力' in line:
        return 'front_status', pools['front_status']
    if re.search(r'\bfirst\b', code):
        return 'num', pools['num']
    if re.search(r'\.Value\b|\bvalue\b', code) and ('人，现有' in line or '清点' in line):
        return 'num', pools['num']
    if re.search(r'ToString\("yyyy', code):
        return 'date', pools['date']
    if re.search(r'\btext\b', code) and '（损耗' in line:
        return 'pair', pools['pair']
    if re.search(r'AvatarBase\)\w+\)\.name|Clean\(.*\.name\)', code):
        return 'user', pools['user']
    if re.search(r'\b(?:step\.Title|immortalStoryStep\.Title|ImmortalCampaign\.Title|next\.Title|captured\.Name)\b', code):
        return 'title', pools['title']
    if re.search(r'TierName\(', code):
        return 'tiers', pools['tiers']
    if re.search(r'ImmortalTaskLocations\.Node\(|ImmortalCampaign\.Location\(|\.Home\b|\.Trail\(', code):
        return 'node_path', pools['node_path']
    if re.search(r'AvatarBase\)Player\)\.name|Player\.name|PlayerEx\.Player.*name', code):
        return 'user', pools['user']
    if re.search(r'\bchosen\b|\bname\b', code) and re.search(r'拜入|改任|卸任|辞别|升任|立宗|名册|开山|加入', line):
        return 'npc', pools['npc']
    if re.search(r'\bschool\b', code):
        return 'sect', pools['sect']
    if re.search(r'\btitle\b', code):
        return 'role', pools['role']
    if re.fullmatch(r'\s*(?:name|chosen)\s*', code):
        if re.search(r'在册|清点', line):
            return 'sect', pools['sect']
        return ('npc', pools['npc']) if re.search(r'拜入|改任|卸任|辞别|升任|立宗|名册|开山|加入', line) else ('user', pools['user'])
    for pat, spec in RULES:
        if re.search(pat, code):
            kind, key = spec
            if kind == 'lit':
                return ('lit', key)
            if key in pools:
                return (key, pools[key])
            return None
    return None


def site_templates(line, pools):
    """Yield (expression, alternative index, text template holes, pools, families)."""
    out = []
    for region in regions(line):
        try:
            alts = alternatives(region)
        except RecursionError:
            alts = []
        for ai, seq in enumerate(alts):
            if not any(k == 'L' and HAN.search(v) for k, v in seq):
                continue
            hole_specs = []
            unbound = False
            for i, (kind, value) in enumerate(seq):
                if kind == 'H':
                    spec = pool_for(value, pools, line)
                    if spec is None:
                        unbound = True
                        break
                    hole_specs.append((i, spec))
            if unbound:
                continue
            out.append((region, ai, seq, hole_specs))
    return out


def expand_site(line, pools, limit=8):
    """Return list of (text, expr, alt) generated from this site expression."""
    rows = []
    for region, ai, seq, holes in site_templates(line, pools):
        if not holes:
            text = ''.join(v for k, v in seq if k == 'L')
            rows.append((text, region, ai))
            continue
        if any(spec[0] == 'auction_name' for _, spec in holes) and \
                {'schedule', 'trail', 'npc', 'auction_fee'}.issubset({spec[0] for _, spec in holes}):
            for record in pools.get('auction_rows', []):
                mapping = dict(zip(('auction_name', 'schedule', 'trail', 'npc', 'auction_fee'), record))
                pieces = []
                hi = 0
                for kind, value in seq:
                    if kind == 'L':
                        pieces.append(value)
                    else:
                        pieces.append(mapping[holes[hi][1][0]])
                        hi += 1
                rows.append((''.join(pieces), region, ai))
            continue
        slots = {str(idx): vals for idx, (_, (_, vals)) in enumerate(holes)}
        for combo in cover(slots, limit=limit):
            parts = []
            hi = 0
            for kind, value in seq:
                if kind == 'L':
                    parts.append(value)
                else:
                    parts.append(combo[str(hi)])
                    hi += 1
            text = ''.join(parts)
            if text.strip().endswith(('、', '，', '；', '：', '·')):
                continue
            if '，，' in text or '、、' in text or '每隔每隔' in text:
                continue
            if '臣服于' in text and text.endswith('占领'):
                continue
            if re.search(r'耗二十缕灵蕴[0-9]', text):
                continue
            rows.append((text, region, ai))
    return rows
