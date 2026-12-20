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
    if sorted(TOKEN.findall(source)) != sorted(TOKEN.findall(rendered)):
        return 'anomaly'
    # Only the verified ImmortalAddress.Speech slot, never arbitrary braces.
    shown = rendered.replace(TITLE, '도우') if context in ADDRESSED else rendered
    if not HAN.search(shown):
        return 'complete'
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


def score(version, output, root):
    work = output.parent
    policy = json.loads((root / 'localization/exclusions.json').read_text())
    game = json.loads(Path(__file__).with_name('game-internal.json').read_text())
    evidence = {**policy['nonDisplay'], **policy['retained']}
    counts = collections.defaultdict(collections.Counter)
    with (work / 'inventory.jsonl').open() as items, output.open() as translations, \
            (work / (version + '.jsonl')).open('w') as report, \
            (work / (version + '.residual.jsonl')).open('w') as residual, \
            (work / 'excluded.jsonl').open('a') as excluded:
        for raw, result in zip(items, translations, strict=True):
            kind, context, source, sites, overlap = json.loads(raw)
            rendered = json.loads(result)
            status = verdict(context, source, rendered)
            why = reason(kind, source, sites, evidence, game) if status == 'unchanged' else None
            if why:
                status = 'excluded'
                print(json.dumps([why, kind, sites, source], ensure_ascii=False), file=excluded)
            counts[kind][status] += 1
            counts['total'][status] += 1
            row = json.dumps([status, source, rendered, kind, context, sites, overlap], ensure_ascii=False)
            print(row, file=report)
            if status not in ('complete', 'excluded'):
                print(row, file=residual)
    (work / (version + '.counts.json')).write_text(json.dumps(counts, indent=2))
    print(version, dict(counts['total']))
    if not all(k in counts for k in ('live', 'pattern', 'sample', 'data', 'lua', 'XianTi.dll',
                                      'XianTi.HeTi.dll', 'game-direct', 'Text', 'TextMeshProUGUI')):
        raise ValueError('incomplete inventory')
    pending = 0
    with (work / 'indirect-review.jsonl').open() as sites, (work / 'indirect-result').open() as results, \
            (work / 'indirect-pending.jsonl').open('w') as todo:
        for raw, result in zip(sites, results, strict=True):
            key, source, callee = json.loads(raw)
            status = verdict('panel', source, json.loads(result))
            if status != 'complete':
                print(json.dumps([status, key, source, callee], ensure_ascii=False), file=todo)
                pending += 1
    print('Indirect unverified sites:', pending)
    return int(any(counts['total'][s] for s in ('unchanged', 'mixed', 'anomaly')) or
               bool((work / 'screen-diff.jsonl').stat().st_size) or
               pending > 0)


if __name__ == '__main__':
    sys.exit(score(sys.argv[1], Path(sys.argv[2]), Path(sys.argv[3])))
