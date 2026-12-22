"""Replay XUnity.AutoTranslator 5.1.0 rule order over the base Korean patch dictionary.

Move from .local/rc-evidence/rule-order/replay_xunity510.py; this is the only copy.
Order (v5.1.0 source): files by full path DESCENDING (OrdinalIgnoreCase), rules appended,
then scanned from the END. Lookup: exact -> r: (last first) -> sr: (last first, each group
translated recursively, untranslated groups kept because Endpoint is empty).
Not modelled: scopes, rich text, preprocessors, whitespace variants, .NET/Python regex differences.

Usage:
  python3 tools/replay_xunity.py                 # UIText dump -> .local/rc-evidence/rule-order/
  python3 tools/replay_xunity.py --scan ROWS.tsv
        ROWS.tsv is the HookProbe scan table (site, context, source, output). Every output row
        is replayed and a row fails when the replay leaves Han or changes the output.
  python3 tools/replay_xunity.py --guard ROWS.tsv
        ROWS.tsv is the HookProbe guard table (site, context, source, ko). The source is replayed
        through XUnity to get the text the screen would show without the addon, and rows whose ko
        keeps Han while that replay has none are counted and listed (the new write guard).
  --data DIR    game data root (default: ~/workspace/무협위키/.local/graph/michangsheng-xianjie-data)
  --out FILE    report path (default: .local/rc-evidence/rule-order/<mode>.tsv)
"""
import argparse, collections, csv, os, re, sys

HAN = re.compile('[\u4e00-\u9fff]')
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.expanduser('~/workspace/무협위키/.local/graph/michangsheng-xianjie-data')


def decode(line):
    out, cur, i = [], '', 0
    while i < len(line):
        c = line[i]
        if c == '\\' and i + 1 < len(line):
            n = line[i + 1]; i += 2
            cur += {'n': '\n', 'r': '\r', '=': '=', '\\': '\\'}.get(n, '\\' + n)
            continue
        if c == '/' and line[i:i + 2] == '//': break
        if c == '=' and not out: out.append(cur); cur = ''
        else: cur += c
        i += 1
    out.append(cur)
    return out if len(out) == 2 else None


def load_translations(root):
    # XUnity reads the rule files from Translation/en/Text, not from plugins/Translations, which
    # only holds the dictionary the base patch ships (UIText.txt and the per-scene tables).
    folder = os.path.join(root, 'Translation/en/Text')
    files = [f for f in os.listdir(folder) if f.endswith('.txt') and not f.startswith('_') and f != 'resizer.txt']
    files.sort(key=str.upper, reverse=True)
    exact, r, sr, seen, bad = {}, [], [], set(), 0
    for f in files:
        for no, raw in enumerate(open(os.path.join(folder, f), encoding='utf-8-sig').read().splitlines(), 1):
            p = decode(raw)
            if not p or not p[0] or not p[1]: continue
            k, v = p
            kind = 'sr' if k.startswith('sr:') else 'r' if k.startswith('r:') else ''
            if not kind: exact[k] = v; continue
            if k in seen: continue
            seen.add(k)
            pat = k[len(kind) + 1:]
            if len(pat) > 1 and pat[0] == pat[-1] == '"': pat = pat[1:-1]
            if len(v) > 1 and v[0] == v[-1] == '"': v = v[1:-1]
            if kind == 'sr':
                # XUnity wraps a whole-string rule in ^...$ itself, keeping any inline flags
                # first (RegexTranslation.cs: the pattern is built as "^(?flags)...$").
                if not pat.startswith('^'): pat = '^' + pat
                if not pat.endswith('$'): pat += '$'
                fl = re.match(r'\^((?:\(\?[a-z]+\))+)', pat)
                if fl: pat = fl.group(1) + r'\A' + pat[fl.end():]
            try: (sr if kind == 'sr' else r).append((re.compile(pat), v, f'{f}:{no}'))
            except re.error: bad += 1
    return files, exact, r, sr, bad


def make_translate(exact, r, sr):
    def fill(tpl, m, fn):
        for g in range(m.re.groups, 0, -1):
            tpl = tpl.replace(f'${g}', '' if m.group(g) is None else fn(m.group(g)))
        return tpl

    def tr(s, depth=0):
        if not s.strip() or not HAN.search(s): return s, ''
        if s in exact: return exact[s], 'exact'
        core = s.strip()
        if core in exact:
            a = s.index(core); return s[:a] + exact[core] + s[a + len(core):], 'exact'
        for rx, v, at in reversed(r):
            m = rx.search(s)
            if m: return fill(v, m, lambda x: x), 'r ' + at
        if depth < 50:
            for rx, v, at in reversed(sr):
                m = rx.search(s)
                if m: return fill(v, m, lambda x: tr(x, depth + 1)[0]), 'sr ' + at
        return s, ''
    return tr


