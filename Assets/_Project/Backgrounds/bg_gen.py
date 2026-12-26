#!/usr/bin/env python3
"""Fondos con acabado pintado para Liga de las Cenizas.

Toma los fondos pixel-art originales de originales_pixel/ y les da
un acabado mas realista/pintado: funde el pixel duro con suavizado,
sube contraste y color, agrega grano fino, vineta cinematografica y
brasas flotantes. La composicion no cambia, asi el suelo de la arena
sigue donde apoyan los pies de los luchadores.
Uso: python3 bg_gen.py
"""
import os
import random

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'originales_pixel')
NAMES = ['bg_arena_dia.png', 'bg_arena_noche.png', 'bg_mainmenu.png',
         'bg_teamselect.png', 'bg_results.png']


def enhance(path, seed=7):
    img = Image.open(path).convert('RGB')
    # Fundir el pixel: mezcla de la imagen con versiones suavizadas
    soft = img.filter(ImageFilter.GaussianBlur(2.2))
    softer = img.filter(ImageFilter.GaussianBlur(5))
    img = Image.blend(img, soft, 0.55)
    img = Image.blend(img, softer, 0.18)
    img = ImageEnhance.Color(img).enhance(1.22)
    img = ImageEnhance.Contrast(img).enhance(1.14)
    img = ImageEnhance.Brightness(img).enhance(1.03)
    img = img.filter(ImageFilter.UnsharpMask(radius=3, percent=85, threshold=2))
    w, h = img.size
    # Grano fino de pelicula
    rng = random.Random(seed)
    grain = Image.effect_noise((w, h), 14).convert('L')
    img = Image.blend(img, Image.merge('RGB', (grain, grain, grain)), 0.05)
    # Vineta
    vig = Image.new('L', (w, h), 0)
    vd = ImageDraw.Draw(vig)
    vd.ellipse([-w * 0.25, -h * 0.35, w * 1.25, h * 1.35], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(180))
    dark = ImageEnhance.Brightness(img).enhance(0.62)
    img = Image.composite(img, dark, vig)
    # Brasas flotantes
    layer = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for _ in range(150):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        r = rng.uniform(1, 3.2)
        d.ellipse([x - r, y - r, x + r, y + r],
                  fill=(255, rng.randint(120, 195), 60, rng.randint(50, 150)))
    img = Image.alpha_composite(img.convert('RGBA'),
                                layer.filter(ImageFilter.GaussianBlur(0.7))).convert('RGB')
    return img


def main():
    for i, name in enumerate(NAMES):
        src = os.path.join(SRC, name)
        if not os.path.exists(src):
            print('falta', src)
            continue
        out = enhance(src, seed=7 + i)
        out.save(os.path.join(HERE, name))
        print(name, out.size)


if __name__ == '__main__':
    main()
