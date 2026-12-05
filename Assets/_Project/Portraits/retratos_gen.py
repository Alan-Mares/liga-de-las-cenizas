#!/usr/bin/env python3
# Retratos "Liga de las Cenizas" - generados por código con las paletas de los sprites.
# Misma semilla por personaje => misma cara/pelo en todas las emociones.
import math, random, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

K = 2
SZ = 1024
N = SZ * K
OUT = os.environ.get('OUT', '/mnt/user-data/outputs')
os.makedirs(OUT, exist_ok=True)

# ---------------------------------------------------------------- utilidades
def S(p): return (p[0] * K, p[1] * K)
def mix(a, b, t): return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(3))
def tint(c, t): return tuple(max(0, min(255, int(v * t))) for v in c[:3])

def _box(sp, pad):
    xs = [p[0] for p in sp]; ys = [p[1] for p in sp]
    return (max(0, int(min(xs) - pad)), max(0, int(min(ys) - pad)),
            min(N, int(max(xs) + pad)), min(N, int(max(ys) + pad)))

def _clip(clip, box):
    if clip is None: return None
    x0, y0, x1, y1 = box
    if isinstance(clip, Image.Image): return clip.crop(box)
    m = Image.new('L', (x1 - x0, y1 - y0), 0)
    ImageDraw.Draw(m).polygon([(x * K - x0, y * K - y0) for x, y in clip], fill=255)
    return m

def _paste(cv, m, box, col, alpha, clip):
    cm = _clip(clip, box)
    if cm is not None: m = ImageChops.multiply(m, cm)
    if alpha < 1: m = m.point(lambda v: int(v * alpha))
    cv.paste(tuple(col[:3]), box, m)

def blob(cv, pts, col, alpha=1.0, blur=0, clip=None):
    sp = [S(p) for p in pts]; b = blur * K
    box = _box(sp, b * 3 + 3)
    if box[2] <= box[0] or box[3] <= box[1]: return
    x0, y0, x1, y1 = box
    m = Image.new('L', (x1 - x0, y1 - y0), 0)
    ImageDraw.Draw(m).polygon([(x - x0, y - y0) for x, y in sp], fill=255)
    if b: m = m.filter(ImageFilter.GaussianBlur(b))
    _paste(cv, m, box, col, alpha, clip)

def stroke(cv, pts, col, width, alpha=1.0, blur=0, clip=None):
    sp = [S(p) for p in pts]; b = blur * K; wd = max(1, int(width * K))
    box = _box(sp, wd + b * 3 + 3)
    if box[2] <= box[0] or box[3] <= box[1]: return
    x0, y0, x1, y1 = box
    m = Image.new('L', (x1 - x0, y1 - y0), 0)
    d = ImageDraw.Draw(m)
    q = [(x - x0, y - y0) for x, y in sp]
    d.line(q, fill=255, width=wd, joint='curve')
    r = wd / 2
    for (x, y) in (q[0], q[-1]): d.ellipse([x - r, y - r, x + r, y + r], fill=255)
    if b: m = m.filter(ImageFilter.GaussianBlur(b))
    _paste(cv, m, box, col, alpha, clip)

def ribbon(pts, wf):
    n = len(pts); L = []; R = []
    for i, (x, y) in enumerate(pts):
        a = pts[max(0, i - 1)]; b = pts[min(n - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dy) or 1
        nx, ny = -dy / l, dx / l; w = wf(i / max(1, n - 1)) / 2
        L.append((x + nx * w, y + ny * w)); R.append((x - nx * w, y - ny * w))
    return L + R[::-1]

def qb(p0, p1, p2, n=22):
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0],
             (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]) for t in [i / n for i in range(n + 1)]]

def cb(p0, p1, p2, p3, n=28):
    o = []
    for i in range(n + 1):
        t = i / n; u = 1 - t
        o.append((u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
                  u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1]))
    return o

def cr(pts, closed=True, n=10):
    out = []; L = len(pts)
    for i in range(L if closed else L - 1):
        if closed:
            p0 = pts[(i - 1) % L]; p1 = pts[i]; p2 = pts[(i + 1) % L]; p3 = pts[(i + 2) % L]
        else:
            p0 = pts[max(i - 1, 0)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(i + 2, L - 1)]
        for t in range(n):
            u = t / n
            f = lambda k: 0.5 * ((2 * p1[k]) + (-p0[k] + p2[k]) * u + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * u * u + (-p0[k] + 3 * p1[k] - 3 * p2[k] + p3[k]) * u ** 3)
            out.append((f(0), f(1)))
    return out

def ell(cx, cy, rx, ry, rot=0.0, n=40):
    c, s = math.cos(rot), math.sin(rot); o = []
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = rx * math.cos(a), ry * math.sin(a)
        o.append((cx + x * c - y * s, cy + x * s + y * c))
    return o

def closed(p): return p + [p[0]]

def fmask(pts, blur=0):
    m = Image.new('L', (N, N), 0)
    ImageDraw.Draw(m).polygon([S(p) for p in pts], fill=255)
    return m.filter(ImageFilter.GaussianBlur(blur * K)) if blur else m

def light(cv, mask, shadow=(14, 8, 34), key=(255, 140, 60), sh=0.62, ky=0.28, rim=(255, 170, 90), rm=0.38, bottom=0.0, roff=9):
    bb = mask.getbbox()
    if not bb: return
    x0, y0, x1, y1 = bb
    ramp = np.clip((np.arange(N) - x0) / max(1, x1 - x0), 0, 1)
    ys = np.clip((np.arange(N) - y0) / max(1, y1 - y0), 0, 1)
    a = np.clip((ramp[None, :] ** 1.5) * sh + (ys[:, None] ** 2) * bottom, 0, 1)
    m1 = ImageChops.multiply(Image.fromarray((a * 255).astype('uint8'), 'L'), mask)
    cv.paste(shadow, (0, 0, N, N), m1)
    k = np.tile(((1 - ramp) ** 2.4) * ky, (N, 1))
    m2 = ImageChops.multiply(Image.fromarray((k * 255).astype('uint8'), 'L'), mask)
    cv.paste(key, (0, 0, N, N), m2)
    off = ImageChops.offset(mask, int(roff * K), int(2 * K))
    r = ImageChops.subtract(mask, off).filter(ImageFilter.GaussianBlur(2.2 * K))
    r = r.point(lambda v: min(255, int(v * 1.6 * rm)))
    cv.paste(rim, (0, 0, N, N), r)

