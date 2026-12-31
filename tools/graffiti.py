# Paints game/graffiti.png: what has been sprayed on the walls of the old foundry. Every picture is made of strokes like with a real can: soft edge,
# haze of fine drops round it, uneven cover, paint that runs where the hand was slow. Needs numpy and Pillow.  python tools/graffiti.py [folder for single pictures]
import sys, numpy as np
from PIL import Image

PX = 200                                                    # pixels per metre on the wall
rng = np.random.default_rng(7)
def smooth(a, b, x): t = np.clip((x - a)/(b - a), 0, 1); return t*t*(3 - 2*t)
def noise(h, w, cell, r=None):                              # soft clouds, 0..1; cell in metres, one number or (across, up)
    r = r or rng; cx, cy = cell if isinstance(cell, tuple) else (cell, cell); n = (max(2, int(h/PX/cy) + 3), max(2, int(w/PX/cx) + 3)); g = Image.fromarray((r.random(n)*255).astype(np.uint8)); return np.asarray(g.resize((w, h), Image.BICUBIC), float)/255
def spline(p, n=9):                                         # smooth line through the points (x, y, radius)
    p = np.array(p, float); q = np.vstack([2*p[0] - p[1], p, 2*p[-1] - p[-2]]); out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i-1], q[i], q[i+1], q[i+2]
        for k in range(n): t = k/n; out.append(0.5*(2*b + (c - a)*t + (2*a - 5*b + 4*c - d)*t*t + (3*b - a - 3*c + d)*t**3))
    return np.array(out + [p[-1]])

class Wall:
    def __init__(s, w, h, seed=0):
        s.w, s.h = w, h; s.W, s.H = int(w*PX), int(h*PX); s.rgb = np.zeros((s.H, s.W, 3)); s.a = np.zeros((s.H, s.W)); s.r = np.random.default_rng(seed + 100)
        y, x = np.mgrid[0:s.H, 0:s.W]; s.x = (x + 0.5)/PX; s.y = h - (y + 0.5)/PX                                # metres, y upwards
        s.grain = s.r.random((s.H, s.W)); k = 0.012; s.wx = s.x + (noise(s.H, s.W, 0.35, s.r) - 0.5)*k*2 + (noise(s.H, s.W, 0.06, s.r) - 0.5)*k*0.5; s.wy = s.y + (noise(s.H, s.W, 0.35, s.r) - 0.5)*k*2 + (noise(s.H, s.W, 0.06, s.r) - 0.5)*k*0.5   # an unsteady hand
        s.runs = []
    def lay(s, ink, a):                                     # paint over what is there
        a = np.clip(a, 0, 1); out = a + s.a*(1 - a); k = np.where(out > 1e-6, a/np.maximum(out, 1e-6), 0)[..., None]; s.rgb = s.rgb*(1 - k) + np.array(ink)*k; s.a = out
    def dist(s, line, dx=0, dy=0):                          # distance to a line of round pieces that change their width
        d = np.full((s.H, s.W), 9.0); X, Y = s.wx - dx, s.wy - dy
        for a, b in zip(line[:-1], line[1:]):
            m = max(a[2], b[2]) + 0.45; x0, x1 = int((min(a[0], b[0]) + dx - m)*PX), int((max(a[0], b[0]) + dx + m)*PX) + 1; y0, y1 = int((s.h - max(a[1], b[1]) - dy - m)*PX), int((s.h - min(a[1], b[1]) - dy + m)*PX) + 1
            v = (slice(max(0, y0), max(0, y1)), slice(max(0, x0), max(0, x1))); px, py = X[v] - a[0], Y[v] - a[1]; ex, ey = b[0] - a[0], b[1] - a[1]; l = ex*ex + ey*ey; t = np.clip((px*ex + py*ey)/l, 0, 1) if l > 1e-9 else 0*px; d[v] = np.minimum(d[v], np.hypot(px - ex*t, py - ey*t) - (a[2] + (b[2] - a[2])*t))
        return d
    def spray(s, ink, d, soft=0.010, cover=0.96, haze=0.16, reach=0.035):  # one pass of the can along everything with d < 0
        body = 1 - smooth(-soft, soft, d); fog = haze*np.exp(-np.maximum(d, 0)/reach)*(0.35 + 1.3*s.grain); thin = 0.90 + 0.16*noise(s.H, s.W, 0.25, s.r); s.lay(ink, np.maximum(body*cover*thin, fog*(d < 0.25)))
    def run(s, ink, x, y, long, wide=0.0045):               # a drop runs down
        n = 14; line = [(x + 0.0005*s.r.normal(), y - long*i/n, wide*(1.25 - 0.45*i/n)) for i in range(n)]; line.append((x, y - long, wide*1.5)); wx, wy = s.wx, s.wy; s.wx, s.wy = s.x, s.y; d = s.dist(np.array(line)); s.wx, s.wy = wx, wy; s.lay(ink, (1 - smooth(-0.003, 0.003, d))*0.92)
    def save(s): a = (np.clip(np.dstack([s.rgb, s.a[..., None]]), 0, 1)*255 + 0.5).astype(np.uint8); return Image.fromarray(a, 'RGBA')

