import math, random, os
from PIL import Image, ImageDraw

W = 64
GROUND = 60          # fila de suelo (suela de las botas)
PIVOT_X = 26         # pivote horizontal de los pies en todos los frames
SEED = 1337          # misma semilla para todo el flicker de efectos
OUT = os.path.dirname(os.path.abspath(__file__))  # misma carpeta del script (Sprites/Ren)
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
FR = C(110, 80, 45); FO = C(166, 128, 77); FY = C(220, 185, 120); FW = C(245, 235, 205)  # Tierra (0.65, 0.5, 0.3)
ASH = C(150, 140, 140); ASH_D = C(96, 88, 92)
# --- paleta REN ---
SKIN = C(214, 156, 112); SKIN_S = C(160, 104, 78); SKIN_H = C(238, 184, 138)
RED = C(138, 88, 54); RED_S = C(88, 54, 36); RED_H = C(188, 132, 88)       # armadura marrón
CLOTH = C(108, 94, 94); CLOTH_S = C(72, 62, 66); CLOTH_H = C(146, 130, 126)  # tela mangas
CP = C(84, 76, 82); CP_S = C(52, 46, 54); CP_H = C(118, 108, 114)            # pantalón ceniza
BOOT = C(86, 60, 42); BOOT_S = C(50, 34, 26); BOOT_H = C(128, 94, 62)
GLV = C(144, 150, 162); GLV_S = C(84, 90, 106); GLV_H = C(212, 218, 228)     # acero
BEARD = C(64, 50, 46); BEARD_H = C(100, 82, 74)
EYE = C(184, 192, 206)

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


