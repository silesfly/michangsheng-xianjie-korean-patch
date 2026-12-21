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
        if lit == 'yyyy年M月d日' and line[:m.start()].endswith('.ToString('):
            out.extend('年月日')
            continue
        if lit == '金木水火土' and line[m.end():].startswith('[_draft.Element]'):
            out.extend(lit)
            continue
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
            if depth > 0:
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
                if depth == 0:
                    ok = False
                    break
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
    expr = strip_parens(expr).strip()
    while expr.startswith('+'):
        expr = strip_parens(expr[1:]).strip()
    m = re.match(r'^(.*)\?\?\s*("(?:[^"\\]|\\.)*")$', expr, re.S)
    if m and level < 24:
        return alternatives(m.group(1), level + 1) + alternatives(m.group(2), level + 1)
    parts, _ = split_top(expr, '?')
    if len(parts) > 1 and level < 24:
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
    parts = [part for part in parts if part.strip()]
    if not parts:
        return [[('L', '')]]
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
        result = [a + b for a in result for b in sub][:128]
    return result


def regions(line):
    spans = mask(line)
    out, used = [], []

    def span_at(i):
        for x, y in spans:
            if x <= i <= y:
                return x, y
        return None

    for a, b in spans:
        if not HAN.search(line[a:b + 1]) or any(x <= a <= y for x, y in used):
            continue
        lo, hi = a, b
        # Extend left to the argument/concatenation boundary, preserving
        # grouping parentheses that open to the left and close to the right.
        i = lo - 1
        depth, left_opens = 0, 0
        while i >= 0:
            span = span_at(i)
            if span:
                i = span[0] - 1
                continue
            c = line[i]
            if c == '}' and depth == 0:
                break
            if c in ')]}':
                depth += 1
            elif c in '([{':
                if depth > 0:
                    depth -= 1
                else:
                    k = i - 1
                    while k >= 0 and line[k] == ' ':
                        k -= 1
                    prev = line[k] if k >= 0 else ''
                    call_like = (prev.isalnum() or prev in '_]>')
                    if call_like:
                        break
                    left_opens += 1
            elif depth == 0 and (c in ',;' or (c == '=' and line[i - 1:i] not in '=!<>' and line[i + 1:i + 2] != '=') or (c == '>' and line[i - 1:i] == '=') or line[max(0, i - 6):i + 1] == 'return '):
                break
            i -= 1
        left = i
        j = hi + 1
        depth = left_opens
        while j < len(line):
            span = span_at(j)
            if span:
                j = span[1] + 1
                continue
            c = line[j]
            if c in '([{':
                depth += 1
            elif c in ')]}':
                if depth == 0:
                    break
                depth -= 1
            elif depth == 0 and c in ',;':
                break
            j += 1
        right = j
        used.append((left + 1, right - 1))
        out.append(line[left + 1:right].strip())
    return out