# ---------- quick letters written in one go ----------
# strokes in a box of height 1; the last number of a letter is how far the next one is away
HAND = {
 'A': ([[(0.02, 0.0), (0.20, 0.55), (0.36, 1.04)], [(0.36, 1.04), (0.46, 0.5), (0.60, -0.10)], [(0.02, 0.36), (0.34, 0.40), (0.74, 0.50)]], 0.66),
 'C': ([[(0.62, 0.86), (0.42, 1.0), (0.14, 0.78), (0.04, 0.40), (0.20, 0.04), (0.60, 0.10)]], 0.62),
 'D': ([[(0.16, 1.02), (0.12, 0.5), (0.06, -0.04)], [(-0.08, 0.94), (0.34, 1.02), (0.68, 0.70), (0.60, 0.26), (0.30, 0.0), (-0.10, 0.02)]], 0.74),
 'E': ([[(0.58, 0.96), (0.24, 0.98), (0.10, 0.78), (0.22, 0.56), (0.46, 0.54)], [(0.46, 0.54), (0.12, 0.48), (0.02, 0.22), (0.18, 0.0), (0.62, 0.08)]], 0.60),
 'I': ([[(0.14, 1.0), (0.12, 0.5), (0.08, 0.0)]], 0.24),
 'J': ([[(0.40, 1.0), (0.42, 0.40), (0.28, 0.02), (0.02, 0.10)]], 0.56),
 'K': ([[(0.12, 1.06), (0.10, 0.5), (0.02, -0.10)], [(0.62, 1.0), (0.34, 0.66), (0.10, 0.44)], [(0.10, 0.46), (0.40, 0.34), (0.78, -0.14)]], 0.66),
 'M': ([[(0.0, -0.04), (0.08, 0.5), (0.16, 0.98)], [(0.16, 0.98), (0.28, 0.62), (0.38, 0.38)], [(0.38, 0.38), (0.52, 0.70), (0.66, 1.02)], [(0.66, 1.02), (0.70, 0.5), (0.80, -0.08)]], 0.88),
 'N': ([[(0.02, -0.06), (0.06, 0.5), (0.12, 0.98)], [(0.12, 0.98), (0.32, 0.5), (0.52, 0.02)], [(0.52, 0.02), (0.58, 0.55), (0.70, 1.14)]], 0.72),
 'O': ([[(0.40, 0.98), (0.12, 0.80), (0.02, 0.42), (0.20, 0.04), (0.50, 0.08), (0.66, 0.46), (0.56, 0.86), (0.30, 1.0)]], 0.70),
 'P': ([[(0.14, 1.0), (0.10, 0.5), (0.02, -0.16)], [(-0.06, 0.88), (0.30, 1.04), (0.60, 0.84), (0.48, 0.56), (0.10, 0.46)]], 0.60),
 'R': ([[(0.14, 1.0), (0.10, 0.5), (0.02, -0.06)], [(-0.08, 0.86), (0.30, 1.04), (0.60, 0.84), (0.46, 0.58), (0.12, 0.48)], [(0.12, 0.48), (0.44, 0.24), (0.80, -0.10)]], 0.66),
 'S': ([[(0.60, 0.92), (0.34, 1.02), (0.12, 0.82), (0.22, 0.58), (0.46, 0.40), (0.50, 0.14), (0.26, -0.02), (-0.06, 0.10)]], 0.56),
 'T': ([[(-0.06, 0.90), (0.30, 0.96), (0.70, 1.04)], [(0.34, 0.96), (0.30, 0.5), (0.22, -0.08)]], 0.56),
 'U': ([[(0.06, 1.0), (0.02, 0.44), (0.16, 0.04), (0.42, 0.10), (0.56, 0.5), (0.62, 1.04)]], 0.68),
 'X': ([[(0.02, 0.98), (0.30, 0.5), (0.66, -0.06)], [(0.62, 1.04), (0.30, 0.5), (-0.04, -0.04)]], 0.66),
 'Z': ([[(0.0, 0.90), (0.32, 0.96), (0.62, 1.0)], [(0.62, 1.0), (0.32, 0.5), (0.0, 0.02)], [(0.0, 0.02), (0.36, 0.0), (0.84, 0.12)]], 0.68),
 '0': ([[(0.30, 1.0), (0.04, 0.70), (0.06, 0.20), (0.28, 0.0), (0.50, 0.26), (0.48, 0.76), (0.26, 1.0)]], 0.58), '1': ([[(0.0, 0.76), (0.20, 1.0)], [(0.20, 1.0), (0.18, 0.5), (0.16, 0.0)]], 0.34),
 '3': ([[(0.04, 0.90), (0.32, 1.0), (0.46, 0.78), (0.20, 0.54)], [(0.20, 0.54), (0.50, 0.40), (0.46, 0.08), (0.20, -0.02), (-0.02, 0.12)]], 0.56), '7': ([[(0.0, 0.94), (0.30, 0.96), (0.54, 1.0)], [(0.54, 1.0), (0.34, 0.5), (0.18, -0.04)]], 0.54),
 '8': ([[(0.46, 0.86), (0.24, 1.0), (0.08, 0.80), (0.26, 0.54), (0.48, 0.28), (0.30, 0.0), (0.06, 0.18), (0.24, 0.50), (0.46, 0.80)]], 0.56), '9': ([[(0.46, 0.80), (0.24, 1.0), (0.04, 0.76), (0.22, 0.54), (0.46, 0.76), (0.44, 0.36), (0.30, -0.02)]], 0.54), '+': ([[(0.24, 0.72), (0.24, 0.22)], [(0.0, 0.46), (0.48, 0.48)]], 0.62), ' ': ([], 0.40),
}
def tag(text, tall, ink, pen=0.013, slant=0.16, seed=0, wild=1.0, flourish='', drips=3, tight=0.92, cover=0.95):
    r = np.random.default_rng(seed); strokes = []; x = 0; n = len(text)
    for i, ch in enumerate(text):
        st, step = HAND[ch]; k = 1 + 0.16*wild*r.normal(); up = 0.09*wild*r.normal() + 0.05*wild*np.sin(i*1.9 + seed); wide = 1 + 0.12*wild*r.normal(); k *= 1.28 if i == 0 and wild > 0.5 else 1
        for line in st:
            q = [(x + px*wide*k + slant*(py*k + up) + 0.018*wild*r.normal(), py*k + up + 0.018*wild*r.normal()) for px, py in line]; strokes.append(q)
        x += step*wide*k*tight
    if 'under' in flourish: strokes.append([(x + 0.02, -0.16), (x*0.55, -0.27), (x*0.12, -0.24), (-0.10, -0.18), (x*0.30, -0.34), (x*0.80, -0.40)])
    if 'arrow' in flourish: strokes.append([(-0.05, -0.24), (x*0.5, -0.20), (x + 0.22, -0.10)]); strokes.append([(x + 0.05, 0.04), (x + 0.24, -0.10), (x + 0.07, -0.26)])
    if 'halo' in flourish: strokes.append([(x*0.40, 1.28), (x*0.58, 1.36), (x*0.70, 1.28), (x*0.54, 1.21), (x*0.40, 1.28)])
    if 'ticks' in flourish:
        for k in range(2): strokes.append([(-0.26 + 0.09*k, 1.02), (-0.30 + 0.09*k, 0.82)]); strokes.append([(x + 0.18 + 0.09*k, 1.12), (x + 0.14 + 0.09*k, 0.92)])
    if 'cross' in flourish: strokes.append([(-0.14, 0.30), (x*0.5, 0.50), (x + 0.12, 0.64)])
    P = np.array([p for s in strokes for p in s])*tall; m = 0.10; lo = P.min(0) - m - pen; hi = P.max(0) + m + pen; lo[1] -= 0.30 if drips else 0; w = Wall(hi[0] - lo[0], hi[1] - lo[1], seed); d = np.full((w.H, w.W), 9.0)
    for q in strokes:
        q = np.array(q)*tall - lo; l = len(q); line = spline([(a, b, pen*(1.0 + (0.22 if i in (0, l - 1) else -0.08))) for i, (a, b) in enumerate(q)]) if l > 2 else np.array([(a, b, pen) for a, b in q]); d = np.minimum(d, w.dist(line))
        if drips and r.random() < drips*0.10: w.runs.append((line[-1][0] + 0.3*pen*r.normal(), line[-1][1], (0.05 + 0.22*r.random()**2)))
    w.spray(ink, d, soft=pen*0.55, cover=cover, haze=0.13, reach=pen*1.6)
    for x, y, l in w.runs: w.run(ink, x, y, min(l, y - 0.02))
    return w

