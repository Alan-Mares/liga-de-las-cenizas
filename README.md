# Liga de las Cenizas

Juego de lucha 2D por equipos de 3, estilo King of Fighters, con modo historia
de decisiones y progresión RPG, estilo Epic Conquest.

- **Género:** Fighting game 2D por equipos de 3 (KOF) + Modo Historia con decisiones y progresión RPG.
- **Bucle de juego:** el jugador gestiona un equipo. Entre combates, en mapas de nodos,
  toma decisiones narrativas (novela visual) que desbloquean perks y escenas de vínculo.
  Los vínculos desbloquean Súper Especiales de Equipo.
- **Combate:** 1v1 por turnos de personajes (sin tag). Sistema de barras (hasta 3).
  "Asistencia" (llamar a un compañero una vez por pelea). Medidor de "Ceniza" para comeback.
- **Progresión:** Stats (Fuerza / Técnica / Aguante) y Perks desbloqueables por decisiones narrativas.

## Requisitos

- Unity 6 o superior (6000.x)
- Render Pipeline 2D URP
- Paquetes recomendados: 2D Sprite, Input System (para producción), TextMeshPro

## Cómo abrirlo en Unity 6

1. Abre Unity Hub y pulsa **Add** / **Add project from disk**.
2. Selecciona esta carpeta (`liga-de-las-cenizas`).
3. Cuando Unity pida el render pipeline, crea un URP Asset con Renderer 2D:
   `Assets > Create > Rendering > URP Asset (with 2D Renderer)` y asígnalo en
   `Project Settings > Graphics > Scriptable Render Pipeline Settings`.
4. Crea las escenas listadas abajo en `Assets/_Project/Scenes/` y añádelas en
   `File > Build Settings > Scenes In Build` en este orden:
   Bootstrap, MainMenu, WorldMap, Dialogue, CharacterSelect, Battle, Results.
5. En la escena `Bootstrap`, crea un GameObject `Managers` con `GameManager`,
   `StoryManager` y `AudioManager`. Solo `Bootstrap` debe tener estos managers.
   `GameManager` y `StoryManager` usan `DontDestroyOnLoad`.
6. Crea los `FighterData` en `Assets/_Project/ScriptableObjects/Fighters/`
   (clic derecho > Create > LigaDeLasCenizas > Fighter) y los `StoryNode`
   en `ScriptableObjects/StoryNodes/` (Create > LigaDeLasCenizas > StoryNode).
7. Pulsa Play desde `Bootstrap`.

## Escenas

| Escena | Qué contiene |
| --- | --- |
| `Bootstrap` | Solo managers persistentes: GameManager, StoryManager, SaveManager, AudioManager. Carga MainMenu. |
| `MainMenu` | Menú principal, nueva partida / continuar. |
| `WorldMap` | Mapa de nodos entre combates. `MapManager` muestra nodos según flags. |
| `Dialogue` | Novela visual. `DialogueUI` muestra el `StoryNode` actual y sus opciones. |
| `CharacterSelect` | Elegir equipo de 3. Guarda la party en `GameManager`. |
| `Battle` | Combate 1v1 por turnos. `BattleManager` spawnea luchadores, controla KO, cambio de personaje, asistencia y Súper de Equipo. |
| `Results` | Resultado del combate, perks ganados, vínculo. |

Ver también `Assets/_Project/Scenes/README-ESCENAS.txt`.

## Estructura

```
Assets/_Project/
  Scenes/
  Scripts/
    Core/      GameManager.cs, SaveSystem.cs
    Combat/    FighterController.cs, HitboxManager.cs, BattleManager.cs
    Story/     StoryNode.cs, StoryManager.cs
    Data/      FighterData.cs, PerkData.cs
    UI/        (DialogueUI.cs, BattleHUD.cs, MainMenuUI.cs, MapUI.cs - por crear)
  ScriptableObjects/
    Fighters/  FighterData (Kael, Mira, Ren, ...)
    StoryNodes/ StoryNode (Intro_01, ...)
    Perks/     PerkData (Vinculo_Kael_Mira_Nivel3, ...)
  Prefabs/
    Fighters/  Prefab por luchador
    UI/
```

