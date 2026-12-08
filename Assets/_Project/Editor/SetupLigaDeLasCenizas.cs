// SetupLigaDeLasCenizas.cs
// Script de Editor para "Liga de las Cenizas" (Unity 6, URP 2D).
//
// Menú: Liga de las Cenizas > Setup Completo
//
// Genera todo el setup que falta para que el juego sea jugable:
//   1. FighterData de Kael, Mira y Ren.
//   2. PerkData de los vínculos.
//   3. StoryNode de la historia (Intro, decisión del rival, vínculos, jefe final).
//   4. Prefabs de luchador (Kael, Mira, Ren) + prefab del botón de diálogo.
//   5. Las 7 escenas: Bootstrap, MainMenu, WorldMap, Dialogue,
//      CharacterSelect, Battle y Results.
//   6. La lista de escenas en Build Settings, en ese orden.
//
// IMPORTANTE: este script solo usa campos y métodos que ya existen en el
// proyecto. No inventa componentes. Por eso:
//   - AudioManager NO existe en el repo, así que Bootstrap solo lleva
//     GameManager y StoryManager.
//   - SaveSystem es una clase estática, no necesita componente.
//   - Los campos privados con [SerializeField] (allFighters, allNodes,
//     rb, animator, groundCheck, groundLayer, spawnP1, spawnP2,
//     playerTeam, enemyTeam, y los campos de DialogueUI / BattleHUD /
//     MapUI) se asignan con SerializedObject, no por acceso directo.
//   - FighterData.animatorController queda en null: todavía no existen
//     AnimatorControllers en el proyecto (ver SETUP.md).
//   - Los spritesheets se usan tal cual como sprite del prefab; hay que
//     cortarlos en el Sprite Editor antes de animar (ver SETUP.md).
//
// Si se vuelve a ejecutar, los ScriptableObjects se actualizan en su
// sitio, pero los prefabs y las escenas se recrean desde cero: no lo
// ejecutes después de personalizar prefabs o escenas, o perderás cambios.

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupLigaDeLasCenizas
{
    // ---------- Rutas ----------
    // FighterData van en Resources: BattleManager los carga en
    // runtime con Resources.Load, porque las listas de la escena
    // Battle no se guardaban y el equipo quedaba vacío.
    const string FightersPath = "Assets/Resources/Fighters";
    const string PerksPath = "Assets/_Project/ScriptableObjects/Perks";
    const string NodesPath = "Assets/_Project/ScriptableObjects/StoryNodes";
    const string FighterPrefabsPath = "Assets/_Project/Prefabs/Fighters";
    const string UiPrefabsPath = "Assets/_Project/Prefabs/UI";
    const string ScenesPath = "Assets/_Project/Scenes";

    const string KaelIdle = "Assets/_Project/Sprites/Kael/kael_idle_sheet.png";
    const string MiraIdle = "Assets/_Project/Sprites/Mira/mira_idle_sheet.png";
    const string RenIdle = "Assets/_Project/Sprites/Ren/ren_idle_sheet.png";

    // Plantilla completa: 20 luchadores (Kael, Mira, Ren + 17).
    // Cada uno tiene su propio elemento: su poder (súper y asistencia)
    // se ve con su color y su forma. id, nombre, vida, fuerza,
    // técnica, aguante, base, tinte, elemento, color del elemento.
    static readonly (string id, string name, int hp, int f, int t, int a, string baseId, Color tint, string element, Color elementColor)[] RosterExtra =
    {
        ("Yuna", "Yuna", 950, 9, 13, 8, "Mira", new Color(0.55f, 0.85f, 0.95f), "Naturaleza", new Color(0.3f, 0.8f, 0.3f)),
        ("Dante", "Dante", 1050, 13, 9, 9, "Kael", new Color(1f, 0.45f, 0.2f), "Oscuridad", new Color(0.6f, 0.1f, 0.25f)),
        ("Sombra", "Sombra", 900, 11, 12, 7, "Kael", new Color(0.35f, 0.3f, 0.5f), "Oscuridad", new Color(0.55f, 0.2f, 0.9f)),
        ("Luna", "Luna", 880, 8, 13, 8, "Mira", new Color(0.8f, 0.75f, 1f), "Luna", new Color(0.8f, 0.8f, 1f)),
        ("Brax", "Brax", 1300, 13, 6, 16, "Ren", new Color(0.35f, 0.6f, 0.3f), "Tierra", new Color(0.7f, 0.55f, 0.35f)),
        ("Nia", "Nia", 920, 10, 12, 8, "Mira", new Color(1f, 0.85f, 0.25f), "Trueno", new Color(1f, 0.9f, 0.2f)),
        ("Kuro", "Kuro", 1000, 12, 11, 9, "Kael", new Color(0.15f, 0.2f, 0.35f), "Oscuridad", new Color(0.2f, 0.2f, 0.6f)),
        ("Aria", "Aria", 900, 8, 14, 7, "Mira", new Color(1f, 0.6f, 0.8f), "Agua", new Color(0.2f, 0.6f, 1f)),
        ("Volkan", "Volkan", 1250, 14, 7, 13, "Ren", new Color(1f, 0.35f, 0.1f), "Magma", new Color(1f, 0.35f, 0.05f)),
        ("Ivy", "Ivy", 940, 9, 12, 9, "Mira", new Color(0.4f, 0.85f, 0.4f), "Planta", new Color(0.4f, 0.9f, 0.4f)),
        ("Rex", "Rex", 1150, 13, 8, 12, "Ren", new Color(0.7f, 0.35f, 0.2f), "Bestia", new Color(0.9f, 0.6f, 0.2f)),
        ("Saya", "Saya", 890, 9, 13, 8, "Mira", new Color(0.65f, 0.9f, 1f), "Hielo", new Color(0.5f, 0.9f, 1f)),
        ("Orion", "Orion", 1020, 11, 11, 10, "Kael", new Color(1f, 0.8f, 0.3f), "Luz", new Color(1f, 0.95f, 0.6f)),
        ("Vera", "Vera", 1100, 12, 9, 13, "Ren", new Color(0.6f, 0.65f, 0.7f), "Acero", new Color(0.7f, 0.75f, 0.85f)),
        ("Ash", "Ash", 980, 11, 10, 9, "Kael", new Color(0.55f, 0.55f, 0.55f), "Ceniza", new Color(0.6f, 0.6f, 0.6f)),
        ("Ember", "Ember", 930, 10, 12, 8, "Mira", new Color(1f, 0.55f, 0.25f), "Fuego", new Color(1f, 0.55f, 0.15f)),
        ("Titan", "Titan", 1350, 14, 6, 15, "Ren", new Color(0.6f, 0.5f, 0.4f), "Roca", new Color(0.55f, 0.5f, 0.45f)),
    };

    // ================================================================
    // Entrada del menú
    // ================================================================
    [MenuItem("Liga de las Cenizas/Setup Completo")]
    public static void SetupCompleto()
    {
        // No perder el trabajo sin guardar de la escena abierta.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("[Setup Liga] Cancelado por el usuario.");
            return;
        }

        AssetDatabase.Refresh();
        EnsureTag("Hurtbox");

        EnsureFolder(FightersPath);
        EnsureFolder(PerksPath);
        EnsureFolder(NodesPath);
        EnsureFolder(FighterPrefabsPath);
        EnsureFolder(UiPrefabsPath);
        EnsureFolder(ScenesPath);

        // ---------- 1. FighterData ----------
        FighterData kael = CreateFighter("Kael", 1000, 12, 8, 10);
        kael.element = "Fuego";
        kael.elementColor = new Color(1f, 0.45f, 0.1f);
        FighterData mira = CreateFighter("Mira", 900, 8, 12, 8);
        mira.element = "Luz";
        mira.elementColor = new Color(1f, 0.85f, 0.3f);
        FighterData ren = CreateFighter("Ren", 1200, 10, 8, 14);
        ren.element = "Tierra";
        ren.elementColor = new Color(0.65f, 0.5f, 0.3f);
        // Los 17 restantes de la plantilla de 20.
        foreach (var r in RosterExtra)
        {
            FighterData f = CreateFighter(r.id, r.hp, r.f, r.t, r.a);
            f.tint = r.tint;
            f.element = r.element;
            f.elementColor = r.elementColor;
            EditorUtility.SetDirty(f);
        }

        // ---------- 2. PerkData ----------
        CreatePerk("Vinculo_Kael_Mira_Nivel1",
            "Vínculo Kael y Mira - Nivel 1",
            "Kael y Mira compartieron la hoguera y confían el uno en el otro.");
        CreatePerk("Vinculo_Kael_Mira_Nivel3",
            "Vínculo Kael y Mira - Nivel 3",
            "Su confianza es total. Desbloquea el Súper Especial de Equipo cuando Kael y Mira están en el equipo y hay 3 barras de súper.");
        CreatePerk("Vinculo_Mira_Ren_Nivel1",
            "Vínculo Mira y Ren - Nivel 1",
            "Mira y Ren entrenaron juntos al amanecer y confían el uno en el otro.");
        CreatePerk("Vinculo_Kael_Ren_Nivel1",
            "Vínculo Kael y Ren - Nivel 1",
            "Kael y Ren forjaron su camaradería en el callejón.");

        // ---------- 3. StoryNode ----------
        // Grafo de la historia (todos los nodos son alcanzables):
        // Intro_01 -> Intro_02 -> Decision_Rival -> Vinculo_Kael_Mira / Vinculo_Mira_Ren
        //                      \-> Vinculo_Kael_Ren
        // Los tres vínculos llevan a Jefe_Final.
        StoryNode intro01 = CreateNode("Intro_01", "Narrador", null,
            "La arena los esperaba. La ceniza también. Kael, Mira y Ren cruzan las puertas por primera vez, con el rugido del público encima y el polvo flotando en el aire.",
            Choice("Entrar en la arena", "Intro_02"));

        StoryNode intro02 = CreateNode("Intro_02", "Kael",
            "Assets/_Project/Portraits/kael_neutral.png",
            "Tres luchadores, un equipo. Si caigo yo, entra Mira. Si cae Mira, entra Ren. Así se gana la Liga de las Cenizas.",
            Choice("Ir a la arena", "Decision_Rival", "Llego_A_La_Arena"),
            Choice("Buscar a Ren en el callejón", "Vinculo_Kael_Ren"));

        StoryNode decision = CreateNode("Decision_Rival", "Mira",
            "Assets/_Project/Portraits/mira_neutral.png",
            "El rival está herido en el suelo de la arena. No puede seguir. La multitud grita, pero la decisión es nuestra.",
            Choice("Perdonar al rival", "Vinculo_Kael_Mira", "Perdono_A_Rival"),
            Choice("Rematar al rival", "Vinculo_Mira_Ren", "Remato_A_Rival"));

        StoryNode vinculoKM = CreateNode("Vinculo_Kael_Mira", "Kael",
            "Assets/_Project/Portraits/kael_neutral.png",
            "De noche, sentados en el borde de la arena, Kael y Mira comparten una manta junto a la hoguera. Hablan de lo que dejaron atrás.",
            Choice("Descansar junto a la hoguera", "Jefe_Final", "", "Vinculo_Kael_Mira_Nivel1"),
            Choice("Jurarse luchar juntos hasta el final", "Jefe_Final", "", "Vinculo_Kael_Mira_Nivel3"));

        StoryNode vinculoMR = CreateNode("Vinculo_Mira_Ren", "Mira",
            "Assets/_Project/Portraits/mira_alegre.png",
            "Al amanecer, Mira ataca y Ren bloquea con su guantelete. Entrenan juntos, sonriendo, porque confían el uno en el otro.",
            Choice("Entrenar juntos", "Jefe_Final", "", "Vinculo_Mira_Ren_Nivel1"));

        StoryNode vinculoKR = CreateNode("Vinculo_Kael_Ren", "Ren",
            "Assets/_Project/Portraits/ren_alegre.png",
            "Apoyados contra una pared del callejón, Kael y Ren comparten una bebida. Sin arena y sin público: solo camaradería.",
            Choice("Compartir una bebida", "Jefe_Final", "", "Vinculo_Kael_Ren_Nivel1"));

        StoryNode jefe = CreateNode("Jefe_Final", "Narrador", null,
            "La arena destruida tiembla. Una figura envuelta en llamas negras y ceniza se alza en el centro. Los tres héroes se ponen de pie, juntos, una última vez.");

        AssetDatabase.SaveAssets();

        // ---------- Escena temporal para construir prefabs ----------
        // (no se guarda; cada escena real se crea con NewScene después).
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- 4. Prefabs ----------
        // Cada luchador usa su propia hoja idle y su propio
        // AnimatorController (los 17 nuevos ya tienen arte propio).
        Button choiceButton = CreateChoiceButtonPrefab();
        CreateFighterPrefab(kael, KaelIdle);
        CreateFighterPrefab(mira, MiraIdle);
        CreateFighterPrefab(ren, RenIdle);
        foreach (var r in RosterExtra)
        {
            FighterData f = AssetDatabase.LoadAssetAtPath<FighterData>(FightersPath + "/" + r.id + ".asset");
            if (f == null) continue;
            string idle = $"Assets/_Project/Sprites/{r.id}/{r.id.ToLowerInvariant()}_idle_sheet.png";
            CreateFighterPrefab(f, idle);
        }
        AssetDatabase.SaveAssets();

        // ---------- 5. Escenas ----------
        // Se recargan los FighterData desde disco antes de construir
        // las escenas, por si la referencia en memoria quedó destruida
        // en una corrida anterior (ver CreateFighterPrefab).
        kael = AssetDatabase.LoadAssetAtPath<FighterData>(FightersPath + "/Kael.asset") ?? kael;
        mira = AssetDatabase.LoadAssetAtPath<FighterData>(FightersPath + "/Mira.asset") ?? mira;
        ren = AssetDatabase.LoadAssetAtPath<FighterData>(FightersPath + "/Ren.asset") ?? ren;
        // Lo mismo con los StoryNode: si se usan las referencias en
        // memoria, llegan destruidas a BuildBootstrap y allNodes queda
        // vacío (0 nodos cargados en Play). Se recargan desde disco.
        intro01 = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Intro_01.asset") ?? intro01;
        intro02 = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Intro_02.asset") ?? intro02;
        decision = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Decision_Rival.asset") ?? decision;
        vinculoKM = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Vinculo_Kael_Mira.asset") ?? vinculoKM;
        vinculoMR = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Vinculo_Mira_Ren.asset") ?? vinculoMR;
        vinculoKR = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Vinculo_Kael_Ren.asset") ?? vinculoKR;
        jefe = AssetDatabase.LoadAssetAtPath<StoryNode>(NodesPath + "/Jefe_Final.asset") ?? jefe;
        Debug.Log("[Setup Liga] Prefabs listos, creando escenas...");
        List<FighterData> party = new List<FighterData> { kael, mira, ren };
        List<StoryNode> nodes = new List<StoryNode>
            { intro01, intro02, decision, vinculoKM, vinculoMR, vinculoKR, jefe };

        BuildBootstrap(party, nodes);
        BuildMainMenu();
        BuildWorldMap();
        BuildDialogue(choiceButton);
        BuildCharacterSelect();
        BuildBattle(kael, mira, ren);
        BuildResults();

        // ---------- 6. Build Settings ----------
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(ScenesPath + "/Bootstrap.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/WorldMap.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/Dialogue.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/CharacterSelect.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/Battle.unity", true),
            new EditorBuildSettingsScene(ScenesPath + "/Results.unity", true),
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Dejar abierta la escena inicial.
        EditorSceneManager.OpenScene(ScenesPath + "/Bootstrap.unity");

        Debug.Log("[Setup Liga] Setup completo: 20 FighterData, 4 PerkData, 7 StoryNode, " +
            "20 prefabs de luchador, 1 prefab de botón de diálogo y 7 escenas en Build Settings. " +
            "Pulsa Play desde Bootstrap. Lee Assets/_Project/SETUP.md para los pasos a mano.");
    }

    // ================================================================
    // ScriptableObjects
    // ================================================================
    static FighterData CreateFighter(string id, int maxHealth, int fuerza, int tecnica, int aguante)
    {
        FighterData data = GetOrCreateSO<FighterData>(FightersPath + "/" + id + ".asset");
        data.fighterId = id;
        data.displayName = id;
        data.maxHealth = maxHealth;
        data.fuerza = fuerza;
        data.tecnica = tecnica;
        data.aguante = aguante;
        // animatorController queda en null: todavía no existen
        // AnimatorControllers en el proyecto (ver SETUP.md).
        EditorUtility.SetDirty(data);
        return data;
    }

    static PerkData CreatePerk(string perkId, string nombre, string descripcion)
    {
        PerkData perk = GetOrCreateSO<PerkData>(PerksPath + "/" + perkId + ".asset");
        perk.perkId = perkId;
        perk.nombre = nombre;
        perk.descripcion = descripcion;
        EditorUtility.SetDirty(perk);
        return perk;
    }

    static StoryNode CreateNode(string nodeId, string speakerId, string portraitPath,
        string text, params StoryChoice[] choices)
    {
        StoryNode node = GetOrCreateSO<StoryNode>(NodesPath + "/" + nodeId + ".asset");
        node.nodeId = nodeId;
        node.speakerId = speakerId;
        node.speakerPortrait = LoadSprite(portraitPath);
        node.dialogueText = text;
        node.choices = new List<StoryChoice>(choices);
        EditorUtility.SetDirty(node);
        return node;
    }

    static StoryChoice Choice(string buttonText, string nextNodeId,
        string flagToSet = "", string perkToUnlock = "")
    {
        return new StoryChoice
        {
            buttonText = buttonText,
            nextNodeId = nextNodeId,
            flagToSet = flagToSet,
            requiredFlag = "",
            perkToUnlock = perkToUnlock,
            requiredPerk = ""
        };
    }

    static T GetOrCreateSO<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    // ================================================================
    // Prefabs
    // ================================================================
    static GameObject CreateFighterPrefab(FighterData data, string idleSpritePath)
    {
        string prefabPath = FighterPrefabsPath + "/" + data.fighterId + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            AssetDatabase.DeleteAsset(prefabPath);

        GameObject go = new GameObject(data.fighterId);

        // Sprite (la hoja idle completa como placeholder; hay que
        // cortarla en el Sprite Editor, ver SETUP.md).
        // Cada luchador lleva su propio arte, sin tinte.
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(idleSpritePath);
        sr.color = Color.white;
        sr.sortingOrder = 0;

        // Rigidbody2D: Dynamic, sin rotación, gravedad 3 (según README).
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.gravityScale = 4f;

        // Hurtbox del cuerpo (el tag Hurtbox lo crea EnsureTag al inicio).
        CapsuleCollider2D hurtbox = go.AddComponent<CapsuleCollider2D>();
        hurtbox.size = new Vector2(0.8f, 1.8f);
        hurtbox.direction = CapsuleDirection2D.Vertical;

        // Animator (lo exige FighterController con RequireComponent).
        Animator animator = go.AddComponent<Animator>();

        // GroundCheck: FighterController lo usa en Update con
        // Physics2D.OverlapCircle, no puede ser null.
        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(go.transform);
        groundCheck.transform.localPosition = new Vector3(0f, -0.95f, 0f);

        // FighterController (RequireComponent ya añadió Rigidbody2D
        // y Animator, aquí los reutilizamos).
        FighterController fighter = go.AddComponent<FighterController>();
        fighter.data = data;
        SerializedObject fighterSO = new SerializedObject(fighter);
        fighterSO.FindProperty("rb").objectReferenceValue = rb;
        fighterSO.FindProperty("animator").objectReferenceValue = animator;
        fighterSO.FindProperty("groundCheck").objectReferenceValue = groundCheck.transform;
        // Suelo en la capa Default (el Ground de la escena Battle).
        fighterSO.FindProperty("groundLayer").intValue = LayerMask.GetMask("Default");
        fighterSO.ApplyModifiedProperties();

        // AttackHitbox: hijo con BoxCollider2D IsTrigger apagado.
        // HitboxManager lo enciende solo con Animation Events.
        GameObject hitboxGO = new GameObject("AttackHitbox");
        hitboxGO.transform.SetParent(go.transform);
        hitboxGO.transform.localPosition = new Vector3(0.8f, 0.2f, 0f);
        BoxCollider2D hitbox = hitboxGO.AddComponent<BoxCollider2D>();
        hitbox.size = new Vector2(1.2f, 0.8f);
        hitbox.isTrigger = true;
        hitbox.enabled = false;
        HitboxManager hitboxManager = hitboxGO.AddComponent<HitboxManager>();
        SerializedObject hitboxSO = new SerializedObject(hitboxManager);
        hitboxSO.FindProperty("owner").objectReferenceValue = fighter;
        hitboxSO.FindProperty("attackHitbox").objectReferenceValue = hitbox;
        hitboxSO.ApplyModifiedProperties();

        go.tag = "Hurtbox";

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        // El prefab queda asignado al FighterData (lo usa BattleManager
        // en SpawnFighter con data.prefab).
        // Se recarga el asset desde disco en vez de usar 'data' directamente:
        // si el setup se corrió antes en Play mode, la referencia en memoria
        // puede quedar destruida (MissingReferenceException) y abortar
        // el setup antes de crear las escenas.
        FighterData fresh = AssetDatabase.LoadAssetAtPath<FighterData>(
            FightersPath + "/" + data.fighterId + ".asset");
        if (fresh != null)
        {
            fresh.prefab = prefab;
            // Controller propio (Setup Animaciones debe correrse
            // antes que Setup Completo para que exista).
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                $"Assets/_Project/Animations/{data.fighterId}/{data.fighterId}.controller");
            if (controller != null) fresh.animatorController = controller;
            else Debug.LogWarning($"[Setup Liga] Sin AnimatorController para {data.fighterId}. Corre Setup Animaciones primero.");
            // Retrato para el selector: el primer frame de la hoja
            // idle de cada uno, igual para los 20, para que no se
            // vean 3 retratos grandes y 17 sprites pequeños.
            fresh.portrait = LoadIdleFrame0(idleSpritePath);
            EditorUtility.SetDirty(fresh);
        }
        else
        {
            Debug.LogWarning("[Setup Liga] No se pudo recargar FighterData " + data.fighterId + " para asignar el prefab.");
        }
        return prefab;
    }

    // DialogueUI instancia choiceButtonPrefab en tiempo de ejecución
    // (DialogueUI.ShowNode), así que el botón tiene que ser un prefab
    // de verdad: si fuera un objeto de la escena, ShowNode lo destruiría
    // al limpiar choicesParent en el primer nodo.
    static Button CreateChoiceButtonPrefab()
    {
        string path = UiPrefabsPath + "/ChoiceButton.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            AssetDatabase.DeleteAsset(path);

        GameObject go = new GameObject("ChoiceButton", typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300f, 60f);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite("Assets/_Project/UI/ui_button_normal.png");
        img.color = img.sprite == null
            ? new Color(0.6f, 0.15f, 0.15f, 1f)
            : Color.white;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        CreateText(go.transform, "Text", "Opción", 24,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Button>();
    }

    // ================================================================
    // Escenas
    // ================================================================
    static void BuildBootstrap(List<FighterData> party, List<StoryNode> nodes)
    {
        DeleteSceneIfExists("Bootstrap");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject managers = new GameObject("Managers");
        GameManager gm = managers.AddComponent<GameManager>();
        StoryManager sm = managers.AddComponent<StoryManager>();
        // Carga MainMenu al arrancar, si no Bootstrap se queda vacío.
        managers.AddComponent<BootstrapLoader>();
        // No se añade AudioManager: no existe en el proyecto.
        // SaveSystem es una clase estática y no necesita componente.

        // allFighters y allNodes son privados con [SerializeField].
        SerializedObject gmSO = new SerializedObject(gm);
        SetSerializedObjectList(gmSO, "allFighters", party.ConvertAll(f => (Object)f));
        SerializedObject smSO = new SerializedObject(sm);
        SetSerializedObjectList(smSO, "allNodes", nodes.ConvertAll(n => (Object)n));

        CreateCamera();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/Bootstrap.unity");
    }

    static void BuildMainMenu()
    {
        DeleteSceneIfExists("MainMenu");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();
        CreateFullscreenImage(canvas.transform, "Background",
            "Assets/_Project/Backgrounds/bg_mainmenu.png");
        CreateText(canvas.transform, "Title", "LIGA DE LAS CENIZAS", 64,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -100f), new Vector2(1400f, 90f));
        CreateText(canvas.transform, "Subtitle",
            "Fighting 2D por equipos - Historia con decisiones", 24,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -160f), new Vector2(1000f, 40f));

        GameObject uiGO = new GameObject("MainMenuUI");
        MainMenuUI menuUI = uiGO.AddComponent<MainMenuUI>();

        Button btnNew = CreateButton(canvas.transform, "ButtonNewGame", "Nueva partida",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 30f), new Vector2(340f, 64f));
        UnityEventTools.AddPersistentListener(btnNew.onClick, menuUI.OnNewGame);
        EditorUtility.SetDirty(btnNew.gameObject);

        Button btnContinue = CreateButton(canvas.transform, "ButtonContinue", "Continuar",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -50f), new Vector2(340f, 64f));
        UnityEventTools.AddPersistentListener(btnContinue.onClick, menuUI.OnContinue);
        EditorUtility.SetDirty(btnContinue.gameObject);

        Button btnQuit = CreateButton(canvas.transform, "ButtonQuit", "Salir",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -130f), new Vector2(340f, 64f));
        UnityEventTools.AddPersistentListener(btnQuit.onClick, menuUI.OnQuit);
        EditorUtility.SetDirty(btnQuit.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/MainMenu.unity");
    }

    static void BuildWorldMap()
    {
        DeleteSceneIfExists("WorldMap");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();
        CreateFullscreenImage(canvas.transform, "Background",
            "Assets/_Project/Backgrounds/bg_worldmap.png");
        CreateText(canvas.transform, "Title", "MAPA", 56,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -80f), new Vector2(600f, 80f));
        CreateText(canvas.transform, "Hint", "Elige un nodo para continuar la historia", 22,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 40f), new Vector2(800f, 36f));

        GameObject mapGO = new GameObject("MapUI");
        MapUI mapUI = mapGO.AddComponent<MapUI>();

        Button btnIntro = CreateButton(canvas.transform, "NodeIntro02", "Intro 02",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-420f, 0f), new Vector2(320f, 80f));
        Button btnDecision = CreateButton(canvas.transform, "NodeDecision", "Decisión del rival",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(320f, 80f));
        Button btnBattle = CreateButton(canvas.transform, "NodeBattle", "Batalla",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(420f, 0f), new Vector2(320f, 80f));

        // MapUI.nodes es privado con [SerializeField]: se rellena con
        // SerializedObject. MapUI.Start conecta cada botón con su
        // nodo y los muestra u oculta según el flag.
        SerializedObject mapSO = new SerializedObject(mapUI);
        SerializedProperty nodesProp = mapSO.FindProperty("nodes");
        nodesProp.arraySize = 3;
        SetMapNode(nodesProp, 0, "Intro_02", "", btnIntro.gameObject, false);
        SetMapNode(nodesProp, 1, "Decision_Rival", "Llego_A_La_Arena", btnDecision.gameObject, false);
        SetMapNode(nodesProp, 2, "Decision_Rival", "Llego_A_La_Arena", btnBattle.gameObject, true);
        mapSO.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/WorldMap.unity");
    }

    static void BuildDialogue(Button choiceButtonPrefab)
    {
        DeleteSceneIfExists("Dialogue");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();
        CreateFullscreenImage(canvas.transform, "Background",
            "Assets/_Project/Backgrounds/bg_arena_dia.png");

        // Panel de diálogo abajo (ui_dialogue_panel).
        GameObject panelGO = new GameObject("DialoguePanel", typeof(RectTransform));
        panelGO.transform.SetParent(canvas.transform, false);
        RectTransform panelRT = panelGO.GetComponent<RectTransform>();
        SetRect(panelRT, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 130f), new Vector2(0f, 260f));
        Image panelImg = panelGO.AddComponent<Image>();
        panelImg.sprite = LoadSprite("Assets/_Project/UI/ui_dialogue_panel.png");
        panelImg.color = panelImg.sprite == null
            ? new Color(0.1f, 0.1f, 0.15f, 0.9f)
            : Color.white;

        // Marco del retrato + retrato (lo asigna DialogueUI en ShowNode).
        Image frameImg = CreateImage(panelGO.transform, "PortraitFrame",
            "Assets/_Project/UI/ui_portrait_frame.png",
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(120f, 0f), new Vector2(190f, 190f));
        frameImg.preserveAspect = true;
        Image portraitImg = CreateImage(panelGO.transform, "SpeakerPortrait", null,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(120f, 0f), new Vector2(170f, 170f));
        portraitImg.preserveAspect = true;

        TextMeshProUGUI speakerText = CreateText(panelGO.transform, "SpeakerText", "", 28,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(250f, -35f), new Vector2(500f, 40f),
            TextAlignmentOptions.Left);
        TextMeshProUGUI dialogueText = CreateText(panelGO.transform, "DialogueText", "", 24,
            new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(140f, -30f), new Vector2(-280f, -80f),
            TextAlignmentOptions.TopLeft);

        // Contenedor de las opciones (lo rellena DialogueUI.ShowNode).
        GameObject choicesGO = new GameObject("Choices", typeof(RectTransform));
        choicesGO.transform.SetParent(canvas.transform, false);
        RectTransform choicesRT = choicesGO.GetComponent<RectTransform>();
        SetRect(choicesRT, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-170f, 0f), new Vector2(320f, 220f));
        VerticalLayoutGroup layout = choicesGO.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 10f;

        GameObject dialogueGO = new GameObject("DialogueUI");
        dialogueGO.transform.SetParent(canvas.transform, false);
        DialogueUI dialogueUI = dialogueGO.AddComponent<DialogueUI>();
        SerializedObject dialogueSO = new SerializedObject(dialogueUI);
        dialogueSO.Update();
        dialogueSO.FindProperty("speakerText").objectReferenceValue = speakerText;
        dialogueSO.FindProperty("dialogueText").objectReferenceValue = dialogueText;
        dialogueSO.FindProperty("speakerPortrait").objectReferenceValue = portraitImg;
        dialogueSO.FindProperty("choicesParent").objectReferenceValue = choicesGO.transform;
        dialogueSO.FindProperty("choiceButtonPrefab").objectReferenceValue = choiceButtonPrefab;
        SerializedProperty portraitsProp = dialogueSO.FindProperty("portraits");
        portraitsProp.arraySize = 3;
        SetPortrait(portraitsProp, 0, "Kael", "Assets/_Project/Portraits/kael_neutral.png");
        SetPortrait(portraitsProp, 1, "Mira", "Assets/_Project/Portraits/mira_neutral.png");
        SetPortrait(portraitsProp, 2, "Ren", "Assets/_Project/Portraits/ren_neutral.png");
        dialogueSO.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/Dialogue.unity");
    }

    static void BuildCharacterSelect()
    {
        DeleteSceneIfExists("CharacterSelect");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();
        CreateFullscreenImage(canvas.transform, "Background",
            "Assets/_Project/Backgrounds/bg_teamselect.png");
        CreateText(canvas.transform, "Title", "ELIGE TU EQUIPO", 56,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -80f), new Vector2(900f, 80f));

        // Parrilla de 5x4: CharacterSelect crea los 20 botones en
        // runtime con los FighterData de Resources.
        GameObject gridGO = new GameObject("Grid", typeof(RectTransform));
        gridGO.transform.SetParent(canvas.transform, false);
        RectTransform gridRT = gridGO.GetComponent<RectTransform>();
        SetRect(gridRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 60f), new Vector2(1000f, 560f));
        GridLayoutGroup grid = gridGO.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(180f, 130f);
        grid.spacing = new Vector2(10f, 10f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.MiddleCenter;

        TextMeshProUGUI slotsText = CreateText(canvas.transform, "SlotsText", "", 28,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 200f), new Vector2(1100f, 40f));
        TextMeshProUGUI infoText = CreateText(canvas.transform, "InfoText",
            "Toca un luchador para ver sus stats. Elige 3 en orden.", 22,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 150f), new Vector2(1100f, 32f));
        Button fightButton = CreateButton(canvas.transform, "ButtonFight", "¡A LUCHAR!",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(200f, 70f), new Vector2(320f, 64f));
        Button backButton = CreateButton(canvas.transform, "ButtonBack", "Atrás",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-200f, 70f), new Vector2(320f, 64f));

        GameObject csGO = new GameObject("CharacterSelect");
        CharacterSelect cs = csGO.AddComponent<CharacterSelect>();
        SerializedObject csSO = new SerializedObject(cs);
        csSO.FindProperty("gridParent").objectReferenceValue = gridGO.transform;
        csSO.FindProperty("slotsText").objectReferenceValue = slotsText;
        csSO.FindProperty("infoText").objectReferenceValue = infoText;
        csSO.FindProperty("fightButton").objectReferenceValue = fightButton;
        csSO.FindProperty("backButton").objectReferenceValue = backButton;
        csSO.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/CharacterSelect.unity");
    }

    static void BuildBattle(FighterData kael, FighterData mira, FighterData ren)
    {
        DeleteSceneIfExists("Battle");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();

        // Fondo de la arena (SpriteRenderer, detrás de los luchadores).
        GameObject bgGO = new GameObject("Background");
        SpriteRenderer bgSR = bgGO.AddComponent<SpriteRenderer>();
        bgSR.sprite = LoadSprite("Assets/_Project/Backgrounds/bg_arena_dia.png");
        bgSR.sortingOrder = -10;
        bgGO.transform.position = new Vector3(0f, 0f, 10f);

        // Suelo invisible: BoxCollider2D en la capa Default.
        // Su parte superior queda en y = -2. Los luchadores aparecen
        // en y = -1 y caen 0.1 hasta apoyar los pies.
        GameObject groundGO = new GameObject("Ground");
        BoxCollider2D ground = groundGO.AddComponent<BoxCollider2D>();
        ground.size = new Vector2(20f, 1f);
        groundGO.transform.position = new Vector3(0f, -2.5f, 0f);

        // Spawns.
        GameObject spawnP1 = new GameObject("SpawnP1");
        spawnP1.transform.position = new Vector3(-3f, -1f, 0f);
        GameObject spawnP2 = new GameObject("SpawnP2");
        spawnP2.transform.position = new Vector3(3f, -1f, 0f);

        // BattleManager: Start() llama a InitBattle(), que usa
        // GameManager.currentParty si existe y si no, playerTeam.
        GameObject battleGO = new GameObject("BattleManager");
        BattleManager battle = battleGO.AddComponent<BattleManager>();
        SerializedObject battleSO = new SerializedObject(battle);
        battleSO.FindProperty("spawnP1").objectReferenceValue = spawnP1.transform;
        battleSO.FindProperty("spawnP2").objectReferenceValue = spawnP2.transform;
        SerializedProperty playerTeam = battleSO.FindProperty("playerTeam");
        playerTeam.arraySize = 3;
        playerTeam.GetArrayElementAtIndex(0).objectReferenceValue = kael;
        playerTeam.GetArrayElementAtIndex(1).objectReferenceValue = mira;
        playerTeam.GetArrayElementAtIndex(2).objectReferenceValue = ren;
        SerializedProperty enemyTeam = battleSO.FindProperty("enemyTeam");
        enemyTeam.arraySize = 3;
        enemyTeam.GetArrayElementAtIndex(0).objectReferenceValue = ren;
        enemyTeam.GetArrayElementAtIndex(1).objectReferenceValue = mira;
        enemyTeam.GetArrayElementAtIndex(2).objectReferenceValue = kael;
        battleSO.ApplyModifiedProperties();

        // HUD.
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();

        Slider healthP1 = CreateSlider(canvas.transform, "HealthBarP1",
            "Assets/_Project/UI/ui_healthbar_bg.png",
            "Assets/_Project/UI/ui_healthbar_fill.png",
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(230f, -45f), new Vector2(420f, 32f),
            0f, 1000f, 1000f);
        Slider healthP2 = CreateSlider(canvas.transform, "HealthBarP2",
            "Assets/_Project/UI/ui_healthbar_bg.png",
            "Assets/_Project/UI/ui_healthbar_fill.png",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-230f, -45f), new Vector2(420f, 32f),
            0f, 1000f, 1000f);
        TextMeshProUGUI superP1 = CreateText(canvas.transform, "SuperBarsP1", "○○○", 24,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(230f, -85f), new Vector2(200f, 30f),
            TextAlignmentOptions.Left);
        TextMeshProUGUI superP2 = CreateText(canvas.transform, "SuperBarsP2", "○○○", 24,
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-230f, -85f), new Vector2(200f, 30f),
            TextAlignmentOptions.Right);
        Slider ashP1 = CreateSlider(canvas.transform, "AshBarP1",
            "Assets/_Project/UI/ui_ashbar_bg.png",
            "Assets/_Project/UI/ui_ashbar_fill.png",
            new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(230f, 45f), new Vector2(320f, 22f),
            0f, 1f, 0f);
        // La barra de abajo es la azul de asistencia: 6 golpes = 1 carga.
        var ashFill = ashP1.fillRect != null ? ashP1.fillRect.GetComponent<UnityEngine.UI.Image>() : null;
        if (ashFill != null) ashFill.color = new Color(0.2f, 0.5f, 1f, 1f);
        TextMeshProUGUI assistTextP1 = CreateText(canvas.transform, "AssistTextP1", "Asistencia ●○○", 20,
            new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(230f, 75f), new Vector2(320f, 28f),
            TextAlignmentOptions.Left);
        Image teamSuperIcon = CreateImage(canvas.transform, "TeamSuperIcon",
            "Assets/_Project/UI/ui_perk_super.png",
            new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(70f, 45f), new Vector2(64f, 64f));
        teamSuperIcon.preserveAspect = true;
        teamSuperIcon.gameObject.SetActive(false);
        TextMeshProUGUI timerText = CreateText(canvas.transform, "TimerText", "99", 36,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -45f), new Vector2(120f, 44f));
        TextMeshProUGUI roundText = CreateText(canvas.transform, "RoundText", "ROUND 1", 24,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -90f), new Vector2(240f, 32f));
        // Texto grande de final estilo KOF: K.O., VICTORIA, DERROTA.
        TextMeshProUGUI koText = CreateText(canvas.transform, "KOText", "", 72,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 80f), new Vector2(600f, 100f));
        koText.gameObject.SetActive(false);
        CreateText(canvas.transform, "HintText",
            "P1: A/D moverse - W saltar - S agacharse - J puño - U patada - I Advance Strike - K activar apoyo - P poder - L Asistencia", 20,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 25f), new Vector2(1100f, 28f));

        // BattleHUD existe con sus barras asignadas, pero BattleManager
        // no lo referencia en el código actual: el HUD no se actualiza
        // solo. Ver SETUP.md, paso manual.
        GameObject hudGO = canvas.gameObject;
        BattleHUD hud = hudGO.AddComponent<BattleHUD>();
        SerializedObject hudSO = new SerializedObject(hud);
        hudSO.FindProperty("healthBarP1").objectReferenceValue = healthP1;
        hudSO.FindProperty("superBarsTextP1").objectReferenceValue = superP1;
        hudSO.FindProperty("ashBarP1").objectReferenceValue = ashP1;
        hudSO.FindProperty("assistBarP1").objectReferenceValue = ashP1;
        hudSO.FindProperty("assistTextP1").objectReferenceValue = assistTextP1;
        hudSO.FindProperty("teamSuperIconP1").objectReferenceValue = teamSuperIcon.gameObject;
        hudSO.FindProperty("healthBarP2").objectReferenceValue = healthP2;
        hudSO.FindProperty("superBarsTextP2").objectReferenceValue = superP2;
        hudSO.FindProperty("timerText").objectReferenceValue = timerText;
        hudSO.FindProperty("roundText").objectReferenceValue = roundText;
        hudSO.FindProperty("koText").objectReferenceValue = koText;
        hudSO.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/Battle.unity");
    }

    static void BuildResults()
    {
        DeleteSceneIfExists("Results");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        Canvas canvas = CreateCanvas("Canvas");
        CreateEventSystem();
        CreateFullscreenImage(canvas.transform, "Background",
            "Assets/_Project/Backgrounds/bg_results.png");
        CreateText(canvas.transform, "Title", "RESULTADOS", 56,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -120f), new Vector2(800f, 80f));
        CreateText(canvas.transform, "ResultText",
            "Fin del combate. Vuelve al mapa para seguir la historia.", 24,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 40f), new Vector2(1000f, 40f));

        // Reutiliza MainMenuUI.OnContinue (sin parámetros): carga el
        // guardado y vuelve a WorldMap.
        GameObject resultsGO = new GameObject("ResultsUI");
        MainMenuUI menuUI = resultsGO.AddComponent<MainMenuUI>();
        Button btnBack = CreateButton(canvas.transform, "ButtonBackToMap", "Volver al mapa",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -60f), new Vector2(320f, 64f));
        UnityEventTools.AddPersistentListener(btnBack.onClick, menuUI.OnContinue);
        EditorUtility.SetDirty(btnBack.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenesPath + "/Results.unity");
    }

    // ================================================================
    // Utilidades de UI / escenas
    // ================================================================
    static Canvas CreateCanvas(string name)
    {
        GameObject go = new GameObject(name,
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static void CreateEventSystem()
    {
        new GameObject("EventSystem",
            typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static Camera CreateCamera()
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3.5f;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
        go.transform.position = new Vector3(0f, 0f, -10f);
        return cam;
    }

    static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
    }

    static Image CreateFullscreenImage(Transform parent, string name, string spritePath)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite(spritePath);
        img.color = img.sprite == null
            ? new Color(0.08f, 0.08f, 0.12f, 1f)
            : Color.white;
        img.preserveAspect = false;
        return img;
    }

    static Image CreateImage(Transform parent, string name, string spritePath,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, anchorMin, anchorMax, anchoredPosition, sizeDelta);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite(spritePath);
        img.color = img.sprite == null
            ? new Color(0.15f, 0.15f, 0.15f, 1f)
            : Color.white;
        return img;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text,
        int fontSize, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 sizeDelta,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, anchorMin, anchorMax, anchoredPosition, sizeDelta);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        return tmp;
    }

    static Button CreateButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta,
        string imageSpritePath = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, anchorMin, anchorMax, anchoredPosition, sizeDelta);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite(imageSpritePath ?? "Assets/_Project/UI/ui_button_normal.png");
        img.color = img.sprite == null
            ? new Color(0.6f, 0.15f, 0.15f, 1f)
            : Color.white;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        CreateText(go.transform, "Text", label, 28,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return btn;
    }

    static Slider CreateSlider(Transform parent, string name,
        string bgSpritePath, string fillSpritePath,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta,
        float minValue, float maxValue, float value)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        SetRect(rt, anchorMin, anchorMax, anchoredPosition, sizeDelta);
        Image bg = go.AddComponent<Image>();
        bg.sprite = LoadSprite(bgSpritePath);
        bg.color = bg.sprite == null
            ? new Color(0.15f, 0.15f, 0.15f, 1f)
            : Color.white;
        Slider slider = go.AddComponent<Slider>();
        slider.minValue = minValue;
        slider.maxValue = maxValue;
        slider.value = value;
        slider.targetGraphic = bg;

        GameObject fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(go.transform, false);
        RectTransform fillAreaRT = fillAreaGO.GetComponent<RectTransform>();
        SetRect(fillAreaRT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
        fillGO.transform.SetParent(fillAreaGO.transform, false);
        RectTransform fillRT = fillGO.GetComponent<RectTransform>();
        SetRect(fillRT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImg = fillGO.AddComponent<Image>();
        fillImg.sprite = LoadSprite(fillSpritePath);
        fillImg.color = fillImg.sprite == null
            ? new Color(0.8f, 0.2f, 0.2f, 1f)
            : Color.white;
        slider.fillRect = fillRT;
        return slider;
    }

    // ================================================================
    // Utilidades de assets
    // ================================================================
    static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        // Los PNG llegaron como Texture Type Default (no Sprite),
        // así que LoadAssetAtPath<Sprite> devolvía null y los
        // prefabs quedaban invisibles. Se corrige el import aquí.
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            // Solo los sprites de luchadores van a 32 PPU: 64px por
            // frame = personaje de 2 unidades de alto. Fondos, UI y
            // retratos se quedan con su PPU para no deformarlos.
            bool isFighterSprite = path.Contains("/Sprites/");
            if (isFighterSprite && importer.spritePixelsPerUnit != 32f)
                importer.spritePixelsPerUnit = 32f;
            if (importer.textureType != TextureImporterType.Sprite)
                importer.textureType = TextureImporterType.Sprite;
            if (importer.spriteImportMode == SpriteImportMode.None)
                importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            // Hoja cortada en Multiple: el primer frame es el sprite.
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is Sprite s) { sprite = s; break; }
            }
        }
        if (sprite == null)
        {
            Debug.LogWarning("[Setup Liga] No se encontró el sprite en " + path +
                ". Se deja en null; revisa que el PNG esté importado en el proyecto.");
        }
        return sprite;
    }

    // Primer frame de una hoja idle ya cortada (Setup Animaciones):
    // sirve de retrato para el selector de personajes.
    static Sprite LoadIdleFrame0(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (obj is Sprite s && s.name == "frame_0") return s;
        }
        return LoadSprite(path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    static void EnsureTag(string tag)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/TagManager.asset"));
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    static void SetSerializedObjectList(SerializedObject so, string propertyName,
        List<Object> values)
    {
        so.Update();
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning("[Setup Liga] No se encontró la propiedad " + propertyName + ".");
            return;
        }
        prop.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }

    static void SetMapNode(SerializedProperty nodesProp, int index,
        string nodeId, string requiredFlag, GameObject buttonObject, bool isBattle)
    {
        SerializedProperty el = nodesProp.GetArrayElementAtIndex(index);
        el.FindPropertyRelative("nodeId").stringValue = nodeId;
        el.FindPropertyRelative("requiredFlag").stringValue = requiredFlag;
        el.FindPropertyRelative("buttonObject").objectReferenceValue = buttonObject;
        el.FindPropertyRelative("isBattle").boolValue = isBattle;
    }

    static void SetPortrait(SerializedProperty portraitsProp, int index,
        string speakerId, string spritePath)
    {
        SerializedProperty el = portraitsProp.GetArrayElementAtIndex(index);
        el.FindPropertyRelative("speakerId").stringValue = speakerId;
        el.FindPropertyRelative("portrait").objectReferenceValue = LoadSprite(spritePath);
    }

    static void DeleteSceneIfExists(string sceneName)
    {
        string path = ScenesPath + "/" + sceneName + ".unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }
}
