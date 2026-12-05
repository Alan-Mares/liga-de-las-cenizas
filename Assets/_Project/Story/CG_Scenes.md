# CG de historia - Liga de las Cenizas
## Storyboard para Unity, con los assets que ya existen

Las 6 CG no se generaron como imagen única. Se arman en Unity como
escena de novela visual, con fondo + retratos / sprites + partículas.
Usa la escena `Dialogue` con un Canvas en 1920x1080.

Personajes (consistentes):
- KAEL: varón 25 años, cabello negro despeinado, ojos ámbar, chaqueta roja sin mangas, guantes negros.
- MIRA: mujer 22 años, cabello largo rojo en coleta, ojos verdes, túnica violeta con dorado.
- REN: varón 30 años, corpulento, calvo con barba, armadura marrón, guanteletes metálicos.

Archivos que se usan (ya están en el proyecto):
- Fondos: `Assets/_Project/Backgrounds/bg_*.png`
- Retratos: `Assets/_Project/Portraits/*_neutral.png`, `*_alegre.png`, `*_enfadado.png`, `*_herido.png`
- Sprites: `Assets/_Project/Sprites/Kael/kael_idle_sheet.png`, `Mira/mira_idle_sheet.png`, `Ren/ren_idle_sheet.png`
- VFX: `Assets/_Project/VFX/vfx_ash_aura_sheet.png`, `vfx_impact_special_sheet.png`

## 1. cg_intro - Los tres frente a la arena
- Fondo: `bg_arena_dia.png` con tinte naranja de atardecer (Color #FF8C42, alpha 0.35 encima).
- Personajes: sprites idle de Kael (izquierda), Mira (centro), Ren (derecha), de espaldas.
  En Unity: usa los sprites idle girados con `SpriteRenderer.flipX` y un material
  oscuro / silueta, o los retratos en primer plano si prefieres novela visual clásica.
- Efecto: `vfx_ash_aura_sheet.png` en loop, ceniza flotando, velocidad lenta.
- Cámara: plano general, los tres en el tercio inferior, arena gigante al fondo.
- Texto sugerido: "La arena los esperaba. La ceniza también."

## 2. cg_decision - El rival herido
- Fondo: `bg_arena_dia.png`, con viñeta oscura en los bordes.
- Personajes: Kael, Mira y Ren de pie, en fila. Retratos: `kael_neutral.png`,
  `mira_neutral.png`, `ren_neutral.png` en el panel de diálogo.
- Rival: sprite `kael_ko_sheet.png` o `ren_ko_sheet.png` reutilizado como rival
  caído en el suelo, en el centro, con luz dramática desde arriba.
- Uno de los héroes extiende la mano: usa el sprite de ataque ligero
  con la mano abierta, o un retrato `kael_alegre.png` / `mira_alegre.png`.
- Luz: un Spot Light 2D blanco cálido sobre el rival, resto en sombra.
- Decisión en el juego: perdonar (flag `Perdono_A_Rival`) o rematar
  (flag `Remato_A_Rival`). Ver `StoryNode` con esas opciones.

## 3. cg_vinculo_kael_mira - Noche en la arena
- Fondo: `bg_arena_noche.png`.
- Personajes: retratos `kael_neutral.png` y `mira_neutral.png`, lado a lado,
  sentados en el borde. Añade una manta: un rectángulo rojo oscuro en primer plano.
- Hoguera: `vfx_impact_special_sheet.png` en loop pequeño, luz naranja
  parpadeante (Point Light 2D, intensidad animada 0.8 - 1.2).
- Efecto: estrellas y ceniza lenta. Tono azul noche + naranja de la hoguera.
- Desbloquea: perk `Vinculo_Kael_Mira_Nivel1`, luego Nivel 3 con más escenas.

## 4. cg_vinculo_mira_ren - Entrenamiento al amanecer
- Fondo: `bg_arena_dia.png` con tinte rosa / dorado de amanecer.
- Personajes: sprites `mira_light_attack_sheet.png` atacando,
  `ren_block_sheet.png` bloqueando con el guantelete.
- Retratos al hablar: `mira_alegre.png`, `ren_alegre.png`, ambos sonriendo.
- Efecto: `vfx_impact_light_sheet.png` en el punto de contacto del bloqueo.
- Cámara: plano medio, Mira a la izquierda, Ren a la derecha.

## 5. cg_vinculo_kael_ren - Callejón, camaradería
- Fondo: `bg_dialogue_ciudad.png`, con viñeta y tinte cálido nocturno.
- Personajes: retratos `kael_alegre.png` y `ren_alegre.png`,
  apoyados contra una pared. Usa `bg_dialogue_campamento.png` como
  alternativa si quieres un tono más íntimo.
- Detalle: dos vasos / bebidas en primer plano, actitud relajada.
  No se necesita sprite nuevo: la camaradería se cuenta con el diálogo
  y los retratos alegres.
- Desbloquea: perk `Vinculo_Kael_Ren_Nivel1`.

## 6. cg_jefe_final - Llamas negras y ceniza
- Fondo: `bg_arena_noche.png` + `bg_dialogue_ruinas.png` mezclados,
  arena destruida, grietas y humo.
- Jefe: silueta grande en el centro, con `vfx_impact_special_sheet.png`
  y `vfx_ash_aura_sheet.png` en negro / morado. Usa un sprite de Ren
  escalado x2.5 con material oscuro como placeholder del jefe.
- Héroes: sprites `kael_hit_sheet.png`, `mira_hit_sheet.png`,
  `ren_hit_sheet.png` arrodillados frente al jefe, en el tercio inferior.
- Luz: luz roja / negra desde el jefe, resto casi en sombra.
  Partículas de ceniza densa en toda la pantalla.

## Cómo montarlo en Unity
1. En la escena `Dialogue`, crea un `Canvas` 1920x1080.
2. Añade un `Image` de fondo con el `bg_*.png` de cada escena.
3. Añade los retratos como `Image` en la parte inferior, con
   `ui_portrait_frame.png` como marco.
4. Añade los sprites de los personajes como `SpriteRenderer` en el mundo 2D,
   detrás del Canvas de diálogo.
5. Añade los VFX como `Animator` con los spritesheets, en loop.
6. Cada CG es un `StoryNode` con `speakerId` y `dialogueText`, y sus
   opciones llevan a los perks de vínculo.