# ---------- fat letters: throw-ups in two colours and pieces in many ----------
# round strokes with their half width, then slits that take the place of the holes, then the step to the next letter
FAT = {
 'A': ([[(0.12, 0.10, .16), (0.28, 0.50, .16), (0.44, 0.84, .19)], [(0.44, 0.84, .19), (0.62, 0.48, .16), (0.82, 0.08, .17)], [(0.28, 0.32, .12), (0.66, 0.34, .12)]], [[(0.44, 0.50), (0.46, 0.64)]], 0.84),
 'C': ([[(0.74, 0.78, .16), (0.46, 0.88, .17), (0.20, 0.52, .19), (0.42, 0.14, .18), (0.76, 0.20, .16)]], [], 0.80),
 'D': ([[(0.18, 0.12, .17), (0.17, 0.50, .16), (0.20, 0.86, .16)], [(0.20, 0.86, .16), (0.58, 0.82, .17), (0.76, 0.50, .18), (0.56, 0.16, .17), (0.20, 0.12, .17)]], [], 0.88),
 'E': ([[(0.22, 0.14, .18), (0.17, 0.50, .17), (0.24, 0.86, .17)], [(0.24, 0.86, .16), (0.70, 0.90, .13)], [(0.22, 0.51, .13), (0.60, 0.53, .11)], [(0.22, 0.14, .17), (0.76, 0.12, .14)]], [], 0.78),
 'I': ([[(0.24, 0.12, .20), (0.22, 0.50, .17), (0.26, 0.88, .19)]], [], 0.44),
 'K': ([[(0.20, 0.08, .17), (0.17, 0.50, .16), (0.22, 0.92, .18)], [(0.28, 0.46, .12), (0.50, 0.66, .15), (0.76, 0.92, .16)], [(0.34, 0.54, .12), (0.56, 0.32, .16), (0.82, 0.06, .19)]], [], 0.84),
 'M': ([[(0.12, 0.10, .16), (0.14, 0.5, .14), (0.20, 0.86, .16)], [(0.20, 0.86, .15), (0.36, 0.60, .13), (0.48, 0.38, .13)], [(0.48, 0.38, .13), (0.62, 0.62, .13), (0.78, 0.88, .16)], [(0.78, 0.88, .16), (0.84, 0.5, .14), (0.88, 0.08, .17)]], [], 0.98),
 'N': ([[(0.16, 0.10, .16), (0.15, 0.5, .14), (0.18, 0.88, .17)], [(0.18, 0.88, .16), (0.44, 0.50, .15), (0.70, 0.14, .16)], [(0.70, 0.14, .15), (0.72, 0.5, .14), (0.78, 0.94, .17)]], [], 0.88),
 'O': ([[(0.46, 0.80, .20), (0.22, 0.54, .20), (0.42, 0.20, .21), (0.68, 0.44, .20), (0.52, 0.78, .20)], [(0.44, 0.5, .16), (0.46, 0.52, .16)]], [[(0.40, 0.42), (0.47, 0.60)]], 0.80),
 'P': ([[(0.20, 0.06, .17), (0.17, 0.50, .16), (0.20, 0.86, .16)], [(0.20, 0.86, .16), (0.58, 0.88, .16), (0.70, 0.66, .16), (0.52, 0.46, .15), (0.24, 0.44, .14)]], [], 0.76),
 'R': ([[(0.20, 0.08, .17), (0.17, 0.50, .16), (0.20, 0.86, .16)], [(0.20, 0.86, .16), (0.58, 0.90, .16), (0.70, 0.68, .16), (0.52, 0.50, .15), (0.24, 0.46, .14)], [(0.36, 0.46, .13), (0.58, 0.30, .16), (0.82, 0.06, .18)]], [], 0.84),
 'S': ([[(0.74, 0.82, .15), (0.46, 0.92, .16), (0.22, 0.72, .17), (0.44, 0.52, .16), (0.68, 0.32, .18), (0.46, 0.10, .17), (0.14, 0.18, .15)]], [], 0.78),
 'T': ([[(0.10, 0.82, .15), (0.46, 0.86, .16), (0.84, 0.92, .15)], [(0.46, 0.84, .17), (0.44, 0.46, .16), (0.46, 0.08, .20)]], [], 0.80),
 'U': ([[(0.18, 0.92, .17), (0.16, 0.44, .17), (0.44, 0.14, .19), (0.72, 0.44, .17), (0.76, 0.94, .16)]], [], 0.86),
 'Z': ([[(0.14, 0.84, .15), (0.44, 0.87, .15), (0.76, 0.86, .16)], [(0.76, 0.86, .15), (0.48, 0.50, .15), (0.20, 0.16, .16)], [(0.20, 0.16, .16), (0.50, 0.12, .15), (0.84, 0.16, .16)]], [], 0.84),
}
def melt(a, b, k): h = np.clip(0.5 + 0.5*(b - a)/k, 0, 1); return b*(1 - h) + a*h - k*h*(1 - h)
def letters(text, tall, seed, tight, fat, bounce, stretch, room):
    r = np.random.default_rng(seed); x = 0; out = []; n = len(text)
    for i, ch in enumerate(text):
        st, slit, step = FAT[ch]; end = 1.12 if i in (0, n - 1) else 1.0; k = end*(1 + 0.07*r.normal()); up = bounce*(r.normal()*0.5 + (0.5 if i%2 else -0.3)); t = 0.10*r.normal() + (0.10 if i == 0 else -0.10 if i == n - 1 else 0); c, s = np.cos(t), np.sin(t)
        def put(px, py): px = (px - 0.45)*stretch*k; py = (py - 0.5)*k; return x + 0.45*stretch + px*c - py*s, 0.5 + up + px*s + py*c
        out.append(([[(*put(a, b), w*fat*k) for a, b, w in line] for line in st], [[put(a, b) for a, b in line] for line in slit])); x += step*stretch*k*tight
    P = np.array([(a - w, b - w) for l, _ in out for line in l for a, b, w in line] + [(a + w, b + w) for l, _ in out for line in l for a, b, w in line])*tall; lo = P.min(0) - np.array(room[:2]); hi = P.max(0) + np.array(room[2:])
    return [([[(a*tall - lo[0], b*tall - lo[1], w*tall) for a, b, w in line] for line in l], [[(a*tall - lo[0], b*tall - lo[1]) for a, b in line] for line in sl]) for l, sl in out], hi - lo