def unescape(s):
    return s.replace('\\n', '\n').replace('\\r', '\r')


def dump_uitext(root, out, tr):
    rows, total, stat = [], 0, collections.Counter()
    done = set()
    path = os.path.join(root, 'plugins/Translations/UIText.txt')
    for no, line in enumerate(open(path, encoding='utf-8-sig'), 1):
        a = line.rstrip('\r\n').split('¤')
        if len(a) < 2 or a[0] == a[1] or a[0] in done or not HAN.search(a[0]): continue
        done.add(a[0]); total += 1
        src = a[0].replace('\\n', '\n').replace('\\r', '\r')
        text, rule = tr(src)
        if not rule: stat['no XUnity rule (dictionary can apply)'] += 1
        elif HAN.search(text): stat['PREEMPTED, Han left'] += 1
        rows.append((no, a[0], a[1], text.replace('\n', '\\n'), rule))
        if not HAN.search(text): stat['XUnity result without Han'] += 1
    with open(out, 'w', encoding='utf-8', newline='') as h:
        w = csv.writer(h, delimiter='\t'); w.writerow(['uitext_line', 'source', 'dictionary_ko', 'xunity_result', 'rule']); w.writerows(rows)
    print('UIText entries', total, dict(stat), 'preempted rows', len(rows))
    print('KNOWN SCREEN CASE:', tr('选择越多难度越高,道友谨慎选择'))


def scan(root, rows_path, out, tr):
    stat, bad = collections.Counter(), []
    with open(rows_path, encoding='utf-8') as h:
        for row in csv.DictReader(h, delimiter='\t'):
            text = unescape(row['output'])
            stat['rows'] += 1
            if not text.strip():
                stat['empty'] += 1; bad.append((row['site'], row['context'], row['source'], '', 'empty')); continue
            replayed, rule = tr(text)
            if HAN.search(replayed):
                stat['replay left Han'] += 1; bad.append((row['site'], row['context'], row['source'], replayed, rule or 'no rule'))
            elif replayed != text:
                stat['replay changed output'] += 1; bad.append((row['site'], row['context'], row['source'], replayed, rule))
            elif rule:
                stat['rule touched, no Han'] += 1
            else:
                stat['untouched'] += 1
    with open(out, 'w', encoding='utf-8', newline='') as h:
        w = csv.writer(h, delimiter='\t'); w.writerow(['site', 'context', 'source', 'replayed', 'rule']); w.writerows(bad)
    print('SCAN', dict(stat), 'failures', len(bad))
    for r in bad[:12]: print(' ', r[0], '|', r[1], '|', r[3][:60], '|', r[4])
    return 0 if not bad else 1


def guard(root, rows_path, out, tr):
    stat, hits = collections.Counter(), []
    with open(rows_path, encoding='utf-8') as h:
        for row in csv.DictReader(h, delimiter='\t'):
            src, ko = unescape(row['source']), unescape(row['ko'])
            shown, rule = tr(src)
            stat['rows'] += 1
            if not ko.strip():
                stat['empty ko'] += 1; continue
            if HAN.search(ko) and not HAN.search(shown):
                stat['guard hits'] += 1
                hits.append((row['site'], row['context'], src.replace('\n', '\\n'),
                             shown.replace('\n', '\\n'), ko.replace('\n', '\\n'), rule or 'no rule'))
    with open(out, 'w', encoding='utf-8', newline='') as h:
        w = csv.writer(h, delimiter='\t')
        w.writerow(['site', 'context', 'source', 'xunity_result', 'ko', 'rule']); w.writerows(hits)
    print('GUARD', dict(stat), 'hits', len(hits))
    for r in hits[:20]: print(' ', r[0], '|', r[1], '|', r[2][:60], '|', r[3][:60], '|', r[4][:60])
    return 0


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument('--data', default=DATA)
    ap.add_argument('--root')
    ap.add_argument('--scan')
    ap.add_argument('--guard')
    ap.add_argument('--out')
    args = ap.parse_args(argv)
    root = args.root or os.path.join(args.data, 'raw_koreapatch')
    files, exact, r, sr, bad = load_translations(root)
    print('files', files)
    print('exact', len(exact), 'r', len(r), 'sr', len(sr), 'bad', bad)
    tr = make_translate(exact, r, sr)
    if args.guard:
        out = args.out or os.path.join(HERE, '.local/rc-evidence/rule-order/guard.tsv')
        return guard(root, args.guard, out, tr)
    if args.scan:
        out = args.out or os.path.join(HERE, '.local/rc-evidence/rule-order/scan-replay.tsv')
        return scan(root, args.scan, out, tr)
    out = args.out or os.path.join(HERE, '.local/rc-evidence/rule-order/uitext-preempted.tsv')
    dump_uitext(root, out, tr)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
