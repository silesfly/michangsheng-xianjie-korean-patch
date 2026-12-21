"""Prepare KOPATCH input rows without changing source wording.

Raw queue files stay untouched.  This module writes separate KOPATCH input and
mapping records:
- ``@`` slot markers become sequential ``{0}``, ``{1}`` ... template slots.
- Unsupported display glyphs are stripped from the translatable segment and
  recorded with their offsets so they can be reassembled unchanged.  Text on
  both sides of such a glyph is split into separate segments/rows.
"""
from hashlib import sha256
import json
from pathlib import Path

# KOPATCH GLYPH_UNSUPPORTED: rare brackets / fullwidth vertical bar used as
# display separators, never translated themselves.
GLYPHS = '【】（）；［］「」『』《》〈〉〔〕〖〗｜'


def sha(value):
    return sha256(value.encode('utf-8')).hexdigest()


def convert_text(raw):
    """Return ordered pieces and slot records for one raw source string."""
    pieces = []
    buf = []
    buf_start = None
    slots = []
    glyphs = []
    slot_index = 0

    def flush():
        nonlocal buf, buf_start
        if buf:
            pieces.append({'kind': 'text', 'template': ''.join(buf), 'raw_start': buf_start})
            buf = []
            buf_start = None

    for offset, ch in enumerate(raw):
        if ch == '@':
            if buf_start is None:
                buf_start = offset
            buf.append('{' + str(slot_index) + '}')
            slots.append({'index': slot_index, 'placeholder': '{' + str(slot_index) + '}',
                          'raw_token': '@', 'raw_offset': offset})
            slot_index += 1
        elif ch in GLYPHS:
            flush()
            pieces.append({'kind': 'glyph', 'glyph': ch, 'raw_offset': offset})
            glyphs.append({'glyph': ch, 'raw_offset': offset})
        else:
            if buf_start is None:
                buf_start = offset
            buf.append(ch)
    flush()
    return pieces, slots, glyphs


def convert_entry(entry):
    raw = entry.get('source', '')
    pieces, slots, glyphs = convert_text(raw)
    segments = []
    ordered_pieces = []
    for piece in pieces:
        if piece['kind'] == 'text':
            seg = {'index': len(segments), 'template_source': piece['template'],
                   'raw_start': piece['raw_start']}
            segments.append(seg)
            ordered_pieces.append({'kind': 'text', 'segment_index': seg['index'],
                                   'raw_start': piece['raw_start']})
        else:
            ordered_pieces.append({'kind': 'glyph', 'glyph': piece['glyph'],
                                   'raw_offset': piece['raw_offset']})
    # Attach slot records to the segment that contains their placeholder.
    for seg in segments:
        seg_slots = []
        for slot in slots:
            if slot['placeholder'] in seg['template_source']:
                seg_slots.append(slot)
        seg['slots'] = seg_slots
    # Glyph neighbours in piece order (before/after segment indexes).
    glyph_records = []
    for pos, piece in enumerate(pieces):
        if piece['kind'] != 'glyph':
            continue
        before = next((pieces[i] for i in range(pos - 1, -1, -1) if pieces[i]['kind'] == 'text'), None)
        after = next((pieces[i] for i in range(pos + 1, len(pieces)) if pieces[i]['kind'] == 'text'), None)
        glyph_records.append({
            'glyph': piece['glyph'], 'raw_offset': piece['raw_offset'],
            'placement': 'prefix' if before is None and after is not None else
                         'suffix' if after is None and before is not None else
                         'middle' if before is not None and after is not None else 'only',
        })
    mapping = {
        'raw_id': entry.get('id'), 'raw_source': raw, 'raw_source_sha256': sha(raw),
        'template_source': segments[0]['template_source'] if len(segments) == 1 else None,
        'slot_count': len(slots), 'slots': slots,
        'glyph_count': len(glyphs), 'glyphs': glyphs,
        'segments': [{'index': s['index'], 'template_source': s['template_source'],
                      'raw_start': s['raw_start'], 'slots': s['slots']} for s in segments],
        'pieces': ordered_pieces,
    }
    rows = []
    if not segments:
        # Nothing translatable remains (glyph-only source): preserve a raw row.
        row = dict(entry)
        row['raw_id'] = entry.get('id')
        row['raw_source'] = raw
        row['slot_mapping'] = []
        row['glyph_mapping'] = glyph_records
        row['segment_index'] = 0
        rows.append(row)
    else:
        for seg in segments:
            row = dict(entry)
            row['raw_id'] = entry.get('id')
            row['id'] = entry['id'] if len(segments) == 1 else entry['id'] + '#' + str(seg['index'])
            row['source'] = seg['template_source']
            row['raw_source'] = raw
            row['source_sha256'] = sha(raw)
            row['template_source_sha256'] = sha(seg['template_source'])
            row['slot_mapping'] = seg['slots']
            row['glyph_mapping'] = glyph_records
            row['segment_index'] = seg['index']
            rows.append(row)
    return rows, mapping


def export_queue(src, dst, map_dst):
    entries = [json.loads(line) for line in Path(src).read_text().splitlines() if line.strip()]
    input_rows = []
    mappings = []
    for entry in entries:
        rows, mapping = convert_entry(entry)
        input_rows.extend(rows)
        mappings.append(mapping)
    dst.parent.mkdir(parents=True, exist_ok=True)
    with Path(dst).open('w') as stream:
        for row in input_rows:
            print(json.dumps(row, ensure_ascii=False), file=stream)
    with Path(map_dst).open('a') as stream:
        for mapping in mappings:
            print(json.dumps(mapping, ensure_ascii=False), file=stream)
    return {'entries': len(entries), 'rows': len(input_rows),
            'slots': sum(m['slot_count'] for m in mappings),
            'glyph_entries': sum(1 for m in mappings if m['glyph_count'])}


def export_queues(queue_dir, version):
    root = Path(queue_dir)
    mapping = root / (version + '-kopatch-mapping.jsonl')
    mapping.unlink(missing_ok=True)
    result = {}
    for name in ('untranslated', 'repolish'):
        src = root / (version + '-' + name + '.jsonl')
        if not src.exists():
            continue
        dst = root / (version + '-' + name + '.kopatch-input.jsonl')
        result[name] = export_queue(src, dst, mapping)
    return result


if __name__ == '__main__':
    import sys
    if len(sys.argv) != 3:
        raise SystemExit('usage: kopatch_input.py <queue_dir> <version>')
    print(json.dumps(export_queues(sys.argv[1], sys.argv[2]), ensure_ascii=False))