# ---------------------------------------------------------------- personajes
# colores tomados de kael_gen.py / mira_gen.py / ren_gen.py
CH = dict(
    kael=dict(seed=1111, cx=505, cy=478, w=150, h=360, jaw=1.0, chin=1.0, sp=395,
              skin=(236, 178, 130), skin_s=(184, 118, 88), skin_h=(250, 208, 160),
              eye=(255, 172, 20), ew=80, lip=(190, 108, 94), lip_u=(160, 86, 78), lip_th=(8, 12),
              brow=(26, 20, 30), brow_th=18, accent=(255, 110, 40),
              bg=((34, 14, 22), (8, 6, 14)), glow=(150, 50, 30)),
    mira=dict(seed=2222, cx=510, cy=486, w=132, h=350, jaw=0.88, chin=1.0, sp=335,
              skin=(236, 178, 130), skin_s=(184, 118, 88), skin_h=(250, 208, 160),
              eye=(96, 226, 120), ew=78, lip=(208, 92, 100), lip_u=(176, 70, 84), lip_th=(9, 14),
              brow=(118, 26, 30), brow_th=10, accent=(170, 110, 224),
              bg=((24, 14, 40), (8, 6, 16)), glow=(90, 50, 140)),
    ren=dict(seed=3333, cx=500, cy=472, w=188, h=370, jaw=1.12, chin=1.0, sp=470,
             skin=(214, 156, 112), skin_s=(160, 104, 78), skin_h=(238, 184, 138),
             eye=(184, 192, 206), ew=82, lip=(166, 96, 84), lip_u=(140, 78, 70), lip_th=(7, 10),
             brow=(50, 38, 36), brow_th=21, accent=(230, 150, 60),
             bg=((34, 22, 16), (10, 8, 10)), glow=(130, 80, 36)),
)

EXPR = dict(
    neutral=dict(o=0.95, tilt=2, bi=0, bo=0, arch=6, lowup=0, droop=0,
                 mouth=dict(cl=0, cr=0, topm=-2, open=0, teeth=0, wide=1.0)),
    alegre=dict(o=0.62, tilt=-1, bi=-6, bo=-8, arch=10, lowup=7, droop=0,
                mouth=dict(cl=-16, cr=-14, topm=-3, open=34, teeth=1, wide=1.18)),
    enfadado=dict(o=0.80, tilt=10, bi=17, bo=-10, arch=-3, lowup=2, droop=4,
                  mouth=dict(cl=13, cr=13, topm=-4, open=17, teeth=2, wide=1.05)),
    herido=dict(o=0.52, tilt=-5, bi=-15, bo=8, arch=3, lowup=0, droop=7,
                mouth=dict(cl=8, cr=5, topm=-2, open=15, teeth=0, wide=0.95)),
    oscuro=dict(o=0.86, tilt=9, bi=13, bo=-7, arch=-1, lowup=0, droop=3,
                mouth=dict(cl=5, cr=-3, topm=-3, open=8, teeth=1, wide=1.05)),
)

# ---------------------------------------------------------------- fondo
def background(ch, rng, dark=False):
    y = np.linspace(0, 1, N, dtype=np.float32)[:, None]
    x = np.linspace(0, 1, N, dtype=np.float32)[None, :]
    top = np.array(ch['bg'][0], np.float32); bot = np.array(ch['bg'][1], np.float32)
    base = top[None, None, :] * (1 - y)[..., None] + bot[None, None, :] * y[..., None]
    gc = np.array(ch['glow'], np.float32)
    if dark: gc = np.array((170, 24, 24), np.float32)
    d = np.sqrt(((x - 0.05) / 0.70) ** 2 + ((y - 0.40) / 0.80) ** 2)
    g = np.clip(1 - d, 0, 1) ** 2
    base = base + gc[None, None, :] * g[..., None] * 0.62
    hx = ch['cx'] / SZ; hy = ch['cy'] / SZ
    d3 = np.sqrt(((x - hx) / 0.42) ** 2 + ((y - hy + 0.05) / 0.46) ** 2)
    base = base + gc[None, None, :] * (np.clip(1 - d3, 0, 1) ** 2)[..., None] * 0.55
    d2 = np.sqrt(((x - 1.0) / 0.5) ** 2 + ((y - 0.9) / 0.6) ** 2)
    base = base + np.array((10, 14, 34), np.float32)[None, None, :] * (np.clip(1 - d2, 0, 1) ** 2)[..., None]
    return Image.fromarray(np.clip(base, 0, 255).astype('uint8'), 'RGB')

def particles(cv, ch, rng, dark=False):
    n = 70
    for i in range(n):
        x = rng.uniform(30, 1000); y = rng.uniform(30, 1000); r = rng.uniform(1.4, 4.2)
        if abs(x - ch['cx']) < ch['w'] * 1.3 and abs(y - ch['cy']) < ch['h'] * 0.62: continue
        ash = dark and rng.random() < 0.5
        col = (150, 140, 140) if ash else mix(ch['accent'], (255, 230, 150), rng.random() * 0.6)
        blob(cv, ell(x, y, r, r, n=10), col, rng.uniform(0.35, 0.85), blur=1.0)

# ---------------------------------------------------------------- cabeza
def head_pts(ch):
    cx, cy, w, h, j, chn = ch['cx'], ch['cy'], ch['w'], ch['h'], ch['jaw'], ch['chin']
    rel = [(0.05, -0.50), (0.60, -0.45), (0.93, -0.24), (1.00, 0.00), (0.92, 0.20), (0.72, 0.38),
           (0.30, 0.51), (-0.05, 0.54), (-0.40, 0.46), (-0.80, 0.30), (-1.02, 0.08), (-1.05, -0.18), (-0.82, -0.42)]
    pts = []
    for rx, ry in rel:
        pts.append((cx + w * rx * (j if ry > 0.25 else 1.0), cy + h * ry * (chn if ry > 0.4 else 1.0)))
    return cr(pts, True, 10)

def qmid(p0, p2, midy):
    return ((p0[0] + p2[0]) / 2, (4 * midy - p0[1] - p2[1]) / 2)