def fields(w, L, k):
    D = []
    for l, _ in L:
        d = None
        for line in l: e = w.dist(spline(line) if len(line) > 2 else np.array(line)); d = e if d is None else melt(d, e, k)
        D.append(d)
    return D
def throw(text, tall, fill, line, seed=0, tight=0.80, fat=1.12, pen=0.020, shine=None, drips=5, bounce=0.10, stretch=1.0, back=None, hatch=0.5, depth=None):
    L, size = letters(text, tall, seed, tight, fat, bounce, stretch, (0.16, 0.34, 0.16, 0.16)); w = Wall(size[0], size[1], seed); D = fields(w, L, 0.05*tall); U = np.minimum.reduce(D); r = w.r
    a = 0.5 + 0.25*r.random(); u = w.x*np.cos(a) + w.y*np.sin(a); v = -w.x*np.sin(a) + w.y*np.cos(a); lanes = 0.5 + 0.5*np.sin(v*2*np.pi/0.085 + 9*noise(w.H, w.W, (0.9, 0.25), r)); patch = noise(w.H, w.W, 0.18, r)   # filled quickly with a wide can: lanes, and gaps close to the line
    if back: w.lay(back, (1 - smooth(-0.02, 0.05, U - 0.075))*(0.80 + 0.2*w.grain))
    if depth: # the letters stand out from the wall to one side
        ink, dx, dy = depth; e = U.copy()
        for q in range(1, 9): e = np.minimum(e, np.roll(np.roll(U, int(dx*PX*q/8), 1), int(-dy*PX*q/8), 0))
        w.spray(ink, e, soft=0.010, cover=0.95, haze=0.06)
    fresh = np.clip(1.05 - hatch*lanes*smooth(0.35, 0.75, patch) - 0.55*hatch*smooth(-0.05, 0.0, U)*patch, 0.12, 1); w.lay(fill if not callable(fill) else (0, 0, 0), (1 - smooth(-0.022, 0.016, U))*fresh*0.94)
    if callable(fill): m = (1 - smooth(-0.022, 0.016, U))[..., None]; w.rgb = w.rgb*(1 - m) + fill(w, r)*m
    w.lay(fill if not callable(fill) else (0.5, 0.5, 0.5), 0.10*np.exp(-np.maximum(U, 0)/0.05)*(0.3 + 1.4*w.grain)*(U > 0)*(U < 0.3))
    for i, d in enumerate(D):                               # each letter lies on the one before it
        if i > 0: m = (1 - smooth(-0.012, 0.004, d)); w.lay(fill if not callable(fill) else (0, 0, 0), m*np.clip(fresh + 0.3, 0.93, 1)*(0.0 if callable(fill) else 1.0))
        if i > 0 and callable(fill): m = (1 - smooth(-0.012, 0.004, d))[..., None]; w.rgb = w.rgb*(1 - m) + fill(w, r, True)*m
        wob = pen*(0.80 + 0.5*noise(w.H, w.W, 0.30, r)); w.spray(line, np.abs(d) - wob, soft=0.008, cover=0.97, haze=0.10, reach=0.022)
        for s in L[i][1]: w.spray(line, w.dist(np.array([(x, y, pen*0.95) for x, y in s])), soft=0.008, cover=0.97, haze=0.08, reach=0.02)
        if shine: inner = d + 0.075*tall/1.1; g = np.hypot(*np.gradient(d)) + 1e-9; gy, gx = np.gradient(d); lit = smooth(0.55, 0.85, (-gx*0.75 - gy*0.65)/g); part = smooth(0.48, 0.60, noise(w.H, w.W, 0.30, r)); w.lay(shine, (1 - smooth(0.004, 0.014, np.abs(inner)))*lit*part*0.95)
    low = np.argwhere((np.abs(U) < pen*0.8) & (np.roll(U, -14, 0) > 0.03)); r.shuffle(low)
    for y, x in low[:drips]: l = 0.05 + 0.30*r.random()**2; w.run(line, (x + 0.5)/PX, w.h - (y + 0.5)/PX, min(l, w.h - y/PX - 0.02), 0.0055)
    return w
