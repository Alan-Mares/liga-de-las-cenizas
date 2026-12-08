# Controles - Liga de las Cenizas

## Mando (sí, ya funciona)

Funciona con mando de Xbox, PlayStation y Switch Pro, por cable o Bluetooth,
sin paquete Input System. Usa el Input legacy de Unity, que ya viene
incluido, así no hay problemas de versión.

### Para activarlo en Unity
No hay que instalar nada. Conecta el mando antes de pulsar Play.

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

### Teclado
Jugador 1: WASD, A/D para moverse, W saltar, S agacharse, J ataque ligero, U patada, I Advance Strike, K activar apoyo, P poder (Súper de Equipo), L Asistencia.
Jugador 2: flechas para moverse, flecha arriba saltar, y los ejes `Horizontal_P2`, `Jump_P2`, `Fire1_P2`, `Fire2_P2`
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