## Sistemas principales

### Combate (`Scripts/Combat/`)

- `FighterController.cs`: movimiento 2D con `Rigidbody2D` y `Animator`,
  detección de suelo con `Physics2D.OverlapCircle`, movimiento horizontal
  limitado al escenario (`stageMinX` / `stageMaxX`) y giro automático hacia
  el oponente (Auto-Face).
- `HitboxManager.cs`: el daño NO se detecta con el collider del arma.
  Se activa con Animation Events que encienden y apagan un `Collider2D`
  (`IsTrigger`) del ataque. `OnTriggerEnter2D` aplica daño al objeto con
  Tag `Hurtbox`.
- `BattleManager.cs`: equipos de 3, cambio de personaje al perder,
  asistencia una vez por pelea y Súper de Equipo.

Setup del luchador en Unity:
- `Rigidbody2D` Dynamic, Freeze Rotation Z, Gravity Scale 3.
- `CapsuleCollider2D` o `BoxCollider2D` para el cuerpo, Tag `Hurtbox`.
- Hijo `AttackHitbox`: `BoxCollider2D`, IsTrigger true, Enabled false al inicio.
- `Animator` en el mismo GameObject que `FighterController` y `HitboxManager`.
- En la animación de ataque: Animation Event `EnableHitbox(12)` en el frame
  de impacto y `DisableHitbox()` 2 frames después.

### Narrativa (`Scripts/Story/`)

- `StoryNode.cs`: `ScriptableObject` con `nodeId`, `dialogueText`, `speakerId`,
  `speakerPortrait` y lista de `StoryChoice`. Cada opción tiene `buttonText`,
  `nextNodeId`, `flagToSet`, `requiredFlag`, `perkToUnlock` y `requiredPerk`.
- `StoryManager.cs`: carga nodos por ID, aplica la opción elegida
  (guarda flag, desbloquea perk, salta al siguiente nodo) y guarda la partida.
- Guardado: `SaveSystem.cs` guarda un JSON simple en
  `Application.persistentDataPath/liga_cenizas_save.json` con flags,
  perks desbloqueados, party y nodo actual. No usa `PlayerPrefs` para las listas.

### Integración combate-narrativa

Ejemplo: una decisión en la historia desbloquea el perk
`Vinculo_Kael_Mira_Nivel3`. En `BattleManager.InitBattle()` se comprueba:

```csharp
bool hasTeamSuper = GameManager.Instance.PartyContains("Kael")
    && GameManager.Instance.PartyContains("Mira")
    && GameManager.Instance.HasPerk("Vinculo_Kael_Mira_Nivel3");
```

Ese booleano se pasa a `FighterController.InitFighter(..., hasTeamSuper)`.
Solo si es `true` y hay 3 barras de súper, `TryTeamSuper()` activa la
animación `TeamSuper`.

## Advertencias técnicas 2D (checklist)

- Todos los colliders son 2D: `BoxCollider2D`, `CircleCollider2D`,
  `CapsuleCollider2D`. Nunca colliders 3D.
- `Rigidbody2D` en Dynamic, nunca Static si va a moverse o detectar triggers.
- La hitbox de ataque es `IsTrigger = true` y empieza desactivada.
  La hurtbox del cuerpo es un collider aparte.
- `OnTriggerEnter2D` solo se dispara si al menos uno de los dos objetos
  tiene `Rigidbody2D`. La hitbox hija usa el Rigidbody del padre.
- Animation Events: el método debe ser `public void Nombre()` o
  `public void Nombre(int)` y estar en un script del mismo GameObject
  que tiene el `Animator`.
- No modifiques el `FighterData` ScriptableObject en runtime; crea una
  copia de stats en `FighterController`.
- Posición Z en 0 para los luchadores; usa Sorting Layer / Sorting Order
  para profundidad, no Z.
- Guarda siempre después de una decisión, no solo al salir del juego.

## Estado

Proyecto base / prototipo. No incluye arte ni sprites, solo lógica y
estructura de carpetas. Los scripts de UI (`DialogueUI`, `BattleHUD`,
`MainMenuUI`, `MapUI`) y las escenas `.unity` se crean en Unity siguiendo
este README.