def fade(*inks):                                            # filled with several colours from below upwards, with clouds and dots
    keep = {}
    def f(w, r, again=False):
        if again and 'c' in keep: return keep['c']
        t = np.clip((w.y - 0.34)/(w.h - 0.50) + 0.22*(noise(w.H, w.W, 0.5, r) - 0.5), 0, 0.9999)*(len(inks) - 1); i = t.astype(int); k = smooth(0.15, 0.85, t - i)[..., None]; C = np.array(inks); c = C[i]*(1 - k) + C[np.minimum(i + 1, len(inks) - 1)]*k
        for _ in range(26): x, y, q = r.random()*w.w, r.random()*w.h, 0.012 + 0.05*r.random()**2; d = np.hypot(w.wx - x, w.wy - y) - q; m = ((1 - smooth(-0.006, 0.010, d))*0.75)[..., None]; c = c*(1 - m) + np.array(inks[r.integers(len(inks))])*m
        keep['c'] = c; return c
    return f
def roller(wide, high, ink, seed, ghost=None):              # somebody has painted over it with a roller
    w = Wall(wide + 0.2, high + 0.2, seed); r = w.r; lane = 0.19; a = np.zeros((w.H, w.W)); n = int(wide/lane) + 1
    if ghost: g = ghost.save().resize((min(w.W, ghost.W), min(w.H, ghost.H))); q = np.asarray(g, float)/255; y, x = (w.H - q.shape[0])//2, (w.W - q.shape[1])//2; w.rgb[y:y + q.shape[0], x:x + q.shape[1]] = q[..., :3]; w.a[y:y + q.shape[0], x:x + q.shape[1]] = q[..., 3]
    for i in range(n): x = 0.1 + lane*i; top = 0.1 + high - 0.10*r.random(); low = 0.1 + 0.12*r.random(); e = np.maximum(np.abs(w.wx - x - lane/2) - lane*0.54, np.maximum(w.wy - top, low - w.wy)); a = np.maximum(a, (1 - smooth(-0.004, 0.006, e))*(0.80 + 0.18*noise(w.H, w.W, (0.05, 0.6), r)))
    w.lay(ink, a*(0.88 + 0.12*w.grain)*0.95); return w
