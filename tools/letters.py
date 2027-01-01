# Makes game/letters.bin: the letters on signs, gates and drones as flat triangles, cut out of the fonts in tools/fonts (licence OFL, see docs/FONTS.txt).
# Needs fontTools and shapely 2.1.  python tools/letters.py [picture.png]     Read by game/Letters.cs; the order of the fonts is that of the enum Letters
import struct, sys, os, math, shapely
from shapely.geometry import LineString
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools.pens.recordingPen import DecomposingRecordingPen
here = os.path.dirname(os.path.abspath(__file__)); BIG = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'; REST = '0123456789-/'; UNIT = 8000
FONTS = [('BlackOpsOne-Regular', 0, BIG + REST, 1), ('RobotoCondensed', 700, BIG + REST, 1), ('BebasNeue-Regular', 0, BIG + REST, 1), ('Lobster-Regular', 0, BIG + BIG.lower() + REST, 1.22), ('PlayfairDisplay', 750, BIG + REST, 0.96)] # file, weight, characters, size

def rings(font, name, fine):                                    # outlines as closed rows of points; fine: longest error of a curve
    pen = DecomposingRecordingPen(font.getGlyphSet()); font.getGlyphSet()[name].draw(pen); out, ring = [], []
    def curve(*p):
        n = len(p) - 1; flat = sum(math.dist(a, b) for a, b in zip(p, p[1:])); k = max(1, math.ceil(math.sqrt(flat/fine)*0.22))
        for i in range(1, k + 1):
            q = [tuple(c) for c in p]
            while len(q) > 1: q = [((1 - i/k)*a[0] + i/k*b[0], (1 - i/k)*a[1] + i/k*b[1]) for a, b in zip(q, q[1:])]
            ring.append(q[0])
    for op, a in pen.value:
        if op == 'moveTo': ring = [a[0]]
        elif op == 'lineTo': ring.append(a[0])
        elif op == 'curveTo': curve(ring[-1], *a)
        elif op == 'qCurveTo':
            a = list(a)
            if a[-1] is None: a[-1] = ((a[0][0] + a[-2][0])/2, (a[0][1] + a[-2][1])/2); ring = [a[-1]]   # a ring without a corner
            for i, c in enumerate(a[:-1]): e = a[i + 1] if i == len(a) - 2 else ((c[0] + a[i + 1][0])/2, (c[1] + a[i + 1][1])/2); curve(ring[-1], c, e)
        elif op in ('closePath', 'endPath') and len(ring) > 2: out.append([p for p, q in zip(ring, ring[1:] + ring[:1]) if math.dist(p, q) > 1e-6])
    return out

def solid(rs):                                                  # what the font fills: everywhere the outlines wind round a point, also where they cross themselves
    lines = shapely.unary_union([LineString(r + r[:1]) for r in rs]); faces = []
    for f in shapely.get_parts(shapely.polygonize(list(shapely.get_parts(lines)))):
        p = f.representative_point(); w = 0
        for r in rs:
            for (x0, y0), (x1, y1) in zip(r, r[1:] + r[:1]):
                if (y0 > p.y) != (y1 > p.y) and x0 + (p.y - y0)*(x1 - x0)/(y1 - y0) > p.x: w += 1 if y1 > y0 else -1
        if w: faces.append(f)
    return shapely.unary_union(faces)

def lookups(table, tag): return [l for r in table.table.FeatureList.FeatureRecord if r.FeatureTag == tag for l in r.Feature.LookupListIndex] if table else []
def plain(s): return s.ExtSubTable if hasattr(s, 'ExtSubTable') else s
def lining(font):                                               # figures as tall as capital letters, where the font has two kinds
    m = {}
    for i in set(lookups(font.get('GSUB'), 'lnum')):
        for s in font['GSUB'].table.LookupList.Lookup[i].SubTable: m.update(getattr(plain(s), 'mapping', {}))
    return m
def kerning(font, names):
    k = {}
    for i in sorted(set(lookups(font.get('GPOS'), 'kern'))):
        for s in map(plain, font['GPOS'].table.LookupList.Lookup[i].SubTable):
            if s.LookupType != 2: continue
            cover = set(s.Coverage.glyphs)
            for a in names:
                if a not in cover: continue
                if s.Format == 1: found = {r.SecondGlyph: r.Value1 for r in s.PairSet[s.Coverage.glyphs.index(a)].PairValueRecord}
                else: row = s.Class1Record[s.ClassDef1.classDefs.get(a, 0)].Class2Record; found = {b: row[s.ClassDef2.classDefs.get(b, 0)].Value1 for b in names}
                for b in names:
                    if b in found and (a, b) not in k: k[a, b] = getattr(found[b], 'XAdvance', 0) or 0
    return k

data, show = bytearray(struct.pack('<B', len(FONTS))), []
for file, weight, chars, size in FONTS:
    font = TTFont(f'{here}/fonts/{file}.ttf')
    if weight: font = instancer.instantiateVariableFont(font, {'wght': weight})
    cmap, tall = font.getBestCmap(), lining(font); name = {c: tall.get(cmap[ord(c)], cmap[ord(c)]) for c in chars}; cap = max(y for r in rings(font, name['H'], 1) for _, y in r); k = size/cap; total = 0; data += struct.pack('<B', len(chars))
    for c in chars:
        shape = solid(rings(font, name[c], cap*0.004)); points, index = {}, []
        for t in shapely.get_parts(shapely.constrained_delaunay_triangles(shape)):
            for x, y in list(t.exterior.coords)[:3]: index.append(points.setdefault((round(x*k*UNIT), round((y - cap/2)*k*UNIT)), len(points)))
        area = sum(abs(shapely.Polygon(list(t.exterior.coords)).area) for t in shapely.get_parts(shapely.constrained_delaunay_triangles(shape))); assert abs(area - shape.area) < 1e-3*shape.area, (file, c)
        data += struct.pack('<cHHH', c.encode(), round(font['hmtx'][name[c]][0]*k*UNIT), len(points), len(index)) + b''.join(struct.pack('<hh', *p) for p in points) + struct.pack(f'<{len(index)}H', *index); total += len(index)//3; show.append((file, c, list(points), index))
    back = {v: c for c, v in name.items()}; pairs = [(back[a], back[b], round(v*k*UNIT)) for (a, b), v in kerning(font, list(back)).items() if v]; data += struct.pack('<H', len(pairs)) + b''.join(struct.pack('<cch', a.encode(), b.encode(), v) for a, b, v in pairs); print(f'{file}: {len(chars)} letters, {total} triangles, {len(pairs)} pairs')
open(f'{here}/../game/letters.bin', 'wb').write(data); print(len(data), 'bytes')
if len(sys.argv) > 1:
    from PIL import Image, ImageDraw
    im = Image.new('RGB', (40*64, 7*90), (40, 46, 50)); d = ImageDraw.Draw(im); col = row = 0; last = None
    for file, c, pts, ix in show:
        if file != last or col == 40: row += last is not None; col = 0; last = file
        q = [(col*64 + 8 + x/UNIT*42, row*90 + 45 - y/UNIT*42) for x, y in pts]; col += 1
        for i in range(0, len(ix), 3): d.polygon([q[j] for j in ix[i:i+3]], fill=(235, 235, 230))
    im.save(sys.argv[1])
