# SETUP - Liga de las Cenizas

Cómo dejar el juego jugable en Unity 6 (URP 2D) con un solo clic,
usando el script `Assets/_Project/Editor/SetupLigaDeLasCenizas.cs`.

## Requisitos previos

- Unity 6 o superior (6000.x) con el módulo 2D.
- Paquete **TextMeshPro** instalado (ya lo usan `DialogueUI` y `BattleHUD`).
- El proyecto clonado de GitHub, con los PNG ya dentro:
  `git clone https://github.com/Alan-Mares/liga-de-las-cenizas.git`
  Los sprites, retratos, fondos, UI, VFX e iconos ya están en el repo
  (commit `9f9e30bb`), así que al clonar llegan solos.
- Render Pipeline 2D URP: si el proyecto todavía no tiene un URP Asset
  con 2D Renderer, créalo antes de pulsar Play:
  `Assets > Create > Rendering > URP Asset (with 2D Renderer)` y
  asígnalo en `Project Settings > Graphics > Scriptable Render Pipeline
  Settings`. Sin esto, las escenas se ven con el renderizador
  incorporado y los sprites 2D no se iluminan igual.

## Cómo usar el script

1. Abre el proyecto en Unity Hub: `Add > Add project from disk` y
   elige la carpeta clonada.
2. Espera a que Unity termine de importar. Si la consola muestra
   errores de compilación de otros scripts, resuélvelos primero:
   el menú del setup no aparece si el proyecto no compila.
3. Guarda y cierra cualquier escena que tengas abierta con cambios.
4. En la barra de menús, ve a **Liga de las Cenizas > Setup Completo**.
5. Espera. El script escribe en la consola lo que va creando.
   Si falta algún PNG, avisa con un warning y sigue sin ese sprite
   (el campo queda en null, no se rompe nada).
6. Al terminar, deja abierta la escena **Bootstrap**.
7. Pulsa **Play desde Bootstrap**.

## Qué crea el script

### ScriptableObjects
- `Assets/_Project/ScriptableObjects/Fighters/`
  - `Kael.asset`: vida 1000, Fuerza 12, Técnica 8, Aguante 10.
  - `Mira.asset`: vida 900, Fuerza 8, Técnica 12, Aguante 8.
  - `Ren.asset`: vida 1200, Fuerza 10, Técnica 8, Aguante 14.
  - `animatorController` queda en null (ver pasos a mano).
- `Assets/_Project/ScriptableObjects/Perks/`
  - `Vinculo_Kael_Mira_Nivel1`, `Vinculo_Kael_Mira_Nivel3`,
    `Vinculo_Mira_Ren_Nivel1`, `Vinculo_Kael_Ren_Nivel1`,
    con nombre y descripción en español.
- `Assets/_Project/ScriptableObjects/StoryNodes/`
  - `Intro_01`, `Intro_02`, `Decision_Rival`, `Vinculo_Kael_Mira`,
    `Vinculo_Mira_Ren`, `Vinculo_Kael_Ren`, `Jefe_Final`.
  - Grafo coherente: `Intro_01 -> Intro_02 -> Decision_Rival`,
    y desde ahí a los tres vínculos, que llevan a `Jefe_Final`.
  - `Decision_Rival` tiene las dos opciones del diseño:
    Perdonar (flag `Perdono_A_Rival`) y Rematar (flag `Remato_A_Rival`).
  - `Vinculo_Kael_Mira` desbloquea el Nivel 1 o el Nivel 3 según la
    opción elegida. El Nivel 3 es el que pide `BattleManager`
    (`Vinculo_Kael_Mira_Nivel3`) para el Súper Especial de Equipo.

