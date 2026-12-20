"""Fail closed on stale evidence, missing translations or altered placeholders."""
import collections
import hashlib
import json
from pathlib import Path
import re
import sys

HAN = re.compile('[㐀-鿿豈-﫿\U00020000-\U000323af]')
TOKEN = re.compile(r'\{[\w.:,-]+\}|%(?:\d+\$)?[sdif]')
TITLE = '{玩家称呼}'
ADDRESSED = {'ImmortalNpcs.description', 'ImmortalNpcs.text', 'story.dialogue'}


def verdict(context, source, rendered):
    if not isinstance(rendered, str) or not rendered.strip() or '\\n' in rendered:
        return 'anomaly'
    if source.count(TITLE) != rendered.count(TITLE):
        return 'anomaly'
    if sorted(TOKEN.findall(source)) != sorted(TOKEN.findall(rendered)):
        return 'anomaly'
    # Only the verified ImmortalAddress.Speech slot, never arbitrary braces.
    shown = rendered.replace(TITLE, '도우') if context in ADDRESSED else rendered
    if not HAN.search(shown):
        return 'complete'
    if TITLE in rendered and context not in ADDRESSED and rendered != source:
        return 'anomaly'
    return 'unchanged' if source == rendered else 'mixed'


def reason(kind, source, sites, evidence, game):
    if not sites:
        raise ValueError('missing provenance')
    key = hashlib.sha256(source.encode()).hexdigest()
    if kind in ('XianTi.dll', 'XianTi.HeTi.dll'):
        entry = evidence.get(key)
        prefix = 'Core:' if kind == 'XianTi.dll' else 'HeTi:'
        if entry and any(x.startswith(prefix) for x in entry['sourceOccurrences']):
            return [entry['reason'], entry['sourceOccurrences']]
    if kind == 'game-direct' and key in game and game[key]['sites'] == sites:
        return [game[key]['reason'], sites]
    if kind in ('data', 'lua') and all(p.startswith('StoryPacks/MainlineLua/') for p in sites):
        return ['historical backup only', 'HeTi:30028,30059,35209; 主线续篇编辑说明.md']
    if kind == 'data':
        if all(p.startswith('StoryPacks/示例剧情包/') for p in sites):
            return ['manifest Enabled=false', 'HeTi:37080']
        if all(re.fullmatch(r'StoryPacks/[^/]+/manifest\.json/Name', p) for p in sites):
            return ['manifest metadata', 'LoadManifest HeTi:37077; tools/extract.py']
        if all(re.fullmatch(r'(?:config/XianTi\.RealmStories|embedded_resources/RealmStories\.default)\.json/Realms/\d+/\w+/Blocks/\d+/Description', p) for p in sites):
            return ['block editor metadata, not command StoryText', 'Core:18501-18569']
        if all(re.fullmatch(r'config/XianTi\.ImmortalWorld\.json/nodes/\d+/kind', p) for p in sites):
            return ['node kind predicate', 'HeTi:21753-21771,26729; localization/exclusions.json forbidden']
    return None


def contract_status(entry, checks):
    # One obligation per expression. Every consumer site must pass independently.
    if entry['consumer'] == 'config/identifier/predicate':
        if checks:
            raise ValueError('display consumer cannot be excluded')
        return 'excluded'
    if not checks or set(checks) != set(entry['lines']):
        raise ValueError('missing display consumer')
    for failure in ('anomaly', 'mixed', 'unchanged'):
        if failure in checks.values():
            return failure
    if set(checks.values()) != {'complete'}:
        raise ValueError('display exemption')
    return 'complete'


def reviewed_pattern(source, sites, review, origins, components):
    # A quoted C# expression is not a rendered string. Only allow a reviewed
    # reconstruction artifact when every real Han literal is accounted for in
    # the same assembly's independently extracted IL. Never apply this rule to UI.
    key = hashlib.sha256(source.encode()).hexdigest()
    entry = review.get(key)
    if not entry:
        return None
    if not sites or sorted(entry['lines']) != sites or not entry['reason']:
        raise ValueError('synthetic provenance changed')
    evidence = collections.Counter()
    for site in sites:
        digest, assembly, values = origins[site]
        if digest != entry['lines'][site] or not values:
            raise ValueError('source changed: ' + site)
        for value in values:
            state = components.get((assembly, value))
            if state not in ('complete', 'excluded'):
                raise ValueError('unreviewed component at ' + site)
            evidence[state] += 1
    return [entry['reason'], sites, dict(evidence), entry.get('consumer'), key]


