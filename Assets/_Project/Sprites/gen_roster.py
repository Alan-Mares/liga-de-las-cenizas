"""Generador parametrizado de la plantilla de Liga de las Cenizas.

Reutiliza el rig de poses de kael_gen.py (render con IK de brazos/piernas,
64x64 por frame, hojas de 256x64 o segun frames) y parametriza:
  - paleta (piel/pelo/ropa/pantalon/botas/guantes/ojos/colores de efectos)
  - cuerpo (slim/base/bulky, como Mira/Kael/Ren)
  - pelo (messy/long/bald/spiky) y rasgos de criatura (cuernos, orejas,
    colas, alas/aletas, capa, halo, hojas, grietas, placas)

Genera los 17 luchadores nuevos en Assets/_Project/Sprites/<Nombre>/
con las mismas 11 hojas que los base:
  idle(6) walk(6) light_attack(4) heavy_attack(4) special(5)
  hit(2) block(2) super(6) ko(3) victory(3) kick(4)
Cada luchador tiene su elemento (EL): la rampa FR/FO/FY/FW da el color
y la familia EL da la FORMA del efecto en super/special/idle.
"""
import math, random, os
from PIL import Image, ImageDraw

W = 64
GROUND = 60          # fila de suelo (suela de las botas)
SEED = 1337          # misma semilla para todo el flicker de efectos
ROOT = os.path.dirname(os.path.abspath(__file__))  # Assets/_Project/Sprites

def C(r, g, b): return (r, g, b, 255)
OL = C(20, 12, 18)

def tint(c, t): return (int(c[0] * t), int(c[1] * t), int(c[2] * t), 255)
def shade(c, f=0.72): return (int(c[0] * f), int(c[1] * f), int(c[2] * f), 255)
def hi(c, f=1.18):
    return (min(255, int(c[0] * f)), min(255, int(c[1] * f)), min(255, int(c[2] * f)), 255)
def rp(p): return (int(round(p[0])), int(round(p[1])))

# ---------------- paleta / cuerpo / rasgos activos ----------------
# Se reasignan por personaje con apply_spec(); render() los lee como
# hacian los scripts base con sus reasignaciones de modulo.
SKIN = C(236, 178, 130); SKIN_S = C(184, 118, 88); SKIN_H = C(250, 208, 160)
HAIR = C(30, 24, 34); HAIR_S = C(20, 18, 26); HAIR_H = C(76, 62, 84)
RED = C(214, 46, 38); RED_S = C(146, 26, 30); RED_H = C(246, 100, 64)
GLV = C(34, 30, 40); GLV_S = C(20, 18, 26); GLV_H = C(84, 76, 96)
ORG = C(255, 140, 32); GOLD = C(246, 196, 64); AMBER = C(255, 172, 20)
PANT = C(58, 50, 68); PANT_S = C(34, 28, 44); PANT_H = C(88, 78, 102)
BOOT = C(72, 60, 52); BOOT_S = C(40, 32, 30); BOOT_H = C(108, 90, 74)
FR = C(214, 46, 38); FO = C(255, 124, 30); FY = C(255, 205, 80); FW = C(255, 245, 205)
EYE = C(255, 172, 20)
ASH = C(150, 140, 140); ASH_D = C(96, 88, 92)

PIVOT_X = 28
BODY = dict(tl=13, hh=19, arm_len=8, leg_len=11, arm_w=3, glove_w=4,
            leg_w=5, boot_w=5, boot_len=4, head_rx=4, head_ry_t=5,
            head_ry_b=4, torso_s=1.0, skirt=False)
FEATS = dict(hair='messy', horns=None, ears=None, tail=None, halo=False,
             leaves=False, cape=None, beard=False, cracks=False,
             plates=False, fins=False)

BODIES = {
    'slim': dict(tl=12, hh=19, arm_len=8, leg_len=11, arm_w=3, glove_w=4,
                 leg_w=4, boot_w=4, boot_len=8, head_rx=4, head_ry_t=5,
                 head_ry_b=4, torso_s=0.8, skirt=True, pivot=26),
    'base': dict(tl=13, hh=19, arm_len=8, leg_len=11, arm_w=3, glove_w=4,
                 leg_w=5, boot_w=5, boot_len=4, head_rx=4, head_ry_t=5,
                 head_ry_b=4, torso_s=1.0, skirt=False, pivot=28),
    'bulky': dict(tl=14, hh=20, arm_len=9, leg_len=12, arm_w=5, glove_w=5,
                  leg_w=6, boot_w=5, boot_len=6, head_rx=5, head_ry_t=6,
                  head_ry_b=5, torso_s=1.25, skirt=False, pivot=26),
}

def _trio(base):
    b = (base[0], base[1], base[2], 255)
    return b, shade(b), hi(b)

def apply_spec(sp):
    g = globals()
    for key, base in (('SKIN', sp['skin']), ('HAIR', sp['hair']), ('RED', sp['outfit']),
                      ('PANT', sp['pants']), ('BOOT', sp['boots']), ('GLV', sp['glove'])):
        b, s, h = _trio(base)
        g[key], g[key + '_S'], g[key + '_H'] = b, s, h
    g['FR'], g['FO'], g['FY'], g['FW'] = [C(*c) for c in sp['fx']]
    g['EYE'] = C(*sp['eye'])
    g['EL'] = sp.get('element', 'fire')
    if 'gold' in sp: g['GOLD'] = C(*sp['gold'])
    if 'org' in sp: g['ORG'] = C(*sp['org'])
    body = dict(BODIES[sp['body']])
    g['PIVOT_X'] = body.pop('pivot')
    g['BODY'] = body
    f = dict(hair='messy', horns=None, ears=None, tail=None, halo=False,
             leaves=False, cape=None, beard=False, cracks=False,
             plates=False, fins=False)
    f.update(sp.get('feats', {}))
    g['FEATS'] = f

def disc(d, p, r, col):
    x, y = p
    d.ellipse([x - r, y - r, x + r, y + r], fill=col)

def limb(d, a, b, w, cols, t=1.0):
    base, sh, hh = [tint(c, t) for c in cols]
    d.line([rp(a), rp(b)], fill=base, width=w)
    disc(d, rp(a), (w - 1) / 2, base); disc(d, rp(b), (w - 1) / 2, base)
    dx, dy = b[0] - a[0], b[1] - a[1]
    L = math.hypot(dx, dy) or 1
    px, py = dy / L, -dx / L
    if (-px + py) < 0: px, py = -px, -py
    off = (w - 1) / 2
    d.line([rp((a[0] + px * off, a[1] + py * off)), rp((b[0] + px * off, b[1] + py * off))], fill=sh, width=1)
    if w >= 4:
        d.line([rp((a[0] - px * off, a[1] - py * off)), rp((b[0] - px * off, b[1] - py * off))], fill=hh, width=1)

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

