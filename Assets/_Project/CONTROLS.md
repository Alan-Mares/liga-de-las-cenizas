# Controles - Liga de las Cenizas

## Menús y selección de personajes

Se puede jugar como juego de puros botones, sin dejar de poder usar el mouse:

- **WASD**: mover la opción o el cursor.
- **Enter**: elegir la opción marcada.
- **Mouse**: también funciona para elegir opciones y personajes.

En la ruleta de personajes, WASD mueve el cursor por la parrilla y Enter elige o quita al luchador marcado. Al completar los 3 sale la pantalla **ORDEN DE PELEA**:

1. Con WASD eliges quién pelea primero y confirmas con Enter.
2. Repites para el segundo y el tercero.
3. Las tarjetas se acomodan en el orden final. Con **WASD** te mueves entre **Cambiar orden**, **Estoy de acuerdo** y **Volver a elegir**, y con **Enter** eliges la opción marcada.

En esa pantalla, Retroceso deshace el último puesto o permite cambiar el orden, y Escape vuelve a la elección de personajes. El mouse también puede tocar las tarjetas y los botones.

La pausa con Escape también se mueve con WASD y se confirma con Enter.

## Ciclo de tercias rivales

Tu equipo se queda fijo y vas peleando contra tercias rivales al azar, sin repetir personajes:

- **Si ganas**: no sale la pantalla de resultados. Se sortea otra tercia de los personajes que todavía no han entrado y pasas directo a elegir de nuevo el orden de tu equipo (la pantalla dice contra quién vas: ciclo, número de tercia y los tres rivales).
- Cuentan los **20 personajes, incluidos los 3 de tu equipo**: también pueden salir como rivales, así que a veces peleas contra tus mismos personajes. Salen 6 tercias completas y una última con los 2 que faltaban más 1 que ya había entrado, para que nadie se quede sin pelear: **7 tercias por ciclo**. Al ganar esa última empieza un **ciclo nuevo**, con todos disponibles otra vez en otro orden al azar. Así el ciclo sigue siempre.
- **Si pierdes**: sale la pantalla de derrota con la tercia que te ganó. **Volver a intentar** te manda contra los mismos tres (puedes cambiar el orden de tu equipo antes de la revancha). **Salir** cierra el ciclo: vuelves al menú y, al jugar de nuevo, eliges otro equipo en la ruleta y las tercias empiezan desde cero.
- En la pantalla de orden, **Volver a elegir** o Escape también cierra el ciclo y te regresa a la ruleta para escoger otro equipo.

## Pelea con teclado

Jugador 1:

- **A/D**: caminar. Hacia el rival se camina un poco más rápido que hacia atrás, y la animación de caminata va sincronizada con la zancada para que los pies no patinen.
- **Doble toque A o D hacia el rival, sosteniendo el segundo toque**: correr hacia el rival. Se deja de correr al soltar la dirección, al llegar junto al rival, al saltar, agacharse o atacar.
- **Doble toque A o D hacia atrás**: dash de esquive, un pequeño salto hacia atrás con unos instantes de invulnerabilidad al inicio. En ese momento no cubre: esquiva. Sostener hacia atrás una sola vez sigue cubriendo como siempre.
- El doble toque **no funciona saltando ni agachado**: solo de pie en el suelo.
- **W**: saltar; se puede hacer doble salto.
- **S**: agacharse con pose dibujada (rodillas dobladas), ya no se aplasta la imagen. **S + J**: puño bajo. **S + U**: barrida con la pierna pegada al suelo.
- **S + dirección contraria al rival**: cubrirse agachado. Por ejemplo, si el rival está a la derecha, es **S + A**; si está a la izquierda, es **S + D**.
- **Dirección contraria al rival**: cubrirse de pie.
- **J**: puño.
- **U**: patada.
- **I**: Advance Strike.
- **K**: activar apoyo con 3 barras de súper.
- **P**: poder / Súper de Equipo.
- **L**: asistencia. El compañero de apoyo siempre es el siguiente personaje en entrar; si ya estás con el último personaje, no tienes apoyo.
- **Escape**: pausa.

