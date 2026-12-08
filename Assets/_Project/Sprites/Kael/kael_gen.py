import math, random, os
from PIL import Image, ImageDraw

W = 64
GROUND = 60          # fila de suelo (suela de las botas)
PIVOT_X = 28         # pivote horizontal de los pies en todos los frames
SEED = 1337          # misma semilla para todo el flicker de efectos
OUT = os.path.dirname(os.path.abspath(__file__))  # misma carpeta del script (Sprites/Kael)
os.makedirs(OUT, exist_ok=True)

def C(r, g, b): return (r, g, b, 255)
OL = C(20, 12, 18)
SKIN = C(236, 178, 130); SKIN_S = C(184, 118, 88); SKIN_H = C(250, 208, 160)
HAIR = C(30, 24, 34); HAIR_H = C(76, 62, 84)
RED = C(214, 46, 38); RED_S = C(146, 26, 30); RED_H = C(246, 100, 64)
GLV = C(34, 30, 40); GLV_S = C(20, 18, 26); GLV_H = C(84, 76, 96)
ORG = C(255, 140, 32); GOLD = C(246, 196, 64); AMBER = C(255, 172, 20)
PANT = C(58, 50, 68); PANT_S = C(34, 28, 44); PANT_H = C(88, 78, 102)
BOOT = C(72, 60, 52); BOOT_S = C(40, 32, 30); BOOT_H = C(108, 90, 74)
FR = C(200, 45, 10); FO = C(255, 115, 26); FY = C(255, 195, 90); FW = C(255, 246, 215)  # Fuego (1, 0.45, 0.1)
ASH = C(150, 140, 140); ASH_D = C(96, 88, 92)

def tint(c, t): return (int(c[0] * t), int(c[1] * t), int(c[2] * t), 255)
def rp(p): return (int(round(p[0])), int(round(p[1])))

def disc(d, p, r, col):
    x, y = p
    d.ellipse([x - r, y - r, x + r, y + r], fill=col)

def limb(d, a, b, w, cols, t=1.0):
    base, shade, hi = [tint(c, t) for c in cols]
    d.line([rp(a), rp(b)], fill=base, width=w)
    disc(d, rp(a), (w - 1) / 2, base); disc(d, rp(b), (w - 1) / 2, base)
    dx, dy = b[0] - a[0], b[1] - a[1]
    L = math.hypot(dx, dy) or 1
    px, py = dy / L, -dx / L
    if (-px + py) < 0: px, py = -px, -py
    off = (w - 1) / 2
    d.line([rp((a[0] + px * off, a[1] + py * off)), rp((b[0] + px * off, b[1] + py * off))], fill=shade, width=1)
    if w >= 4:
        d.line([rp((a[0] - px * off, a[1] - py * off)), rp((b[0] - px * off, b[1] - py * off))], fill=hi, width=1)

def ik(s, t, l1, l2, bend):
    dx, dy = t[0] - s[0], t[1] - s[1]
    d = max(0.001, math.hypot(dx, dy))
    mx = l1 + l2 - 0.02
    if d > mx:
        k = mx / d; dx *= k; dy *= k; d = mx
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0, l1 * l1 - a * a))
    ux, uy = dx / d, dy / d
    mxp, myp = s[0] + ux * a, s[1] + uy * a
    e = (mxp - uy * h * bend, myp + ux * h * bend)
    return e, (s[0] + dx, s[1] + dy)

def outline(img):
    px = img.split()[3].load()
    out = img.copy(); o = out.load()
    for y in range(W):
        for x in range(W):
            if px[x, y] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < W and 0 <= ny < W and px[nx, ny] > 0:
                        o[x, y] = OL; break
    return out

# ---------------- EFECTOS ----------------
def flame(d, cx, cy, s, dirv=(-1, -0.3), m=2.8, rng=None):
    L = math.hypot(*dirv); ux, uy = dirv[0] / L, dirv[1] / L
    px, py = -uy, ux
    for k, col in ((1.0, FR), (0.78, FO), (0.5, FY), (0.26, FW)):
        r = s * k
        j = 1 + (rng.uniform(-.15, .15) if rng else 0)
        tip = (cx + ux * r * m * j, cy + uy * r * m * j)
        d.polygon([rp((cx + px * r, cy + py * r)), rp(tip), rp((cx - px * r, cy - py * r))], fill=col)
        disc(d, rp((cx, cy)), r, col)