def classify_sink(line, body='', class_name=''):
    if '论道时，对' in line or '"对" + text + "的感悟"' in line:
        return ['insight']
    if re.search(r'ex\d*\.Message\b', line):
        return ['msg']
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
    # Real config fields used by display lines that were previously unbound.
    item_desc_values = []
    for x in II.get('items', []):
        if isinstance(x, dict) and isinstance(x.get('description'), str):
            item_desc_values.append(x['description'])
    for x in LG.get('items', []):
        if isinstance(x, dict) and isinstance(x.get('description'), str):
            item_desc_values.append(x['description'])
    for x in CR.get('recipes', []):
        if isinstance(x, dict) and isinstance(x.get('description'), str):
            item_desc_values.append(x['description'])
    tech_desc_values, ability_desc_values, ability_name_values = [], [], []
    realm_techniques, realm_abilities, realm_art_names = [], [], []
    for group in (RT.get('realms', []), RT.get('additional', [])):
        for x in group:
            technique = x.get('technique') or {}
            ability = x.get('ability') or {}
            if isinstance(technique.get('name'), str) and technique['name']:
                realm_techniques.append(technique['name'])
                realm_art_names.append(technique['name'])
            if isinstance(ability.get('name'), str) and ability['name']:
                realm_abilities.append(ability['name'])
                realm_art_names.append(ability['name'])
            for part in (technique, ability):
                if isinstance(part.get('name'), str) and part['name']:
                    ability_name_values.append(part['name'])
                if isinstance(part.get('description'), str) and part['description']:
                    tech_desc_values.append(part['description'])
    for x in RA.get('abilities', []):
        if isinstance(x, dict):
            if isinstance(x.get('name'), str) and x['name']:
                ability_name_values.append(x['name'])
            if isinstance(x.get('description'), str) and x['description']:
                ability_desc_values.append(x['description'])
    production_labels = [x.get('label') for x in PR.get('sources', [])
                         if isinstance(x.get('label'), str) and x['label']]
    game_items_path = game / 'd_items.py.datas.json'
    game_items = rd(game_items_path) if game_items_path.exists() else {}
    game_item_name = {}
    for key, val in game_items.items():
        if isinstance(val, dict) and isinstance(val.get('name'), str):
            game_item_name[int(key) if str(key).isdigit() else key] = val['name']
    tier_name = {t.get('id'): t.get('name') for t in II.get('tiers', [])
                 if isinstance(t, dict) and t.get('id') is not None and t.get('name')}
    lg_item_name = {x.get('id'): x.get('name') for x in LG.get('items', [])
                    if isinstance(x, dict) and isinstance(x.get('name'), str)}
    def item_name(item_id):
        return (game_item_name.get(item_id, game_item_name.get(str(item_id), None)) or
                lg_item_name.get(item_id, '物品'))
    item_prices = set()
    for val in game_items.values():
        if isinstance(val, dict) and isinstance(val.get('price'), int) and val['price'] > 0:
            item_prices.add(val['price'])
    for x in LG.get('items', []):
        if isinstance(x, dict) and isinstance(x.get('price'), int) and x['price'] > 0:
            item_prices.add(x['price'])
    grid_loot_summary = []
    for m in LM['maps']:
        for ev in (m.get('grid') or {}).get('events', []) or []:
            items = ev.get('items') or []
            if items:
                parts = []
                for it in items:
                    if isinstance(it, dict) and isinstance(it.get('itemId'), int) and isinstance(it.get('count'), int):
                        parts.append(item_name(it['itemId']) + ' ×' + str(it['count']))
                if parts:
                    grid_loot_summary.append('、'.join(parts))
    furnace_summaries = []
    for f in CR.get('furnaces', []):
        if not isinstance(f, dict):
            continue
        ingredients = f.get('ingredients') or []
        counts = f.get('counts') or []
        parts = [item_name(i) + '×' + str(c) for i, c in zip(ingredients, counts)]
        furn_name = f.get('name', '')
        if furn_name:
            furnace_summaries.append(
                furn_name + ' · ' + tier_name.get(f.get('tier'), '天阶') +
                '\n容量' + str(f.get('capacity', '')) + '，耐久100。\n' +
                '、'.join(parts) + '，另需' + str(f.get('merit', 0)) + '千灵石；耗时7日。')
    mainline_labels_spirit, mainline_labels_immortal = [], []
    for pack_path in (data / 'raw_mod/StoryPacks').glob('**/*.json'):
        try:
            pack = rd(pack_path)
        except Exception:
            continue
        if not isinstance(pack, dict) or not isinstance(pack.get('chapters'), list):
            continue
        realm = '灵界' if 'Spirit' in str(pack_path) or pack.get('domain') == 'spirit' else '仙界'
        for idx, ch in enumerate(pack['chapters'], 1):
            if not isinstance(ch, dict):
                continue
            title = ch.get('title')
            if not isinstance(title, str) or not title:
                continue
            number = ch.get('number')
            if not isinstance(number, int):
                m = re.match(r'^第([0-9]+)章', title)
                number = int(m.group(1)) if m else idx
            short = title.split('·')[-1] if '·' in title else title
            label = realm + '·第' + str(number) + '章·' + short
            (mainline_labels_spirit if realm == '灵界' else mainline_labels_immortal).append(label)
    mainline_labels = (spread(list(dict.fromkeys(mainline_labels_spirit)), 8) +
                       spread(list(dict.fromkeys(mainline_labels_immortal)), 8))
    investigation_progress = []
    for pack_path in (data / 'raw_mod/StoryPacks').glob('**/*.json'):
        try:
            pack = rd(pack_path)
        except Exception:
            continue
        def walk_inv(node):
            if isinstance(node, dict):
                invs = node.get('investigations')
                if isinstance(invs, list) and invs and all(isinstance(x, dict) and x.get('label') for x in invs):
                    total = len(invs)
                    for done in range(total + 1):
                        rows_inv = []
                        for idx, inv in enumerate(invs):
                            if idx < done:
                                rows_inv.append('✓ ' + inv.get('label', '') + '：' + inv.get('finding', ''))
                            else:
                                rows_inv.append('· ' + inv.get('label', ''))
                        investigation_progress.append('\n查证进度 ' + str(done) + '/' + str(total) + '\n' + '\n'.join(rows_inv))
                for value in node.values():
                    walk_inv(value)
            elif isinstance(node, list):
                for value in node:
                    walk_inv(value)
        walk_inv(pack)
    investigation_progress = list(dict.fromkeys(investigation_progress))
    def option_details(o):
        text = '耗时 ' + str(o.get('days', 0)) + ' 日'
        if isinstance(o.get('costItemId'), int) and o['costItemId'] > 0:
            text += '；消耗 ' + item_name(o['costItemId']) + ' ×' + str(o.get('costCount', 0))
        text += '\n收获：'
        reward_id = o.get('rewardItemId')
        if isinstance(reward_id, int) and reward_id > 0:
            text += item_name(reward_id) + ' ×' + str(o.get('rewardCount', 0))
        exp = o.get('experience')
        if isinstance(exp, int) and exp > 0:
            if isinstance(reward_id, int) and reward_id > 0:
                text += '、'
            text += '修为 ' + f'{exp:,}'
        return text
    discovery_surveys, discovery_days, discovery_details, discovery_choices = [], [], [], []
    discovery_with_cost = []
    for m in LM['maps']:
        for site in m.get('sites', []) or []:
            disc = site.get('discovery')
            if not isinstance(disc, dict):
                continue
            survey = disc.get('survey')
            days = disc.get('surveyDays')
            if isinstance(survey, str) and survey:
                discovery_surveys.append(survey)
            if isinstance(days, int):
                discovery_days.append(str(days))
                if isinstance(survey, str) and survey:
                    discovery_choices.append(survey + '\n耗时 ' + str(days) + ' 日。')
            for opt in disc.get('options', []) or []:
                if not isinstance(opt, dict):
                    continue
                detail = option_details(opt)
                discovery_details.append(detail)
                if isinstance(opt.get('costItemId'), int) and opt['costItemId'] > 0:
                    discovery_with_cost.append(detail)
                label = opt.get('label')
                if isinstance(label, str) and label:
                    discovery_choices.append(label + '\n' + detail + '\n完成后此处的其他处置将关闭。')
    grid_event_names = []
    map_site_names = []
    for m in LM['maps']:
        for ev in (m.get('grid') or {}).get('events', []) or []:
            if isinstance(ev.get('name'), str) and ev['name']:
                grid_event_names.append(ev['name'])
        for site in m.get('sites', []) or []:
            if isinstance(site.get('name'), str) and site['name']:
                map_site_names.append(site['name'])
    step_targets = sorted(set(map_site_names + grid_event_names +
                              [n['name'] for n in NP['npcs'] if n.get('name')]))
    death_states = []
    for npc in NP['npcs']:
        stage = npc.get('stage')
        if isinstance(stage, int) and 0 <= stage < len(STAGES):
            parts = [p for p in (npc.get('title'), npc.get('name')) if isinstance(p, str) and p]
            if parts:
                death_states.append(' '.join(parts) + '（' + STAGES[stage] + '）')
    death_states = sorted(set(death_states))
    story_chapter_titles, battle_names = [], []
    def walk_story(obj):
        if isinstance(obj, dict):
            if isinstance(obj.get('chapters'), list):
                for ch in obj['chapters']:
                    if isinstance(ch, dict) and isinstance(ch.get('title'), str) and ch['title']:
                        story_chapter_titles.append(ch['title'])
            if isinstance(obj.get('battle'), dict):
                if isinstance(obj['battle'].get('name'), str) and obj['battle']['name']:
                    battle_names.append(obj['battle']['name'])
            for v in obj.values():
                walk_story(v)
        elif isinstance(obj, list):
            for v in obj:
                walk_story(v)
    ending_values = []
    for p in (data / 'raw_mod/StoryPacks').glob('**/*.json'):
        try:
            obj = rd(p)
        except Exception:
            continue
        walk_story(obj)
        def walk_endings(node):
            if isinstance(node, dict):
                ends = node.get('endings')
                if isinstance(ends, dict):
                    for key in ends:
                        if isinstance(key, str) and key:
                            ending_values.append(key)
                for value in node.values():
                    walk_endings(value)
            elif isinstance(node, list):
                for value in node:
                    walk_endings(value)
        walk_endings(obj)
    names = rd(game / 'd_WuDao.py.wudaoType.json')
    # X:5213-5219 delegates out-of-range ids to UpperDao.IsType.
    source = (data / 'decompiled/XianTi/XianTi.decompiled.cs').read_text()
    lower = re.search(r'bool IsTopic\(int id\)\s*\{\s*if \(id < (\d+) \|\| id > (\d+)\)\s*\{\s*return UpperDao.IsType\(id\);', source)
    upper = re.search(r'bool IsType\(int id\)\s*\{\s*if \(id >= (\d+)\)\s*\{\s*return id <= (\d+);', source)
    if not lower or not upper or lower.groups() + upper.groups() != ('1', '10', '201', '203'):
        raise ValueError('DaoDiscussionSafety/UpperDao bounds drift')
    upper_names = rd(data / 'raw_mod/embedded_resources/UpperDao.json')['types']
    wudao = [table[str(i)]['name1'] for bounds, table in ((lower, names), (upper, upper_names))
             for i in range(int(bounds[1]), int(bounds[2]) + 1)]
    if len(set(wudao)) != 13 or not all(wudao):
        raise ValueError('Invalid discussion topic names')
    dungeon_desc = (B.get('dungeon') or {}).get('description')
    intro_values = [ML.get('introduction')] if isinstance(ML.get('introduction'), str) else []
    epilogue_values = [ML.get('epilogue')] if isinstance(ML.get('epilogue'), str) else []
    node_name_map = {n['id']: n['name'] for n in Wd['nodes']}
    war_names = [next((n['name'] for n in Wd['nodes'] if n['id'] == sec['node']), sec['node']) for sec in LM['sects'][:4]]
    war_outcomes = ['遭守军击退。', '攻占山门。', '未能迫降。', '破去守山阵一重，阵力余14。']
    war_all_names = [node_name_map.get(sec['node'], sec['node']) for sec in LM['sects']]
    war_attack_prefixes, war_surrender_lines, war_reclaim_lines = [], [], []
    for i in range(min(len(war_all_names), 5)):
        for j in range(min(len(war_all_names), 5)):
            if i != j:
                a, b = war_all_names[i], war_all_names[j]
                war_attack_prefixes.append(a + '进攻' + b + '，')
                war_surrender_lines.append(a + '进攻' + b + '，' + b + '奉表臣服，每季纳贡。')
                war_reclaim_lines.append(a + '进攻' + b + '，' + a + '收复山门，自立门户。')
    war_attack_lines = []
    if len(war_names) >= 2:
        for i, outcome in enumerate(war_outcomes):
            an, bn = war_names[i % len(war_names)], war_names[(i + 1) % len(war_names)]
            war_attack_lines.append(f'1024年{i + 3}月 {an}进攻{bn}，{outcome}')
    patrol_lines = []
    for sect in LM['sects']:
        names = [node_name_map.get(n, n) for n in sect.get('patrol', [])]
        if names:
            patrol_lines.append('领取后到访：\n' + '\n'.join('· ' + n for n in names) +
                               '\n所得150贡献、150千灵石与15万灵石。')
            patrol_lines.append('领取后到访：\n' + '\n'.join('✓ ' + n for n in names) +
                               '\n所得150贡献、150千灵石与15万灵石。')
    item_choices = pools_item_names = [x['name'] for x in II.get('items', []) if x.get('name')][:4]
    duty_lines = ['本次宗务已交付。下个月可另领一项。',
                  '每月可从采办、除患、巡守中领取一项。任务不限时，完成后回本宗执事处交付；旧胜绩和接取前的到访不计入。']
    for name in (item_choices or ['物品']):
        duty_lines.append('交付 ' + name + ' ×3，所得120贡献、120千灵石与12万灵石。')
    for beast in [b['name'] for b in B['beasts'][:3] if b.get('name')]:
        duty_lines.append('击败：' + beast + '，所得180贡献、180千灵石与18万灵石。')
        duty_lines.append('已击败：' + beast + '，所得180贡献、180千灵石与18万灵石。')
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
    war_lines = []
    if len(war_names) >= 2:
        for i, outcome in enumerate(war_outcomes[:4]):
            a, b = war_names[i % len(war_names)], war_names[(i + 1) % len(war_names)]
            war_lines.append(f'1024年{i + 3}月 {a}进攻{b}，{outcome}')
    else:
        war_lines = ['1024年3月 金虹剑派进攻竹山宗，遭守军击退。']
    pools = {
        'trail': trails,
        'war_attack_prefix': spread(war_attack_prefixes, 12) or ['金虹剑派进攻竹山宗，'],
        'war_surrender_lines': spread(war_surrender_lines, 8) or ['金虹剑派进攻竹山宗，竹山宗奉表臣服，每季纳贡。'],
        'war_reclaim_lines': spread(war_reclaim_lines, 8) or ['金虹剑派进攻竹山宗，金虹剑派收复山门，自立门户。'],
        'small_num': spread([str(v) for v in sorted(v for v in nums if 1 <= v <= 999)], 12) or ['1'],
        'war_log2': ['\n'.join((war_lines * 2)[:2])],
        'war_log4': ['\n'.join((war_lines * 2)[:4])],
        'wudao': wudao,
        'dungeon_desc': [dungeon_desc] if isinstance(dungeon_desc, str) else ['无'],
        'introduction': spread(intro_values, 4) or ['无'],
        'epilogue': spread(epilogue_values, 4) or ['无'],
        'ending': spread(ending_values, 8) or ['无'],
        'patrol_joined': spread(patrol_lines, 8) or ['领取后到访：'],
        'duty_desc': spread(duty_lines, 16) or ['本次宗务已交付。'],
        'grid_loot_summary': spread(grid_loot_summary, 12) or ['物品 ×1'],
        'item_price': spread([str(v) for v in sorted(item_prices)], 12) or ['1000'],
        'furnace_summaries': furnace_summaries or ['仙炉 · 天阶\n容量1，耐久100。\n物品×1，另需1千灵石；耗时7日。'],
        'mainline_labels': spread(mainline_labels, 12) or ['灵界·第1章·名册无名'],
        'investigation_progress': spread(investigation_progress, 12) or ['\n查证进度 1/1\n· 目标'],
        'discovery_survey': spread(list(dict.fromkeys(discovery_surveys)), 12) or ['细查'],
        'discovery_days': spread(list(dict.fromkeys(discovery_days)), 12) or ['1'],
        'discovery_details': spread(list(dict.fromkeys(
            (discovery_with_cost[:2] + discovery_details))), 12) or ['耗时 1 日\n收获：修为 1'],
        'discovery_choices': spread(list(dict.fromkeys(discovery_choices)), 12) or ['细查\n耗时 1 日。'],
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
        'realm_technique': spread(realm_techniques, 12),
        'realm_ability': spread(realm_abilities, 12),
        'realm_art_name': spread(realm_art_names, 12),
        'realm_art_desc': spread(tech_desc_values, 12),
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
        'item_desc': spread(item_desc_values, 12) or ['无'],
        'tech_desc': spread(tech_desc_values, 12) or ['无'],
        'ability_desc': spread(ability_desc_values, 12) or ['无'],
        'ability_name': spread(ability_name_values, 12) or ['无'],
        'production_label': spread(production_labels, 12) or ['采集仙药'],
        'grid_event_names': spread(grid_event_names, 12) or ['敌人'],
        'step_targets': spread(step_targets, 12) or ['陆衡'],
        'death_state': spread(death_states, 12) or ['陆衡'],
        'story_chapter_title': spread(story_chapter_titles, 12) or ['名册无名'],
        'battle_name': spread(battle_names, 12) or ['妖兽'],
        'toxicity': ['100', '50', '25'],
        'quotient_yi': spread([f'{n / 1e8:.2f}'.rstrip('0').rstrip('.') for n in numbers if n >= 10 ** 8] or ['1'], 12),
        'quotient_wan': spread([f'{n / 1e4:.2f}'.rstrip('0').rstrip('.') for n in numbers if n >= 10 ** 4] or ['1'], 12),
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
    pools['reports_replaced'] = [r.replace('｜', '\n\u3000\u3000') for r in pools['reports']]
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


def pool_for(code, pools, line='', literals=''):
    # Contextual roles resolved from the source line before the general rules.
    if re.search(r'\.Message\b|\berror\b|ex\d*\.', code):
        return 'error', ['InvalidOperationException']
    if re.search(r'\bxianTiPair\b', code):
        return 'pair', pools['pair']
    if re.search(r'\b(?:hp|hpMaximum)\b', code):
        return 'num', pools['num']
    if code.strip() == 'price':
        return 'item_price', pools['item_price']
    if re.search(r'discovery\.Survey\b', code):
        return 'discovery_survey', pools['discovery_survey']
    if re.search(r'discovery\.SurveyDays\b', code):
        return 'discovery_days', pools['discovery_days']
    if re.search(r'site\.Discovery\.Survey\b', code):
        return 'discovery_survey', pools['discovery_survey']
    if re.search(r'site\.Discovery\.SurveyDays\b', code):
        return 'discovery_days', pools['discovery_days']
    if re.search(r'immortalDiscoveryOption\.Label|Details\(immortalDiscoveryOption\)', code):
        return 'discovery_choices', pools['discovery_choices']
    if 'immortalGridEvent.Items.Select' in code:
        return 'grid_loot_summary', pools['grid_loot_summary']
    if code.strip() == 'text' and 'text = text +' in line:
        return 'war_attack_prefix', pools['war_attack_prefix']
    if 'text = text +' in line and code.strip() in ('num', 'front2.Wall'):
        return 'small_num', pools['small_num']
    if re.search(r'war\.Log\.Take\(2\)', code):
        return 'war_log2', pools['war_log2']
    if re.search(r'war\.Log\.Take\(4\)', code):
        return 'war_log4', pools['war_log4']
    if re.search(r'\bitem2\.Name\b', code) and '仙界委托' in line:
        return 'quest', pools['quest']
    if 'row.name' in code or re.search(r'\b(?:item\.name|d\.Name|immortalItemDefinition\.Name)\b', code):
        return 'item', pools['item']
    if re.search(r'\b(?:item\.Description|item2\.Description|d\.Description)\b|_ItemJsonData\[.*?\]\["desc"\]', code):
        return 'item_desc', pools['item_desc']
    if 'definition.TechniqueDescription' in code:
        return 'tech_desc', pools['tech_desc']
    if 'definition.AbilityDescription' in code:
        return 'ability_desc', pools['ability_desc']
    if re.search(r'\babilityName\b', code):
        return 'ability_name', pools['ability_name']
    # RealmArtInfo is XianTi's real technique/ability record, not a generic item.
    # These sites must only draw names/descriptions from RealmTechniques.json.
    if code.strip() == 'item.Name' and 'item.IsTechnique' in line:
        if '功法·' in literals and 'realm_technique' in pools:
            return 'realm_technique', pools['realm_technique']
        if '神通·' in literals and 'realm_ability' in pools:
            return 'realm_ability', pools['realm_ability']
    if code.strip() == 'item.Name' and '功法/神通界面装备' in line and 'realm_art_name' in pools:
        return 'realm_art_name', pools['realm_art_name']
    if 'captured.Name' in line and 'captured.Description' in line and '是否领悟' in line:
        if code.strip() == 'captured.Name' and 'realm_art_name' in pools:
            return 'realm_art_name', pools['realm_art_name']
        if code.strip() == 'captured.Description' and 'realm_art_desc' in pools:
            return 'realm_art_desc', pools['realm_art_desc']
    if 'ImmortalTaskLocations.Delivery(' in code or re.search(r'\bNode\(world\b', code):
        return 'node_path', pools['node_path']
    if re.search(r'\bchapter2?\.Title\b', code):
        return 'story_chapter_title', pools['story_chapter_title']
    if re.search(r'\b__state\b', code) and '辞世。' in line:
        return 'death_state', pools['death_state']
    if 'immortalGridEvent.Name' in code:
        return 'grid_event_names', pools['grid_event_names']
    if 'source.Label' in code:
        return 'production_label', pools['production_label']
    if 'spiritMainlineStep.Battle.Name' in code:
        return 'battle_name', pools['battle_name']
    if 'NativeRealmAdvancement.ToxicityPercent' in code:
        return 'toxicity', pools['toxicity']
    if re.search(r'/ 100000000m', code):
        return 'quotient_yi', pools['quotient_yi']
    if re.search(r'/ 10000m', code):
        return 'quotient_wan', pools['quotient_wan']
    if code.strip() == 'realm' and '破境，晋入' in line:
        return 'stage', pools['stage']
    if code.strip() == 'oldSchool' and '离开' in line:
        return 'sect', pools['sect']
    if code.strip() == 'text' and '目标：' in line and 'step.Title' in line:
        return 'step_targets', pools['step_targets']
    if re.search(r'\bnpcName\b', code):
        return 'npc', pools['npc']
    if code.strip() == 'text' and ('的感悟' in line or '论道时' in line):
        return 'wudao', pools['wudao']
    if re.search(r'\btarget\.Name\b', code) or re.search(r'\bnode\.Name\b', code):
        return 'node', pools['node']
    if 'sect.Role(' in code:
        return 'sect_titles', pools['sect_titles']
    if 'HighRealmBeastConfig.DungeonDescription' in code:
        return 'dungeon_desc', pools['dungeon_desc']
    if re.search(r'\bData\.Introduction\b', code):
        return 'introduction', pools['introduction']
    if re.search(r'\bData\.Epilogue\b', code):
        return 'epilogue', pools['epilogue']
    if 'Campaign.Ending' in code:
        return 'ending', pools['ending']
    if 'ImmortalRealmSects.DutyDescription(' in code:
        return 'duty_desc', pools['duty_desc']
    if re.search(r'string\.Join\("\\n", d\.Patrol', code) or ('d.Patrol.Select' in code):
        return 'patrol_joined', pools['patrol_joined']
    if re.search(r'current\.Find\([^)]*\)\.Name', code):
        return 'node', pools['node']
    if re.search(r'immortalInn\.Name', code):
        return 'inn', pools['inn']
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
    # ImmortalPlayerSect.ChooseHome captures the player's sect name, not an NPC.
    if code.strip() == 'chosen' and '已立宗。山门位于' in line:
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
            literals = ''.join(v for k, v in seq if k == 'L')
            for i, (kind, value) in enumerate(seq):
                if kind == 'H':
                    spec = pool_for(value, pools, line, literals)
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
    regs = regions(line)
    if 'return text + "（损耗" + Compact(maximum - current)' in line:
        # X:20911: only show loss when unequal values round to the same label.
        return [(compact(cur) + '/' + compact(mx) + '（损耗' + compact(mx-cur) + '）', line, 0)
                for mx in (15000, 120000000, 1200000000000, 12000000000000000)
                for cur in (mx-1, mx-10000) if 0 < cur < mx and compact(cur) == compact(mx)]
    if '"金木水火土"[_draft.Element]' in line and '五行：' in line:
        return [('五行：' + element, line, 0) for element in '金木水火土']
    if '"你与" + npcName + "论道时，对" + text' in line:
        return [('在' + date + '你与' + npc + '论道时，对' + dao + '产生了感悟', line, 0)
                for date, npc, dao in itertools.product(pools['date'], pools['npc'], pools['wudao'])]
    if '奉表臣服，每季纳贡。' in line and regs:
        for text in pools.get('war_surrender_lines', []):
            rows.append((text, regs[0], 0))
        return rows
    if '收复山门，自立门户。' in line and regs:
        for text in pools.get('war_reclaim_lines', []):
            rows.append((text, regs[0], 0))
        return rows
    if 'o.CostItemId' in line and 'o.RewardItemId' in line and regs:
        for text in pools.get('discovery_details', []):
            rows.append((text, regs[0], 0))
        return rows
    if '查证进度' in line and 'step.Investigations' in line and regs:
        # full progress block generated from real story-pack investigations
        for text in pools.get('investigation_progress', []):
            rows.append((text, regs[0], 0))
        return rows
    if 'immortalDiscoveryOption == null' in line and 'site.Discovery.Survey' in line and regs:
        for text in pools.get('discovery_choices', []):
            rows.append((text, regs[0], 0))
        return rows
    if 'f2.Ingredients' in line and 'f2.Name' in line and regs:
        for text in pools.get('furnace_summaries', []):
            rows.append((text, regs[0], 0))
        return rows
    if 'mainlineChapterRange.Title' in line and regs:
        for text in pools.get('mainline_labels', []):
            rows.append((text, regs[0], 0))
        return rows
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