### Prefabs
- `Assets/_Project/Prefabs/Fighters/Kael.prefab`,
  `Mira.prefab`, `Ren.prefab`. Cada uno con:
  - `SpriteRenderer` con su sprite idle (`kael_idle_sheet.png`, etc.).
  - `Rigidbody2D` Dynamic, Freeze Rotation Z, Gravity Scale 3.
  - `CapsuleCollider2D` (0.8 x 1.8) con Tag `Hurtbox`
    (el script crea el tag si no existe).
  - `Animator` (sin controller todavía).
  - `FighterController` con `data` asignado, `groundCheck` hijo en
    (0, -0.95, 0) y `groundLayer` en Default.
  - Hijo `AttackHitbox` con `BoxCollider2D` IsTrigger desactivado
    y `HitboxManager` (se enciende solo con Animation Events).
  - El prefab queda asignado a `FighterData.prefab`, que es lo que
    usa `BattleManager.SpawnFighter`.
- `Assets/_Project/Prefabs/UI/ChoiceButton.prefab`: botón de opción
  para `DialogueUI`. Tiene que ser prefab de verdad y no un objeto
  de la escena, porque `DialogueUI.ShowNode` destruye los hijos de
  `choicesParent` en cada nodo.

### Escenas (en `Assets/_Project/Scenes/`, en este orden en Build Settings)
1. `Bootstrap.unity`: GameObject `Managers` con `GameManager` y
   `StoryManager`. No lleva `AudioManager` porque no existe en el
   proyecto, y `SaveSystem` es una clase estática que no necesita
   componente. `GameManager.allFighters` y `StoryManager.allNodes`
   quedan asignados con los assets creados.
2. `MainMenu.unity`: Canvas + `MainMenuUI` + fondo `bg_mainmenu`.
   Botones Nueva partida, Continuar y Salir, conectados a
   `OnNewGame`, `OnContinue` y `OnQuit`.
3. `WorldMap.unity`: `MapUI` + fondo `bg_worldmap` + 3 botones de
   nodo registrados en el array `nodes` de `MapUI`.
4. `Dialogue.unity`: `DialogueUI` + panel `ui_dialogue_panel` +
   fondo `bg_arena_dia` + retrato con marco `ui_portrait_frame` +
   contenedor de opciones. El botón de opción es el prefab de arriba.
5. `CharacterSelect.unity`: Canvas para elegir equipo de 3, con
   botones de Kael, Mira y Ren (con su retrato) y botón Luchar.
6. `Battle.unity`: `BattleManager` (equipo jugador Kael, Mira, Ren;
   equipo enemigo Ren, Mira, Kael), spawns en (-3, -1) y (3, -1),
   suelo con `BoxCollider2D` (parte superior en y = -2), fondo
   `bg_arena_dia` y `BattleHUD` con barras de vida, súper, Ceniza,
   icono de Súper de Equipo, temporizador y ronda.
7. `Results.unity`: Canvas de resultados + botón Volver al mapa
   (reutiliza `MainMenuUI.OnContinue`).

## Cómo se juega

Flujo: Bootstrap -> MainMenu -> Nueva partida -> Dialogue (Intro_01)
-> decisiones -> vínculos -> Jefe_Final. Desde WorldMap se puede ir
a los nodos de historia o a la batalla.

Controles del Jugador 1 (Input legacy, los que usa `FighterController`):
flechas para moverse, Espacio para saltar, Ctrl para ataque ligero
y Alt para el Súper de Equipo (solo con 3 barras y el vínculo Nivel 3).

## Qué hay que hacer a mano después

El script no hace magia: deja el juego jugable, pero hay trabajo
manual que Unity no puede adivinar.

1. **URP 2D Renderer**: si no lo hiciste en requisitos, crea el URP
   Asset con 2D Renderer y asígnalo en Graphics.
2. **AnimatorControllers**: cada `FighterData` tiene
   `animatorController` en null. Crea un Animator Controller por
   luchador, con las animaciones `Idle`, `Walk`, `LightAttack`,
   `Hurt`, `KO`, `Jump`, `TeamSuper` y `AssistAttack` (son los
   nombres que usan `FighterController` y `BattleManager`), y
   asígnalo en el campo `animatorController` de cada `FighterData`.
   Sin controller, el luchador se mueve y recibe daño, pero no se
   ven animaciones.