def heart(ink, seed): # two people were here
    w = Wall(1.05, 0.95, seed); t = np.linspace(0, 1, 90); a = 2*np.pi*t + 0.25; x = 16*np.sin(a)**3; y = 13*np.cos(a) - 5*np.cos(2*a) - 2*np.cos(3*a) - np.cos(4*a); line = np.array([(0.52 + 0.026*q*(1 + 0.04*np.sin(7*u)), 0.52 + 0.025*v, 0.010) for q, v, u in zip(x, y, t)]); d = w.dist(line); L = tag('M+J', 0.20, ink, pen=0.009, seed=seed, wild=0.4, drips=0)
    w.spray(ink, d, soft=0.006, haze=0.12, reach=0.02); im = w.save(); im.alpha_composite(L.save(), (int(im.width*0.5 - L.W*0.5), int(im.height*0.46 - L.H*0.5))); return im

def pad(ink, seed):                                         # a place to start from: stencilled on the floor, the arrow shows the way
    w = Wall(3.0, 3.0, seed); X, Y = w.wx - 1.5, w.wy - 1.5; q = np.maximum(np.abs(X), np.abs(Y)); e = np.abs(q - 1.36) - 0.055; gap = np.minimum(np.abs(np.abs(X) - 0.68), np.abs(np.abs(Y) - 0.68)) - 0.03; e = np.maximum(e, -gap)
    shaft = np.maximum(np.abs(X + 0.22) - 0.52, np.abs(Y) - 0.11); head = np.maximum((np.abs(Y)*0.80 + (X - 0.34)*0.60) - 0.33, 0.36 - X); e = np.minimum(e, np.minimum(shaft, head)); a = (1 - smooth(-0.006, 0.008, e))*(0.70 + 0.25*w.grain)*(0.65 + 0.35*noise(w.H, w.W, 0.35, w.r)); w.lay(ink, a); return w