# ---------------- RENDER REN ----------------
DEF = dict(hx=0, hh=20, lean=6, tl=14, head=(0, 0), f=(8, 0), b=(-9, 0),
           fa=(11, -5, 1), ba=(8, -2, 1), face='n', fxb=None, fxf=None)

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
    PANTS = (CP, CP_S, CP_H); BOOTS = (BOOT, BOOT_S, BOOT_H)
    SLV = (CLOTH, CLOTH_S, CLOTH_H); MET = (GLV, GLV_S, GLV_H); SK = (SKIN, SKIN_S, SKIN_H)

    def arm(att, spec, t, key):
        hxr, hyr, bd = spec
        e, h = ik(att, (S[0] + hxr, S[1] + hyr), 9, 9, bd)
        limb(d, att, e, 5, SLV, t)
        g = (e[0] + (h[0] - e[0]) * .3, e[1] + (h[1] - e[1]) * .3)
        limb(d, e, g, 5, SLV, t)
        limb(d, g, h, 5, MET, t)
        dx, dy = h[0] - g[0], h[1] - g[1]; L = math.hypot(dx, dy) or 1
        ux, uy = dx / L, dy / L
        c0 = (g[0] + dx * .12, g[1] + dy * .12)
        d.line([rp((c0[0] - uy * 3, c0[1] + ux * 3)), rp((c0[0] + uy * 3, c0[1] - ux * 3))], fill=tint(GOLD, t))
        disc(d, rp(h), 2.6, tint(GLV, t))
        d.point(rp((h[0] + ux * 2, h[1] + uy * 2 - 1)), fill=tint(GLV_H, t))
        d.point(rp((h[0] - uy * 2, h[1] + ux * 2)), fill=tint(GLV_S, t))
        J[key] = h

    def leg(foot, hipoff, t, key, bend):
        hp = (H[0] + hipoff, H[1])
        tgt = (H[0] + foot[0], (GROUND - 2) - foot[1])
        k, an = ik(hp, tgt, 12, 12, bend)
        limb(d, hp, k, 6, PANTS, t)
        limb(d, k, an, 5, PANTS, t)
        disc(d, rp(k), 2, tint(RED, t)); d.point(rp(k), fill=tint(GOLD, t))
        vx, vy = k[0] - an[0], k[1] - an[1]; L = math.hypot(vx, vy) or 1
        bs = (an[0] + vx / L * 6, an[1] + vy / L * 6)
        limb(d, bs, an, 5, BOOTS, t)
        d.line([rp((an[0] - 1, an[1])), rp((an[0] + 5, an[1]))], fill=tint(BOOT, t), width=4)
        d.line([rp((an[0] - 2, an[1] + 2)), rp((an[0] + 6, an[1] + 2))], fill=tint(BOOT_S, t))
        d.point(rp((an[0] + 5, an[1])), fill=tint(BOOT_H, t))
        J[key] = an

    # --- atrás ---
    arm((S[0] - n[0] * 2, S[1] - n[1] * 2), p['ba'], .7, 'bh')
    disc(d, rp((S[0] - n[0] * 2.5, S[1] - n[1] * 2.5)), 3, tint(RED, .7))
    leg(p['b'], -1, .7, 'bf', p.get('lb', -1))
    # --- torso ---
    disc(d, rp(H), 3, CP)
    pts = [(S[0] - n[0] * 5, S[1] - n[1] * 5), (S[0] + n[0] * 4.5, S[1] + n[1] * 4.5),
           (H[0] + n[0] * 4, H[1] + n[1] * 4), (H[0] - n[0] * 4.5, H[1] - n[1] * 4.5)]
    d.polygon([rp(q) for q in pts], fill=RED)
    d.line([rp((S[0] - n[0] * 4, S[1] - n[1] * 4)), rp((H[0] - n[0] * 3.5, H[1] - n[1] * 3.5))], fill=RED_S, width=2)
    d.line([rp((S[0] + n[0] * 3.4, S[1] + n[1] * 3.4)), rp((H[0] + n[0] * 3, H[1] + n[1] * 3))], fill=RED_H)
    for fr in (.33, .66):
        Pm = (S[0] + (H[0] - S[0]) * fr, S[1] + (H[1] - S[1]) * fr)
        d.line([rp((Pm[0] - n[0] * 4.5, Pm[1] - n[1] * 4.5)), rp((Pm[0] + n[0] * 4, Pm[1] + n[1] * 4))], fill=RED_S)
        d.point(rp((Pm[0] + n[0] * 3, Pm[1] + n[1] * 3 - 1)), fill=GOLD)
    d.line([rp((H[0] - n[0] * 4.5, H[1] - n[1] * 4.5)), rp((H[0] + n[0] * 4, H[1] + n[1] * 4))], fill=C(34, 24, 24), width=2)
    d.point(rp((H[0] + n[0] * 2.5, H[1] + n[1] * 2.5)), fill=GOLD)
    sk = [(H[0] - n[0] * 4.4, H[1] - n[1] * 4.4), (H[0] + n[0] * 4.2, H[1] + n[1] * 4.2),
          (H[0] + n[0] * 5.2 - u[0] * 5, H[1] + n[1] * 5.2 - u[1] * 5),
          (H[0] - n[0] * 5 - u[0] * 5, H[1] - n[1] * 5 - u[1] * 5)]
    d.polygon([rp(q) for q in sk], fill=RED)
    d.line([rp(sk[0]), rp(sk[3])], fill=RED_S)
    d.line([rp(sk[3]), rp(sk[2])], fill=RED_S)
    d.point(rp(((sk[1][0] + sk[2][0]) / 2, (sk[1][1] + sk[2][1]) / 2)), fill=GOLD)
    # --- pierna delantera ---
    leg(p['f'], 1, 1.0, 'ff', p.get('lf', -1))
    # --- cabeza ---
    cx = S[0] + u[0] * 6.5 + n[0] * 1.5 + p['head'][0]
    cy = S[1] + u[1] * 6.5 + n[1] * 1.5 + p['head'][1]
    limb(d, (S[0] + u[0], S[1] + u[1]), (cx, cy + 1), 4, SK)
    cx, cy = int(round(cx)), int(round(cy))
    J['C'] = (cx, cy)
    d.ellipse([cx - 5, cy - 6, cx + 5, cy + 5], fill=SKIN)
    d.line([(cx - 4, cy - 3), (cx - 4, cy + 2)], fill=SKIN_S)
    d.line([(cx - 3, cy - 5), (cx - 2, cy - 5)], fill=SKIN_S)
    d.line([(cx - 1, cy - 5), (cx + 2, cy - 5)], fill=SKIN_H)
    d.point((cx + 3, cy - 4), fill=SKIN_H)
    d.point((cx - 1, cy), fill=SKIN_S); d.point((cx - 1, cy + 1), fill=SKIN_S)
    beard = [(cx + 5, cy + 1), (cx + 5, cy + 3), (cx + 3, cy + 6), (cx - 1, cy + 6), (cx - 3, cy + 3),
             (cx - 3, cy), (cx - 2, cy + 2), (cx + 2, cy + 2)]
    d.polygon(beard, fill=BEARD)
    d.point((cx + 3, cy + 4), fill=BEARD_H); d.point((cx, cy + 5), fill=BEARD_H); d.point((cx + 4, cy + 2), fill=SKIN_S)
    f = p['face']
    if f == 'n':
        d.line([(cx + 2, cy - 2), (cx + 5, cy - 2)], fill=BEARD)
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
    elif f == 's':
        d.line([(cx + 2, cy - 3), (cx + 5, cy - 2)], fill=BEARD); d.point((cx + 3, cy - 2), fill=BEARD)
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
        d.line([(cx + 3, cy + 2), (cx + 5, cy + 2)], fill=OL)
    elif f == 'h':
        d.line([(cx + 2, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.line([(cx + 3, cy - 3), (cx + 5, cy - 2)], fill=BEARD)
        d.line([(cx + 3, cy + 2), (cx + 5, cy + 2)], fill=OL); d.point((cx + 4, cy + 3), fill=OL)
    elif f == 'c':
        d.line([(cx + 2, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.line([(cx + 2, cy - 2), (cx + 5, cy - 2)], fill=BEARD)
    # --- brazo delantero + hombrera ancha ---
    arm((S[0] + n[0] * .5, S[1] + n[1] * .5), p['fa'], 1.0, 'fh')
    pc = (S[0] + n[0] * .5, S[1] + n[1] * .5)
    disc(d, rp(pc), 4, RED_S)
    disc(d, rp((pc[0], pc[1] - 1)), 3, RED)
    d.line([rp((pc[0] - 2, pc[1] - 3)), rp((pc[0] + 1, pc[1] - 3))], fill=RED_H)
    d.point(rp((pc[0] + 3, pc[1] - 1)), fill=GOLD); d.point(rp((pc[0] - 3, pc[1] + 1)), fill=GOLD)

    if p['fxb']: p['fxb'](ImageDraw.Draw(bg), J)
    out = Image.alpha_composite(bg, outline(ch))
    if p['fxf']:
        p['fxf'](ImageDraw.Draw(fg), J)
        out = Image.alpha_composite(out, fg)
    return out
# ---------------- ANIMACIONES REN ----------------
PX = PIVOT_X
SWOOSH = (ASH, C(214, 208, 208), FW)
def hand_fx(which, fn): return lambda d, J: fn(d, J[which][0], J[which][1])
def shards(d, cx, cy, s, seed=0):
    """Tierra: fragmentos angulares de roca levantándose."""
    rng = random.Random(SEED + seed)
    cols = (FR, FO, FY)
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.6, 1.3)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a) * .7
        w = rng.uniform(2, 4.5)
        d.polygon([rp((x, y - w)), rp((x + w, y + w * .6)), rp((x - w, y + w * .6))],
                  fill=cols[i % 3])

def el_burst(d, x, y, r, seed=0):
    """Explosión de rocas con chispa en el centro."""
    shards(d, x, y, r, seed)
    spark(d, x, y, r * .8)

def el_ambient(i, k=4, ax=18, aw=26, base=52, span=28):
    """Polvo de tierra flotando (ambiente del idle/super)."""
    def fx(d, J):
        for j in range(k):
            x = ax + (j * 11 + i * 3) % aw
            y = base - ((i * 5 + j * 9) % span)
            d.point((x, y), fill=FO if j % 2 else FR)
            if j % 3 == 0: d.point((x + 1, y), fill=FY)
    return fx

def glowR(r, cy=36):
    return lambda d, J: (dither(d, PX, cy, r, FO), dither(d, PX, cy, r * .6, FY))
def ringR(r, y=58):
    return lambda d, J: d.ellipse([PX - r, y - r // 3, PX + r, y + r // 4 + 2], outline=FY)
def auraR(size, seed=0):
    """Aura de tierra: fragmentos de roca subiendo desde el suelo."""
    def fx(d, J):
        rng = random.Random(SEED + seed)
        for x in range(PX - 16, PX + 17, 4):
            h = size * (0.7 + rng.random() * .6)
            shards(d, x, 57 - h * .25, h * .3, seed + x)
    return fx
def trailfire(d, J):
    """Estela de rocas detrás del puño en el super."""
    for k in range(4):
        shards(d, J['S'][0] - 6 - k * 5, J['S'][1] + 3 + (k % 2) * 6, 4 - k * .7, k)
def shock(d, J):
    for r, col in ((16, FO), (11, FY)):
        d.ellipse([46 - r, 57 - r // 4, 46 + r, 61], outline=col)
    dust(d, 40, 60, 7, 2)

anims = {}
# Respiración de 6 frames: ciclo en coseno (pecho alto en el frame 0,
# bajo en el 3, alto otra vez en el 6), así el frame 6 empalma con el 1
# sin salto brusco. Respiran el pecho, los brazos y la cabeza.
anims['idle'] = [dict(hh=[20.6, 20.3, 19.7, 19.4, 19.7, 20.3][i], lean=[4, 4.5, 5.5, 6, 5.5, 4.5][i], f=(8, 0), b=(-9, 0),
                      fa=(12, -6 + [.4, .2, -.2, -.4, -.2, .2][i], 1), ba=(9, -2, 1),
                      fxb=el_ambient(i, 3, 12, 30, 52, 28)) for i in range(6)]

def walkpose(i):
    def foot(u):
        u %= 1
        if u < .55: return (8 - 16 * u / .55, 0)
        v = (u - .55) / .45
        return (-8 + 16 * v, 4 * math.sin(math.pi * v))
    u = i / 6; c = math.cos(2 * math.pi * u)
    return dict(hh=20.5 - 1.0 * abs(c), lean=8, f=foot(u), b=foot(u + .5),
                fa=(12 + 1.0 * c, -5, 1), ba=(9 - 1.0 * c, -2, 1))
anims['walk'] = [walkpose(i) for i in range(6)]

anims['light_attack'] = [
    # 0 anticipación: el cuerpo se echa atrás y el brazo se recoge
    dict(hx=-3, hh=19, lean=-4, f=(7, 0), b=(-10, 0), fa=(3, -3, 1), ba=(8, -4, 1)),
    # 1 salida: empieza el avance
    dict(hx=0, hh=19, lean=6, f=(9, 0), b=(-10, 0), fa=(9, -4, 1), ba=(8, -4, 1)),
    # 2 golpe: puño extendido
    dict(hx=3, hh=18, lean=14, f=(12, 0), b=(-9, 0), fa=(17, -5, 1), ba=(7, -3, 1), face='s',
         fxf=lambda d, J: (spark(d, int(J['fh'][0] + 5), int(J['fh'][1]), 4),
                           streaks(d, int(J['fh'][0] - 16), int(J['fh'][0] - 3), [int(J['fh'][1]) - 3, int(J['fh'][1]) + 3], (ASH, FW)))),
    # 3 recogida
    dict(hx=1, hh=19.5, lean=7, f=(9, 0), b=(-9, 0), fa=(11, -5, 1), ba=(8, -2, 1)),
]

anims['heavy_attack'] = [
    dict(hx=-3, hh=19, lean=-6, f=(6, 0), b=(-10, 0), fa=(1, -16, -1), ba=(-2, -15, -1)),
    dict(hx=-4, hh=18, lean=-14, f=(6, 0), b=(-11, 0), fa=(-3, -16.5, -1), ba=(-6, -15, -1), face='s',
         fxf=hand_fx('fh', lambda d, x, y: spark(d, int(x), int(y - 3), 3))),
    dict(hx=4, hh=16, lean=34, f=(13, 0), b=(-10, 0), fa=(13, 10, 1), ba=(10, 11, 1), face='s',
         fxb=lambda d, J: arc(d, J['S'], 14, 20, 110, -60, SWOOSH),
         fxf=hand_fx('fh', lambda d, x, y: (burst(d, x + 3, y, 5, 7), dust(d, 40, 60, 5, 1)))),
    dict(hx=5, hh=15, lean=38, f=(14, 0), b=(-10, 0), fa=(11, 14, 1), ba=(8, 15, 1), face='s',
         fxb=lambda d, J: arc(d, J['S'], 14, 19, 30, -90, (FR, FO)),
         fxf=combo(shock, embers(2, 5, 34, 24, 52, 20))),
]

anims['special'] = [   # contraataque
    dict(hx=-2, hh=15, lean=0, f=(8, 0), b=(-9, 0), fa=(8, -7, 1), ba=(10, -5, 1),
         fxf=hand_fx('fh', lambda d, x, y: d.point((int(x + 2), int(y - 3)), fill=FW))),
    dict(hx=-4, hh=15, lean=-4, f=(8, 0), b=(-10, 0), fa=(8, -7, 1), ba=(10, -5, 1), face='s',
         fxb=glowR(16, 38),
         fxf=lambda d, J: (el_burst(d, int(J['S'][0] + 15), int(J['S'][1] - 5), 7, 2), spark(d, int(J['S'][0] + 15), int(J['S'][1] - 5), 10))),
    dict(hx=3, hh=17, lean=22, f=(13, 0), b=(-10, 0), fa=(17, -1, 1), ba=(7, 3, 1), face='s',
         fxf=combo(hand_fx('fh', lambda d, x, y: shards(d, x, y, 5, 3)),
                   lambda d, J: streaks(d, int(J['fh'][0] - 26), int(J['fh'][0] - 8), [int(J['fh'][1]) - 4, int(J['fh'][1]) + 4], (FO, FY)))),
    dict(hx=3, hh=17, lean=22, f=(13, 0), b=(-10, 0), fa=(17, -1, 1), ba=(7, 3, 1), face='s',
         fxf=hand_fx('fh', lambda d, x, y: (el_burst(d, x + 1, y, 9, 4), spark(d, int(x + 1), int(y), 11)))),
    dict(hx=1, hh=18, lean=8, f=(9, 0), b=(-9, 0), fa=(12, -5, 1), ba=(9, -2, 1),
         fxf=combo(el_ambient(1, 4, 32, 22, 46, 18), hand_fx('fh', lambda d, x, y: spark(d, int(x + 3), int(y), 3)))),
]

anims['hit'] = [
    dict(hx=-2, hh=19, lean=-10, head=(-1, 0), f=(6, 0), b=(-10, 0), fa=(8, 5, 1), ba=(-2, 6, 1), face='h',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 8), int(J['S'][1] + 1), 5)),
    dict(hx=-5, hh=18, lean=-18, head=(-2, 1), f=(5, 0), b=(-11, 0), fa=(6, 7, 1), ba=(-4, 7, 1), face='h',
         fxf=lambda d, J: dust(d, 16, 60, 4, 5)),
]

anims['block'] = [
    dict(hx=-1, hh=16, lean=8, f=(9, 0), b=(-10, 0), fa=(11, -7, 1), ba=(10, -4, 1), face='s',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 17), int(J['S'][1] - 5), 4)),
    dict(hx=-3, hh=16, lean=5, f=(8, 0), b=(-11, 0), fa=(11, -7, 1), ba=(10, -4, 1), face='s',
         fxf=lambda d, J: (spark(d, int(J['S'][0] + 17), int(J['S'][1] - 5), 7), dust(d, 14, 60, 6, 6))),
]

anims['super'] = [
    dict(hx=-1, hh=14, lean=14, f=(10, 0), b=(-10, 0), fa=(5, 10, 1), ba=(1, 10, 1), face='s', fxb=auraR(8, 1)),
    dict(hx=2, hh=10, lean=40, f=(13, 0), b=(-12, 0), fa=(6, 16.5, 1), ba=(2, 16.5, 1), face='s',
         fxb=combo(auraR(10, 2), ringR(16)), fxf=lambda d, J: dust(d, 34, 60, 8, 8)),
    dict(hh=20, lean=-2, f=(9, 0), b=(-9, 0), fa=(8, -12, 1), ba=(-6, -12, -1), head=(0, -1), face='s',
         fxb=combo(glowR(22, 32), auraR(20, 3), ringR(20)), fxf=el_ambient(3, 6, 6, 40, 50, 36)),
    dict(hx=3, hh=16, lean=36, f=(13, 0), b=(-11, 0), fa=(14, 5, 1), ba=(11, 6, 1), face='s',
         fxb=combo(glowR(14, 40), trailfire)),
    dict(hx=3, hh=16, lean=36, f=(13, 0), b=(-11, 0), fa=(14, 5, 1), ba=(11, 6, 1), face='s',
         fxb=combo(glowR(16, 40), trailfire),
         fxf=hand_fx('fh', lambda d, x, y: (el_burst(d, x + 1, y - 2, 9, 5), spark(d, int(x + 1), int(y - 2), 11)))),
    dict(hx=2, hh=17, lean=12, f=(10, 0), b=(-9, 0), fa=(9, 3, 1), ba=(6, 4, 1),
         fxb=auraR(6, 4), fxf=el_ambient(4, 6, 10, 38, 48, 30)),
]

anims['ko'] = [
    dict(hx=-5, hh=24, lean=-45, f=(10, 8), b=(5, 5), fa=(2, -12, -1), ba=(-9, -4, -1), head=(-1, 0), face='h',
         fxf=lambda d, J: spark(d, int(J['S'][0] + 9), int(J['S'][1]), 5)),
    dict(hx=-3, hh=12, lean=-75, f=(14, 5), b=(10, 3), fa=(-4, -9, -1), ba=(-10, 0, -1), face='h'),
    dict(hx=3, hh=3, lean=-88, f=(20, 0), b=(16, 0), fa=(-8, 4, 1), ba=(5, 4, 1), face='c',
         fxf=lambda d, J: dust(d, 22, 60, 10, 7)),
]

anims['victory'] = [
    dict(hh=20, lean=2, f=(8, 0), b=(-9, 0), fa=(8, -16, 1), ba=(5, -1, 1), face='s',
         fxf=hand_fx('fh', lambda d, x, y: spark(d, int(x + 1), int(y - 5), 3))),
    dict(hh=21, lean=0, f=(8, 0), b=(-9, 0), fa=(6, -16.5, -1), ba=(-3, -16.5, -1), head=(0, -1), face='s',
         fxf=embers(2, 6, 12, 30, 32, 24)),
    dict(hh=20, lean=-2, f=(9, 0), b=(-9, 0), fa=(10, -2, 1), ba=(9, -4, -1), head=(-1, 0), face='n',
         fxf=combo(embers(3, 5, 14, 28, 34, 22), hand_fx('fh', lambda d, x, y: spark(d, int(x + 3), int(y - 4), 3)))),
]

def kick_fx(d, J):
    # estela de velocidad detras del pie al patear
    streaks(d, J['ff'][0] - 22, J['ff'][0] - 2, [J['ff'][1] - 3, J['ff'][1] + 2])

anims['kick'] = [
    # 0 guardia (como el primer frame del idle)
    dict(anims['idle'][0]),
    # 1 rodilla recogida: pie subido y pegado al cuerpo
    dict(hx=-1, hh=19, lean=-2, f=(3, 12), b=(-10, 0), fa=(8, -2, 1), ba=(5, -1, 1)),
    # 2 pierna COMPLETAMENTE extendida a la altura de la cadera,
    # pie en punta hacia adelante (pierna de 12+12, alcance 24)
    dict(hx=-2, hh=18, lean=-12, f=(24, 13), b=(-11, 0), fa=(0, -8, 1), ba=(6, -8, 1),
         face='s', fxf=kick_fx),
    # 3 recogida de vuelta
    dict(hx=0, hh=19, lean=0, f=(9, 6), b=(-9, 0), fa=(8, -4, 1), ba=(6, -1, 1)),
]

ORDER = ['idle', 'walk', 'light_attack', 'heavy_attack', 'special', 'hit', 'block', 'super', 'ko', 'victory', 'kick']
COUNTS = [6, 6, 4, 4, 5, 2, 2, 6, 3, 3, 4]
files = []
for name, cnt in zip(ORDER, COUNTS):
    assert len(anims[name]) == cnt, name
    sheet = Image.new('RGBA', (W * cnt, W), (0, 0, 0, 0))
    for i, P in enumerate(anims[name]):
        sheet.paste(render(P), (i * W, 0))
    fn = f'ren_{name}_sheet.png'
    sheet.save(os.path.join(OUT, fn)); files.append(fn)
S_ = 3
pv = Image.new('RGBA', (W * 6 * S_, W * len(ORDER) * S_), (44, 40, 52, 255))
for r, fn in enumerate(files):
    im = Image.open(os.path.join(OUT, fn))
    im = im.resize((im.width * S_, im.height * S_), Image.NEAREST)
    pv.alpha_composite(im, (0, r * W * S_))
pv.save(os.path.join(OUT, '_preview.png'))
print(files)
