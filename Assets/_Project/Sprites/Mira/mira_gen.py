import math, random, os
from PIL import Image, ImageDraw

W = 64
GROUND = 60          # fila de suelo (suela de las botas)
PIVOT_X = 26         # pivote horizontal de los pies en todos los frames
SEED = 1337          # misma semilla para todo el flicker de efectos
OUT = os.path.dirname(os.path.abspath(__file__))  # misma carpeta del script (Sprites/Mira)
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
FR = C(200, 150, 20); FO = C(255, 217, 77); FY = C(255, 235, 150); FW = C(255, 250, 225)  # Luz (1, 0.85, 0.3)
ASH = C(150, 140, 140); ASH_D = C(96, 88, 92)
# --- paleta MIRA ---
HAIR = C(200, 40, 34); HAIR_S = C(132, 24, 32); HAIR_H = C(248, 112, 66)
RED = C(122, 64, 176); RED_S = C(76, 38, 124); RED_H = C(170, 110, 224)
PANT = C(34, 30, 42); PANT_S = C(20, 16, 28); PANT_H = C(70, 62, 88)
BOOT = C(74, 56, 58); BOOT_S = C(44, 32, 36); BOOT_H = C(124, 98, 94)
GLV = C(40, 34, 46); GLV_S = C(22, 18, 28); GLV_H = C(88, 78, 100)
EYE = C(96, 226, 120)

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
DEF = dict(hx=0, hh=19, lean=8, tl=12, head=(0, 0), f=(7, 0), b=(-8, 0),
           fa=(11, -4, 1), ba=(6, -1, 1), face='n', tw=0, fxb=None, fxf=None)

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
        g = (e[0] + (h[0] - e[0]) * .55, e[1] + (h[1] - e[1]) * .55)
        limb(d, e, g, 3, SK, t)
        limb(d, g, h, 4, GL, t)
        dx, dy = h[0] - g[0], h[1] - g[1]; L = math.hypot(dx, dy) or 1
        ux, uy = dx / L, dy / L
        c0 = (g[0] + dx * .18, g[1] + dy * .18)
        d.line([rp((c0[0] - uy * 2, c0[1] + ux * 2)), rp((c0[0] + uy * 2, c0[1] - ux * 2))], fill=tint(GOLD, t))
        disc(d, rp(h), 2, tint(SKIN, t))
        d.point(rp((h[0] + ux * 2, h[1] + uy * 2)), fill=tint(SKIN_H, t))
        d.point(rp((h[0] - uy, h[1] + ux)), fill=tint(SKIN_S, t))
        J[key] = h
        return h

    def leg(foot, hipoff, t, key, bend):
        hp = (H[0] + hipoff, H[1])
        tgt = (H[0] + foot[0], (GROUND - 2) - foot[1])
        k, an = ik(hp, tgt, 11, 11, bend)
        limb(d, hp, k, 4, PANTS, t)
        limb(d, k, an, 3, PANTS, t)
        vx, vy = k[0] - an[0], k[1] - an[1]; L = math.hypot(vx, vy) or 1
        bs = (an[0] + vx / L * 8, an[1] + vy / L * 8)
        limb(d, bs, an, 4, BOOTS, t)
        d.line([rp((an[0] - 1, an[1] + 1)), rp((an[0] + 4, an[1] + 1))], fill=tint(BOOT, t), width=3)
        d.line([rp((an[0] - 2, an[1] + 2)), rp((an[0] + 5, an[1] + 2))], fill=tint(BOOT_S, t))
        qx, qy = -vy / L, vx / L
        d.line([rp((bs[0] - qx * 2, bs[1] - qy * 2)), rp((bs[0] + qx * 2, bs[1] + qy * 2))], fill=tint(BOOT_H, t))
        d.point(rp(((bs[0] + an[0]) / 2, (bs[1] + an[1]) / 2)), fill=tint(GOLD, t))
        J[key] = an

    # atrás
    arm((S[0] - n[0] * 1.5, S[1] - n[1] * 1.5), p['ba'], .7, 'bh')
    leg(p['b'], -1, .7, 'bf', p.get('lb', -1))
    # pelvis + torso
    disc(d, rp(H), 2, PANT)
    pts = [(S[0] - n[0] * 3, S[1] - n[1] * 3), (S[0] + n[0] * 2.8, S[1] + n[1] * 2.8),
           (H[0] + n[0] * 2.4, H[1] + n[1] * 2.4), (H[0] - n[0] * 2.6, H[1] - n[1] * 2.6)]
    d.polygon([rp(q) for q in pts], fill=RED)
    d.line([rp((S[0] - n[0] * 3, S[1] - n[1] * 3)), rp((H[0] - n[0] * 2.5, H[1] - n[1] * 2.5))], fill=RED_S, width=2)
    d.line([rp((S[0] + n[0] * 2.6, S[1] + n[1] * 2.6)), rp((H[0] + n[0] * 2.2, H[1] + n[1] * 2.2))], fill=GOLD)
    d.line([rp((H[0] - n[0] * 3.5, H[1] - n[1] * 3.5)), rp((H[0] + n[0] * 3, H[1] + n[1] * 3))], fill=C(30, 22, 30), width=2)
    d.point(rp((H[0] + n[0] * 2, H[1] + n[1] * 2)), fill=GOLD)
    sk = [(H[0] - n[0] * 2.8, H[1] - n[1] * 2.8), (H[0] + n[0] * 2.8, H[1] + n[1] * 2.8),
          (H[0] + n[0] * 4.6 - u[0] * 5, H[1] + n[1] * 4.6 - u[1] * 5),
          (H[0] - n[0] * 4.2 - u[0] * 5, H[1] - n[1] * 4.2 - u[1] * 5)]
    d.polygon([rp(q) for q in sk], fill=RED)
    d.line([rp(sk[0]), rp(sk[3])], fill=RED_S)
    d.line([rp(sk[3]), rp(sk[2])], fill=GOLD)
    # pierna delantera
    leg(p['f'], 1, 1.0, 'ff', p.get('lf', -1))
    # cabeza
    cx = S[0] + u[0] * 5.5 + n[0] * 1.2 + p['head'][0]
    cy = S[1] + u[1] * 5.5 + n[1] * 1.2 + p['head'][1]
    limb(d, (S[0] + u[0], S[1] + u[1]), (cx, cy), 3, SK)
    cx, cy = int(round(cx)), int(round(cy))
    J['C'] = (cx, cy)
    tie = (cx - 5, cy - 2)
    ex = tie[0] + (-n[0] * 4 - u[0] * 3) + p['tw']
    ey = min(tie[1] + (-n[1] * 4 - u[1] * 3) + 6, GROUND - 1)
    mid = ((tie[0] + ex) / 2 - 1, (tie[1] + ey) / 2 - 1)
    limb(d, tie, mid, 4, (HAIR, HAIR_S, HAIR_H))
    limb(d, mid, (ex, ey), 3, (HAIR, HAIR_S, HAIR_H))
    d.point(rp((ex, ey + 1)), fill=HAIR_S)
    d.ellipse([cx - 4, cy - 5, cx + 5, cy + 4], fill=SKIN)
    d.line([(cx - 2, cy + 3), (cx + 2, cy + 3)], fill=SKIN_S)
    d.point((cx - 1, cy), fill=SKIN_S)
    hair = [(cx + 5, cy - 2), (cx + 6, cy - 1), (cx + 5, cy - 4), (cx + 3, cy - 6), (cx, cy - 7),
            (cx - 3, cy - 6), (cx - 5, cy - 4), (cx - 6, cy - 1), (cx - 5, cy + 2), (cx - 3, cy),
            (cx - 2, cy - 2), (cx + 1, cy - 3)]
    d.polygon(hair, fill=HAIR)
    d.line([(cx - 1, cy - 5), (cx + 2, cy - 5)], fill=HAIR_H)
    d.point((cx + 3, cy - 6), fill=HAIR_H)
    d.point((cx - 5, cy - 2), fill=GOLD)
    f = p['face']
    if f == 'n':
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
        d.point((cx + 4, cy + 2), fill=SKIN_S)
    elif f == 's':   # grito / agresivo
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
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

