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

## Pelea con teclado

Jugador 1:

- **A/D**: moverse.
- **W**: saltar; se puede hacer doble salto.
- **S**: agacharse.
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

## Cómo está hecho

- `Assets/_Project/Scripts/UI/MainMenuUI.cs`: WASD + Enter en menú y resultados, con mouse activo.
- `Assets/_Project/Scripts/UI/CharacterSelect.cs`: cursor WASD en la parrilla, elección con Enter o mouse y pantalla de orden 1º, 2º y 3º.
- `Assets/_Project/Scripts/UI/PauseMenu.cs`: WASD + Enter en la pausa, con mouse activo.
- `Assets/_Project/Scripts/Combat/FighterInput.cs`: lee teclado o mando.
- `Assets/_Project/Scripts/Combat/FighterController.cs`: movimiento, ataques y bloqueo de pie o agachado.
