# -*- coding: utf-8 -*-
"""Извлечение текста по страницам из PDF (для определения номеров страниц заголовков)."""
import re
import zlib


def _objects(data):
    objs = {}
    for m in re.finditer(rb'(\d+)\s+0\s+obj', data):
        num = int(m.group(1))
        start = m.end()
        end = data.find(b'endobj', start)
        if end < 0:
            continue
        objs[num] = data[start:end]
    return objs


def _stream(body):
    m = re.search(rb'stream\r?\n', body)
    if not m:
        return None
    raw = body[m.end():body.rfind(b'endstream')]
    if b'/FlateDecode' in body[:m.start()]:
        try:
            return zlib.decompress(raw)
        except Exception:
            try:
                return zlib.decompressobj().decompress(raw)
            except Exception:
                return None
    return raw


def _dict(body):
    m = re.search(rb'stream\r?\n', body)
    return body[:m.start()] if m else body


def _cmap(txt):
    cmap = {}
    for m in re.finditer(rb'beginbfchar(.*?)endbfchar', txt, re.S):
        for a, b in re.findall(rb'<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>', m.group(1)):
            try:
                cmap[int(a, 16)] = bytes.fromhex(b.decode()).decode('utf-16-be')
            except Exception:
                pass
    for m in re.finditer(rb'beginbfrange(.*?)endbfrange', txt, re.S):
        for a, b, rest in re.findall(
                rb'<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*(\[(?:[^\]]*)\]|<[0-9A-Fa-f]+>)',
                m.group(1)):
            lo, hi = int(a, 16), int(b, 16)
            if rest.startswith(b'['):
                for i, item in enumerate(re.findall(rb'<([0-9A-Fa-f]+)>', rest)):
                    try:
                        cmap[lo + i] = bytes.fromhex(item.decode()).decode('utf-16-be')
                    except Exception:
                        pass
            else:
                base = int(rest.strip(b'<>'), 16)
                for i in range(hi - lo + 1):
                    cmap[lo + i] = chr(base + i)
    return cmap


def extract_pages(path):
    data = open(path, 'rb').read()
    objs = _objects(data)
    decoded = {n: _stream(b) for n, b in objs.items()}

    font_cmap = {}
    for n, body in objs.items():
        dp = _dict(body)
        if b'/Type' in dp and b'/Font' in dp:
            m = re.search(rb'/ToUnicode\s+(\d+)\s+0\s+R', dp)
            if m:
                cm = decoded.get(int(m.group(1)))
                if cm is None:
                    cm = _stream(objs.get(int(m.group(1)), b''))
                if cm:
                    font_cmap[n] = _cmap(cm)

    name_font = {}
    for n, body in objs.items():
        for m in re.finditer(rb'/(F\d+)\s+(\d+)\s+0\s+R', _dict(body)):
            name_font[m.group(1).decode()] = int(m.group(2))

    pages = sorted(n for n, b in objs.items()
                   if re.search(rb'/Type\s*/Page[^s]', _dict(b)))

    result = []
    for pn in pages:
        dp = _dict(objs[pn])
        res_names = {}
        mres = re.search(rb'/Resources\s+(\d+)\s+0\s+R', dp)
        if mres:
            for m in re.finditer(rb'/(F\d+)\s+(\d+)\s+0\s+R', _dict(objs[int(mres.group(1))])):
                res_names[m.group(1).decode()] = int(m.group(2))
        else:
            mres = re.search(rb'/Resources\s*<<(.*?)>>', dp, re.S)
            if mres:
                for m in re.finditer(rb'/(F\d+)\s+(\d+)\s+0\s+R', mres.group(1)):
                    res_names[m.group(1).decode()] = int(m.group(2))
        res_names = res_names or name_font

        contents = []
        mc = re.search(rb'/Contents\s+(\d+)\s+0\s+R', dp)
        if mc:
            c = decoded.get(int(mc.group(1)))
            if c:
                contents.append(c)
        else:
            mc = re.search(rb'/Contents\s*\[(.*?)\]', dp, re.S)
            if mc:
                for num in re.findall(rb'(\d+)\s+0\s+R', mc.group(1)):
                    c = decoded.get(int(num))
                    if c:
                        contents.append(c)
        result.append(_decode(b'\n'.join(contents), res_names, font_cmap))
    return result


def _decode(content, res_names, font_cmap):
    lines = []
    cur = ''
    last_y = None
    cmap = {}
    tokens = re.finditer(
        rb'/(F\d+)\s+[-\d.]+\s+Tf|1 0 0 1\s+[-\d.]+\s+([-\d.]+)\s+Tm|'
        rb'\[(.*?)\]\s*TJ|\((.*?)\)\s*Tj|<([0-9A-Fa-f]+)>\s*Tj',
        content, re.S)
    for m in tokens:
        if m.group(1):
            cmap = font_cmap.get(res_names.get(m.group(1).decode(), -1), {})
        elif m.group(2):
            y = float(m.group(2))
            if last_y is not None and abs(y - last_y) > 1.5:
                if cur.strip():
                    lines.append(cur)
                cur = ''
            last_y = y
        elif m.group(3) is not None:
            for hx in re.findall(rb'<([0-9A-Fa-f]+)>', m.group(3)):
                cur += _hex(hx, cmap)
            for s in re.findall(rb'\(((?:\\.|[^()\\])*)\)', m.group(3)):
                cur += s.decode('latin-1')
        elif m.group(4) is not None:
            cur += m.group(4).decode('latin-1')
        elif m.group(5) is not None:
            cur += _hex(m.group(5), cmap)
    if cur.strip():
        lines.append(cur)
    return re.sub(r'[ \t]+', ' ', '\n'.join(l.strip() for l in lines))


def _hex(hx, cmap):
    hx = re.sub(rb'\s', b'', hx)
    if len(hx) % 2:
        hx += b'0'
    b = bytes.fromhex(hx.decode())
    out = ''
    if len(b) % 2 == 0 and cmap:
        for i in range(0, len(b), 2):
            out += cmap.get((b[i] << 8) | b[i + 1], '')
        if out.strip():
            return out
    return ''.join(cmap.get(x, '') for x in b)