def eye(cv, cx, cy, w, o, tilt, iris, near, lash, glow, lowup=0, droop=0, gaze=0.07):
    ox, ix = (cx - w / 2, cx + w / 2) if near else (cx + w / 2, cx - w / 2)
    oy, iy = cy - tilt, cy + tilt
    hg = w * 0.40 * o
    mid = ((ox + ix) / 2, (oy + iy) / 2)
    cu = (mid[0], mid[1] - 1.25 * hg + droop)
    cl = (mid[0], mid[1] + 0.85 * hg - lowup)
    up = qb((ox, oy), cu, (ix, iy), 26); lo = qb((ix, iy), cl, (ox, oy), 26)
    poly = up + lo[1:]
    blob(cv, poly, (238, 230, 228))
    stroke(cv, up, (130, 96, 106), hg * 0.8 + 4, 0.45, blur=3, clip=poly)
    gx = mid[0] + w * gaze; gy = mid[1] + hg * 0.05; r = w * 0.30
    ic = (225, 40, 34) if glow else iris
    blob(cv, ell(gx, gy, r, r), tint(ic, 0.5), 1, clip=poly)
    blob(cv, ell(gx, gy + r * 0.25, r * 0.85, r * 0.72), ic, 1, blur=2, clip=poly)
    blob(cv, ell(gx, gy + r * 0.5, r * 0.5, r * 0.34), mix(ic, (255, 255, 255), 0.35), 0.6, blur=3, clip=poly)
    blob(cv, ell(gx, gy, r * 0.46, r * 0.46), (14, 8, 12), 1, clip=poly)
    blob(cv, ell(gx - r * 0.38, gy - r * 0.42, r * 0.26, r * 0.26), (255, 255, 255), 0.95, clip=poly)
    blob(cv, ell(gx + r * 0.35, gy + r * 0.38, r * 0.12, r * 0.12), (255, 255, 255), 0.6, clip=poly)
    stroke(cv, closed(ell(gx, gy, r, r)), tint(ic, 0.35), 2.2, 0.7, clip=poly)
    stroke(cv, up, (30, 12, 20), 6, 0.5, blur=2.5, clip=poly)
    if glow:
        blob(cv, ell(gx, gy, r * 2.0, r * 1.5), (255, 40, 30), 0.5, blur=12)
        blob(cv, ell(gx, gy, r * 1.0, r * 0.8), (255, 120, 90), 0.35, blur=5, clip=poly)
    lidc = (28, 14, 20)
    blob(cv, ribbon(up, lambda t: 3.5 + (7 if lash else 4.6) * (1 - t)), lidc)
    s = -1 if near else 1
    fl = 15 if lash else 8
    blob(cv, ribbon(qb((ox, oy), (ox + s * 8, oy - 1), (ox + s * fl, oy - 8 - (3 if lash else 0)), 8), lambda t: 5 * (1 - t) + 0.8), lidc)
    stroke(cv, lo, (150, 92, 76), 2.2, 0.55)
    cre = qb((ox, oy - hg * 0.5 - 6), (mid[0], mid[1] - 1.25 * hg * 1.5 - 9 + droop * 0.5), (ix, iy - hg * 0.4 - 5), 20)
    stroke(cv, cre, (150, 92, 76), 2.2, 0.42)

def brow(cv, xi, yi, xo, yo, arch, th, col):
    ctrl = ((xi + xo) / 2, (yi + yo) / 2 - arch * 2)
    pts = qb((xi, yi), ctrl, (xo, yo), 22)
    blob(cv, ribbon(pts, lambda t: th * (1 - 0.78 * t ** 1.4) * (0.75 + 0.25 * math.sin(math.pi * min(1, t * 1.3)))), col, 0.96)

def nose(cv, ch, nx, ny, ey, clip, flare=0):
    ss = ch['skin_s']
    blob(cv, [(nx - 6, ey + 6), (nx + 16, ey + 10), (nx + 30, ny - 8), (nx + 10, ny + 6), (nx - 2, ny - 10)], ss, 0.38, blur=6, clip=clip)
    blob(cv, ell(nx + 4, ny + 26, 34, 10), (40, 12, 20), 0.18, blur=8, clip=clip)
    stroke(cv, qb((nx - 22, ny + 6), (nx - 4, ny + 20), (nx + 26, ny + 8), 12), (92, 44, 40), 2.6, 0.7)
    blob(cv, ell(nx - 13, ny + 9, 9 + flare, 5 + flare * 0.4, 0.2), (72, 30, 30), 0.78)
    blob(cv, ell(nx + 19, ny + 8, 7 + flare, 4 + flare * 0.4, -0.2), (72, 30, 30), 0.7)
    stroke(cv, qb((nx - 26, ny - 2), (nx - 30, ny + 10), (nx - 18, ny + 14), 8), ss, 2.2, 0.6)
    blob(cv, ell(nx - 2, ny - 7, 9, 6), ch['skin_h'], 0.55, blur=3, clip=clip)
    blob(cv, ell(nx - 4, ey + 22, 6, 24, 0.05), ch['skin_h'], 0.28, blur=5, clip=clip)

def mouth(cv, ch, mp, fc, my, w, clip):
    mw = w * 0.30 * mp['wide']
    L = (fc - mw, my + mp['cl']); R = (fc + mw * 0.88, my + mp['cr'])
    op = mp['open']; tm = my + mp['topm']; bm = tm + op + (0 if op else 1)
    T = qb(L, qmid(L, R, tm), R, 28); B = qb(L, qmid(L, R, bm), R, 28)
    ut, lt = ch['lip_th']
    low_out = qb(L, qmid(L, R, bm + lt), R, 28)
    blob(cv, B + low_out[::-1], ch['lip'])
    up_out = qb(L, qmid(L, R, tm - ut), R, 28)
    blob(cv, T + up_out[::-1], ch['lip_u'])
    inner = T + B[::-1]
    if op > 3:
        blob(cv, inner, (62, 18, 28))
        blob(cv, ell(fc, bm - 2, mw * 0.6, op * 0.28), (150, 56, 66), 0.8, blur=2, clip=inner)
        if mp['teeth'] == 1:
            tt = qb(L, qmid(L, R, tm + op * 0.62), R, 28)
            blob(cv, T + tt[::-1], (240, 232, 224), 1, clip=inner)
            stroke(cv, tt, (120, 80, 80), 2.2, 0.35, blur=1.5, clip=inner)
            for k in range(1, 6):
                xk = L[0] + (R[0] - L[0]) * k / 6
                stroke(cv, [(xk, tm), (xk, tm + op * 0.6)], (150, 110, 110), 1.2, 0.35, clip=inner)
        elif mp['teeth'] == 2:
            blob(cv, inner, (236, 228, 220), 1)
            stroke(cv, qb(L, qmid(L, R, (tm + bm) / 2), R, 28), (110, 60, 64), 2.4, 0.8, clip=inner)
            for k in range(1, 7):
                xk = L[0] + (R[0] - L[0]) * k / 7
                stroke(cv, [(xk, tm), (xk, bm)], (140, 100, 100), 1.4, 0.55, clip=inner)
            stroke(cv, T, (70, 20, 30), 3, 0.35, blur=2, clip=inner)
    stroke(cv, T, (70, 28, 34), 2.8, 0.9)
    if op <= 3: stroke(cv, B, (60, 22, 28), 2.2, 0.8)
    for p in (L, R): blob(cv, ell(p[0], p[1], 3.2, 3.2, n=10), (70, 28, 34), 0.85)
    blob(cv, ell(fc - 6, bm + lt * 0.55, mw * 0.32, 2.6), (255, 255, 255), 0.22, blur=1.6)
    blob(cv, ell(fc, bm + lt + 18, mw * 0.5, 7), (0, 0, 0), 0.12, blur=5, clip=clip)
    return L, R, bm