3. **Spritesheets**: los sprites idle del prefab son la hoja
   completa (`kael_idle_sheet.png`, etc.). Ábrelos en el Sprite
   Editor, pon Sprite Mode en Multiple y corta los frames; después
   crea las animaciones con esos frames.
4. **Colliders**: ajusta el tamaño del `CapsuleCollider2D` y la
   posición/tamaño del `AttackHitbox` según el sprite de cada
   luchador. Los valores del setup (0.8 x 1.8 y 1.2 x 0.8) son de
   partida, no finales.
5. **Ejes de Input del Jugador 2**: `FighterController` usa
   `Horizontal_P2`, `Jump_P2`, `Fire1_P2` y `Fire2_P2`, que no
   existen por defecto. Añádelos en
   `Project Settings > Input Manager` (copia los del Jugador 1 y
   ponles otras teclas), o el Jugador 2 no se moverá.
6. **Bootstrap no carga MainMenu solo**: no hay ningún código en el
   repo que lo haga. Añade este script mínimo y pon el componente
   en el GameObject `Managers` de Bootstrap:
   ```csharp
   // BootstrapLoader.cs - crear en Assets/_Project/Scripts/Core/
   using UnityEngine;
   using UnityEngine.SceneManagement;
   public class BootstrapLoader : MonoBehaviour
   {
       void Start() { SceneManager.LoadScene("MainMenu"); }
   }
   ```
7. **Fin de la historia**: `Jefe_Final` no tiene opciones y
   `DialogueUI` solo escribe "Fin de nodo" en la consola. Para
   seguir a WorldMap al terminar, añade al final de
   `DialogueUI.ShowNode`, donde está el `if (node.choices.Count == 0)`:
   ```csharp
   UnityEngine.SceneManagement.SceneManager.LoadScene("WorldMap");
   ```
8. **CharacterSelect**: los botones no están conectados porque no
   existe ningún script de selección. Conéctalos a mano, por
   ejemplo llamando a `GameManager.Instance.SetParty(...)` con los
   3 `FighterData` elegidos y luego
   `SceneManager.LoadScene("Battle")`.
9. **Botones del mapa**: los botones están registrados en el array
   `nodes` de `MapUI`, pero su `onClick` no está conectado, porque
   `MapUI.OnNodeClicked(string, bool)` tiene 2 parámetros y
   `Button.onClick` solo admite métodos de 0 o 1 parámetro.
   Haz un envoltorio de 1 parámetro por nodo (por ejemplo
   `OnNodeIntro02()` que llame a
   `OnNodeClicked("Intro_02", false)`) o conéctalos a mano en el
   Inspector.
10. **BattleHUD**: el HUD existe con sus barras asignadas, pero
    `BattleManager` no lo referencia en el código actual, así que
    la vida no se actualiza sola. Para conectarlo, llama a
    `BattleHUD.SetMaxHealth` al iniciar el combate y a
    `BattleHUD.UpdateFighter` cuando cambie la vida, y a
    `SetTeamSuperAvailable` con `BattleManager.hasTeamSuper`.
11. **No re-ejecutar el setup después de personalizar**: los
    ScriptableObjects se actualizan sin borrarse, pero los prefabs
    y las escenas se recrean desde cero y se pierden los cambios
    hechos a mano en ellos.
12. **CG de historia**: las 6 CG no son imágenes únicas; se arman
    con retratos + fondos + VFX según
    `Assets/_Project/Story/CG_Scenes.md`.

## Notas

- El script es idempotente para los ScriptableObjects, pero
  destructivo para prefabs y escenas si se vuelve a ejecutar.
- Si el menú `Liga de las Cenizas` no aparece, revisa la consola:
  el proyecto tiene que compilar sin errores para que Unity
  compile el script del Editor.
- `FighterController` usa `Input` legacy (`Horizontal`, `Jump`,
  `Fire1`, `Fire2`). Si migras al Input System con `InputAction`,
  hay que tocar ese script.