# ---------------- EFECTOS (de kael_gen.py) ----------------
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
            sh = 1 - 0.5 * i / steps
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

# ---------------- EFECTOS ELEMENTALES ----------------
# EL es la familia de forma del elemento activo; la pone apply_spec()
# desde sp['element']. La rampa FR/FO/FY/FW da el color, la familia
# da la FORMA: dos luchadores nunca comparten forma y color a la vez.
EL = 'fire'

def rays(d, cx, cy, s, seed=0):
    """Luz/Luna: rayos en estrella con destello blanco en el centro."""
    rng = random.Random(SEED + seed)
    for k in range(8):
        a = math.pi * k / 4 + rng.uniform(-.15, .15)
        L = s * (1.6 if k % 2 == 0 else 1.0)
        d.line([rp((cx, cy)), rp((cx + L * math.cos(a), cy + L * math.sin(a)))],
               fill=FY if k % 2 == 0 else FW, width=1)
    disc(d, rp((cx, cy)), max(1, int(s * .35)), FW)

def shards(d, cx, cy, s, seed=0):
    """Tierra/Roca/Acero: fragmentos angulares de roca o metal."""
    rng = random.Random(SEED + seed)
    cols = (FR, FO, FY)
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.6, 1.3)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a) * .7
        w = rng.uniform(2, 4.5)
        d.polygon([rp((x, y - w)), rp((x + w, y + w * .6)), rp((x - w, y + w * .6))],
                  fill=cols[i % 3])

def leaves_fx(d, cx, cy, s, seed=0):
    """Naturaleza/Planta: hojas en rombo flotando alrededor."""
    rng = random.Random(SEED + seed)
    cols = (FR, FO, FY)
    for i in range(7):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.5, 1.4)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        c = cols[i % 3]
        d.polygon([rp((x, y - 2)), rp((x + 2, y)), rp((x, y + 2)), rp((x - 2, y))], fill=c)

def smoke(d, cx, cy, s, seed=0):
    """Oscuridad: nubes de humo punteadas y volutas violetas."""
    rng = random.Random(SEED + seed)
    for i in range(5):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.4, 1.1)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a) * .8
        dither(d, x, y, rng.uniform(2, 4), (FR, FO)[i % 2])
    for i in range(3):
        y0 = cy - s + i * s * .7
        pts = [(cx - s + k * s / 4, y0 + math.sin(k) * 2) for k in range(5)]
        d.line([rp(p) for p in pts], fill=FO, width=1)

def bolt(d, cx, cy, s, seed=0):
    """Trueno: rayo en zigzag hacia arriba desde la mano."""
    rng = random.Random(SEED + seed)
    x, y = cx, cy
    pts = [(x, y)]
    for k in range(5):
        x += rng.uniform(-3, 3) + 4
        y -= s * .45
        pts.append((x, y))
    d.line([rp(p) for p in pts], fill=FY, width=2)
    d.line([rp(p) for p in pts], fill=FW, width=1)
    spark(d, cx, cy, 3)

def drops(d, cx, cy, s, seed=0):
    """Agua: gotas y un arco de ola debajo."""
    rng = random.Random(SEED + seed)
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.5, 1.3)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        disc(d, rp((x, y)), rng.uniform(1, 2), (FO, FY)[i % 2])
    arc(d, (cx, cy + s * .5), s * .4, s * .9, 200, 340, (FO, FY))

def crystals(d, cx, cy, s, seed=0):
    """Hielo: cristales en rombo alargado, azul claro y blanco."""
    rng = random.Random(SEED + seed)
    for i in range(5):
        a = rng.uniform(0, 2 * math.pi); r = s * rng.uniform(.5, 1.2)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        h = rng.uniform(3, 6); w = rng.uniform(1.5, 2.5)
        d.polygon([rp((x, y - h)), rp((x + w, y)), rp((x, y + h * .5)), rp((x - w, y))],
                  fill=(FW, FY)[i % 2])

def claws(d, cx, cy, s, seed=0):
    """Bestia: tres garras en arco y estela ámbar."""
    for dy in (-3, 0, 3):
        arc(d, (cx - 4, cy + dy), 2, s * .8, -30, 30, (FO, FY))
    streaks(d, cx - s * 2, cx, [cy - 2, cy + 2], (FO, FY))

def motes(d, cx, cy, s, seed=0):
    """Ceniza: motas grises flotando."""
    rng = random.Random(SEED + seed)
    for i in range(10):
        x = cx + rng.uniform(-s, s); y = cy + rng.uniform(-s, s)
        d.point(rp((x, y)), fill=(FR, FO, FY)[i % 3])

def el_fx(d, cx, cy, s, seed=0):
    """Efecto elemental en un punto: la forma depende de EL."""
    if EL == 'fire':
        flame(d, cx, cy, s, (-1, -.3), 2.8, random.Random(SEED + seed))
    elif EL == 'light':
        rays(d, cx, cy, s, seed)
    elif EL == 'earth':
        shards(d, cx, cy, s, seed)
    elif EL == 'nature':
        leaves_fx(d, cx, cy, s, seed)
    elif EL == 'dark':
        smoke(d, cx, cy, s, seed)
    elif EL == 'thunder':
        bolt(d, cx, cy, s, seed)
    elif EL == 'water':
        drops(d, cx, cy, s, seed)
    elif EL == 'ice':
        crystals(d, cx, cy, s, seed)
    elif EL == 'beast':
        claws(d, cx, cy, s, seed)
    else:  # 'ash'
        motes(d, cx, cy, s, seed)

def EFF(s, which='fh', seed=0):
    """Como FF pero con el efecto elemental en la mano indicada."""
    def fx(d, J):
        el_fx(d, J[which][0], J[which][1], s, seed)
    return fx

def el_aura(size, seed=0, cx=28):
    """Aura en el suelo al cargar el super, con la forma del elemento."""
    def fx(d, J):
        rng = random.Random(SEED + seed)
        for x in range(cx - 16, cx + 17, 4):
            h = size * (0.7 + rng.random() * .6)
            y = 57 - h * .3
            if EL == 'fire':
                flame(d, x, 57, h * .32, (rng.uniform(-.2, .2), -1), 3.2 + size / 6, rng)
            elif EL == 'light':
                rays(d, x, y, h * .3, seed + x)
            elif EL == 'earth':
                shards(d, x, 57 - h * .25, h * .3, seed + x)
            elif EL == 'nature':
                leaves_fx(d, x, y, h * .35, seed + x)
            elif EL == 'dark':
                smoke(d, x, y, h * .35, seed + x)
            elif EL == 'thunder':
                bolt(d, x, 57, h * .3, seed + x)
            elif EL == 'water':
                drops(d, x, y, h * .35, seed + x)
            elif EL == 'ice':
                crystals(d, x, y, h * .35, seed + x)
            elif EL == 'beast':
                claws(d, x, y, h * .3, seed + x)
            else:
                motes(d, x, y, h * .4, seed + x)
    return fx