# ---------------------------------------------------------------- pelo
def kael_hair(cv, ch, dark):
    rng = random.Random(ch['seed'])
    cx, cy, w, h = ch['cx'], ch['cy'], ch['w'], ch['h']
    H = (46, 38, 58); HS = (26, 20, 34); HH = (112, 96, 132)
    if dark: HH = (120, 112, 124)
    ex, ey, rx, ry = cx, cy - h * 0.12, w * 1.02, h * 0.42
    n = 15; tufts = []
    for i in range(n):
        t = i / (n - 1); th = math.radians(192 - 204 * t)
        b = (ex + rx * math.cos(th), ey - ry * math.sin(th))
        dx, dy = math.cos(th), -math.sin(th)
        L = (34 + rng.random() * 46) * (1.0 + 0.5 * math.sin(math.pi * t)) * (1.25 if dark else 1.0)
        jit = rng.uniform(-30, 30); bw = rng.uniform(26, 40); curl = rng.uniform(-16, 16)
        tn = (-dy, dx)
        tip = (b[0] + dx * L + tn[0] * jit + 8, b[1] + dy * L + tn[1] * jit)
        b1 = (b[0] + tn[0] * bw, b[1] + tn[1] * bw); b2 = (b[0] - tn[0] * bw, b[1] - tn[1] * bw)
        m1 = ((b1[0] + tip[0]) / 2 + tn[0] * curl, (b1[1] + tip[1]) / 2 + tn[1] * curl)
        m2 = ((b2[0] + tip[0]) / 2 + tn[0] * curl, (b2[1] + tip[1]) / 2 + tn[1] * curl)
        tufts.append((b1, m1, tip, m2, b2, i, t))
    for b1, m1, tip, m2, b2, i, t in tufts:
        blob(cv, [b1, m1, tip, m2, b2], HS if i % 2 else H)
    capp = [(cx - w * 1.02, cy - h * 0.10), (cx - w * 0.96, cy - h * 0.30), (cx - w * 0.6, cy - h * 0.54),
            (cx, cy - h * 0.63), (cx + w * 0.65, cy - h * 0.53), (cx + w * 1.0, cy - h * 0.28),
            (cx + w * 0.96, cy - h * 0.08), (cx + w * 0.72, cy - h * 0.20), (cx + w * 0.35, cy - h * 0.27),
            (cx - w * 0.05, cy - h * 0.23), (cx - w * 0.45, cy - h * 0.29), (cx - w * 0.80, cy - h * 0.19)]
    cap = cr(capp, True, 8)
    blob(cv, cap, H)
    # flequillo
    for k in range(6):
        t = k / 5; x = cx - w * 0.78 + w * 1.56 * t
        yb = cy - h * 0.27 + 8 * math.sin(t * 6)
        Ls = rng.uniform(34, 72); sw = rng.uniform(-16, 16)
        blob(cv, [(x - 24, yb - 20), (x + sw * 0.5 - 4, yb + Ls * 0.55), (x + sw, yb + Ls), (x + 24 + sw * 0.4, yb + Ls * 0.5), (x + 24, yb - 20)], HS if k % 2 else H)
    # brillos de mechones
    for b1, m1, tip, m2, b2, i, t in tufts:
        if rng.random() < 0.8:
            sc = HH if t > 0.25 else (200, 110, 70)
            stroke(cv, [((b1[0] + b2[0]) / 2, (b1[1] + b2[1]) / 2), m1, tip], sc, 2.6, 0.7 if t < 0.7 else 0.3)
    mask = fmask(cap)
    for b1, m1, tip, m2, b2, i, t in tufts:
        mask = ImageChops.lighter(mask, fmask([b1, m1, tip, m2, b2]))
    return mask

def mira_hair_back(cv, ch):
    rng = random.Random(ch['seed'])
    cx, cy, w, h = ch['cx'], ch['cy'], ch['w'], ch['h']
    HR = (200, 40, 34); HS = (132, 24, 32); HH = (248, 112, 66)
    back = cr([(cx - w * 1.12, cy - h * 0.05), (cx - w * 1.02, cy - h * 0.42), (cx, cy - h * 0.62), (cx + w * 1.05, cy - h * 0.45),
               (cx + w * 1.25, cy - h * 0.10), (cx + w * 1.10, cy + h * 0.18), (cx + w * 0.5, cy + h * 0.15), (cx - w * 0.4, cy + h * 0.2)], True, 8)
    blob(cv, back, HS)
    tie = (cx + w * 1.12, cy - h * 0.12)
    path = cb(tie, (cx + w * 1.95, cy - h * 0.10), (cx + w * 1.85, cy + h * 0.60), (cx + w * 1.40, cy + h * 1.30), 40)
    pony = ribbon(path, lambda t: 34 + 70 * math.sin(math.pi * min(1, t * 1.15)) * (1 - 0.35 * t))
    blob(cv, pony, HR)
    blob(cv, pony, HS, 0.5, blur=6, clip=pony)
    for k in range(9):
        off = (k - 4) * 9
        pp = [(x + off * math.sin(math.pi * min(1, i / 40 * 1.15)), y) for i, (x, y) in enumerate(path)]
        stroke(cv, pp, HH if k % 3 == 0 else (160, 28, 30), 2.2, 0.55, clip=pony)
    stroke(cv, ell(tie[0] + 2, tie[1], 20, 14, 0.4) + [ell(tie[0] + 2, tie[1], 20, 14, 0.4)[0]], (246, 196, 64), 6)
    stroke(cv, ell(tie[0] - 1, tie[1] - 2, 20, 14, 0.4)[:18], (255, 236, 160), 2)
    return fmask(back), fmask(pony)

def mira_hair_front(cv, ch):
    rng = random.Random(ch['seed'] + 7)
    cx, cy, w, h = ch['cx'], ch['cy'], ch['w'], ch['h']
    HR = (200, 40, 34); HS = (132, 24, 32); HH = (248, 112, 66)
    cap = cr([(cx - w * 1.04, cy - h * 0.12), (cx - w * 0.98, cy - h * 0.42), (cx - w * 0.5, cy - h * 0.56), (cx + w * 0.3, cy - h * 0.57),
              (cx + w * 0.9, cy - h * 0.44), (cx + w * 1.03, cy - h * 0.12), (cx + w * 0.8, cy - h * 0.22), (cx + w * 0.3, cy - h * 0.28),
              (cx - w * 0.1, cy - h * 0.30), (cx - w * 0.6, cy - h * 0.24)], True, 8)
    blob(cv, cap, HR)
    A = cr([(cx + w * 0.22, cy - h * 0.53), (cx - w * 0.5, cy - h * 0.5), (cx - w * 1.0, cy - h * 0.34), (cx - w * 1.03, cy - h * 0.06),
            (cx - w * 0.80, cy - h * 0.20), (cx - w * 0.45, cy - h * 0.19), (cx - w * 0.1, cy - h * 0.25)], True, 8)
    B = cr([(cx + w * 0.22, cy - h * 0.53), (cx + w * 0.8, cy - h * 0.46), (cx + w * 1.04, cy - h * 0.30), (cx + w * 1.02, cy - h * 0.06),
            (cx + w * 0.82, cy - h * 0.19), (cx + w * 0.56, cy - h * 0.2), (cx + w * 0.3, cy - h * 0.27)], True, 8)
    blob(cv, A, HR); blob(cv, B, HR)
    blob(cv, B, HS, 0.35, blur=4)
    for P, side in ((A, -1), (B, 1)):
        for k in range(5):
            t = (k + 1) / 6
            s0 = (cx + w * 0.2, cy - h * 0.52)
            e0 = (cx + side * w * (0.2 + 0.75 * t) - (0 if side > 0 else 0), cy - h * 0.14 - 8 * k)
            stroke(cv, qb(s0, (cx + side * w * 0.5 * t, cy - h * 0.46 - 6 * t), e0, 14), HH if k % 2 == 0 else HS, 2.4, 0.55)
    # mechones laterales
    locks = []
    for side, x in ((-1, cx - w * 1.0), (1, cx + w * 1.0)):
        pts = qb((x, cy - h * 0.22), (x + side * 22, cy + h * 0.06), (x - side * 8 + (0 if side < 0 else -6), cy + h * 0.36), 20)
        poly = ribbon(pts, lambda t: 34 * (1 - 0.85 * t) + 4)
        blob(cv, poly, HR); stroke(cv, pts, HH if side < 0 else HS, 2.2, 0.55)
        locks.append(poly)
    m = fmask(cap)
    for P in (A, B, *locks): m = ImageChops.lighter(m, fmask(P))
    return m

