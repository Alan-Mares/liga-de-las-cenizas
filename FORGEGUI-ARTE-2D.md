# ForgeGUI — arte 2D para Liga de las Cenizas

Decisión del usuario (2026-12-25): arte 2D, retratos e interfaz, en vez de modelos 3D.
El juego es 2D con sprite sheets; el arte nuevo entra a Unity como PNG sin cambiar el gameplay.

## Reglas antes de generar

- No crear cuenta ni pagar plan sin que el usuario lo diga.
- Si hay créditos gratis, apagar antes "Publish free generations" en My Account:
  lo generado con créditos gratis puede ir al catálogo público de ForgeGUI.
- Una generación de prueba primero; revisar calidad y costo antes de seguir.
- Pedir elementos sin texto: las letras las pone Unity con TextMeshPro
  (Jugar, Salir, nombres), así no salen palabras mal escritas en la imagen.
- Fondo transparente y elementos separados, para recortar y usar cada pieza.

## Prueba 1: set de interfaz

Referencia de estilo: `Assets/_Project/Portraits/kael_neutral.png`

Prompt:

> Complete 2D fighting game UI set, original dark ash-fantasy style, charcoal
> black panels, ember orange and deep red accents, thin gold trim, sharp
> angular shapes. Include: main menu panel, two health bars (left and right
> mirrored), a 3-segment super meter, a blue assist meter, rectangular menu
> buttons in normal/hover/pressed states, a character portrait frame, and a
> versus screen banner. Clean game UI, consistent style across every element,
> transparent background, individual elements separated, no text, no letters,
> no watermark, no characters.

Plataforma si la pide: Unity. Exportar PNG o ZIP.

## Después, si la prueba sale bien

1. Retratos de los 20 luchadores, mismo estilo, busto mirando a cámara,
   fondo transparente, sin texto. Uno por generación o en lámina para recortar,
   según costo en créditos. Roster y elementos en `Assets/_Project/ROSTER.md`.
2. Fondo de menú principal y pantalla de selección, ceniza y brasas, sin texto.
3. Iconos de elemento (fuego, agua, luz, oscuridad, trueno, hielo, tierra,
   roca, acero, naturaleza, planta, bestia, ceniza, magma, luna).

## Integración en Unity

- PNG nuevos en `Assets/_Project/UI/` y `Assets/_Project/Portraits/`.
- No pisar los PNG actuales hasta ver que los nuevos se ven mejor en el juego.
- Los PNG no se pueden subir por el conector de GitHub: van en zip para que
  el usuario los extraiga en su clon y los suba con Git local, como antes.

## Resultado prueba 1 (2026-12-25)

- Cuenta ForgeGUI gratuita creada con Google (usuario BlueFox1709), plan Free,
  sin tarjeta. Publicación automática de generaciones: APAGADA y verificada.
- Créditos: 10,000 -> 7,751. La generación costó 2,249 créditos
  (no mostró el costo antes). Quedan unas 3 generaciones similares este mes;
  recarga el 25 de enero.
- Archivo: `Assets/_Project/UI/forgegui_ui_set_prueba.png`, 1536x1024 RGBA,
  fondo transparente real (46% píxeles transparentes, verificado).
- Contiene panel de menú con 5 botones, 2 barras de vida espejadas, medidor
  súper de 3 segmentos, barra azul de asistencia, 3 botones por estado,
  marco de retrato y banner versus. Sin texto.
- Problemas: trae marca de agua "Made with..." abajo a la derecha en el plan
  gratis (quitarla es de planes pagados) y el botón hover tiene un leve
  contorno verdoso. No integrar tal cual sin decidir qué hacer con la marca.

## Decisión final (2026-12-25): set limpio por código

El usuario dijo "haz lo que sea mejor". Lo mejor fue recrear el set por
código (`Assets/_Project/UI/ui_gen.py`, PIL) en el mismo estilo carbón /
brasa / dorado, sin marca de agua y sin gastar más créditos de ForgeGUI:
botones normal/hover/pressed, barras de vida, súper de 3 segmentos,
asistencia azul, marco de retrato, iconos, panel de menú, banner versus
y panel de diálogo. Mismos nombres ui_*.png y proporciones que los
anteriores, en mayor resolución, para que las escenas ya creadas los usen
al reemplazar los archivos, sin correr Setup. La imagen de ForgeGUI queda
solo como referencia de estilo (`forgegui_ui_set_prueba.png`, con marca de
agua, no usar en el juego). Créditos ForgeGUI restantes: 7,751.

## Generaciones realistas (2026-12-26)

El usuario pidio usar ForgeGUI para imagenes mas realistas porque los
luchadores casi no tienen ojos. Saldo 7,751 -> 2,041 tras 3
generaciones: lamina de retratos 1,632 (salio foto grupal estilo
bloque, no recortable, guardada como referencia en
Portraits/forgegui_grupo_referencia.png), arena realista 2,142
(Backgrounds/bg_arena_realista.png), menu realista 1,936
(Backgrounds/bg_menu_realista.png). Las tres traen marca de agua
"Made with" abajo a la derecha en el plan gratis. Publicacion
automatica verificada apagada. Alternativas gratis investigadas por
si se acaban los creditos: PixelLab, Scenario (50/dia), Leonardo
(150 tokens/dia), SpriteGen, SEELE AI.

Segunda lamina de retratos ForgeGUI: tambien foto grupal estilo
bloque con texto FIGHTERS, costo 1,641, saldo final 400 creditos.
SEELE AI: cuenta gratis creada, 360 Koins, arena generada por 16
Koins pero descarga bloqueada en Free (exige Standard $20/mes), no
se pago; saldo 344 Koins. Leonardo.Ai: cuenta gratis con Google,
150 tokens diarios, arena y menu realistas 2720x1536 sin marca de
agua, 20 tokens cada una, saldo 110. Instaladas como
Backgrounds/bg_arena_realista.png y bg_menu_realista.png (1920x1080)
y Setup las usa en Battle, MainMenu y Loading.
