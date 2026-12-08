# Plantilla — Liga de las Cenizas (20 luchadores)

Kael, Mira y Ren tienen hojas de sprites propias. Los 17 nuevos usan la
hoja de un luchador base con su propio tinte, hasta que tengan hojas
propias. Todos se crean con **Liga de las Cenizas > Setup Completo**
(FighterData en `Assets/Resources/Fighters`, prefabs en
`Assets/_Project/Prefabs/Fighters`).

| # | Luchador | Vida | Fuerza | Técnica | Aguante | Base | Tinte |
|---|----------|------|--------|---------|---------|------|-------|
| 1 | Kael | 1000 | 12 | 8 | 10 | — | — |
| 2 | Mira | 900 | 8 | 12 | 8 | — | — |
| 3 | Ren | 1200 | 10 | 8 | 14 | — | — |
| 4 | Yuna | 950 | 9 | 13 | 8 | Mira | celeste |
| 5 | Dante | 1050 | 13 | 9 | 9 | Kael | rojo anaranjado |
| 6 | Sombra | 900 | 11 | 12 | 7 | Kael | gris morado |
| 7 | Luna | 880 | 8 | 13 | 8 | Mira | lavanda |
| 8 | Brax | 1300 | 13 | 6 | 16 | Ren | verde oscuro |
| 9 | Nia | 920 | 10 | 12 | 8 | Mira | amarillo |
| 10 | Kuro | 1000 | 12 | 11 | 9 | Kael | azul negro |
| 11 | Aria | 900 | 8 | 14 | 7 | Mira | rosa |
| 12 | Volkan | 1250 | 14 | 7 | 13 | Ren | magma |
| 13 | Ivy | 940 | 9 | 12 | 9 | Mira | verde |
| 14 | Rex | 1150 | 13 | 8 | 12 | Ren | rojo pardo |
| 15 | Saya | 890 | 9 | 13 | 8 | Mira | azul hielo |
| 16 | Orion | 1020 | 11 | 11 | 10 | Kael | dorado |
| 17 | Vera | 1100 | 12 | 9 | 13 | Ren | gris acero |
| 18 | Ash | 980 | 11 | 10 | 9 | Kael | gris ceniza |
| 19 | Ember | 930 | 10 | 12 | 8 | Mira | brasa |
| 20 | Titan | 1350 | 14 | 6 | 15 | Ren | pardo piedra |

El equipo inicial sigue siendo Kael / Mira / Ren, y el enemigo
Ren / Mira / Kael. Los demás se cargan con
`Resources.Load<FighterData>("Fighters/<Nombre>")` y se usarán en la
selección de personajes.