def el_glow(r, cy=36):
    return lambda d, J: (dither(d, 28, cy, r, FO), dither(d, 28, cy, r * .6, FY))

def el_ring(r):
    return lambda d, J: d.ellipse([28 - r, 57 - r // 3, 28 + r, 60 + r // 4], outline=FY)

def el_beam(d, J):
    """Ráfaga hacia adelante del super, con la forma del elemento."""
    y = J['fh'][1]; x0 = J['fh'][0]
    if EL == 'thunder':
        pts = [(x0, y)]
        x, yy = x0, y
        for k in range(6):
            x -= 7; yy = y + random.Random(SEED + k).uniform(-3, 3)
            pts.append((x, yy))
        d.line([rp(p) for p in pts], fill=FY, width=2)
        d.line([rp(p) for p in pts], fill=FW, width=1)
    elif EL == 'water':
        for dy, col in ((-4, FO), (0, FY), (4, FO)):
            pts = [(x0 - k * 6, y + dy + math.sin(k * 1.2) * 2) for k in range(6)]
            d.line([rp(p) for p in pts], fill=col, width=1)
    elif EL == 'dark':
        smoke(d, x0 - 12, y, 6, 11); smoke(d, x0 - 22, y, 5, 12)
    elif EL == 'earth':
        shards(d, x0 - 10, y, 6, 13); shards(d, x0 - 20, y, 5, 14)
    elif EL == 'nature':
        leaves_fx(d, x0 - 12, y, 6, 15); leaves_fx(d, x0 - 22, y, 5, 16)
    elif EL == 'ice':
        crystals(d, x0 - 12, y, 6, 17); crystals(d, x0 - 22, y, 5, 18)
    elif EL == 'light':
        rays(d, x0 - 10, y, 5, 19)
        for dy, col in ((-3, FY), (0, FW), (3, FY)):
            d.line([(0, y + dy), (x0 - 4, y + dy)], fill=col)
    elif EL == 'beast':
        claws(d, x0 - 8, y, 5, 20)
        streaks(d, x0 - 30, x0 - 6, [y - 3, y + 3], (FO, FY))
    elif EL == 'ash':
        motes(d, x0 - 12, y, 7, 21); motes(d, x0 - 24, y, 6, 22)
    else:  # fire
        for dy, col in ((-5, FR), (-3, FO), (-1, FY), (0, FW), (1, FY), (3, FO), (5, FR)):
            d.line([(0, y + dy), (x0 - 4, y + dy)], fill=col)

def el_burst(d, x, y, r, seed=0):
    """Explosión de impacto con la forma del elemento."""
    if EL == 'fire':
        burst(d, x, y, r, 10, .2)
    elif EL == 'light':
        rays(d, x, y, r, seed); spark(d, x, y, r)
    elif EL == 'thunder':
        bolt(d, x, y, r, seed); spark(d, x, y, r)
    elif EL == 'water':
        drops(d, x, y, r, seed)
    elif EL == 'ice':
        crystals(d, x, y, r, seed)
    elif EL == 'dark':
        smoke(d, x, y, r, seed)
    elif EL == 'earth':
        shards(d, x, y, r, seed)
    elif EL == 'nature':
        leaves_fx(d, x, y, r, seed)
    elif EL == 'beast':
        claws(d, x, y, r, seed)
    else:
        motes(d, x, y, r, seed)

def el_trail(d, J):
    """Estela detrás de la mano en el special, con la forma del elemento."""
    y = J['fh'][1]; x0 = J['fh'][0]
    if EL == 'thunder':
        for dy in (-4, 0, 4):
            pts = [(x0 - 30, y + dy)]
            x = x0 - 30
            for k in range(5):
                x += 5; pts.append((x, y + dy + ((k % 2) * 2 - 1) * 2))
            d.line([rp(p) for p in pts], fill=FY if dy == 0 else FO, width=1)
    elif EL == 'water':
        for dy, col in ((-4, FO), (0, FY), (4, FO)):
            pts = [(x0 - 30 + k * 6, y + dy + math.sin(k) * 2) for k in range(6)]
            d.line([rp(p) for p in pts], fill=col, width=1)
    elif EL == 'dark':
        smoke(d, x0 - 18, y, 5, 31); smoke(d, x0 - 26, y, 4, 32)
    elif EL == 'earth':
        shards(d, x0 - 16, y, 5, 33); shards(d, x0 - 26, y, 4, 34)
    elif EL == 'nature':
        leaves_fx(d, x0 - 16, y, 5, 35); leaves_fx(d, x0 - 26, y, 4, 36)
    elif EL == 'ice':
        crystals(d, x0 - 16, y, 5, 37); crystals(d, x0 - 26, y, 4, 38)
    elif EL == 'light':
        for dy, col in ((-4, FY), (0, FW), (4, FY)):
            d.line([(x0 - 30 + abs(dy) * 3, y + dy), (x0 - 6, y + dy)], fill=col)
        spark(d, x0 - 14, y, 3)
    elif EL == 'beast':
        claws(d, x0 - 12, y, 5, 39)
        streaks(d, x0 - 30, x0 - 6, [y - 3, y + 3], (FO, FY))
    elif EL == 'ash':
        motes(d, x0 - 16, y, 6, 40); motes(d, x0 - 26, y, 5, 41)
    else:  # fire
        for i, (dy, col) in enumerate(((-4, FR), (-2, FO), (0, FY), (2, FO), (4, FR))):
            d.line([(x0 - 30 + abs(dy) * 3, y + dy), (x0 - 6, y + dy)], fill=col)

def el_ambient(i, k=4, ax=18, aw=26, base=52, span=28):
    """Partículas ambientales del idle/super, con la forma del elemento."""
    def fx(d, J):
        for j in range(k):
            x = ax + (j * 11 + i * 3) % aw
            y = base - ((i * 5 + j * 9) % span)
            if EL == 'fire':
                d.point((x, y), fill=[ORG, GOLD, FR, ORG][j % 4])
            elif EL == 'light':
                d.point((x, y), fill=FW if j % 2 else FY)
                if j % 2 == 0: d.point((x + 1, y), fill=FY)
            elif EL == 'earth':
                d.point((x, y), fill=FO if j % 2 else FR)
                if j % 3 == 0: d.point((x + 1, y), fill=FY)
            elif EL == 'nature':
                d.polygon([(x, y - 1), (x + 1, y), (x, y + 1), (x - 1, y)],
                          fill=FO if j % 2 else FR)
            elif EL == 'dark':
                d.point((x, y), fill=FO if j % 2 else FR)
                d.point((x, y + 1), fill=FR)
            elif EL == 'thunder':
                d.point((x, y), fill=FY)
                if j % 2 == 0: d.line([(x, y), (x + 1, y + 1)], fill=FW)
            elif EL == 'water':
                disc(d, (x, y), 1, FO if j % 2 else FY)
            elif EL == 'ice':
                d.polygon([(x, y - 2), (x + 1, y), (x, y + 2), (x - 1, y)],
                          fill=FW if j % 2 else FY)
            elif EL == 'beast':
                d.point((x, y), fill=FO if j % 2 else FY)
            else:  # ash
                d.point((x, y), fill=ASH if j % 2 else ASH_D)
    return fx

def el_ground(seed=0, x=18, y=60):
    """Partículas del elemento cerca del suelo (polvo del special)."""
    def fx(d, J):
        el_fx(d, x, y, 3, seed)
    return fx

# ---------------- RENDER (rig de kael_gen.py, parametrizado) ----------------
DEF = dict(hx=0, hh=19, lean=8, tl=13, head=(0, 0), f=(7, 0), b=(-8, 0),
           fa=(11, -4, 1), ba=(6, -1, 1), face='n', tw=0, fxb=None, fxf=None)

def _hair_polygon(style):
    if style == 'messy':
        return [(5, -2), (6, -1), (5, -4), (4, -7), (2, -6), (1, -9),
                (-2, -6), (-4, -8), (-4, -5), (-7, -5), (-5, -2),
                (-6, 1), (-3, 1), (-2, -2), (1, -3)]
    if style == 'long':
        return [(5, -2), (6, -1), (5, -4), (3, -6), (0, -7),
                (-3, -6), (-5, -4), (-6, -1), (-5, 2), (-3, 0),
                (-2, -2), (1, -3)]
    if style == 'spiky':
        return [(5, -2), (7, -3), (5, -6), (7, -9), (3, -7), (2, -11),
                (0, -7), (-2, -10), (-4, -6), (-7, -8), (-5, -4),
                (-7, -2), (-5, 1), (-3, 1), (-2, -2), (1, -3)]
    return []  # bald

def _features_back(d, J, S, H, u, n):
    """Cola, capa, alas: van detras del torso."""
    if FEATS['tail']:
        col, tip, wdt = FEATS['tail'][0], FEATS['tail'][1], FEATS['tail'][2]
        mid = (H[0] - 8, H[1] + 4)
        end = (H[0] - 13, H[1] - 3)
        limb(d, (H[0] - 2, H[1] + 2), mid, wdt, (col, shade(col), hi(col)))
        limb(d, mid, end, wdt, (col, shade(col), hi(col)))
        disc(d, rp(end), wdt, tip)
        if len(FEATS['tail']) > 3 and FEATS['tail'][3] == 'spade':  # cola con punta (diablilla)
            d.polygon([rp((end[0] - 4, end[1] - 2)), rp((end[0] - 7, end[1] + 1)),
                       rp((end[0] - 4, end[1] + 4)), rp((end[0] - 1, end[1] + 1))], fill=tip)
    if FEATS['cape']:
        col, lining = FEATS['cape']
        d.polygon([rp((S[0] - n[0] * 2, S[1] - n[1] * 2)),
                   rp((S[0] + n[0] * 1, S[1] + n[1] * 1)),
                   rp((H[0] + n[0] * 3, GROUND - 2)),
                   rp((H[0] - n[0] * 7, GROUND - 2))], fill=col)
        d.line([rp((H[0] - n[0] * 7, GROUND - 2)), rp((H[0] + n[0] * 3, GROUND - 2))], fill=lining)

def _features_head(d, cx, cy):
    """Cuernos, orejas, halo, hojas, aletas: van sobre la cabeza."""
    if FEATS['horns']:
        col, size = FEATS['horns']
        s = size
        d.polygon([(cx - 4, cy - 5), (cx - 4 - s, cy - 5 - s), (cx - 1, cy - 7)], fill=col)
        d.polygon([(cx + 3, cy - 6), (cx + 3 + s, cy - 6 - s), (cx + 5, cy - 5)], fill=col)
        d.point((cx - 4 - s, cy - 5 - s), fill=hi(col))
        d.point((cx + 3 + s, cy - 6 - s), fill=hi(col))
    if FEATS['ears'] == 'elf':
        d.polygon([(cx - 5, cy - 2), (cx - 11, cy - 4), (cx - 5, cy + 1)], fill=SKIN)
        d.polygon([(cx + 5, cy - 2), (cx + 8, cy - 3), (cx + 5, cy + 1)], fill=SKIN)
        d.point((cx - 9, cy - 3), fill=SKIN_S)
    elif FEATS['ears'] == 'fox':
        col = HAIR
        d.polygon([(cx - 4, cy - 6), (cx - 2, cy - 13), (cx + 1, cy - 7)], fill=col)
        d.polygon([(cx + 2, cy - 7), (cx + 5, cy - 13), (cx + 6, cy - 6)], fill=col)
        d.polygon([(cx - 3, cy - 7), (cx - 2, cy - 11), (cx, cy - 7)], fill=SKIN)
        d.polygon([(cx + 3, cy - 7), (cx + 4, cy - 11), (cx + 5, cy - 7)], fill=SKIN)
    elif FEATS['ears'] == 'beast':
        col = HAIR
        d.polygon([(cx - 4, cy - 6), (cx - 3, cy - 11), (cx, cy - 7)], fill=col)
        d.polygon([(cx + 2, cy - 7), (cx + 4, cy - 11), (cx + 6, cy - 6)], fill=col)
        disc(d, (cx - 2, cy - 8), 1, SKIN)
        disc(d, (cx + 4, cy - 8), 1, SKIN)
    if FEATS['fins']:
        col = FEATS['fins']
        d.polygon([(cx - 2, cy - 6), (cx + 1, cy - 12), (cx + 4, cy - 6)], fill=col)
        d.polygon([(cx - 6, cy - 3), (cx - 9, cy - 6), (cx - 6, cy + 1)], fill=col)
    if FEATS['halo']:
        d.ellipse([cx - 5, cy - 13, cx + 6, cy - 10], outline=GOLD)
        d.point((cx, cy - 12), fill=FW)
    if FEATS['leaves']:
        leaf = FEATS['leaves']
        for (lx, ly) in ((-3, -7), (2, -8), (5, -3)):
            d.polygon([(cx + lx, cy + ly - 2), (cx + lx + 2, cy + ly),
                       (cx + lx, cy + ly + 2), (cx + lx - 2, cy + ly)], fill=leaf)

def _features_front(d, J, S, H, u, n):
    """Placas de golem y grietas de lava: van sobre el torso."""
    if FEATS['plates']:
        col = FEATS['plates']
        pc = (S[0] + n[0] * .5, S[1] + n[1] * .5)
        d.polygon([rp((pc[0] - 4, pc[1] - 3)), rp((pc[0] + 4, pc[1] - 3)),
                   rp((pc[0] + 3, pc[1] + 2)), rp((pc[0] - 3, pc[1] + 2))], fill=col)
        d.point(rp((pc[0], pc[1] - 1)), fill=hi(col))
        bc = (S[0] - n[0] * 2, S[1] - n[1] * 2)
        d.polygon([rp((bc[0] - 3, bc[1] - 2)), rp((bc[0] + 3, bc[1] - 2)),
                   rp((bc[0] + 2, bc[1] + 2)), rp((bc[0] - 2, bc[1] + 2))], fill=shade(col))
    if FEATS['cracks']:
        mx, my = (S[0] + H[0]) / 2, (S[1] + H[1]) / 2
        for (ox, oy, ln) in ((-2, -3, 3), (1, 1, 4), (-1, 4, 3)):
            d.line([rp((mx + ox, my + oy)), rp((mx + ox + ln, my + oy + 1))], fill=FO)
            d.point(rp((mx + ox + ln // 2, my + oy)), fill=FY)

def render(P):
    p = dict(DEF); p.update(P)
    p['tl'] = BODY['tl']; p['hh'] = p.get('hh', BODY['hh'])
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
    ts = BODY['torso_s']

    def arm(att, spec, t, key):
        hxr, hyr, bd = spec
        e, h = ik(att, (S[0] + hxr, S[1] + hyr), BODY['arm_len'], BODY['arm_len'], bd)
        limb(d, att, e, BODY['arm_w'], SK, t)
        g = (e[0] + (h[0] - e[0]) * .4, e[1] + (h[1] - e[1]) * .4)
        limb(d, e, g, BODY['arm_w'], SK, t)
        limb(d, g, h, BODY['glove_w'], GL, t)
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
        k, an = ik(hp, tgt, BODY['leg_len'], BODY['leg_len'], bend)
        limb(d, hp, k, BODY['leg_w'], PANTS, t)
        limb(d, k, an, max(3, BODY['leg_w'] - 1), PANTS, t)
        vx, vy = k[0] - an[0], k[1] - an[1]; L = math.hypot(vx, vy) or 1
        bs = (an[0] + vx / L * BODY['boot_len'], an[1] + vy / L * BODY['boot_len'])
        limb(d, bs, an, BODY['boot_w'], BOOTS, t)
        d.line([rp((an[0] - 1, an[1] + 1)), rp((an[0] + 4, an[1] + 1))], fill=tint(BOOT, t), width=3)
        d.line([rp((an[0] - 2, an[1] + 2)), rp((an[0] + 5, an[1] + 2))], fill=tint(BOOT_S, t))
        d.point(rp(bs), fill=tint(GOLD, t))
        J[key] = an

    # atras
    arm((S[0] - n[0] * 1.5, S[1] - n[1] * 1.5), p['ba'], .7, 'bh')
    leg(p['b'], -1, .7, 'bf', p.get('lb', -1))
    _features_back(d, J, S, H, u, n)
    # pelvis + torso
    disc(d, rp(H), 3, PANT)
    pts = [(S[0] - n[0] * 4 * ts, S[1] - n[1] * 4 * ts), (S[0] + n[0] * 3.5 * ts, S[1] + n[1] * 3.5 * ts),
           (H[0] + n[0] * 3 * ts, H[1] + n[1] * 3 * ts), (H[0] - n[0] * 3.5 * ts, H[1] - n[1] * 3.5 * ts)]
    d.polygon([rp(q) for q in pts], fill=RED)
    d.line([rp((S[0] - n[0] * 3 * ts, S[1] - n[1] * 3 * ts)), rp((H[0] - n[0] * 2.5 * ts, H[1] - n[1] * 2.5 * ts))], fill=RED_S, width=2)
    d.line([rp((S[0] + n[0] * 2.6 * ts, S[1] + n[1] * 2.6 * ts)), rp((H[0] + n[0] * 2.2 * ts, H[1] + n[1] * 2.2 * ts))], fill=RED_H)
    d.line([rp((H[0] - n[0] * 3.5 * ts, H[1] - n[1] * 3.5 * ts)), rp((H[0] + n[0] * 3 * ts, H[1] + n[1] * 3 * ts))], fill=C(30, 22, 30), width=2)
    d.point(rp((H[0] + n[0] * 2, H[1] + n[1] * 2)), fill=GOLD)
    if BODY['skirt']:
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
    if FEATS['hair'] == 'long':
        tie = (cx - 5, cy - 2)
        ex = tie[0] + (-n[0] * 4 - u[0] * 3) + p['tw']
        ey = min(tie[1] + (-n[1] * 4 - u[1] * 3) + 6, GROUND - 1)
        mid = ((tie[0] + ex) / 2 - 1, (tie[1] + ey) / 2 - 1)
        limb(d, tie, mid, 4, (HAIR, HAIR_S, HAIR_H))
        limb(d, mid, (ex, ey), 3, (HAIR, HAIR_S, HAIR_H))
        d.point(rp((ex, ey + 1)), fill=HAIR_S)
    rx, rt, rb_ = BODY['head_rx'], BODY['head_ry_t'], BODY['head_ry_b']
    d.ellipse([cx - rx, cy - rt, cx + rx + 1, cy + rb_], fill=SKIN)
    d.line([(cx - 2, cy + 3), (cx + 2, cy + 3)], fill=SKIN_S)
    d.point((cx - 1, cy), fill=SKIN_S)
    hair = _hair_polygon(FEATS['hair'])
    if hair:
        d.polygon([(cx + dx, cy + dy) for (dx, dy) in hair], fill=HAIR)
        d.line([(cx - 1, cy - 5), (cx + 2, cy - 5)], fill=HAIR_H)
        d.point((cx + 3, cy - 6), fill=HAIR_H)
    f = p['face']
    if f == 'n':
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
        d.point((cx + 4, cy + 2), fill=SKIN_S)
    elif f == 's':
        d.point((cx + 3, cy - 1), fill=EYE); d.point((cx + 4, cy - 1), fill=EYE)
        d.point((cx + 4, cy - 2), fill=HAIR); d.point((cx + 3, cy - 2), fill=HAIR)
        d.line([(cx + 3, cy + 2), (cx + 4, cy + 2)], fill=OL); d.point((cx + 4, cy + 3), fill=OL)
    elif f == 'h':
        d.line([(cx + 3, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.line([(cx + 3, cy + 2), (cx + 4, cy + 2)], fill=OL); d.point((cx + 4, cy + 3), fill=OL)
    elif f == 'c':
        d.line([(cx + 3, cy - 1), (cx + 4, cy - 1)], fill=OL)
        d.point((cx + 4, cy + 2), fill=SKIN_S)
    if FEATS['beard']:
        beard = [(cx + 5, cy + 1), (cx + 5, cy + 3), (cx + 3, cy + 6), (cx - 1, cy + 6), (cx - 3, cy + 3),
                 (cx - 3, cy), (cx - 2, cy + 2), (cx + 2, cy + 2)]
        d.polygon(beard, fill=HAIR)
        d.point((cx + 3, cy + 4), fill=HAIR_H); d.point((cx, cy + 5), fill=HAIR_H)
    _features_head(d, cx, cy)
    # brazo delantero
    arm((S[0] + n[0] * .5, S[1] + n[1] * .5), p['fa'], 1.0, 'fh')
    disc(d, rp((S[0] + n[0] * .5, S[1] + n[1] * .5)), 2, RED)
    d.point(rp((S[0] + n[0] * .5 + 1, S[1] + n[1] * .5 - 1)), fill=RED_H)
    _features_front(d, J, S, H, u, n)

    if p['fxb']: p['fxb'](ImageDraw.Draw(bg), J)
    out = Image.alpha_composite(bg, outline(ch))
    if p['fxf']:
        p['fxf'](ImageDraw.Draw(fg), J)
        out = Image.alpha_composite(out, fg)
    return out

# ---------------- ANIMACIONES (poses de kael_gen.py) ----------------
def jab_fx(d, J):
    spark(d, J['fh'][0] + 4, J['fh'][1], 4)
    streaks(d, J['fh'][0] - 18, J['fh'][0] - 3, [J['fh'][1] - 3, J['fh'][1] + 3], (FO, FY))

anims = {}

# Respiración de 6 frames: ciclo en coseno (pecho alto en el frame 0,
# bajo en el 3, alto otra vez en el 6), así el frame 6 empalma con el 1
# sin salto brusco. Respiran el pecho, los brazos, la cabeza y el pelo.
_idle_hh = [19.3, 19.0, 18.4, 18.1, 18.4, 19.0]
_idle_lean = [7, 7.5, 8.5, 9, 8.5, 7.5]
_idle_arm = [.4, .2, -.2, -.4, -.2, .2]
_idle_head = [-.4, -.2, .2, .4, .2, -.2]
_idle_tw = [1.3, .65, -.65, -1.3, -.65, .65]
anims['idle'] = [dict(hh=_idle_hh[i], lean=_idle_lean[i], f=(7, 0), b=(-8, 0),
                      head=(0, _idle_head[i]), tw=_idle_tw[i],
                      fa=(11, -4 + _idle_arm[i], 1), ba=(6, -1 + _idle_arm[i], 1),
                      fxb=el_ambient(i)) for i in range(6)]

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
    dict(hx=-4, hh=12, lean=24, f=(11, 0), b=(-9, 0), fa=(5, 8, 1), ba=(8, -2, 1), face='s', fxf=EFF(3, 'fh', seed=2)),
    dict(hx=0, hh=15, lean=30, f=(14, 0), b=(-8, 0), fa=(13, 5, 1), ba=(6, -1, 1), face='s',
         fxf=combo(EFF(4.5, 'fh', seed=3), el_ground(3))),
    dict(hx=3, hh=17, lean=32, f=(13, 0), b=(-12, 5), fa=(15.5, 0, 1), ba=(0, -3, 1), face='s',
         fxb=el_trail, fxf=EFF(5, 'fh', seed=4)),
    dict(hx=3, hh=17, lean=32, f=(13, 0), b=(-12, 5), fa=(15.5, 0, 1), ba=(0, -3, 1), face='s',
         fxb=el_trail, fxf=AT(lambda d, x, y: el_burst(d, x - 1, y, 7, 5))),
    dict(hx=2, hh=17, lean=18, f=(10, 0), b=(-8, 0), fa=(11, -1, 1), ba=(6, -1, 1),
         fxf=combo(el_ambient(1, 5, 36, 24, 44, 20), AT(lambda d, x, y: spark(d, x + 3, y, 3)))),
]

def ring(r):
    return lambda d, J: d.ellipse([28 - r, 57 - r // 3, 28 + r, 60 + r // 4], outline=FY)
def glow(r, cy=36):
    return lambda d, J: (dither(d, 28, cy, r, FO), dither(d, 28, cy, r * .6, FY))
def beam(d, J):
    y = J['fh'][1]
    for dy, col in ((-5, FR), (-3, FO), (-1, FY), (0, FW), (1, FY), (3, FO), (5, FR)):
        d.line([(0, y + dy), (J['fh'][0] - 4, y + dy)], fill=col)
anims['super'] = [
    dict(hx=-2, hh=12, lean=20, f=(11, 0), b=(-9, 0), fa=(5, 9, 1), ba=(1, 9, 1), face='s', fxb=el_aura(8, 1)),
    dict(hx=0, hh=19, lean=0, f=(8, 0), b=(-8, 0), fa=(4, 10, 1), ba=(-2, 10, 1), head=(0, -1), face='s',
         fxb=combo(el_glow(14), el_aura(12, 2), el_ring(14))),
    dict(hh=20, lean=-4, f=(8, 0), b=(-8, 0), fa=(6, -14.5, -1), ba=(-3, -14.5, -1), head=(0, -1), face='s',
         fxb=combo(el_glow(22, 32), el_aura(20, 3), el_ring(20)), fxf=el_ambient(3, 6, 8, 40, 50, 36)),
    dict(hx=3, hh=16, lean=30, f=(13, 0), b=(-11, 0), fa=(15.5, -2, 1), ba=(3, 2, 1), face='s',
         fxb=el_beam, fxf=EFF(6, 'fh', seed=5)),
    dict(hx=3, hh=16, lean=30, f=(13, 0), b=(-11, 0), fa=(15.5, -2, 1), ba=(3, 2, 1), face='s',
         fxb=el_beam, fxf=AT(lambda d, x, y: (el_burst(d, x - 2, y, 12, 6), spark(d, x - 2, y, 14)))),
    dict(hx=1, hh=18, lean=10, f=(9, 0), b=(-8, 0), fa=(8, 6, 1), ba=(4, 7, 1),
         fxb=el_aura(6, 4), fxf=el_ambient(4, 6, 12, 36, 48, 30)),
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

def kick_anims():
    """Patada con el pie, como en KOF 2002: guardia, rodilla
    recogida, pierna extendida a la altura de la cadera con el
    pie en punta, y recogida. Depende del cuerpo porque la pierna
    cambia de largo (leg_len 11 slim/base, 12 bulky) y el alcance
    maximo es 2*leg_len: el pie se pone mas alla para que la
    pierna quede recta del todo."""
    ext = 23 if BODY['leg_len'] == 11 else 24
    hh2 = 17 if BODY['leg_len'] == 11 else 18
    return [
        # 0 guardia (como el primer frame del idle)
        dict(anims['idle'][0]),
        # 1 rodilla recogida: pie subido y pegado al cuerpo
        dict(hx=-1, hh=18, lean=-2, f=(3, 12), b=(-9, 0), fa=(8, -2, 1), ba=(5, -1, 1), tw=2),
        # 2 pierna COMPLETAMENTE extendida, pie en punta
        dict(hx=-2, hh=hh2, lean=-14, f=(ext, 13), b=(-10, 0), fa=(0, -8, 1), ba=(6, -8, 1),
             face='s', tw=-4, fxf=kick_fx),
        # 3 recogida de vuelta
        dict(hx=0, hh=18, lean=0, f=(8, 6), b=(-8, 0), fa=(8, -4, 1), ba=(6, -1, 1), tw=0),
    ]

ORDER = ['idle', 'walk', 'light_attack', 'heavy_attack', 'special', 'hit', 'block', 'super', 'ko', 'victory', 'kick']
COUNTS = [6, 6, 4, 4, 5, 2, 2, 6, 3, 3, 4]

# ---------------- PLANTILLA (17 luchadores nuevos) ----------------
BONE = (225, 215, 190)
DARKHORN = (70, 55, 70)

def S(name, body, skin, hair, outfit, pants, boots, glove, eye, fx, feats=None, element='fire'):
    return dict(name=name, body=body, skin=skin, hair=hair, outfit=outfit,
                pants=pants, boots=boots, glove=glove, eye=eye, fx=fx,
                org=fx[1], gold=fx[2], feats=feats or {}, element=element)

SPECS = [
    # Yuna: elfa del bosque (orejas puntiagudas, verde, hojas)
    S('Yuna', 'slim', (236, 190, 150), (74, 160, 74), (46, 130, 70), (40, 70, 45),
      (110, 80, 50), (60, 90, 50), (90, 220, 120),
      ((34, 139, 60), (77, 204, 77), (160, 235, 150), (235, 255, 230)),
      {'hair': 'long', 'ears': 'elf', 'leaves': (90, 200, 90)}, element='nature'),
    # Dante: vampiro (palido, capa oscura, rojo sangre)
    S('Dante', 'base', (232, 214, 200), (20, 18, 26), (40, 30, 60), (30, 26, 36),
      (24, 20, 30), (30, 26, 40), (220, 40, 40),
      ((90, 10, 40), (153, 26, 64), (215, 90, 120), (250, 215, 230)),
      {'hair': 'messy', 'cape': ((28, 20, 40), (160, 30, 40))}, element='dark'),
    # Sombra: demonio sombra (cuernos, morado oscuro)
    S('Sombra', 'base', (140, 110, 180), (50, 30, 80), (70, 40, 110), (45, 30, 70),
      (40, 28, 60), (55, 40, 85), (180, 120, 255),
      ((80, 30, 130), (140, 51, 230), (190, 130, 255), (240, 225, 255)),
      {'hair': 'spiky', 'horns': (DARKHORN, 5)}, element='dark'),
    # Luna: elfa lunar (orejas puntiagudas, plateado/lavanda)
    S('Luna', 'slim', (240, 225, 235), (220, 220, 235), (150, 130, 200), (90, 80, 130),
      (120, 110, 150), (110, 100, 150), (170, 160, 230),
      ((150, 140, 200), (190, 180, 240), (220, 220, 255), (255, 255, 255)),
      {'hair': 'long', 'ears': 'elf'}, element='light'),
    # Brax: minotauro semihumano (cuernos de toro, corpulento, barba)
    S('Brax', 'bulky', (150, 105, 70), (90, 60, 35), (110, 75, 45), (90, 65, 45),
      (70, 50, 35), (95, 65, 40), (255, 172, 20),
      ((110, 75, 40), (179, 140, 89), (225, 185, 120), (250, 240, 205)),
      {'hair': 'bald', 'horns': (BONE, 7), 'beard': True}, element='earth'),
    # Nia: kitsune trueno (orejas de zorro + cola, amarillo electrico)
    S('Nia', 'slim', (240, 190, 140), (240, 190, 60), (230, 170, 40), (120, 90, 40),
      (140, 100, 50), (200, 150, 50), (255, 220, 60),
      ((250, 200, 0), (255, 230, 60), (255, 250, 150), (255, 255, 230)),
      {'hair': 'long', 'ears': 'fox',
       'tail': ((220, 170, 50), (255, 240, 200), 5)}, element='thunder'),
    # Kuro: demonio espada (cuernos, negro/azul oscuro)
    S('Kuro', 'base', (110, 120, 160), (30, 35, 60), (35, 40, 70), (30, 32, 55),
      (25, 28, 45), (45, 50, 75), (120, 180, 255),
      ((25, 25, 80), (51, 51, 153), (110, 130, 240), (215, 225, 255)),
      {'hair': 'spiky', 'horns': (DARKHORN, 5)}, element='dark'),
    # Aria: sirena (aletas, azul/rosa)
    S('Aria', 'slim', (235, 200, 185), (60, 180, 200), (50, 140, 170), (40, 90, 120),
      (60, 110, 130), (70, 130, 150), (80, 200, 220),
      ((20, 90, 180), (51, 153, 255), (130, 200, 255), (230, 245, 255)),
      {'hair': 'long', 'fins': (240, 140, 180)}, element='water'),
    # Volkan: demonio magma (cuernos, grietas de lava, naranja/rojo)
    S('Volkan', 'bulky', (200, 80, 50), (30, 20, 20), (90, 30, 20), (70, 30, 25),
      (60, 35, 25), (80, 40, 30), (255, 140, 30),
      ((200, 40, 10), (255, 90, 20), (255, 170, 40), (255, 230, 150)),
      {'hair': 'spiky', 'horns': ((180, 60, 40), 6), 'cracks': True}, element='fire'),
    # Ivy: semihumana planta (hojas en pelo/hombros, verde)
    S('Ivy', 'slim', (190, 225, 170), (80, 170, 70), (50, 140, 70), (45, 90, 55),
      (90, 70, 45), (60, 110, 60), (120, 220, 120),
      ((30, 130, 50), (102, 230, 102), (170, 245, 150), (235, 255, 230)),
      {'hair': 'long', 'leaves': (60, 180, 80)}, element='nature'),
    # Rex: hombre bestia (orejas animales + cola, pelaje pardo)
    S('Rex', 'bulky', (160, 115, 75), (90, 60, 35), (120, 85, 50), (95, 70, 45),
      (75, 55, 35), (100, 70, 40), (255, 172, 20),
      ((140, 85, 25), (230, 153, 51), (250, 200, 110), (255, 240, 200)),
      {'hair': 'messy', 'ears': 'beast',
       'tail': ((140, 100, 60), (90, 60, 35), 4)}, element='beast'),
    # Saya: kitsune hielo (orejas de zorro + cola, azul hielo)
    S('Saya', 'slim', (238, 228, 235), (210, 225, 245), (90, 160, 220), (70, 110, 160),
      (90, 120, 150), (100, 140, 180), (120, 220, 255),
      ((60, 150, 210), (128, 230, 255), (190, 240, 255), (255, 255, 255)),
      {'hair': 'long', 'ears': 'fox',
       'tail': ((220, 230, 245), (255, 255, 255), 5)}, element='ice'),
    # Orion: celestial (dorado, halo)
    S('Orion', 'base', (245, 215, 170), (240, 200, 90), (240, 225, 180), (200, 175, 120),
      (170, 140, 90), (220, 190, 120), (255, 200, 60),
      ((200, 160, 20), (240, 200, 60), (255, 230, 130), (255, 250, 220)),
      {'hair': 'messy', 'halo': True}, element='light'),
    # Vera: golem de acero (gris, formas angulares, placas)
    S('Vera', 'bulky', (150, 155, 165), (120, 125, 135), (120, 130, 150), (100, 105, 120),
      (90, 95, 110), (140, 150, 170), (120, 220, 255),
      ((110, 120, 145), (179, 191, 217), (215, 225, 240), (245, 248, 255)),
      {'hair': 'bald', 'plates': (170, 180, 200)}, element='earth'),
    # Ash: demonio ceniza (cuernitos, gris ceniza)
    S('Ash', 'base', (170, 160, 155), (120, 115, 110), (110, 105, 105), (90, 85, 85),
      (80, 75, 75), (100, 95, 95), (255, 140, 60),
      ((100, 95, 95), (150, 140, 140), (200, 190, 190), (240, 235, 235)),
      {'hair': 'spiky', 'horns': ((150, 145, 140), 3)}, element='ash'),
    # Ember: diablilla de fuego (cuernitos + cola con punta, naranja)
    S('Ember', 'slim', (240, 180, 130), (230, 90, 40), (220, 90, 30), (140, 60, 35),
      (120, 55, 30), (200, 80, 40), (255, 150, 40),
      ((200, 60, 10), (255, 140, 38), (255, 195, 90), (255, 242, 200)),
      {'hair': 'spiky', 'horns': ((200, 60, 30), 3),
       'tail': ((220, 90, 30), (255, 60, 30), 3, 'spade')}, element='fire'),
    # Titan: golem de roca (pardo piedra, muy corpulento, placas)
    S('Titan', 'bulky', (140, 125, 105), (110, 95, 80), (120, 100, 80), (100, 85, 65),
      (85, 70, 55), (115, 95, 75), (255, 172, 20),
      ((90, 80, 65), (140, 128, 115), (195, 180, 155), (240, 230, 210)),
      {'hair': 'bald', 'plates': (150, 130, 105), 'cracks': True}, element='earth'),
]

# ---------------- MAIN ----------------
def build_character(sp, verify=True):
    apply_spec(sp)
    anims['kick'] = kick_anims()  # depende del cuerpo (BODY) del personaje
    name = sp['name'].lower()
    outdir = os.path.join(ROOT, sp['name'])
    os.makedirs(outdir, exist_ok=True)
    made = []
    for sheet_name, cnt in zip(ORDER, COUNTS):
        assert len(anims[sheet_name]) == cnt, sheet_name
        sheet = Image.new('RGBA', (W * cnt, W), (0, 0, 0, 0))
        for i, P in enumerate(anims[sheet_name]):
            sheet.paste(render(P), (i * W, 0))
        fn = f'{name}_{sheet_name}_sheet.png'
        path = os.path.join(outdir, fn)
        sheet.save(path)
        made.append(fn)
        if verify:
            im = Image.open(path)
            assert im.size == (W * cnt, W) and im.mode == 'RGBA', (fn, im.size, im.mode)
            for f in range(cnt):
                frame = im.crop((f * W, 0, (f + 1) * W, W))
                assert frame.getbbox() is not None, f'{fn} frame {f} en blanco'
    return made

def contact_sheet(sp, scale=3):
    """Montaje de todas las hojas del personaje para revision visual."""
    name = sp['name'].lower()
    outdir = os.path.join(ROOT, sp['name'])
    rows = []
    for sheet_name in ORDER:
        im = Image.open(os.path.join(outdir, f'{name}_{sheet_name}_sheet.png'))
        rows.append(im)
    width = max(im.width for im in rows) * scale
    height = sum(im.height for im in rows) * scale
    pv = Image.new('RGBA', (width, height), (44, 40, 52, 255))
    y = 0
    for im in rows:
        im2 = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        pv.alpha_composite(im2, (0, y))
        y += im.height * scale
    pvdir = os.path.join(ROOT, '_preview')
    os.makedirs(pvdir, exist_ok=True)
    pv.save(os.path.join(pvdir, f"{sp['name']}_preview.png"))
    return pv

def idle_contact(scale=4):
    """Un solo montaje con el idle de los 17 para comparar de un vistazo."""
    rows = []
    for sp in SPECS:
        name = sp['name'].lower()
        im = Image.open(os.path.join(ROOT, sp['name'], f'{name}_idle_sheet.png'))
        rows.append(im)
    width = max(im.width for im in rows) * scale
    height = sum(im.height for im in rows) * scale
    pv = Image.new('RGBA', (width, height), (44, 40, 52, 255))
    y = 0
    for im in rows:
        im2 = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        pv.alpha_composite(im2, (0, y))
        y += im.height * scale
    pvdir = os.path.join(ROOT, '_preview')
    os.makedirs(pvdir, exist_ok=True)
    pv.save(os.path.join(pvdir, 'ALL_idle_contact.png'))
    return pv

if __name__ == '__main__':
    total = 0
    for sp in SPECS:
        made = build_character(sp)
        contact_sheet(sp)
        total += len(made)
        print(f"{sp['name']}: {len(made)} hojas -> {made}")
    idle_contact()
    print(f'TOTAL: {total} hojas en {len(SPECS)} personajes')