def check_consumer(site, reason, chain):
    # The pinned game emits identical strings for logs and UI. A hash or even
    # a matching source line alone is not evidence of a non-display sink.
    calls = chain.split('>')
    end = calls[-1]
    if re.search(r'UIPopTip|USelectBox|TMPro\.|::(?:set_text|SetText|AddText|Say|Show|Pop)\b', chain):
        raise ValueError('display consumer: ' + site)
    if reason in ('diagnostic', 'Debug.Log'):
        if end in ('UnityEngine.Debug::Log', 'UnityEngine.Debug::LogError', 'UnityEngine.Debug::LogWarning'):
            return
        # Null coalescing and a temporary item index interrupt linear scanning.
        if (site, end) in {
            ('System.Void KBEngine.Avatar::resetNode(JSONObject)@1050', 'brtrue.s'),
            ('System.Void NpcJieSuanManager::SendMessage(System.Int32)@745', 'stloc.s'),
        }:
            return
    elif reason in ('transform path', 'Transform.Get path'):
        if calls[0] in ('UnityEngine.Transform::Find', 'UIBase::Get'):
            return
    elif reason == 'RecordShengPing id':
        if site == 'System.Void KBEngine.WuDaoMag::addWuDaoEx(System.Int32,System.Int32)@126' and chain == 'System.Collections.Generic.Dictionary`2<System.String,System.String>::.ctor':
            return
    elif end in {
        'throw': {'System.Exception::.ctor'},
        'audio asset key': {'YSGame.MusicMag::PlayEffectMusic', 'YSGame.MusicMag::playMusic'},
        'GlobalValue.SetTalk source tag': {'GlobalValue::SetTalk'},
        'GlobalValue diagnostic argument': {'GlobalValue::Get', 'GlobalValue::Set'},
        'failInfoSB -> Debug.LogError': {'System.Text.StringBuilder::AppendLine'},
        'stringBuilder -> Debug.LogError': {'System.Text.StringBuilder::AppendLine'},
    }.get(reason, set()):
        return
    raise ValueError('unverified consumer: ' + site + ': ' + chain)


# Pin site, route and source together. Switching a popup to a panel
# lookup must fail even when the latter happens to return good Korean.
def fingerprint(entries):
    return hashlib.sha256(json.dumps(sorted(entries), ensure_ascii=False).encode()).hexdigest()


