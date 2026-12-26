#!/usr/bin/env python3
"""Hojas de agachado real para los 20 luchadores.

Antes agacharse solo aplastaba la imagen (scaleY 0.65). Estas hojas
dibujan la pose de verdad con el mismo rig de gen_roster.py:
rodillas dobladas, cadera baja, torso inclinado y guardia baja.
Genera por luchador:
  <nombre>_crouch_sheet.png        4 frames, respiracion agachado
  <nombre>_crouch_attack_sheet.png 4 frames, puno bajo
  <nombre>_crouch_kick_sheet.png   4 frames, barrida con la pierna
Uso: python3 crouch_gen.py
"""
import os

from PIL import Image

import gen_roster as G

ROOT = os.path.dirname(os.path.abspath(__file__))

# Kael, Mira y Ren no estan en SPECS (tienen generador propio);
# su especificacion equivalente para el rig parametrizado.
BASE = [
    G.S('Kael', 'base', (236, 178, 130), (30, 24, 34), (214, 46, 38),
        (58, 50, 68), (72, 60, 52), (34, 30, 40), (255, 172, 20),
        ((214, 46, 38), (255, 124, 30), (255, 205, 80), (255, 245, 205)),
        {'hair': 'messy'}, element='fire'),
    G.S('Mira', 'slim', (242, 196, 160), (190, 44, 40), (112, 64, 170),
        (70, 48, 110), (60, 44, 70), (90, 60, 130), (70, 220, 130),
        ((150, 110, 230), (255, 220, 120), (255, 245, 200), (255, 255, 255)),
        {'hair': 'long'}, element='light'),
    G.S('Ren', 'bulky', (222, 166, 124), (52, 40, 34), (120, 82, 52),
        (74, 62, 52), (66, 52, 42), (110, 112, 120), (200, 150, 90),
        ((120, 82, 52), (180, 130, 80), (230, 190, 130), (250, 235, 210)),
        {'hair': 'bald', 'beard': True}, element='earth'),
]


def crouch_poses():
    # Cadera baja (hh ~12 frente a 19 de pie), pies separados,
    # torso inclinado al frente y guardia baja. Respira en 4 frames.
    hh = [12.2, 11.8, 11.5, 11.8]
    lean = [15, 16, 17, 16]
    arm = [0.3, 0.0, -0.3, 0.0]
    return [dict(hx=1, hh=hh[i], lean=lean[i], f=(11, 0), b=(-12, 0),
                 fa=(11, 3 + arm[i], 1), ba=(6, 5 + arm[i], 1),
                 head=(0, arm[i] * 0.5)) for i in range(4)]


def crouch_attack_poses():
    return [
        dict(hx=0, hh=12, lean=12, f=(11, 0), b=(-12, 0),
             fa=(6, 4, 1), ba=(6, 5, 1)),
        dict(hx=2, hh=11.5, lean=18, f=(12, 0), b=(-12, 0),
             fa=(11, 4, 1), ba=(5, 5, 1)),
        # Puno bajo extendido a la altura de la rodilla del rival
        dict(hx=4, hh=11, lean=24, f=(13, 0), b=(-12, 0),
             fa=(16.5, 5, 1), ba=(4, 6, 1), face='s'),
        dict(hx=2, hh=11.8, lean=16, f=(11, 0), b=(-12, 0),
             fa=(11, 3, 1), ba=(6, 5, 1)),
    ]


def crouch_kick_poses():
    return [
        dict(hx=0, hh=12, lean=14, f=(11, 0), b=(-12, 0),
             fa=(11, 3, 1), ba=(6, 5, 1)),
        # Recoge la pierna delantera antes de barrer
        dict(hx=-1, hh=11, lean=8, f=(4, 4), b=(-11, 0),
             fa=(9, 2, 1), ba=(5, 5, 1)),
        # Barrida: pierna extendida pegada al suelo, cuerpo bajo
        dict(hx=-2, hh=10, lean=-4, f=(25, 1), b=(-10, 0),
             fa=(2, 0, 1), ba=(8, 4, 1), face='s'),
        dict(hx=0, hh=11.5, lean=10, f=(10, 2), b=(-12, 0),
             fa=(10, 3, 1), ba=(6, 5, 1)),
    ]


def build(sp):
    G.apply_spec(sp)
    name = sp['name'].lower()
    outdir = os.path.join(ROOT, sp['name'])
    os.makedirs(outdir, exist_ok=True)
    made = []
    for sheet_name, poses in (('crouch', crouch_poses()),
                              ('crouch_attack', crouch_attack_poses()),
                              ('crouch_kick', crouch_kick_poses())):
        sheet = Image.new('RGBA', (G.W * len(poses), G.W), (0, 0, 0, 0))
        for i, pose in enumerate(poses):
            sheet.paste(G.render(pose), (i * G.W, 0))
        fn = f'{name}_{sheet_name}_sheet.png'
        sheet.save(os.path.join(outdir, fn))
        for i in range(len(poses)):
            frame = sheet.crop((i * G.W, 0, (i + 1) * G.W, G.W))
            assert frame.getbbox() is not None, f'{fn} frame {i} en blanco'
        made.append(fn)
    return made


def main():
    total = 0
    for sp in BASE + G.SPECS:
        made = build(sp)
        total += len(made)
        print(f"{sp['name']}: {made}")
    print(f'TOTAL: {total} hojas de agachado')


if __name__ == '__main__':
    main()