def burst(d, cx, cy, r, n=8, rot=0.3):
    for k, col in ((1, FR), (.78, FO), (.52, FY), (.26, FW)):
        pts = []
        for i in range(2 * n):
            ang = math.pi * i / n + rot
            rr = r * k * (1 if i % 2 == 0 else .45)
            pts.append(rp((cx + rr * math.cos(ang), cy + rr * math.sin(ang))))
        d.polygon(pts, fill=col)

def spark(d, cx, cy, r):
    for (dx, dy) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        d.line([rp((cx + dx, cy + dy)), rp((cx + dx * r, cy + dy * r))], fill=FY)
    for (dx, dy) in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        d.point(rp((cx + dx * (r * .6), cy + dy * (r * .6))), fill=FO)
    d.point(rp((cx, cy)), fill=FW)

def dither(d, cx, cy, r, col):
    for y in range(int(cy - r), int(cy + r) + 1):
        for x in range(int(cx - r), int(cx + r) + 1):
            if (x + y) % 2 == 0 and (x - cx) ** 2 + (y - cy) ** 2 <= r * r and 0 <= x < W and 0 <= y < W:
                d.point((x, y), fill=col)

def arc(d, c, r0, r1, a0, a1, cols, steps=14):
    for k, col in enumerate(cols):
        ro = r1 - k * 1.6; ri = r0 + k * 1.6
        if ro <= ri: break
        outer, inner = [], []
        for i in range(steps + 1):
            a = math.radians(a0 + (a1 - a0) * i / steps)
            sh = 1 - 0.5 * i / steps  # se afina hacia el final
            outer.append(rp((c[0] + ro * math.cos(a), c[1] - ro * math.sin(a))))
            rr = ri + (ro - ri) * (1 - sh) * .9
            inner.append(rp((c[0] + rr * math.cos(a), c[1] - rr * math.sin(a))))
        d.polygon(outer + inner[::-1], fill=col)

def streaks(d, x0, x1, ys, cols=(FO, FY, FW)):
    for i, y in enumerate(ys):
        L = x1 - (i * 3) % 7
        d.line([(x0 + (i * 5) % 6, y), (L, y)], fill=cols[i % len(cols)])

def dust(d, x, y, n=5, seed=0):
    r = random.Random(SEED + seed)
    for _ in range(n):
        px = x + r.randint(-8, 8); py = y - r.randint(0, 5)
        d.point((px, py), fill=ASH if r.random() < .6 else ASH_D)
        if r.random() < .5: d.point((px + 1, py), fill=ASH)

def embers(i, k=4, ax=18, aw=26, base=52, span=28):
    def fx(d, J):
        for j in range(k):
            x = ax + (j * 11 + i * 3) % aw
            y = base - ((i * 5 + j * 9) % span)
            d.point((x, y), fill=[ORG, GOLD, FR, ORG][j % 4])
    return fx

def combo(*fs):
    def fx(d, J):
        for f in fs:
            if f: f(d, J)
    return fx

def FF(s, which='fh', dirv=(-1, -.3), m=2.8, seed=0):
    def fx(d, J):
        rng = random.Random(SEED + seed)
        flame(d, J[which][0], J[which][1], s, dirv, m, rng)
    return fx

def AT(fn, which='fh', dx=0, dy=0):
    return lambda d, J: fn(d, J[which][0] + dx, J[which][1] + dy)

def aura(size, seed=0, cx=28):
    def fx(d, J):
        rng = random.Random(SEED + seed)
        for x in range(cx - 16, cx + 17, 4):
            h = size * (0.7 + rng.random() * .6)
            flame(d, x, 57, h * .32, (rng.uniform(-.2, .2), -1), 3.2 + size / 6, rng)
    return fx

# ---------------- RENDER ----------------
DEF = dict(hx=0, hh=19, lean=8, tl=13, head=(0, 0), f=(7, 0), b=(-8, 0),
           fa=(11, -4, 1), ba=(6, -1, 1), face='n', fxb=None, fxf=None)