def score(version, output, root):
    work = output.parent
    policy = json.loads((root / 'localization/exclusions.json').read_text())
    game = json.loads(Path(__file__).with_name('game-internal.json').read_text())
    evidence = {**policy['nonDisplay'], **policy['retained']}
    counts = collections.defaultdict(collections.Counter)
    review = json.loads(Path(__file__).with_name('review.json').read_text())
    origins = dict(map(json.loads, (work / 'pattern-lines.jsonl').read_text().splitlines()))
    consumers = json.loads((work / 'consumers.json').read_text())
    for proof in game.values():
        for site in proof['sites']:
            check_consumer(site, proof['reason'], consumers[site])
    components = {}
    references = collections.Counter()
    contracts = list(map(json.loads, (work / 'contracts.jsonl').read_text().splitlines()))
    if fingerprint(contracts) != '3d1581c66859e7508be7e3da18877ed7b63d3b3f809610e7abd4eb0a59d1765f':
        raise ValueError('consumer binding drift')
    checked = collections.defaultdict(dict)
    with (work / 'contract-result').open() as results, (work / 'contract-input.jsonl').open() as inputs, \
            (work / (version + '.contracts.jsonl')).open('w') as report:
        for (key, site, route, text), raw, result in zip(contracts, inputs, results, strict=True):
            if json.loads(raw) != [route, text] or site in checked[key]:
                raise ValueError('duplicate or misrouted display check')
            rendered = json.loads(result)
            status = verdict(route, text, rendered)
            checked[key][site] = status
            print(json.dumps([status, key, site, route, text, rendered], ensure_ascii=False), file=report)
    seen_patterns = set()
    assembled = []
    traces = collections.defaultdict(list)
    coverage = collections.Counter()
    seen_sites = set()
    with (work / 'inventory.jsonl').open() as items, output.open() as translations, \
            (work / (version + '.jsonl')).open('w') as report, \
            (work / (version + '.residual.jsonl')).open('w') as residual, \
            (work / 'excluded.jsonl').open('a') as excluded:
        for raw, result in zip(items, translations, strict=True):
            kind, context, source, sites, overlap = json.loads(raw)
            rendered = json.loads(result)
            status = verdict(context, source, rendered)
            why = reason(kind, source, sites, evidence, game) if status == 'unchanged' else None
            if kind == 'assembled':
                assembled.append((sites, context, source))
            if kind == 'pattern':
                if status == 'anomaly' or context != 'synthetic-panel':
                    raise ValueError('invalid synthetic probe: ' + repr(sites))
                proof = reviewed_pattern(source, sites, review['synthetic'], origins, components)
                if proof:
                    seen_patterns.add(source)
                    references.update(proof[2])
                    if not proof[3]:
                        raise ValueError('missing consumer for ' + repr(sites))
                    coverage[proof[3]] += 1
                    key = proof[4]
                    status = contract_status(review['synthetic'][key], checked.get(key))
                    counts['contract'][status] += 1
                    counts['total'][status] += 1
                    if status == 'excluded':
                        print(json.dumps([proof[0], 'contract', sites, key]), file=excluded)
                    elif status != 'complete':
                        print(json.dumps([status, key, checked[key], 'contract', proof[3], sites]), file=residual)
                else:
                    counts['pattern'][status] += 1
                continue
            if why:
                status = 'excluded'
                print(json.dumps([why, kind, sites, source], ensure_ascii=False), file=excluded)
            if kind in ('XianTi.dll', 'XianTi.HeTi.dll'):
                components[kind, source] = status
                for site in sites:
                    chain = consumers[kind + ':' + site]
                    traces[kind].append((source, site, chain))
                    if why and re.search(r'UIPopTip|USelectBox|TMPro\.|::(?:set_text|SetText|AddText|Say|Show|Pop)\b', chain):
                        raise ValueError('excluded DLC display sink: ' + site)
            counts[kind][status] += 1
            counts['total'][status] += 1
            row = json.dumps([status, source, rendered, kind, context, sites, overlap], ensure_ascii=False)
            print(row, file=report)
            if status not in ('complete', 'excluded'):
                print(row, file=residual)
    if len(seen_patterns) != len(review['synthetic']):
        raise ValueError('reviewed source lines missing')
    print('Synthetic expressions:', len(seen_patterns), 'IL components:', dict(references))
    print('Synthetic only (outside totals):', dict(counts['pattern']), 'review origins:', dict(coverage))
    if sum(counts['pattern'].values()) != 234 or sum(counts['contract'].values()) != 168 or \
            counts['contract']['excluded'] != 6 or set(checked) - review['synthetic'].keys():
        raise ValueError('synthetic inventory drift')
    if fingerprint(assembled) != 'b4233a1aca13a72bfac65f4661ab4b424b2320343144529da98689e124fedc5a':
        raise ValueError('assembled input or consumer drift')
    if {k: fingerprint(v) for k, v in traces.items()} != {
        'XianTi.dll': 'cd6d6160037984eecae1f4c1b2a19dd352a49d5083516b753270fe837885f682',
        'XianTi.HeTi.dll': '14a276b214552347c62e3255349691bb46e9c989a38050f5fb31a9a71ab3af30',
    }:
        raise ValueError('DLC literal/IL site/consumer drift')
    if not all(k in counts for k in ('live', 'pattern', 'sample', 'data', 'lua', 'XianTi.dll',
                                      'XianTi.HeTi.dll', 'game-direct', 'Text', 'TextMeshProUGUI')):
        raise ValueError('incomplete inventory')
    with (work / 'indirect-review.jsonl').open() as sites, (work / 'indirect-result').open() as results, \
            (work / 'indirect-pending.jsonl').open('w') as todo, \
            (work / (version + '.indirect.jsonl')).open('w') as report:
        for raw, result in zip(sites, results, strict=True):
            key, source, callee = json.loads(raw)
            if key in seen_sites:
                raise ValueError('duplicate indirect site: ' + key)
            seen_sites.add(key)
            rendered = json.loads(result)
            status = verdict('journal.reward' if callee == 'UIPopTip::Pop' else 'panel', source, rendered)
            proof = review['indirect'].get(key)
            if proof and status != 'anomaly':
                digest, reason_text, origin = proof
                check_consumer(key, reason_text, consumers[key])
                if not reason_text or not origin or digest != hashlib.sha256(source.encode()).hexdigest():
                    raise ValueError('indirect literal drift: ' + key)
                status = 'excluded'
            counts['indirect'][status] += 1
            counts['total'][status] += 1
            print(json.dumps([status, key, source, rendered, proof], ensure_ascii=False), file=report)
            if status not in ('complete', 'excluded'):
                print(json.dumps([status, key, source, callee], ensure_ascii=False), file=todo)
    if len(seen_sites) != 525 or review['indirect'].keys() - seen_sites:
        raise ValueError('missing indirect evidence')
    import assemble
    assembly_exit = assemble.check(version, work)
    assembly = json.loads((work / (version + '.assemble.counts.json')).read_text())
    assembly_total = 0
    for family, states in assembly.items():
        for state, number in states.items():
            counts['assemble'][state] += number
            counts['total'][state] += number
            assembly_total += number
    if sum(counts['total'].values()) != 25833 - 402 + 525 + 3821 + 168 + assembly_total:
        raise ValueError('incomplete audit population')
    (work / (version + '.counts.json')).write_text(json.dumps(counts, indent=2))
    print(version, 'indirect', dict(counts['indirect']), 'assemble', dict(counts['assemble']),
          'total', dict(counts['total']))
    return int(assembly_exit != 0 or
               any(counts['total'][s] for s in ('unchanged', 'mixed', 'anomaly')) or
               any(counts['pattern'][s] for s in ('unchanged', 'mixed')) or
               bool((work / 'screen-diff.jsonl').stat().st_size))


if __name__ == '__main__':
    sys.exit(score(sys.argv[1], Path(sys.argv[2]), Path(sys.argv[3])))
