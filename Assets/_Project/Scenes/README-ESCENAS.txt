Escenas a crear en Unity (Assets/_Project/Scenes/)
=====================================================

Este proyecto base no incluye archivos .unity. Crea las escenas en Unity
con File > New Scene y guárdalas aquí con estos nombres, en este orden
en File > Build Settings > Scenes In Build:

1. Bootstrap.unity
   - Solo managers persistentes: GameManager, StoryManager, AudioManager.
   - GameManager y StoryManager usan DontDestroyOnLoad.
   - Al arrancar, carga MainMenu.
   - No pongas un GameManager en ninguna otra escena.

2. MainMenu.unity
   - Menú principal: Nueva partida / Continuar / Salir.
   - Botón Continuar llama a GameManager.Instance.LoadGame().

3. WorldMap.unity
   - Mapa de nodos entre combates.
   - MapManager muestra los nodos desbloqueados según los flags de GameManager.
   - Cada nodo lleva a una escena Dialogue o Battle.

4. Dialogue.unity
   - Novela visual.
   - DialogueUI muestra el StoryNode actual de StoryManager y crea un botón
     por cada StoryChoice (filtrando por requiredFlag / requiredPerk).
   - Al pulsar un botón, llama a StoryManager.Instance.ChooseOption(choice).

5. CharacterSelect.unity
   - Elegir equipo de 3 luchadores.
   - Guarda la party con GameManager.Instance.SetParty(party).

6. Battle.unity
   - Combate 1v1 por turnos, estilo KOF.
   - BattleManager, spawns P1 y P2, escenario con suelo (Layer Ground),
     límites stageMinX / stageMaxX, cámara 2D y BattleHUD.
   - Cada luchador: Rigidbody2D Dynamic, CapsuleCollider2D (Tag Hurtbox),
     hijo AttackHitbox (BoxCollider2D, IsTrigger, desactivado),
     Animator, FighterController y HitboxManager.

7. Results.unity
   - Resultado del combate, perks ganados y escenas de vínculo.
   - Botón para volver a WorldMap.

Nota: los scripts de UI (DialogueUI.cs, BattleHUD.cs, MainMenuUI.cs,
MapUI.cs) se crean en Assets/_Project/Scripts/UI/.