# ---------------- ANIMACIONES MIRA ----------------
PX = PIVOT_X
def rays(d, cx, cy, s, seed=0):
    """Luz: rayos en estrella con destello blanco en el centro."""
    rng = random.Random(SEED + seed)
    for k in range(8):
        a = math.pi * k / 4 + rng.uniform(-.15, .15)
        L = s * (1.6 if k % 2 == 0 else 1.0)
        d.line([rp((cx, cy)), rp((cx + L * math.cos(a), cy + L * math.sin(a)))],
               fill=FY if k % 2 == 0 else FW, width=1)
    disc(d, rp((cx, cy)), max(1, int(s * .35)), FW)

def el_ambient(i, k=3, ax=12, aw=30, base=52, span=28):
    """Destellos de luz flotando (ambiente del idle/super)."""
    def fx(d, J):
        for j in range(k):
            x = ax + (j * 11 + i * 3) % aw
            y = base - ((i * 5 + j * 9) % span)
            d.point((x, y), fill=FW if j % 2 else FY)
            if j % 2 == 0: d.point((x + 1, y), fill=FY)
    return fx

def lightball(d, x, y, s, seed=0):
    """Orbe de luz: núcleo blanco, halo dorado y rayos cortos."""
    disc(d, rp((x, y)), s, FO)
    disc(d, rp((x, y)), s * .6, FY)
    disc(d, rp((x, y)), s * .3, FW)
    for k in range(4):
        a = math.pi * k / 2 + .4
        d.line([rp((x, y)), rp((x + s * 2 * math.cos(a), y + s * 2 * math.sin(a)))], fill=FY, width=1)

