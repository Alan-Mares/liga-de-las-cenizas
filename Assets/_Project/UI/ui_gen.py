#!/usr/bin/env python3
"""Set de interfaz limpio para Liga de las Cenizas, generado por código.

Estilo: carbón oscuro, brasas naranjas/rojas y filo dorado, formas
angulares. Sin marca de agua y sin texto (las letras las pone Unity
con TextMeshPro). Reemplaza los PNG ui_*.png con los mismos nombres
y proporciones, así las escenas ya creadas los usan sin correr Setup.

Uso: python3 ui_gen.py   (escribe los PNG junto a este script)
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SS = 4  # supersampling para bordes suaves

CHARCOAL = (26, 18, 20, 255)
CHARCOAL_2 = (44, 28, 30, 255)
EMBER = (255, 110, 20, 255)
EMBER_HI = (255, 170, 60, 255)
RED = (190, 30, 25, 255)
RED_DARK = (120, 18, 20, 255)
GOLD = (232, 170, 70, 255)
GOLD_HI = (255, 214, 130, 255)
BLUE = (40, 140, 255, 255)
BLUE_HI = (120, 205, 255, 255)
DARK_LINE = (10, 7, 8, 255)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def save(img, name):
    out = img.resize((img.width // SS, img.height // SS), Image.LANCZOS)
    out.save(os.path.join(HERE, name))
    print(name, out.size)


def poly(points):
    return [(x * SS, y * SS) for x, y in points]


def gradient(w, h, left, right, vertical=False):
    """Degradado lineal como imagen RGBA del tamaño dado (con SS)."""
    small = Image.new("RGBA", (256, 1))
    for i in range(256):
        t = i / 255
        small.putpixel((i, 0), tuple(
            int(left[c] + (right[c] - left[c]) * t) for c in range(4)))
    if vertical:
        small = small.rotate(90, expand=True)
    return small.resize((w * SS, h * SS), Image.BILINEAR)


def fill_poly(img, points, fill_img):
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(poly(points), fill=255)
    img.paste(fill_img, (0, 0), mask)


def outline(draw, points, color, width):
    draw.line(poly(points + [points[0]]), fill=color, width=width * SS,
              joint="curve")


def angular_bar(w, h, cut=None):
    """Rectángulo con esquinas cortadas en diagonal, estilo pelea."""
    c = cut if cut is not None else h * 0.42
    return [(c, 2), (w - c, 2), (w - 2, h / 2), (w - c, h - 2),
            (c, h - 2), (2, h / 2)]


def inset(points, cx, cy, dx, dy):
    return [(cx + (x - cx) * dx, cy + (y - cy) * dy) for x, y in points]


def speckles(img, points, count, seed=7):
    """Brasas tenues dentro de la forma."""
    rng = random.Random(seed)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(poly(points), fill=255)
    dots = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(dots)
    xs = [p[0] for p in points]
    ys = [p[1] for p in points]
    for _ in range(count):
        x = rng.uniform(min(xs), max(xs)) * SS
        y = rng.uniform(min(ys), max(ys)) * SS
        r = rng.uniform(0.8, 2.2) * SS
        d.ellipse([x - r, y - r, x + r, y + r],
                  fill=(255, rng.randint(90, 160), 40, rng.randint(40, 110)))
    dots.putalpha(Image.composite(dots.getchannel("A"),
                                  Image.new("L", img.size, 0), mask))
    img.alpha_composite(dots)


def framed_bar(w, h, fill_left, fill_right, name, glow=False):
    img = canvas(w, h)
    outer = angular_bar(w, h)
    fill_poly(img, outer, gradient(w, h, CHARCOAL_2, CHARCOAL))
    d = ImageDraw.Draw(img)
    outline(d, outer, DARK_LINE, 3)
    outline(d, inset(outer, w / 2, h / 2, 0.995, 0.94), GOLD, 2)
    inner = inset(outer, w / 2, h / 2, 0.965, 0.72)
    fill_poly(img, inner, gradient(w, h, fill_left, fill_right))
    outline(d, inner, (255, 220, 160, 160), 1)
    # Brillo superior
    shine = [(x, y) for x, y in inner]
    shine[3] = (shine[3][0], h * 0.42)
    shine[4] = (shine[4][0], h * 0.42)
    shine[5] = (shine[5][0], h * 0.30)
    fill_poly(img, shine, gradient(w, h, (255, 255, 255, 70),
                                   (255, 255, 255, 0), vertical=True))
    if glow:
        glow_img = img.filter(ImageFilter.GaussianBlur(6 * SS))
        base = canvas(w, h)
        base.alpha_composite(glow_img)
        base.alpha_composite(img)
        img = base
    save(img, name)


def button(state, name):
    w, h = 800, 240
    if state == "normal":
        left, right = CHARCOAL_2, CHARCOAL
    elif state == "hover":
        left, right = EMBER_HI, EMBER
    else:
        left, right = RED, RED_DARK
    img = canvas(w, h)
    outer = angular_bar(w, h, cut=70)
    fill_poly(img, outer, gradient(w, h, left, right))
    d = ImageDraw.Draw(img)
    outline(d, outer, DARK_LINE, 4)
    outline(d, inset(outer, w / 2, h / 2, 0.99, 0.93),
            GOLD_HI if state == "hover" else GOLD, 3)
    inner = inset(outer, w / 2, h / 2, 0.955, 0.74)
    outline(d, inner, (255, 200, 130, 120), 2)
    if state == "normal":
        speckles(img, inner, 60, seed=11)
    # Rombo decorativo a cada lado
    for cx in (52, w - 52):
        cy = h / 2
        r = 20
        diamond = [(cx, cy - r), (cx + r * 0.62, cy), (cx, cy + r),
                   (cx - r * 0.62, cy)]
        fill_poly(img, diamond, gradient(w, h, GOLD_HI, EMBER))
        outline(d, diamond, DARK_LINE, 2)
    if state == "hover":
        glow_img = img.filter(ImageFilter.GaussianBlur(7 * SS))
        base = canvas(w, h)
        base.alpha_composite(glow_img)
        base.alpha_composite(img)
        img = base
    save(img, name)


def bar_bg(w, h, name, segments=1):
    img = canvas(w, h)
    outer = angular_bar(w, h)
    fill_poly(img, outer, gradient(w, h, (38, 26, 28, 255), (16, 12, 14, 255)))
    d = ImageDraw.Draw(img)
    outline(d, outer, DARK_LINE, 3)
    outline(d, inset(outer, w / 2, h / 2, 0.995, 0.90), GOLD, 2)
    inner = inset(outer, w / 2, h / 2, 0.975, 0.66)
    fill_poly(img, inner, gradient(w, h, (24, 16, 18, 255), (12, 9, 11, 255)))
    if segments > 1:
        for i in range(1, segments):
            x = w * i / segments
            d.line(poly([(x, h * 0.16), (x, h * 0.84)]),
                   fill=GOLD, width=3 * SS)
    save(img, name)


def bar_fill(w, h, left, right, name, segments=1):
    img = canvas(w, h)
    # El relleno va insetado para quedar dentro del marco del fondo;
    # el Slider de Unity lo estira según el valor.
    inner = inset(angular_bar(w, h), w / 2, h / 2, 0.975, 0.66)
    fill_poly(img, inner, gradient(w, h, left, right))
    d = ImageDraw.Draw(img)
    shine = [(x, min(y, h * 0.40)) for x, y in inner]
    fill_poly(img, shine, gradient(w, h, (255, 255, 255, 80),
                                   (255, 255, 255, 0), vertical=True))
    if segments > 1:
        for i in range(1, segments):
            x = w * i / segments
            d.line(poly([(x, h * 0.16), (x, h * 0.84)]),
                   fill=(20, 12, 12, 255), width=4 * SS)
            d.line(poly([(x - 3, h * 0.16), (x - 3, h * 0.84)]),
                   fill=GOLD, width=1 * SS)
    save(img, name)


def panel(w, h, name, cut=46):
    img = canvas(w, h)
    outer = [(cut, 3), (w - cut, 3), (w - 3, cut), (w - 3, h - cut),
             (w - cut, h - 3), (cut, h - 3), (3, h - cut), (3, cut)]
    fill_poly(img, outer, gradient(w, h, (34, 22, 24, 245),
                                   (18, 13, 15, 245), vertical=True))
    d = ImageDraw.Draw(img)
    outline(d, outer, DARK_LINE, 4)
    outline(d, inset(outer, w / 2, h / 2, 0.99, 0.985), GOLD, 3)
    outline(d, inset(outer, w / 2, h / 2, 0.965, 0.955),
            (200, 90, 40, 160), 2)
    speckles(img, outer, int(w * h / 9000), seed=23)
    # Punta de ceniza arriba y abajo al centro
    for cy, flip in ((26, 1), (h - 26, -1)):
        cx = w / 2
        spike = [(cx - 46, cy), (cx, cy + 40 * flip), (cx + 46, cy),
                 (cx, cy - 14 * flip)]
        fill_poly(img, spike, gradient(w, h, GOLD_HI, RED))
        outline(d, spike, DARK_LINE, 2)
    save(img, name)


def portrait_frame(name):
    w = h = 480
    img = canvas(w, h)
    cut = 52
    outer = [(cut, 4), (w - cut, 4), (w - 4, cut), (w - 4, h - cut),
             (w - cut, h - 4), (cut, h - 4), (4, h - cut), (4, cut)]
    fill_poly(img, outer, gradient(w, h, CHARCOAL_2, CHARCOAL,
                                   vertical=True))
    # Centro transparente para que se vea el retrato
    inner_cut = 40
    m = 44
    inner = [(m + inner_cut, m), (w - m - inner_cut, m), (w - m, m + inner_cut),
             (w - m, h - m - inner_cut), (w - m - inner_cut, h - m),
             (m + inner_cut, h - m), (m, h - m - inner_cut),
             (m, m + inner_cut)]
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(poly(inner), fill=255)
    alpha = img.getchannel("A")
    alpha.paste(0, (0, 0), mask)
    img.putalpha(alpha)
    d = ImageDraw.Draw(img)
    outline(d, outer, DARK_LINE, 4)
    outline(d, inset(outer, w / 2, h / 2, 0.985, 0.985), GOLD, 3)
    outline(d, inner, GOLD, 3)
    # Rombo arriba al centro
    cx, cy, r = w / 2, 30, 30
    diamond = [(cx, cy - r), (cx + r * 0.62, cy), (cx, cy + r),
               (cx - r * 0.62, cy)]
    fill_poly(img, diamond, gradient(w, h, GOLD_HI, EMBER))
    outline(d, diamond, DARK_LINE, 2)
    save(img, name)


def icon(name, pressed=False):
    w = h = 320
    img = canvas(w, h)
    cx = cy = w / 2
    # Llama de ceniza: gota angular
    pts = []
    for i in range(40):
        t = i / 40 * math.tau
        r = 105 * (1 + 0.28 * math.sin(t - math.pi / 2))
        x = cx + r * math.cos(t) * 0.78
        y = cy + r * math.sin(t) * 1.02 - 18 * max(0, -math.sin(t))
        pts.append((x, y))
    left, right = (BLUE_HI, BLUE) if not pressed else (BLUE, (20, 80, 200, 255))
    fill_poly(img, pts, gradient(w, h, left, right, vertical=True))
    d = ImageDraw.Draw(img)
    outline(d, pts, DARK_LINE, 4)
    outline(d, inset(pts, cx, cy, 0.88, 0.88), (220, 245, 255, 170), 2)
    # Núcleo
    core = [(cx, cy - 58), (cx + 34, cy + 22), (cx, cy + 62),
            (cx - 34, cy + 22)]
    fill_poly(img, core, gradient(w, h, (255, 255, 255, 235),
                                  (170, 225, 255, 235), vertical=True))
    save(img, name)


def perk_super(name):
    w = h = 256
    img = canvas(w, h)
    cx = cy = w / 2
    star = []
    for i in range(16):
        t = i / 16 * math.tau - math.pi / 2
        r = 112 if i % 2 == 0 else 52
        star.append((cx + r * math.cos(t), cy + r * math.sin(t)))
    fill_poly(img, star, gradient(w, h, EMBER_HI, RED, vertical=True))
    d = ImageDraw.Draw(img)
    outline(d, star, DARK_LINE, 4)
    outline(d, inset(star, cx, cy, 0.86, 0.86), GOLD_HI, 2)
    core = [(cx, cy - 40), (cx + 24, cy), (cx, cy + 40), (cx - 24, cy)]
    fill_poly(img, core, gradient(w, h, (255, 240, 200, 255),
                                  GOLD, vertical=True))
    save(img, name)


def versus_banner(name):
    w, h = 1400, 420
    img = canvas(w, h)
    left = [(30, 30), (w * 0.56, 30), (w * 0.46, h / 2), (w * 0.56, h - 30),
            (30, h - 30), (70, h / 2)]
    right = [(w - x, y) for x, y in reversed(left)]
    fill_poly(img, left, gradient(w, h, (52, 30, 30, 255), (24, 16, 18, 255)))
    fill_poly(img, right, gradient(w, h, (24, 16, 18, 255), (52, 30, 30, 255)))
    d = ImageDraw.Draw(img)
    for pts in (left, right):
        outline(d, pts, DARK_LINE, 4)
        outline(d, inset(pts, w / 2, h / 2, 0.99, 0.94), GOLD, 3)
        speckles(img, pts, 90, seed=31)
    # X de brasas al centro
    for sign in (1, -1):
        x1, y1 = w / 2 - 90, h / 2 - 120 * sign
        x2, y2 = w / 2 + 90, h / 2 + 120 * sign
        d.line(poly([(x1, y1), (x2, y2)]), fill=RED, width=34 * SS)
        d.line(poly([(x1, y1), (x2, y2)]), fill=EMBER, width=18 * SS)
        d.line(poly([(x1, y1), (x2, y2)]), fill=GOLD_HI, width=5 * SS)
    save(img, name)


def main():
    button("normal", "ui_button_normal.png")
    button("hover", "ui_button_hover.png")
    button("pressed", "ui_button_pressed.png")
    bar_bg(1200, 120, "ui_healthbar_bg.png")
    bar_fill(1200, 120, EMBER_HI, RED, "ui_healthbar_fill.png")
    bar_bg(900, 90, "ui_ashbar_bg.png")
    bar_fill(900, 90, BLUE_HI, BLUE, "ui_ashbar_fill.png")
    bar_bg(900, 135, "ui_powerbar_bg.png", segments=3)
    bar_fill(900, 135, EMBER_HI, EMBER, "ui_powerbar_fill.png", segments=3)
    panel(1600, 400, "ui_dialogue_panel.png")
    portrait_frame("ui_portrait_frame.png")
    icon("ui_assist_normal.png")
    icon("ui_assist_pressed.png", pressed=True)
    perk_super("ui_perk_super.png")
    panel(900, 1100, "ui_menu_panel.png")
    versus_banner("ui_versus_banner.png")


if __name__ == "__main__":
    main()