# ---------------------------------------------------------------- venas de ceniza
def veins(cv, rng, roots, clip):
    segs = []
    def walk(x, y, ang, n, wd, depth):
        pts = [(x, y)]
        for i in range(n):
            ang += rng.uniform(-0.45, 0.45)
            x += math.cos(ang) * rng.uniform(9, 15); y += math.sin(ang) * rng.uniform(9, 15)
            pts.append((x, y))
            if depth < 2 and rng.random() < 0.13:
                walk(x, y, ang + rng.choice([-1, 1]) * rng.uniform(0.6, 1.1), int(n * 0.5), wd * 0.62, depth + 1)
        segs.append((pts, wd))
    for (x, y, a, n) in roots: walk(x, y, a, n, 3.4, 0)
    for pts, wd in segs: stroke(cv, pts, (255, 90, 30), wd + 7, 0.38, blur=5, clip=clip)
    for pts, wd in segs: stroke(cv, pts, (34, 28, 34), wd + 1.8, 0.9, clip=clip)
    for pts, wd in segs: stroke(cv, pts, (156, 146, 148), max(1.2, wd - 1.4), 0.9, clip=clip)

# ---------------------------------------------------------------- render
def render(char, emo):
    ch = CH[char]; dark = (emo == 'oscuro')
    ex = EXPR[emo]; rng = random.Random(ch['seed'] + (99 if dark else 0))
    cx, cy, w, h, sp = ch['cx'], ch['cy'], ch['w'], ch['h'], ch['sp']
    skin, skin_s, skin_h = ch['skin'], ch['skin_s'], ch['skin_h']
    if dark: skin = mix(skin, (150, 140, 150), 0.18); skin_s = mix(skin_s, (60, 50, 70), 0.25)
    cv = background(ch, rng, dark)
    fc = cx + w * 0.07
    ey = cy - h * 0.03

    # ---- pelo trasero (Mira)
    back_mask = pony_mask = None
    if char == 'mira':
        back_mask, pony_mask = mira_hair_back(cv, ch)

    # ---- torso + cuello
    torso = cr([(cx - sp, 1070), (cx - sp + 10, 930), (cx - sp * 0.86, 820), (cx - sp * 0.55, 760), (cx - w * 0.55, 735),
                (cx + w * 0.55, 735), (cx + sp * 0.55, 760), (cx + sp * 0.86, 820), (cx + sp - 10, 930), (cx + sp, 1070)], True, 8)
    cloth_base = (108, 94, 94) if char == 'ren' else skin
    blob(cv, torso, cloth_base)
    neck = cr([(cx - w * 0.50, cy + h * 0.25), (cx + w * 0.46, cy + h * 0.25), (cx + w * 0.54, 800), (cx - w * 0.60, 800)], True, 6)
    blob(cv, neck, skin)
    blob(cv, ell(cx + 6, cy + h * 0.45, w * 0.62, 54), (30, 10, 20), 0.6, blur=14, clip=neck)
    # clavículas / pecho
    if char != 'ren':
        stroke(cv, qb((cx - 100, 770), (cx - 50, 790), (cx - 12, 780), 12), skin_s, 3, 0.5, blur=1.5)
        stroke(cv, qb((cx + 100, 770), (cx + 50, 790), (cx + 12, 780), 12), skin_s, 3, 0.5, blur=1.5)

    if char == 'kael':
        blob(cv, [(cx - 104, 752), (cx + 104, 752), (cx + 34, 940), (cx - 34, 940)], (36, 32, 44))
        jag = lambda pts: pts
        J = [(cx - 112, 745), (cx - 232, 792), (cx - 266, 880), (cx - 290, 1050), (cx + 290, 1050), (cx + 266, 880), (cx + 232, 792),
             (cx + 112, 745), (cx + 22, 910), (cx - 22, 910)]
        if dark:
            # bordes rasgados (hombros y escote)
            J = [(cx - 112, 745), (cx - 200, 780), (cx - 214, 806), (cx - 246, 822), (cx - 240, 850), (cx - 272, 870), (cx - 262, 905),
                 (cx - 292, 940), (cx - 284, 1000), (cx - 300, 1050), (cx + 300, 1050), (cx + 280, 960), (cx + 262, 920), (cx + 270, 880),
                 (cx + 240, 846), (cx + 246, 810), (cx + 214, 792), (cx + 112, 745), (cx + 40, 880), (cx + 6, 940), (cx - 30, 900), (cx - 22, 910)]
        blob(cv, J, (214, 46, 38))
        blob(cv, J, (146, 26, 30), 0.55, blur=10, clip=J)
        for (a, b) in (((cx - 232, 792), (cx - 170, 900)), ((cx - 150, 830), (cx - 190, 1000)), ((cx + 150, 830), (cx + 200, 1000)), ((cx - 40, 920), (cx - 80, 1040))):
            stroke(cv, qb(a, ((a[0] + b[0]) / 2 + 12, (a[1] + b[1]) / 2), b, 12), (120, 20, 26), 3.5, 0.65, blur=1.5, clip=J)
        stroke(cv, qb((cx - 232, 800), (cx - 262, 840), (cx - 252, 900), 10), (246, 100, 64), 4, 0.6, blur=1.5, clip=J)
        # puntadas naranjas
        for a, b in ((J[0], J[1]), ):
            pass
        if not dark:
            edge = [(cx - 112, 745), (cx - 232, 792), (cx - 266, 880)]
            for k in range(7):
                t0 = k / 7; t1 = t0 + 0.07
                p = qb(edge[0], edge[1], edge[2], 7)
                stroke(cv, [(p[0][0] + (p[-1][0] - p[0][0]) * 0, p[0][1])] * 1 + [], (255, 140, 32), 1)
            seam = qb((cx - 236, 796), (cx - 262, 840), (cx - 270, 890), 12)
            for k in range(0, 12, 2): stroke(cv, seam[k:k + 2], (255, 140, 32), 3.2, 0.95)
            seam2 = qb((cx + 236, 796), (cx + 262, 840), (cx + 270, 890), 12)
            for k in range(0, 12, 2): stroke(cv, seam2[k:k + 2], (255, 140, 32), 3.2, 0.95)
        stroke(cv, [(cx - 112, 745), (cx - 22, 910)], (255, 140, 32), 4, 0.9)
        stroke(cv, [(cx + 112, 745), (cx + 22, 910)], (255, 140, 32), 4, 0.9)
        # solapas del cuello
        for sg in (-1, 1):
            fl = [(cx + sg * 118, 742), (cx + sg * 92, 706), (cx + sg * 46, 738), (cx + sg * 56, 840), (cx + sg * 100, 805)]
            blob(cv, fl, (236, 72, 52) if sg < 0 else (190, 36, 34))
            stroke(cv, closed(fl)[:4], (110, 18, 26), 3, 0.8)
            stroke(cv, [fl[1], fl[2]], (255, 150, 100), 2.4, 0.5)
        if dark:
            # tiras colgando
            for (x, y, l, s) in ((cx - 255, 905, 70, -10), (cx - 240, 850, 52, 12), (cx + 268, 900, 60, 14), (cx - 285, 960, 66, -6)):
                blob(cv, [(x - 9, y), (x + 9, y), (x + s, y + l)], (170, 30, 32))
            blob(cv, [(cx - 60, 930), (cx + 10, 945), (cx - 20, 1020), (cx - 90, 1000)], (96, 62, 56), 0.7, blur=2)

    elif char == 'mira':
        T = cr([(cx - sp, 1070), (cx - sp + 10, 930), (cx - sp * 0.86, 820), (cx - sp * 0.55, 760), (cx - 98, 738), (cx - 62, 792),
                (cx - 22, 846), (cx + 22, 846), (cx + 62, 792), (cx + 98, 738), (cx + sp * 0.55, 760), (cx + sp * 0.86, 820),
                (cx + sp - 10, 930), (cx + sp, 1070)], True, 6)
        blob(cv, T, (122, 64, 176))
        blob(cv, T, (76, 38, 124), 0.5, blur=10, clip=T)
        for a, b in (((cx - 150, 800), (cx - 190, 1000)), ((cx + 150, 800), (cx + 200, 1000)), ((cx - 60, 880), (cx - 90, 1040))):
            stroke(cv, qb(a, ((a[0] + b[0]) / 2 + 10, (a[1] + b[1]) / 2), b, 12), (76, 38, 124), 4, 0.7, blur=2, clip=T)
        stroke(cv, qb((cx - 240, 810), (cx - 200, 850), (cx - 170, 990), 12), (170, 110, 224), 3, 0.5, blur=1.5, clip=T)
        neckl = [(cx - 98, 738), (cx - 62, 792), (cx - 22, 846), (cx + 22, 846), (cx + 62, 792), (cx + 98, 738)]
        stroke(cv, cr(neckl, False, 8), (246, 196, 64), 9)
        stroke(cv, cr([(x, y + 14) for x, y in neckl[1:-1]], False, 8), (214, 160, 40), 3.5, 0.9)
        stroke(cv, cr(neckl, False, 8), (255, 232, 150), 2.6, 0.8)
        sh = cr([(cx - sp * 0.86, 820), (cx - sp * 0.55, 760)], False, 8)
        stroke(cv, [(cx - sp * 0.55, 762), (cx - sp * 0.8, 790), (cx - sp * 0.86, 824)], (246, 196, 64), 8)
        stroke(cv, [(cx + sp * 0.55, 762), (cx + sp * 0.8, 790), (cx + sp * 0.86, 824)], (246, 196, 64), 8)
        stroke(cv, [(cx - sp * 0.8, 880), (cx - sp * 0.86, 940), (cx - sp + 12, 1000)], (246, 196, 64), 7)
        stroke(cv, [(cx + sp * 0.8, 880), (cx + sp * 0.86, 940), (cx + sp - 12, 1000)], (246, 196, 64), 7)

    elif char == 'ren':
        A = [(cx - 120, 742), (cx - 250, 790), (cx - 290, 880), (cx - 310, 1050), (cx + 310, 1050), (cx + 290, 880), (cx + 250, 790),
             (cx + 120, 742), (cx + 70, 790), (cx + 20, 800), (cx - 20, 800), (cx - 70, 790)]
        blob(cv, cr(A, True, 5), (138, 88, 54))
        Ac = cr(A, True, 5)
        blob(cv, Ac, (88, 54, 36), 0.55, blur=10, clip=Ac)
        for sg in (-1, 1):
            pa = [(cx + sg * 215, 770), (cx + sg * 300, 758), (cx + sg * 390, 812), (cx + sg * 420, 900), (cx + sg * 340, 862), (cx + sg * 262, 830)]
            pp = cr(pa, True, 6)
            blob(cv, pp, (150, 98, 62) if sg < 0 else (110, 70, 44))
            stroke(cv, closed(pp), (144, 150, 162), 4, 0.9)
            stroke(cv, qb((cx + sg * 250, 785), (cx + sg * 330, 790), (cx + sg * 395, 840), 14), (188, 132, 88), 3, 0.6)
            for (rx_, ry_) in ((cx + sg * 300, 790), (cx + sg * 370, 835)):
                blob(cv, ell(rx_, ry_, 7, 7, n=12), (246, 196, 64)); blob(cv, ell(rx_ - 1, ry_ - 1, 2.5, 2.5, n=8), (255, 240, 180))
        stroke(cv, [(cx - 190, 780), (cx - 40, 1000)], (60, 38, 28), 26, 0.85, clip=Ac)
        stroke(cv, [(cx - 192, 776), (cx - 42, 996)], (188, 132, 88), 3, 0.55, clip=Ac)
        blob(cv, [(cx - 112, 905), (cx - 84, 925), (cx - 104, 955), (cx - 132, 935)], (144, 150, 162))
        blob(cv, [(cx - 108, 912), (cx - 94, 922), (cx - 104, 938), (cx - 118, 928)], (84, 90, 106))
        for yy in (880, 960):
            for xx in (cx + 120, cx + 190):
                blob(cv, ell(xx, yy, 7, 7, n=12), (246, 196, 64))
        stroke(cv, qb((cx - 120, 742), (cx - 60, 780), (cx - 20, 800), 12), (60, 38, 28), 8, 0.9)
        stroke(cv, qb((cx + 120, 742), (cx + 60, 780), (cx + 20, 800), 12), (60, 38, 28), 8, 0.9)

    body_mask = ImageChops.lighter(fmask(torso), fmask(neck))
    light(cv, body_mask, sh=0.70, ky=0.30, bottom=0.45)

    # ---- oreja cercana (Kael / Ren)
    hp = head_pts(ch)
    ear_pts = ell(cx - w * 1.0, cy + 0.03 * h, 22, 46, 0.12)
    if char != 'mira':
        blob(cv, ear_pts, skin)
        blob(cv, ell(cx - w * 0.98, cy + 0.04 * h, 11, 28, 0.12), skin_s, 0.8, blur=2)

    # ---- cabeza
    blob(cv, hp, skin)
    head_mask = fmask(hp)
    if dark: blob(cv, hp, (110, 100, 120), 0.2, clip=hp)
    # modelado
    blob(cv, ell(cx - w * 0.28, cy - h * 0.30, w * 0.55, h * 0.09, -0.1), skin_h, 0.45, blur=14, clip=hp)
    blob(cv, ell(cx - w * 0.55, cy + h * 0.10, w * 0.32, h * 0.10, 0.5), skin_h, 0.30, blur=12, clip=hp)
    blob(cv, ell(cx + w * 0.78, cy + h * 0.14, w * 0.3, h * 0.22), skin_s, 0.5, blur=14, clip=hp)
    blob(cv, ell(cx - w * 0.9, cy + h * 0.28, w * 0.25, h * 0.2), skin_s, 0.28, blur=14, clip=hp)
    blob(cv, ell(fc - w * 0.43, ey - 20, 52, 26), skin_s, 0.34, blur=11, clip=hp)
    blob(cv, ell(fc + w * 0.39, ey - 20, 46, 24), skin_s, 0.42, blur=11, clip=hp)
    if char == 'ren':
        blob(cv, ell(cx - w * 0.2, cy - h * 0.42, w * 0.5, h * 0.1, -0.15), (255, 224, 180), 0.55, blur=12, clip=hp)
        blob(cv, ell(cx + w * 0.1, cy - h * 0.32, w * 0.8, h * 0.06), (110, 60, 40), 0.18, blur=10, clip=hp)
    if dark:
        for k in (-1, 1):
            blob(cv, ell(fc + k * w * 0.41 - (w * 0.02 if k < 0 else -w * 0.02), ey + 30, 44, 14), (40, 16, 40), 0.5, blur=8, clip=hp)

    # ---- barba (Ren)
    if char == 'ren':
        up_b = [(cx + w * 0.97, cy + 0.02 * h), (cx + w * 0.64, cy + 0.20 * h), (fc + 0.42 * w, cy + 0.34 * h - 18), (fc + 0.12 * w, cy + 0.34 * h - 32),
                (fc - 0.15 * w, cy + 0.34 * h - 30), (fc - 0.42 * w, cy + 0.34 * h - 14), (cx - w * 0.66, cy + 0.20 * h), (cx - w * 0.99, cy + 0.0)]
        out_b = [(cx - w * 1.02, cy + 0.10 * h), (cx - w * 0.95, cy + 0.34 * h), (cx - w * 0.62, cy + 0.52 * h), (cx - 0.05 * w, cy + 0.60 * h),
                 (cx + w * 0.5, cy + 0.55 * h), (cx + w * 0.92, cy + 0.32 * h), (cx + w * 0.99, cy + 0.06 * h)]
        beard = cr(out_b + up_b[::-1][:0], False, 8)
        bp = cr(up_b, False, 8)[::-1] + cr(out_b[::-1], False, 8)[::-1][::-1]
        bpoly = cr([(cx + w * 0.99, cy + 0.04 * h)] + out_b[::-1][1:-1] + [(cx - w * 1.02, cy + 0.06 * h)] +
                   [(cx - w * 0.96, cy + 0.0), (cx - w * 0.66, cy + 0.20 * h), (fc - 0.42 * w, cy + 0.34 * h - 14), (fc - 0.15 * w, cy + 0.34 * h - 30),
                    (fc + 0.12 * w, cy + 0.34 * h - 32), (fc + 0.42 * w, cy + 0.34 * h - 18), (cx + w * 0.64, cy + 0.20 * h)], True, 8)
        bclip = fmask(bpoly)
        bclip = ImageChops.multiply(bclip, ImageChops.lighter(head_mask, fmask(hp)))
        blob(cv, bpoly, (64, 50, 46), 0.94, clip=head_mask)
        br = random.Random(ch['seed'] + 5)
        bb = bclip.getbbox()
        for k in range(900):
            x = br.uniform(bb[0] / K, bb[2] / K); y = br.uniform(bb[1] / K, bb[3] / K)
            a = br.uniform(1.0, 2.2)
            stroke(cv, [(x, y), (x + math.cos(a) * 9, y + math.sin(a) * 9)], (100, 82, 74) if br.random() < 0.5 else (40, 30, 30), 1.4, 0.5, clip=bclip)

    # ---- rasgos
    nx, ny = fc + w * 0.06, cy + h * 0.19
    my = cy + h * 0.335
    flare = 3 if emo in ('enfadado',) else 0
    nose(cv, ch, nx, ny, ey, hp, flare)
    ewn, ewf = ch['ew'], ch['ew'] * 0.86
    ecn = fc - w * 0.43; ecf = fc + w * 0.39
    lash = (char == 'mira')
    eye(cv, ecn, ey, ewn, ex['o'], ex['tilt'], ch['eye'], True, lash, dark, ex['lowup'], ex['droop'])
    eye(cv, ecf, ey + 1, ewf, ex['o'] * 0.96, ex['tilt'], ch['eye'], False, lash, dark, ex['lowup'], ex['droop'])
    byb = ey - 46
    th = ch['brow_th']
    bn_in = (ecn + ewn / 2 - 4, byb + ex['bi']); bn_out = (ecn - ewn / 2 - 8, byb + ex['bo'] + 2)
    bf_in = (ecf - ewf / 2 + 2, byb + ex['bi'] + 1); bf_out = (ecf + ewf / 2 + 6, byb + ex['bo'] + 4)
    bcol = (22, 18, 26) if dark else ch['brow']
    brow(cv, *bn_in, *bn_out, ex['arch'], th, bcol)
    brow(cv, *bf_in, *bf_out, ex['arch'], th * 0.88, bcol)
    L, R, bm = mouth(cv, ch, ex['mouth'], fc, my, w, hp)

    # ---- extras por emoción
    if emo == 'alegre':
        for xc in (ecn, ecf):
            blob(cv, ell(xc, ey + 36, 42, 18), (240, 110, 110), 0.26, blur=14, clip=hp)
        stroke(cv, qb((nx - 30, ny + 8), (L[0] - 14, my - 34), (L[0] - 8, L[1] - 2), 14), skin_s, 4, 0.5, blur=2, clip=hp)
        stroke(cv, qb((nx + 30, ny + 6), (R[0] + 10, my - 30), (R[0] + 6, R[1] - 2), 14), skin_s, 4, 0.5, blur=2, clip=hp)
        for k in (-1, 1):
            xo = ecn - ewn / 2 - 4 if k < 0 else ecf + ewf / 2 + 4
            for j in range(3):
                stroke(cv, [(xo, ey + 4 + j * 8), (xo + k * 14, ey + 2 + j * 10)], skin_s, 1.8, 0.4, clip=hp)
    if emo == 'enfadado':
        stroke(cv, [(fc - 8, ey - 64), (fc - 4, ey - 86)], skin_s, 3.2, 0.55, blur=1, clip=hp)
        stroke(cv, [(fc + 8, ey - 62), (fc + 8, ey - 84)], skin_s, 3.2, 0.55, blur=1, clip=hp)
        stroke(cv, [(cx + w * 0.82, cy - h * 0.22), (cx + w * 0.78, cy - h * 0.16), (cx + w * 0.84, cy - h * 0.10), (cx + w * 0.8, cy - h * 0.04)], (178, 80, 72), 3, 0.5, blur=1, clip=hp)
        stroke(cv, qb((nx - 30, ny + 10), (L[0] - 8, my - 26), (L[0] - 4, L[1] - 6), 12), skin_s, 3.4, 0.45, blur=2, clip=hp)
        stroke(cv, qb((nx + 30, ny + 8), (R[0] + 8, my - 24), (R[0] + 4, R[1] - 6), 12), skin_s, 3.4, 0.45, blur=2, clip=hp)
        blob(cv, ell(ecn, ey - 26, 44, 12), (60, 20, 30), 0.25, blur=6, clip=hp)
    if emo == 'herido':
        blob(cv, ell(ecn - 8, ey + 38, 46, 26, 0.2), (112, 56, 118), 0.5, blur=11, clip=hp)
        blob(cv, ell(ecn - 8, ey + 38, 30, 16, 0.2), (150, 70, 120), 0.3, blur=8, clip=hp)
        blob(cv, ell(cx + w * 0.72, cy + h * 0.30, 30, 18, -0.4), (112, 56, 118), 0.32, blur=9, clip=hp)
        cut = qb((bn_in[0] - 8, bn_in[1] - 4), (bn_in[0] - 30, bn_in[1] + 4), (bn_out[0] + 10, bn_out[1] + 16), 14)
        stroke(cv, cut, (138, 22, 30), 4.6, 0.95)
        stroke(cv, [(cut[7][0], cut[7][1]), (cut[7][0] - 3, cut[7][1] + 30), (cut[7][0] - 2, cut[7][1] + 64)], (150, 22, 30), 4.4, 0.9, blur=0.8)
        blob(cv, ell(cut[7][0] - 2, cut[7][1] + 68, 4.2, 6), (150, 22, 30), 0.95)
        stroke(cv, [(L[0] - 2, L[1] + 4), (L[0] - 6, L[1] + 40), (L[0] - 10, L[1] + 78)], (150, 22, 30), 5.4, 0.92, blur=0.8)
        blob(cv, ell(L[0] - 10, L[1] + 82, 5, 7), (150, 22, 30), 0.95)
        stroke(cv, [(nx - 10, ny + 12), (nx - 12, ny + 40)], (150, 22, 30), 3.4, 0.8, blur=0.8)
        blob(cv, ell(cx + w * 0.88, cy - h * 0.06, 7, 11), (196, 214, 232), 0.8)
        blob(cv, ell(cx + w * 0.88 - 2, cy - h * 0.06 - 3, 2.4, 4), (255, 255, 255), 0.8)
        blob(cv, ell(ecn + 6, ey + 50, 8, 11), (196, 214, 232), 0.55)
        for k in range(6):
            x = cx + rng.uniform(-w * 0.8, w * 0.7); y = cy + rng.uniform(-h * 0.05, h * 0.4)
            blob(cv, ell(x, y, rng.uniform(5, 12), rng.uniform(3, 7), rng.uniform(0, 3)), (70, 40, 34), 0.18, blur=3, clip=hp)

    light(cv, head_mask, sh=0.60, ky=0.26, rim_col=None) if False else light(cv, head_mask, sh=0.58, ky=0.26)

    # ---- pelo delantero
    hair_mask = None
    if char == 'kael': hair_mask = kael_hair(cv, ch, dark)
    if char == 'mira': hair_mask = mira_hair_front(cv, ch)
    if hair_mask is not None:
        light(cv, hair_mask, shadow=(10, 6, 22), key=(255, 150, 80), sh=0.6, ky=0.22, rim=(255, 170, 100), rm=0.35, roff=4)
    if pony_mask is not None:
        light(cv, pony_mask, shadow=(14, 4, 28), key=(255, 150, 80), sh=0.62, ky=0.25, rim=(255, 170, 100), rm=0.3, roff=5)

    if dark:
        allm = ImageChops.lighter(head_mask, fmask(neck))
        rr = random.Random(ch['seed'] + 404)
        roots = [(cx - w * 0.45, 800, -1.95, 26), (fc - w * 0.46, ey + 22, 2.4, 14), (cx + w * 0.72, cy - h * 0.26, 1.25, 18),
                 (fc + 12, cy - h * 0.30, 1.75, 9), (cx + w * 0.3, 800, -1.3, 20), (cx - w * 0.5, cy + h * 0.30, 3.0, 8)]
        veins(cv, rr, roots, allm)
        # pecho
        veins(cv, rr, [(cx - 20, 800, 1.4, 12), (cx + 26, 790, 1.6, 12)], body_mask)

    particles(cv, ch, random.Random(ch['seed'] + 1), dark)

    # ---- grading final
    arr = np.asarray(cv, dtype=np.float32)
    y = np.linspace(-1, 1, N, dtype=np.float32)[:, None]; x = np.linspace(-1, 1, N, dtype=np.float32)[None, :]
    vg = 1 - 0.40 * np.clip(np.sqrt(x ** 2 * 0.8 + y ** 2 * 0.8) - 0.55, 0, 1) ** 1.3
    arr = arr * vg[..., None]
    big = Image.fromarray(np.clip(arr, 0, 255).astype('uint8'), 'RGB')
    zoom = 1.17; cw = int(N / zoom)
    x0 = int(max(0, min(N - cw, cx * K - cw * 0.5))); y0 = int(max(0, min(N - cw, 118 * K)))
    img = big.crop((x0, y0, x0 + cw, y0 + cw)).resize((SZ, SZ), Image.LANCZOS)
    img = img.filter(ImageFilter.UnsharpMask(radius=1.2, percent=60, threshold=2))
    g = np.random.default_rng(ch['seed']).normal(0, 2.6, (SZ, SZ, 1)).astype(np.float32)
    img = Image.fromarray(np.clip(np.asarray(img, np.float32) + g, 0, 255).astype('uint8'), 'RGB')
    return img

PLAN = [('kael', 'neutral'), ('kael', 'alegre'), ('kael', 'enfadado'), ('kael', 'herido'), ('kael', 'oscuro'),
        ('mira', 'neutral'), ('mira', 'alegre'), ('mira', 'enfadado'), ('mira', 'herido'),
        ('ren', 'neutral'), ('ren', 'alegre'), ('ren', 'enfadado'), ('ren', 'herido')]
NAMES = {('mira', 'enfadado'): 'mira_enfadada', ('mira', 'herido'): 'mira_herida', ('mira', 'alegre'): 'mira_alegre', ('mira', 'neutral'): 'mira_neutral'}

if __name__ == '__main__':
    only = sys.argv[1:]
    for c, e in PLAN:
        name = NAMES.get((c, e), f'{c}_{e}')
        if only and name not in only: continue
        render(c, e).save(os.path.join(OUT, name + '.png'))
        print('ok', name, flush=True)