def jet(d, x, y, s, m=4, ang=(1, -.05), seed=0):
    """Chorro de luz hacia adelante: líneas doradas y destello."""
    for dy, col in ((-2, FY), (0, FW), (2, FY)):
        d.line([(x, y + dy), (x + s * m, y + dy)], fill=col)
    spark(d, x + s * m * .6, y, 3)
def hand_fx(which, fn):
    return lambda d, J: fn(d, J[which][0], J[which][1])
def glowM(r, cy=36):
    return lambda d, J: (dither(d, PX, cy, r, FO), dither(d, PX, cy, r * .6, FY))
def ringM(r):
    return lambda d, J: d.ellipse([PX - r, 57 - r // 3, PX + r, 60 + r // 4], outline=FY)
def auraM(size, seed=0):
    """Aura de luz: rayos subiendo desde el suelo."""
    def fx(d, J):
        rng = random.Random(SEED + seed)
        for x in range(PX - 16, PX + 17, 4):
            h = size * (0.7 + rng.random() * .6)
            rays(d, x, 57 - h * .3, h * .3, seed + x)
    return fx
def wave(d, J):
    x, y = J['fh'][0] + 3, J['fh'][1]
    for k, col in ((1, FR), (.75, FO), (.5, FY), (.25, FW)):
        h = 15 * k
        d.polygon([(x, y - 1), (63, int(y - h)), (63, int(y + h))], fill=col)
    for i, dy in enumerate((-9, -4, 3, 9)):
        spark(d, x + 12 + i * 8, y + dy, 3)
def cone_start(d, J):
    x, y = J['fh'][0] + 2, J['fh'][1]
    jet(d, x, y, 4, 3.4, (1, -.05), 3)
    jet(d, x + 6, y - 4, 2, 3, (1, -.3), 4)

anims = {}
GUARD = dict(f=(6, 0), b=(-7, 0), fa=(10, -3, 1), ba=(3, 4, 1))
# Respiración de 6 frames: ciclo en coseno (pecho alto en el frame 0,
# bajo en el 3, alto otra vez en el 6), así el frame 6 empalma con el 1
# sin salto brusco. Respiran el pecho, los brazos, la cabeza y la coleta.
anims['idle'] = [dict(GUARD, hh=[19.6, 19.3, 18.7, 18.4, 18.7, 19.3][i], lean=5 + [-1, -.5, .5, 1, .5, -.5][i],
                      tw=[1.3, .65, -.65, -1.3, -.65, .65][i],
                      fa=(10, -3 + [.4, .2, -.2, -.4, -.2, .2][i], 1),
                      fxb=el_ambient(i, 3, 12, 30, 52, 28),
                      fxf=hand_fx('fh', lambda d, x, y, i=i: rays(d, x + 1, y - 2, [1.5, 2, 2.5, 2, 1.5, 1][i], i)))
                 for i in range(6)]

def walkpose(i):
    def foot(u):
        u %= 1
        if u < .55: return (8 - 16 * u / .55, 0)
        v = (u - .55) / .45
        return (-8 + 16 * v, 5 * math.sin(math.pi * v))
    u = i / 6; c = math.cos(2 * math.pi * u)
    return dict(hh=19.5 - 1.2 * abs(c), lean=7, f=foot(u), b=foot(u + .5), tw=2 * c,
                fa=(9 + 1.2 * c, -2, 1), ba=(3 - 1.2 * c, 4, 1))
anims['walk'] = [walkpose(i) for i in range(6)]

anims['light_attack'] = [
    # 0 anticipación: el cuerpo se echa atrás y el brazo se recoge
    dict(hx=-2, hh=18, lean=-2, f=(6, 0), b=(-8, 0), fa=(3, -2, 1), ba=(2, 4, 1), tw=3),
    # 1 salida: empieza el avance
    dict(hx=0, hh=18, lean=6, f=(8, 0), b=(-8, 0), fa=(8, -3, 1), ba=(1, 5, 1), tw=1),
    # 2 golpe: puño extendido con chorro de luz
    dict(hx=2, hh=18, lean=12, f=(10, 0), b=(-8, 0), fa=(15, -3, 1), ba=(1, 5, 1), face='s', tw=-2,
         fxf=hand_fx('fh', lambda d, x, y: jet(d, x + 2, y, 2.6, 4, seed=2))),
    # 3 recogida
    dict(hx=1, hh=18.5, lean=7, f=(8, 0), b=(-7, 0), fa=(9, -3, 1), ba=(2, 4, 1), tw=0,
         fxf=hand_fx('fh', lambda d, x, y: rays(d, x + 1, y - 2, 1.8, 5))),
]

anims['heavy_attack'] = [
    dict(hx=-3, hh=17, lean=-6, f=(5, 0), b=(-9, 0), fa=(-4, -6, -1), ba=(4, 3, 1), tw=3,
         fxf=FF(2.5, 'fh', (-.4, -1), 2.8, seed=1)),
    dict(hx=-2, hh=16, lean=-10, f=(6, 0), b=(-10, 0), fa=(-6, -9, -1), ba=(5, -4, 1), face='s', tw=4,
         fxf=FF(4, 'fh', (-.3, -1), 2.8, seed=2)),
    dict(hx=3, hh=16, lean=20, f=(12, 0), b=(-8, 0), fa=(14, 3, 1), ba=(2, 3, 1), face='s', tw=-3,
         fxb=lambda d, J: arc(d, J['S'], 12, 18, 125, -20, (FO, FY, FW)),
         fxf=hand_fx('fh', lambda d, x, y: jet(d, x + 1, y, 4, 3.6, (1, .1), 6))),
    dict(hx=4, hh=16, lean=24, f=(12, 0), b=(-8, 0), fa=(11, 9, 1), ba=(2, 4, 1), face='s', tw=-4,
         fxb=lambda d, J: arc(d, J['S'], 12, 17, 40, -65, (FR, FO)), fxf=embers(2, 5, 34, 24, 48, 20)),
]

anims['special'] = [
    dict(hx=-2, hh=16, lean=4, f=(8, 0), b=(-8, 0), fa=(8, -4, 1), ba=(7, -1, 1), face='s',
         fxf=hand_fx('fh', lambda d, x, y: lightball(d, x + 3, y, 2.5, 1))),
    dict(hx=-3, hh=15, lean=-2, f=(8, 0), b=(-9, 0), fa=(6, -4, 1), ba=(5, -2, 1), face='s', tw=2,
         fxf=hand_fx('fh', lambda d, x, y: lightball(d, x + 4, y, 4, 2))),
    dict(hx=1, hh=16, lean=12, f=(11, 0), b=(-9, 0), fa=(14, -3, 1), ba=(11, -1, 1), face='s', tw=-3,
         fxf=hand_fx('fh', lambda d, x, y: (lightball(d, x + 7, y, 5, 3), burst(d, x + 3, y, 3, 6)))),
    dict(hx=1, hh=16.5, lean=10, f=(10, 0), b=(-9, 0), fa=(13, -3, 1), ba=(10, -1, 1), face='s', tw=-3,
         fxf=lambda d, J: (streaks(d, J['fh'][0] + 4, 52, [J['fh'][1] - 3, J['fh'][1] + 3], (FO, FY)),
                           lightball(d, 57, J['fh'][1], 5, 4))),
    dict(hx=0, hh=17.5, lean=7, f=(8, 0), b=(-8, 0), fa=(10, -3, 1), ba=(3, 4, 1), tw=1,
         fxf=combo(el_ambient(1, 4, 30, 22, 46, 18), hand_fx('fh', lambda d, x, y: spark(d, x + 3, y, 3)))),
]

anims['hit'] = [
    dict(hx=-2, hh=18, lean=-10, head=(-1, 0), f=(5, 0), b=(-9, 0), fa=(7, 6, 1), ba=(-3, 7, 1), face='h', tw=4,
         fxf=lambda d, J: spark(d, int(J['S'][0] + 7), int(J['S'][1] + 1), 5)),
    dict(hx=-5, hh=17, lean=-18, head=(-2, 1), f=(4, 0), b=(-10, 0), fa=(5, 8, 1), ba=(-4, 8, 1), face='h', tw=5,
         fxf=lambda d, J: dust(d, 18, 60, 4, 5)),
]

anims['block'] = [
    dict(hx=-1, hh=15, lean=6, f=(8, 0), b=(-8, 0), fa=(9, -7, 1), ba=(8, -10, 1), face='s', tw=1,
         fxf=lambda d, J: arc(d, (J['S'][0] + 8, J['S'][1] - 2), 8, 12, 80, -80, (FO, FY))),
    dict(hx=-3, hh=15, lean=2, f=(7, 0), b=(-10, 0), fa=(9, -7, 1), ba=(8, -10, 1), face='s', tw=3,
         fxf=lambda d, J: (arc(d, (J['S'][0] + 8, J['S'][1] - 2), 8, 13, 80, -80, (FR, FO, FY)),
                           spark(d, int(J['S'][0] + 17), int(J['S'][1] - 4), 5), dust(d, 16, 60, 5, 6))),
]

anims['super'] = [
    dict(hx=-1, hh=13, lean=10, f=(9, 0), b=(-8, 0), fa=(5, 6, 1), ba=(1, 6, 1), face='s', tw=2, fxb=auraM(8, 1)),
    dict(hx=0, hh=19, lean=0, f=(8, 0), b=(-8, 0), fa=(8, 3, 1), ba=(-7, 3, -1), head=(0, -1), face='s', tw=3,
         fxb=combo(glowM(14), auraM(12, 2), ringM(14)),
         fxf=combo(hand_fx('fh', lambda d, x, y: rays(d, x, y, 3, 1)), hand_fx('bh', lambda d, x, y: rays(d, x, y, 3, 2)))),
    dict(hh=20, lean=-3, f=(8, 0), b=(-8, 0), fa=(5, -14.5, -1), ba=(-2, -14.5, -1), head=(0, -1), face='s', tw=4,
         fxb=combo(glowM(22, 32), auraM(20, 3), ringM(20)),
         fxf=combo(hand_fx('fh', lambda d, x, y: rays(d, x, y, 4, 3)), hand_fx('bh', lambda d, x, y: rays(d, x, y, 4, 4)), el_ambient(3, 6, 6, 40, 50, 36))),
    dict(hx=2, hh=17, lean=14, f=(11, 0), b=(-9, 0), fa=(13, -3, 1), ba=(11, 0, 1), face='s', tw=-3,
         fxb=glowM(12, 34), fxf=cone_start),
    dict(hx=2, hh=17, lean=14, f=(11, 0), b=(-9, 0), fa=(13, -3, 1), ba=(11, 0, 1), face='s', tw=-4,
         fxb=glowM(16, 34), fxf=wave),
    dict(hx=0, hh=18, lean=7, f=(8, 0), b=(-8, 0), fa=(8, 6, 1), ba=(4, 7, 1), tw=2,
         fxb=auraM(6, 4), fxf=el_ambient(4, 6, 10, 38, 48, 30)),
]

anims['ko'] = [
    dict(hx=-5, hh=24, lean=-45, f=(10, 8), b=(5, 5), fa=(2, -10, -1), ba=(-8, -4, -1), head=(-1, 0), face='h', tw=4,
         fxf=lambda d, J: spark(d, int(J['S'][0] + 8), int(J['S'][1]), 5)),
    dict(hx=-3, hh=12, lean=-75, f=(14, 5), b=(10, 3), fa=(-4, -7, -1), ba=(-9, 0, -1), face='h', tw=4),
    dict(hx=2, hh=2.5, lean=-88, f=(19, 0), b=(15, 0), fa=(-7, 4, 1), ba=(4, 4, 1), face='c', tw=0,
         fxf=lambda d, J: dust(d, 20, 60, 9, 7)),
]

anims['victory'] = [
    dict(hh=20, lean=2, f=(7, 0), b=(-8, 0), fa=(7, -14.5, 1), ba=(-1, 8, 1), face='s', tw=2,
         fxf=FF(3, 'fh', (-.4, -1), 2.6, seed=6)),
    dict(hh=21, lean=0, f=(7, 0), b=(-8, 0), fa=(5, -15.5, -1), ba=(-2, 8, 1), face='s', head=(0, -1), tw=4,
         fxf=combo(FF(4, 'fh', (-.3, -1), 2.8, seed=7), embers(2, 5, 16, 22, 30, 22))),
    dict(hh=20, lean=-3, f=(8, 0), b=(-8, 0), fa=(9, -8, 1), ba=(-1, 5, 1), face='n', head=(-1, -1), tw=-2,
         fxf=combo(hand_fx('fh', lambda d, x, y: flame(d, x + 1, y - 3, 3, (-.2, -1), 2.8, random.Random(SEED + 9))),
                   embers(3, 5, 12, 30, 32, 22))),
]

def kick_fx(d, J):
    # estela de velocidad detras del pie al patear
    streaks(d, J['ff'][0] - 22, J['ff'][0] - 2, [J['ff'][1] - 3, J['ff'][1] + 2])

anims['kick'] = [
    # 0 guardia (como el primer frame del idle)
    dict(anims['idle'][0]),
    # 1 rodilla recogida: pie subido y pegado al cuerpo
    dict(hx=-1, hh=18, lean=-2, f=(3, 12), b=(-9, 0), fa=(8, -2, 1), ba=(5, -1, 1), tw=2),
    # 2 pierna COMPLETAMENTE extendida a la altura de la cadera,
    # pie en punta hacia adelante (el rig dibuja la bota con la
    # suela hacia adelante; la coleta se va para atras con el giro)
    dict(hx=-2, hh=17, lean=-14, f=(23, 13), b=(-10, 0), fa=(0, -8, 1), ba=(6, -8, 1),
         face='s', tw=-4, fxf=kick_fx),
    # 3 recogida de vuelta
    dict(hx=0, hh=18, lean=0, f=(8, 6), b=(-8, 0), fa=(8, -4, 1), ba=(6, -1, 1), tw=0),
]

ORDER = ['idle', 'walk', 'light_attack', 'heavy_attack', 'special', 'hit', 'block', 'super', 'ko', 'victory', 'kick']
COUNTS = [6, 6, 4, 4, 5, 2, 2, 6, 3, 3, 4]
files = []
for name, cnt in zip(ORDER, COUNTS):
    assert len(anims[name]) == cnt, name
    sheet = Image.new('RGBA', (W * cnt, W), (0, 0, 0, 0))
    for i, P in enumerate(anims[name]):
        sheet.paste(render(P), (i * W, 0))
    fn = f'mira_{name}_sheet.png'
    sheet.save(os.path.join(OUT, fn)); files.append(fn)
S_ = 3
pv = Image.new('RGBA', (W * 6 * S_, W * len(ORDER) * S_), (44, 40, 52, 255))
for r, fn in enumerate(files):
    im = Image.open(os.path.join(OUT, fn))
    im = im.resize((im.width * S_, im.height * S_), Image.NEAREST)
    pv.alpha_composite(im, (0, r * W * S_))
pv.save(os.path.join(OUT, '_preview.png'))
print(files)