black, white, chrome, red, blue, violet = (0.035, 0.035, 0.040), (0.86, 0.85, 0.82), (0.66, 0.67, 0.69), (0.60, 0.07, 0.06), (0.07, 0.16, 0.42), (0.26, 0.09, 0.36)
def everything():
    a = {}
    # names, written in passing
    a['kesor'] = tag('KESOR', 0.42, black, 0.014, seed=3, flourish='under'); a['smek'] = tag('SMEK', 0.36, black, 0.011, seed=5, flourish='ticks'); a['dazo'] = tag('DAZO', 0.50, white, 0.016, seed=8, flourish='halo'); a['ruen'] = tag('RUEN', 0.34, red, 0.012, seed=11, flourish='arrow')
    a['nomad'] = tag('NOMAD', 0.38, violet, 0.012, seed=14); a['tork'] = tag('TORK', 0.55, black, 0.018, seed=17, flourish='under', drips=7); a['ozek'] = tag('OZEK', 0.30, blue, 0.011, seed=21, flourish='ticks'); a['picus'] = tag('PICUS', 0.30, black, 0.009, seed=25); a['meta'] = tag('META', 0.44, chrome, 0.018, seed=28, drips=6)
    a['smek2'] = tag('SMEK', 0.26, white, 0.009, seed=33, flourish='arrow'); a['kesor2'] = tag('KESOR', 0.30, red, 0.010, seed=35, flourish='cross'); a['tork2'] = tag('TORK 03', 0.28, black, 0.010, seed=38); a['y98'] = tag('98', 0.22, white, 0.008, seed=41, wild=0.5, drips=0); a['dazo2'] = tag('DAZO', 0.24, black, 0.009, seed=44, flourish='under')
    # throw-ups: outline and one filling, done in two minutes
    a['T_smek'] = throw('SMEK', 1.25, chrome, black, seed=2, drips=6); a['T_kes'] = throw('KES', 1.45, (0.80, 0.79, 0.75), (0.055, 0.075, 0.24), seed=6, tight=0.76, drips=7, hatch=0.7); a['T_dazo'] = throw('DAZO', 1.10, (0.45, 0.63, 0.72), black, seed=9, shine=white, drips=3); a['T_tork'] = throw('TORK', 1.25, chrome, (0.33, 0.035, 0.04), seed=12, tight=0.95, drips=8, hatch=0.65)
    a['T_ruen'] = throw('RUEN', 1.05, (0.74, 0.42, 0.50), (0.20, 0.03, 0.10), seed=15, tight=0.96, shine=white, drips=4); a['T_oz'] = throw('OZ', 1.50, (0.80, 0.79, 0.75), black, seed=19, tight=0.74, drips=5, hatch=0.8); a['T_nmd'] = throw('NMD', 1.15, (0.035, 0.035, 0.04), (0.78, 0.77, 0.73), seed=23, tight=0.95, drips=3, hatch=0.35); a['T_smk2'] = throw('SMK', 0.95, (0.72, 0.60, 0.22), black, seed=27, tight=0.77, drips=5, hatch=0.6)
    # pieces: an afternoon each
    a['P_kesor'] = throw('KESOR', 1.55, fade((0.07, 0.22, 0.40), (0.10, 0.48, 0.55), (0.50, 0.72, 0.55), (0.86, 0.82, 0.55)), black, seed=31, tight=0.84, fat=0.98, pen=0.022, shine=white, drips=1, bounce=0.07, stretch=1.05, back=(0.74, 0.73, 0.70), depth=((0.17, 0.06, 0.20), 0.13, -0.11), hatch=0)
    a['P_ozek'] = throw('OZEK', 1.45, fade((0.45, 0.08, 0.07), (0.78, 0.30, 0.10), (0.88, 0.62, 0.22)), black, seed=36, tight=0.84, fat=1.0, pen=0.022, shine=(0.95, 0.92, 0.80), drips=2, bounce=0.08, back=(0.10, 0.16, 0.24), depth=((0.60, 0.60, 0.58), -0.11, -0.10), hatch=0)
    # painted over, and the first name on it again
    a['B_grey'] = roller(2.3, 1.25, (0.44, 0.45, 0.44), 3, tag('RUEN', 0.45, (0.30, 0.10, 0.10), 0.016, seed=51)); a['B_cream'] = roller(1.7, 1.0, (0.60, 0.57, 0.48), 4); a['heart'] = heart(red, 6); a['pad'] = pad((0.80, 0.66, 0.22), 7)
    return a

