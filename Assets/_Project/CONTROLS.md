# Controles - Liga de las Cenizas

## Mando (sí, ya funciona)

Funciona con mando de Xbox, PlayStation y Switch Pro, por cable o Bluetooth,
sin archivo .inputactions. Usa el Input System de Unity.

### Para activarlo en Unity
1. Instala el paquete **Input System** si no lo tienes:
   `Window > Package Manager > Unity Registry > Input System > Install`.
2. Ve a `Edit > Project Settings > Player > Configuration > Active Input Handler`
   y ponlo en **Input System Package (New)** o en **Both**.
   Si lo dejas en Input Manager (Old), el mando no se lee.
3. Conecta el mando antes de pulsar Play. Unity lo detecta como `Gamepad`.

### Mapeo de mando
| Acción | Xbox | PlayStation | Switch |
|---|---|---|---|
| Moverse | Stick izquierdo o cruceta | Stick izquierdo o cruceta | Stick izquierdo o cruceta |
| Saltar | A | Cruz | B |
| Ataque ligero | X | Cuadrado | Y |
| Súper de Equipo | Y | Triángulo | X |
| Asistencia | B | Círculo | A |

- Jugador 1 usa el primer mando conectado, Jugador 2 el segundo.
- Si solo hay un mando, el Jugador 2 usa teclado.
- Si no hay mando, los dos usan teclado como antes.

### Teclado (sigue igual)
Jugador 1: flechas para moverse, Espacio saltar, Ctrl ataque ligero, Alt Súper.
Jugador 2: necesita los ejes `Horizontal_P2`, `Jump_P2`, `Fire1_P2`, `Fire2_P2`
en `Project Settings > Input Manager`, como dice el SETUP.md.

## Cómo está hecho
- `Assets/_Project/Scripts/Combat/FighterInput.cs`: lee teclado o mando.
  Si hay mando, manda el mando. Detecta "pulsado una vez" para salto,
  ataque, súper y asistencia, para que no se repita mientras se mantiene.
- `FighterController.cs`: ya no lee `Input` directo, usa `FighterInput`.
  No cambia nada de combate, daño, Auto-Face ni límites de escenario.
- `FighterInput.IsGamepadConnected(true/false)`: por si quieres mostrar
  en el HUD "Mando conectado" o "Teclado".

## Probarlo
1. Conecta un mando, abre la escena Battle y pulsa Play.
2. Mueve el stick: el luchador se mueve. Pulsa A: salta.
3. Pulsa X: ataque ligero. Con 3 barras y el vínculo Nivel 3, pulsa Y:
   Súper de Equipo.
4. Conecta un segundo mando y el Jugador 2 se mueve con ese mando.