Cuando termina una pelea entre dos personajes, el ganador y el siguiente rival regresan a sus posiciones iniciales antes del siguiente round.

Jugador 2 es el bot en la pelea actual. El código conserva controles de flechas para un segundo jugador humano si se activa después.

## Sonido y música

Todo el sonido se genera por código, sin archivos de audio:

- **Puño que conecta**: golpe seco y corto. **Patada que conecta**: golpe más grave, pesado y largo. Si el golpe se cubre, suena el bloqueo, y al caer alguien suena el K.O.
- **Poder según el elemento**: al lanzar el poder del apoyo (L) o el Súper (P) suena su elemento: el fuego crepita, el magma burbujea, el agua salpica, la luz y la luna tintinean, la oscuridad baja grave, el trueno truena, el hielo cristaliza, la tierra y la roca retumban, el acero suena metálico, la naturaleza y la planta suenan a hojas, la bestia gruñe y la ceniza sopla.
- **Grito del apoyo**: el compañero entra gritando, con un tono distinto según el personaje (los grandotes más grave, ellas más agudo). También se grita al lanzar el Súper.
- **Cinco músicas en bucle**: una tranquila para el menú (y la pantalla de derrota), una tensa para la ruleta y el orden de pelea, y tres de batalla que suben de intensidad según la tercia del ciclo: rock en las primeras, tema rápido en las de en medio y tema épico en las últimas. Cambian solas con fundido y bajan de volumen en pausa.
- **M**: silencia o reactiva todo el sonido.
- **F11**: alterna pantalla completa en el juego compilado (en el editor, maximiza la vista Game con clic derecho en su pestaña → Maximize, o Shift+Espacio).

## Mando

Funciona con mando de Xbox, PlayStation y Switch Pro, por cable o Bluetooth, sin paquete Input System. Usa el Input legacy de Unity, que ya viene incluido. Conecta el mando antes de pulsar Play.

| Acción | Xbox | PlayStation | Switch |
|---|---|---|---|
| Moverse | Stick izquierdo o cruceta | Stick izquierdo o cruceta | Stick izquierdo o cruceta |
| Saltar | A | Cruz | B |
| Ataque ligero | X | Cuadrado | Y |
| Súper de Equipo | Y | Triángulo | X |
| Asistencia | B | Círculo | A |

- Jugador 1 usa el primer mando conectado y Jugador 2 el segundo.
- Si solo hay un mando, el Jugador 2 usa teclado.
- Si no hay mando, se usa teclado.
- La patada y activar apoyo todavía no tienen botón separado de mando.
- El doble toque también funciona con stick o cruceta: dos toques hacia el rival para correr (sosteniendo el segundo) y dos toques hacia atrás para el dash de esquive. Hay que soltar la dirección entre toques.

## Cómo está hecho

- `Assets/_Project/Scripts/UI/MainMenuUI.cs`: WASD + Enter en menú y resultados, con mouse activo.
- `Assets/_Project/Scripts/UI/CharacterSelect.cs`: cursor WASD en la parrilla, elección con Enter o mouse y pantalla de orden 1º, 2º y 3º.
- `Assets/_Project/Scripts/UI/PauseMenu.cs`: WASD + Enter en la pausa, con mouse activo.
- `Assets/_Project/Scripts/Combat/FighterInput.cs`: lee teclado o mando.
- `Assets/_Project/Scripts/Combat/FighterController.cs`: movimiento, ataques y bloqueo de pie o agachado.
- `Assets/_Project/Scripts/Core/FighterSounds.cs`: efectos de sonido sintetizados (puño, patada, bloqueo, K.O., poder por elemento y grito del apoyo).
- `Assets/_Project/Scripts/Core/FighterMusic.cs`: las cinco músicas sintetizadas en bucle y su cambio por escena.