def render(P):
    p = dict(DEF); p.update(P)
    bg = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    ch = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    fg = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(ch)
    a = math.radians(p['lean'])
    u = (math.sin(a), -math.cos(a)); n = (math.cos(a), math.sin(a))
    H = (PIVOT_X + p['hx'], (GROUND - 2) - p['hh'])
    S = (H[0] + u[0] * p['tl'], H[1] + u[1] * p['tl'])
    J = dict(S=S, H=H)
    PANTS = (PANT, PANT_S, PANT_H); BOOTS = (BOOT, BOOT_S, BOOT_H)
    SK = (SKIN, SKIN_S, SKIN_H); GL = (GLV, GLV_S, GLV_H)

    def arm(att, spec, t, key):
        hxr, hyr, bd = spec
        e, h = ik(att, (S[0] + hxr, S[1] + hyr), 8, 8, bd)
        limb(d, att, e, 3, SK, t)
        g = (e[0] + (h[0] - e[0]) * .4, e[1] + (h[1] - e[1]) * .4)
        limb(d, e, g, 3, SK, t)
        limb(d, g, h, 4, GL, t)
        dx, dy = h[0] - g[0], h[1] - g[1]; L = math.hypot(dx, dy) or 1
        ux, uy = dx / L, dy / L
        c0 = (g[0] + dx * .18, g[1] + dy * .18)
        d.line([rp((c0[0] - uy * 2, c0[1] + ux * 2)), rp((c0[0] + uy * 2, c0[1] - ux * 2))], fill=tint(ORG, t))
        disc(d, rp(h), 2, tint(GLV, t))
        d.point(rp((h[0] + ux * 2, h[1] + uy * 2)), fill=tint(ORG, t))
        d.point(rp((h[0] - uy, h[1] + ux)), fill=tint(GLV_H, t))
        J[key] = h
        return h

    def leg(foot, hipoff, t, key, bend):
        hp = (H[0] + hipoff, H[1])
        tgt = (H[0] + foot[0], (GROUND - 2) - foot[1])
        k, an = ik(hp, tgt, 11, 11, bend)
        limb(d, hp, k, 5, PANTS, t)
        limb(d, k, an, 4, PANTS, t)
        vx, vy = k[0] - an[0], k[1] - an[1]; L = math.hypot(vx, vy) or 1
        bs = (an[0] + vx / L * 4, an[1] + vy / L * 4)
        limb(d, bs, an, 5, BOOTS, t)
        d.line([rp((an[0] - 1, an[1] + 1)), rp((an[0] + 4, an[1] + 1))], fill=tint(BOOT, t), width=3)
        d.line([rp((an[0] - 2, an[1] + 2)), rp((an[0] + 5, an[1] + 2))], fill=tint(BOOT_S, t))
        d.point(rp(bs), fill=tint(GOLD, t))
        J[key] = an

    # atrás
    arm((S[0] - n[0] * 1.5, S[1] - n[1] * 1.5), p['ba'], .7, 'bh')
    leg(p['b'], -1, .7, 'bf', p.get('lb', -1))
    # pelvis + torso
    disc(d, rp(H), 3, PANT)
    pts = [(S[0] - n[0] * 4, S[1] - n[1] * 4), (S[0] + n[0] * 3.5, S[1] + n[1] * 3.5),
           (H[0] + n[0] * 3, H[1] + n[1] * 3), (H[0] - n[0] * 3.5, H[1] - n[1] * 3.5)]
    d.polygon([rp(q) for q in pts], fill=RED)
    d.line([rp((S[0] - n[0] * 3, S[1] - n[1] * 3)), rp((H[0] - n[0] * 2.5, H[1] - n[1] * 2.5))], fill=RED_S, width=2)
    d.line([rp((S[0] + n[0] * 2.6, S[1] + n[1] * 2.6)), rp((H[0] + n[0] * 2.2, H[1] + n[1] * 2.2))], fill=RED_H)
    d.line([rp((H[0] - n[0] * 3.5, H[1] - n[1] * 3.5)), rp((H[0] + n[0] * 3, H[1] + n[1] * 3))], fill=C(30, 22, 30), width=2)
    d.point(rp((H[0] + n[0] * 2, H[1] + n[1] * 2)), fill=GOLD)
    # pierna delantera
    leg(p['f'], 1, 1.0, 'ff', p.get('lf', -1))
    # cabeza
    cx = S[0] + u[0] * 5.5 + n[0] * 1.2 + p['head'][0]
    cy = S[1] + u[1] * 5.5 + n[1] * 1.2 + p['head'][1]
    limb(d, (S[0] + u[0], S[1] + u[1]), (cx, cy), 3, SK)
    cx, cy = int(round(cx)), int(round(cy))
    J['C'] = (cx, cy)
    d.ellipse([cx - 4, cy - 5, cx + 5, cy + 4], fill=SKIN)
    d.line([(cx - 2, cy + 3), (cx + 2, cy + 3)], fill=SKIN_S)
    d.point((cx - 1, cy), fill=SKIN_S)
    hair = [(cx + 5, cy - 2), (cx + 6, cy - 1), (cx + 5, cy - 4), (cx + 4, cy - 7), (cx + 2, cy - 6), (cx + 1, cy - 9),
            (cx - 2, cy - 6), (cx - 4, cy - 8), (cx - 4, cy - 5), (cx - 7, cy - 5), (cx - 5, cy - 2),
            (cx - 6, cy + 1), (cx - 3, cy + 1), (cx - 2, cy - 2), (cx + 1, cy - 3)]
    d.polygon(hair, fill=HAIR)
    d.line([(cx - 1, cy - 5), (cx + 2, cy - 5)], fill=HAIR_H)
    d.point((cx + 3, cy - 6), fill=HAIR_H)
    f = p['face']
    if f == 'n':
        d.point((cx + 3, cy - 1), fill=AMBER); d.point((cx + 4, cy - 1), fill=AMBER)
        d.point((cx + 4, cy + 2), fill=SKIN_S)
    elif f == 's':   # grito / agresivo
        d.point((cx + 3, cy - 1), fill=AMBER); d.point((cx + 4, cy - 1), fill=AMBER)
        d.point((cx + 4, cy - 2), fill=HAIR); d.point((cx + 3, cy - 2), fill=HAIR)
        d.line([(cx + 3, cy + 2), (cx + 4, cy + 2)], fill=OL); d.point((cx + 4, cy + 3), fill=OL)
    elif f == 'h':   # herido
        d.line([(cx + 3, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.line([(cx + 3, cy + 2), (cx + 4, cy + 2)], fill=OL); d.point((cx + 4, cy + 3), fill=OL)
    elif f == 'c':   # cerrados (KO)
        d.line([(cx + 3, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.point((cx + 4, cy + 2), fill=SKIN_S)
    # brazo delantero
    arm((S[0] + n[0] * .5, S[1] + n[1] * .5), p['fa'], 1.0, 'fh')
    disc(d, rp((S[0] + n[0] * .5, S[1] + n[1] * .5)), 2, RED)
    d.point(rp((S[0] + n[0] * .5 + 1, S[1] + n[1] * .5 - 1)), fill=RED_H)

    if p['fxb']: p['fxb'](ImageDraw.Draw(bg), J)
    out = Image.alpha_composite(bg, outline(ch))
    if p['fxf']:
        p['fxf'](ImageDraw.Draw(fg), J)
        out = Image.alpha_composite(out, fg)
    return out

# ---------------- ANIMACIONES ----------------
def jab_fx(d, J): 
    spark(d, J['fh'][0] + 4, J['fh'][1], 4)
    streaks(d, J['fh'][0] - 18, J['fh'][0] - 3, [J['fh'][1] - 3, J['fh'][1] + 3], (FO, FY))

anims = {}

# Respiración de 6 frames: ciclo en coseno (pecho alto en el frame 0,
# bajo en el 3, alto otra vez en el 6), así el frame 6 empalma con el 1
# sin salto brusco. Respiran el pecho, los brazos y la cabeza.
anims['idle'] = [dict(hh=[19.6, 19.3, 18.7, 18.4, 18.7, 19.3][i], lean=[7, 7.5, 8.5, 9, 8.5, 7.5][i],
                      head=(0, [-.4, -.2, .2, .4, .2, -.2][i]), f=(7, 0), b=(-8, 0),
                      fa=(11, -4 + [.4, .2, -.2, -.4, -.2, .2][i], 1), ba=(6, -1 + [.4, .2, -.2, -.4, -.2, .2][i], 1),
                      fxb=embers(i)) for i in range(6)]

def walkpose(i):
    def foot(u):
        u %= 1
        if u < .55: return (8 - 16 * u / .55, 0)
        v = (u - .55) / .45
        return (-8 + 16 * v, 5 * math.sin(math.pi * v))
    u = i / 6
    fo, ba_ = foot(u), foot(u + .5)
    c = math.cos(2 * math.pi * u)
    return dict(hh=19.5 - 1.2 * abs(c), lean=10, f=fo, b=ba_,
                fa=(11 + 1.5 * c, -4 + .8 * math.sin(2 * math.pi * u), 1),
                ba=(6 - 1.5 * c, -1, 1))
anims['walk'] = [walkpose(i) for i in range(6)]

anims['light_attack'] = [
    # 0 anticipación: el cuerpo se echa atrás y el brazo se recoge
    dict(hx=-2, hh=18, lean=-2, f=(6, 0), b=(-9, 0), fa=(3, -1, 1), ba=(6, -1, 1)),
    # 1 salida: empieza el avance
    dict(hx=0, hh=18, lean=6, f=(8, 0), b=(-9, 0), fa=(8, -3, 1), ba=(6, -1, 1)),
    # 2 golpe: puño extendido
    dict(hx=3, hh=17, lean=16, f=(12, 0), b=(-8, 0), fa=(15.5, -3, 1), ba=(6, -1, 1), face='s', fxf=jab_fx),
    # 3 recogida
    dict(hx=1, hh=18, lean=10, f=(9, 0), b=(-8, 0), fa=(11, -4, 1), ba=(6, -1, 1)),
]

def heavy_arc(a0, a1, cols):
    return lambda d, J: arc(d, J['S'], 12, 17, a0, a1, cols)
anims['heavy_attack'] = [
    dict(hx=-3, hh=16, lean=-4, f=(6, 0), b=(-10, 0), fa=(-5, -9, -1), ba=(6, -1, 1)),
    dict(hx=-1, hh=15, lean=-10, f=(8, 0), b=(-11, 0), fa=(-7, -11, -1), ba=(6, -1, 1), face='s',
         fxf=FF(3, 'fh', (-1, .4), seed=1)),
    dict(hx=5, hh=16, lean=26, f=(14, 0), b=(-9, 0), fa=(14, 5, 1), ba=(2, -2, 1), face='s',
         fxb=heavy_arc(150, 5, (FO, FY, FW)), fxf=combo(AT(lambda d, x, y: burst(d, x + 3, y, 5, 7)),
                                                         AT(lambda d, x, y: dust(d, 30, 60, 5, 1), 'fh'))),
    dict(hx=6, hh=16, lean=30, f=(14, 0), b=(-8, 0), fa=(10, 10, 1), ba=(1, 0, 1), face='s',
         fxb=heavy_arc(60, -35, (FR, FO)), fxf=embers(2, 4, 34, 24, 44, 18)),
]

def trail(d, J):
    y = J['fh'][1]
    for i, (dy, col) in enumerate(((-4, FR), (-2, FO), (0, FY), (2, FO), (4, FR))):
        d.line([(J['fh'][0] - 30 + abs(dy) * 3, y + dy), (J['fh'][0] - 6, y + dy)], fill=col)
anims['special'] = [
    dict(hx=-4, hh=12, lean=24, f=(11, 0), b=(-9, 0), fa=(5, 8, 1), ba=(8, -2, 1), face='s', fxf=FF(3, 'fh', (-1, -.6), seed=2)),
    dict(hx=0, hh=15, lean=30, f=(14, 0), b=(-8, 0), fa=(13, 5, 1), ba=(6, -1, 1), face='s',
         fxf=combo(FF(4.5, 'fh', (-1, -.3), seed=3), lambda d, J: dust(d, 18, 60, 6, 3))),
    dict(hx=3, hh=17, lean=32, f=(13, 0), b=(-12, 5), fa=(15.5, 0, 1), ba=(0, -3, 1), face='s',
         fxb=trail, fxf=FF(5, 'fh', (-1, -.15), 3.4, seed=4)),
    dict(hx=3, hh=17, lean=32, f=(13, 0), b=(-12, 5), fa=(15.5, 0, 1), ba=(0, -3, 1), face='s',
         fxb=trail, fxf=AT(lambda d, x, y: burst(d, x - 1, y, 7, 9, .2))),
    dict(hx=2, hh=17, lean=18, f=(10, 0), b=(-8, 0), fa=(11, -1, 1), ba=(6, -1, 1),
         fxf=combo(embers(1, 5, 36, 24, 44, 20), AT(lambda d, x, y: spark(d, x + 3, y, 3)))),
]

def ring(r):
    return lambda d, J: d.ellipse([28 - r, 57 - r // 3, 28 + r, 60 + r // 4], outline=FY)
def glow(r, cy=36):
    return lambda d, J: (dither(d, 28, cy, r, C(255, 132, 32)), dither(d, 28, cy, r * .6, C(255, 205, 80)))
def beam(d, J):
    y = J['fh'][1]
    for dy, col in ((-5, FR), (-3, FO), (-1, FY), (0, FW), (1, FY), (3, FO), (5, FR)):
        d.line([(0, y + dy), (J['fh'][0] - 4, y + dy)], fill=col)
anims['super'] = [
    dict(hx=-2, hh=12, lean=20, f=(11, 0), b=(-9, 0), fa=(5, 9, 1), ba=(1, 9, 1), face='s', fxb=aura(8, 1)),
    dict(hx=0, hh=19, lean=0, f=(8, 0), b=(-8, 0), fa=(4, 10, 1), ba=(-2, 10, 1), head=(0, -1), face='s',
         fxb=combo(glow(14), aura(12, 2), ring(14))),
    dict(hh=20, lean=-4, f=(8, 0), b=(-8, 0), fa=(6, -14.5, -1), ba=(-3, -14.5, -1), head=(0, -1), face='s',
         fxb=combo(glow(22, 32), aura(20, 3), ring(20)), fxf=embers(3, 6, 8, 40, 50, 36)),
    dict(hx=3, hh=16, lean=30, f=(13, 0), b=(-11, 0), fa=(15.5, -2, 1), ba=(3, 2, 1), face='s',
         fxb=beam, fxf=FF(6, 'fh', (-1, -.1), 3.2, seed=5)),
    dict(hx=3, hh=16, lean=30, f=(13, 0), b=(-11, 0), fa=(15.5, -2, 1), ba=(3, 2, 1), face='s',
         fxb=beam, fxf=AT(lambda d, x, y: (burst(d, x - 2, y, 12, 10, .2), spark(d, x - 2, y, 14)))),
    dict(hx=1, hh=18, lean=10, f=(9, 0), b=(-8, 0), fa=(8, 6, 1), ba=(4, 7, 1),
         fxb=aura(6, 4), fxf=embers(4, 6, 12, 36, 48, 30)),
]

anims['hit'] = [
    dict(hx=-2, hh=18, lean=-10, head=(-1, 0), f=(5, 0), b=(-10, 0), fa=(7, 6, 1), ba=(-3, 7, 1), face='h',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 8), int(J['S'][1] + 1), 5)),
    dict(hx=-5, hh=17, lean=-18, head=(-2, 1), f=(4, 0), b=(-11, 0), fa=(5, 8, 1), ba=(-4, 8, 1), face='h',
         fxf=lambda d, J: dust(d, 20, 60, 4, 5)),
]

anims['block'] = [
    dict(hx=-1, hh=15, lean=6, f=(9, 0), b=(-9, 0), fa=(9, -7, 1), ba=(8, -10, 1), face='s',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 16), int(J['S'][1] - 6), 3)),
    dict(hx=-3, hh=15, lean=2, f=(8, 0), b=(-11, 0), fa=(9, -7, 1), ba=(8, -10, 1), face='s',
         fxf=combo(lambda d, J: spark(d, int(J['S'][0] + 15), int(J['S'][1] - 7), 6),
                   lambda d, J: dust(d, 18, 60, 5, 6))),
]

anims['ko'] = [
    dict(hx=-6, hh=24, lean=-45, f=(10, 8), b=(5, 5), fa=(2, -10, -1), ba=(-8, -4, -1), head=(-1, 0), face='h',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 8), int(J['S'][1]), 5)),
    dict(hx=-7, hh=12, lean=-75, f=(14, 5), b=(10, 3), fa=(-4, -7, -1), ba=(-9, 0, -1), face='h'),
    dict(hx=-3, hh=2.5, lean=-88, f=(19, 0), b=(15, 0), fa=(-7, 4, 1), ba=(4, 4, 1), face='c',
         fxf=lambda d, J: dust(d, 22, 60, 9, 7)),
]

anims['victory'] = [
    dict(hh=20, lean=2, f=(7, 0), b=(-8, 0), fa=(7, -14.5, 1), ba=(-1, 8, 1), face='s', fxf=FF(3, 'fh', (-.4, -1), 2.6, seed=6)),
    dict(hh=21, lean=0, f=(7, 0), b=(-8, 0), fa=(5, -15.5, -1), ba=(-2, 8, 1), face='s', head=(0, -1),
         fxf=combo(FF(4, 'fh', (-.3, -1), 2.8, seed=7), embers(2, 5, 20, 22, 30, 22))),
    dict(hh=20, lean=-3, f=(8, 0), b=(-8, 0), fa=(8, -13, 1), ba=(5, -14, 1), face='n', head=(-1, -1),
         fxf=combo(FF(3, 'fh', (-.3, -1), 2.6, seed=8), FF(3, 'bh', (-.3, -1), 2.6, seed=9), embers(3, 5, 16, 30, 32, 22))),
]

def kick_fx(d, J):
    # estela de velocidad detras del pie al patear
    streaks(d, J['ff'][0] - 22, J['ff'][0] - 2, [J['ff'][1] - 3, J['ff'][1] + 2])

anims['kick'] = [
    # 0 guardia (como el primer frame del idle)
    dict(anims['idle'][0]),
    # 1 rodilla recogida: pie subido y pegado al cuerpo
    dict(hx=-1, hh=18, lean=-2, f=(3, 12), b=(-9, 0), fa=(8, -2, 1), ba=(5, -1, 1)),
    # 2 pierna COMPLETAMENTE extendida a la altura de la cadera,
    # pie en punta hacia adelante (el rig dibuja la bota con la
    # suela hacia adelante; la cadera gira y el cuerpo se inclina
    # atras como en KOF 2002)
    dict(hx=-2, hh=17, lean=-14, f=(23, 13), b=(-10, 0), fa=(0, -8, 1), ba=(6, -8, 1),
         face='s', fxf=kick_fx),
    # 3 recogida de vuelta
    dict(hx=0, hh=18, lean=0, f=(8, 6), b=(-8, 0), fa=(8, -4, 1), ba=(6, -1, 1)),
]

ORDER = ['idle', 'walk', 'light_attack', 'heavy_attack', 'special', 'hit', 'block', 'super', 'ko', 'victory', 'kick']
COUNTS = [6, 6, 4, 4, 5, 2, 2, 6, 3, 3, 4]
files = []
for name, cnt in zip(ORDER, COUNTS):
    assert len(anims[name]) == cnt, name
    sheet = Image.new('RGBA', (W * cnt, W), (0, 0, 0, 0))
    for i, P in enumerate(anims[name]):
        sheet.paste(render(P), (i * W, 0))
    fn = f'kael_{name}_sheet.png'
    sheet.save(os.path.join(OUT, fn)); files.append(fn)

# previsualización (solo para revisión)
S_ = 3
pv = Image.new('RGBA', (W * 6 * S_, W * len(ORDER) * S_), (44, 40, 52, 255))
for r, fn in enumerate(files):
    im = Image.open(os.path.join(OUT, fn))
    im = im.resize((im.width * S_, im.height * S_), Image.NEAREST)
    pv.alpha_composite(im, (0, r * W * S_))
pv.save(os.path.join(OUT, '_preview.png'))
print(files)