if __name__ == '__main__':
    A = everything(); pics = {k: v if isinstance(v, Image.Image) else v.save() for k, v in A.items()}
    if len(sys.argv) > 1:
        import os; os.makedirs(sys.argv[1], exist_ok=True)
        for k, im in pics.items(): bg = Image.new('RGBA', im.size, (150, 138, 120, 255)); bg.alpha_composite(im); bg.convert('RGB').save(f'{sys.argv[1]}/{k}.png')
    # packed row by row, highest first; the list for game/ViewSpray.cs goes beside it
    W = 2048; x = y = row = 0; spots = {}; order = sorted(pics, key=lambda k: -pics[k].height); G = 8
    for k in order:
        im = pics[k]
        if x + im.width + G > W: x = 0; y += row + G; row = 0
        spots[k] = (x + G//2, y + G//2, im.width, im.height); x += im.width + G; row = max(row, im.height)
    H = (y + row + G + 255)//256*256; sheet = Image.new('RGBA', (W, H)); 
    for k, (a, b, w, h) in spots.items(): sheet.paste(pics[k], (a, b))
    v = np.asarray(sheet).astype(float)                     # empty places get the colour of what is near, or small copies would have dark edges
    rgb, al = v[..., :3], v[..., 3:]/255; acc, wsum = rgb*al, al.copy(); lev = [(acc, wsum)]
    for _ in range(9): c, q = lev[-1]; c = (c[0::2, 0::2] + c[1::2, 0::2] + c[0::2, 1::2] + c[1::2, 1::2])/4 if min(c.shape[:2]) > 1 and c.shape[0]%2 == 0 else c; q = (q[0::2, 0::2] + q[1::2, 0::2] + q[0::2, 1::2] + q[1::2, 1::2])/4 if min(q.shape[:2]) > 1 and q.shape[0]%2 == 0 else q; lev.append((c, q))
    full = lev[-1][0]/np.maximum(lev[-1][1], 1e-6)
    for c, q in reversed(lev[:-1]):
        if full.shape != c.shape: full = full.repeat(2, 0).repeat(2, 1)
        m = np.clip(q*8, 0, 1); full = np.where(q > 1e-6, c/np.maximum(q, 1e-6), 0)*m + full*(1 - m)
    out = np.dstack([full, v[..., 3]]); Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8), 'RGBA').save('game/graffiti.png', optimize=True)
    print(W, H); print(', '.join(f'["{k}"] = ({a}, {b}, {w}, {h})' for k, (a, b, w, h) in spots.items()))
