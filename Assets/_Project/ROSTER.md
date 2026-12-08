# Plantilla — Liga de las Cenizas (20 luchadores)

Kael, Mira y Ren tienen hojas de sprites propias. Los 17 nuevos tienen
arte propio en el mismo estilo pixel-art, generado con
`Assets/_Project/Sprites/gen_roster.py` (mismo rig de Kael): semihumanos,
demonios, elfas, kitsunes, gólems y celestiales. Todos se crean con
**Liga de las Cenizas > Setup Completo** (FighterData en
`Assets/Resources/Fighters`, prefabs en `Assets/_Project/Prefabs/Fighters`).

Cada luchador tiene su propio elemento: su súper (P) y su poder de
asistencia (L) se ven con el color y la forma de su elemento.

| # | Luchador | Arquetipo | Elemento | Vida | Fuerza | Técnica | Aguante |
|---|----------|-----------|----------|------|--------|---------|---------|
| 1 | Kael | humano | Fuego | 1000 | 12 | 8 | 10 |
| 2 | Mira | humana | Luz | 900 | 8 | 12 | 8 |
| 3 | Ren | humano | Tierra | 1200 | 10 | 8 | 14 |
| 4 | Yuna | elfa del bosque | Naturaleza | 950 | 9 | 13 | 8 |
| 5 | Dante | vampiro | Oscuridad | 1050 | 13 | 9 | 9 |
| 6 | Sombra | demonio sombra | Oscuridad | 900 | 11 | 12 | 7 |
| 7 | Luna | elfa lunar | Luna | 880 | 8 | 13 | 8 |
| 8 | Brax | minotauro | Tierra | 1300 | 13 | 6 | 16 |
| 9 | Nia | kitsune trueno | Trueno | 920 | 10 | 12 | 8 |
| 10 | Kuro | demonio espada | Oscuridad | 1000 | 12 | 11 | 9 |
| 11 | Aria | sirena | Agua | 900 | 8 | 14 | 7 |
| 12 | Volkan | demonio magma | Magma | 1250 | 14 | 7 | 13 |
| 13 | Ivy | semihumana planta | Planta | 940 | 9 | 12 | 9 |
| 14 | Rex | hombre bestia | Bestia | 1150 | 13 | 8 | 12 |
| 15 | Saya | kitsune hielo | Hielo | 890 | 9 | 13 | 8 |
| 16 | Orion | celestial | Luz | 1020 | 11 | 11 | 10 |
| 17 | Vera | gólem de acero | Acero | 1100 | 12 | 9 | 13 |
| 18 | Ash | demonio ceniza | Ceniza | 980 | 11 | 10 | 9 |
| 19 | Ember | diablilla de fuego | Fuego | 930 | 10 | 12 | 8 |
| 20 | Titan | gólem de roca | Roca | 1350 | 14 | 6 | 15 |

El selector de personajes (escena CharacterSelect, estilo KOF) muestra
los 20: eliges 3 en orden para tu equipo y el bot recibe 3 al azar de
los que no elegiste. Al tocar un luchador se ve su elemento y sus stats.
