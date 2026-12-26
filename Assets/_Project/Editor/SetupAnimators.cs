// SetupAnimators.cs
// Script de Editor para "Liga de las Cenizas" (Unity 6, URP 2D).
//
// Menú: Liga de las Cenizas > Setup Animaciones
//
// Cierra el pendiente manual #2 y #3 de SETUP.md:
//   1. Corta los spritesheets de Kael, Mira y Ren en el Sprite Editor
//      (Sprite Mode: Multiple, celdas de 64x64 en una sola fila, pivote
//      en los pies: x = 28/64, y = 4/64, igual que los generadores .py).
//   2. Crea los AnimationClips desde esos frames.
//   3. Crea un AnimatorController por luchador con los parámetros que
//      usan FighterController y BattleManager:
//        Speed (float), IsGrounded (bool),
//        LightAttack, Jump, TeamSuper, Hurt, KO, AssistAttack (triggers)
//      Estados: Idle, Walk, LightAttack, Hurt, KO, Jump, TeamSuper,
//      AssistAttack. Jump reutiliza el primer frame de idle y
//      AssistAttack el clip de ataque ligero (no hay hojas propias).
//   4. Asigna cada controller al FighterData correspondiente.
//
// No toca Setup Completo ni las escenas: es aditivo y se puede correr
// las veces que haga falta. Si un PNG no existe, avisa y sigue sin él.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SetupAnimators
{
    const string AnimationsPath = "Assets/_Project/Animations";
    const string FightersDataPath = "Assets/Resources/Fighters";
    const string FightersDataPathOld = "Assets/_Project/ScriptableObjects/Fighters";
    const int Cell = 64;

    static readonly string[] FighterNames = { "Kael", "Mira", "Ren", "Yuna", "Dante", "Sombra", "Luna", "Brax", "Nia", "Kuro", "Aria", "Volkan", "Ivy", "Rex", "Saya", "Orion", "Vera", "Ash", "Ember", "Titan" };

    // Hoja -> nombre del estado. Sufijos tal cual están en Sprites/<Luchador>/.
    static readonly (string suffix, string state, int fps, bool loop)[] Sheets =
    {
        ("_idle_sheet",        "Idle",        8,  true),
        ("_walk_sheet",        "Walk",        10, true),
        ("_light_attack_sheet","LightAttack", 12, false),
        // La patada usa su propia hoja: pierna extendida con el pie
        // en la punta. La hoja de ataque pesado es un puñetazo con
        // arco, no una patada, por eso ya no se usa para Kick.
        ("_kick_sheet",        "Kick",        10, false),
        ("_block_sheet",       "Block",       8,  false),
        ("_hit_sheet",         "Hurt",        10, false),
        ("_ko_sheet",          "KO",          8,  false),
        ("_super_sheet",       "TeamSuper",   12, false),
        ("_special_sheet",     "AssistAttack",12, false),
        ("_victory_sheet",     "Victory",     8,  false),
        // Agachado real: pose dibujada con rodillas dobladas, ya no
        // se aplasta la imagen con scaleY.
        ("_crouch_sheet",        "Crouch",       6,  true),
        ("_crouch_attack_sheet", "CrouchAttack", 12, false),
        ("_crouch_kick_sheet",   "CrouchKick",   10, false),
    };

    [MenuItem("Liga de las Cenizas/Setup Animaciones")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder(AnimationsPath))
            AssetDatabase.CreateFolder("Assets/_Project", "Animations");

        foreach (string fighter in FighterNames)
        {
            string prefix = fighter.ToLowerInvariant();
            string folder = $"{AnimationsPath}/{fighter}";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(AnimationsPath, fighter);

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var sheet in Sheets)
            {
                string path = $"Assets/_Project/Sprites/{fighter}/{prefix}{sheet.suffix}.png";
                AnimationClip clip = BuildClip(path, folder, fighter, sheet.state, sheet.fps, sheet.loop);
                if (clip != null) clips[sheet.state] = clip;
            }

            if (clips.Count == 0)
            {
                Debug.LogWarning($"[Setup Liga] {fighter}: sin clips, se salta el controller.");
                continue;
            }

            // Jump no tiene hoja propia: reutiliza el primer frame de idle.
            if (!clips.ContainsKey("Jump") && clips.TryGetValue("Idle", out var idle))
                clips["Jump"] = idle;
            // Patada, ataques agachados y en el aire reutilizan los
            // clips de puño y patada si no hay hoja propia.
            if (!clips.ContainsKey("Kick") && clips.TryGetValue("LightAttack", out var light2))
                clips["Kick"] = light2;

            AnimatorController controller = BuildController(folder, fighter, clips);
            AssignToFighterData(fighter, controller);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Setup Liga] Animaciones listas. Prueba Play desde Bootstrap.");
    }

    // Corta la hoja en celdas de 64px y crea el clip con esos frames.
    static AnimationClip BuildClip(string sheetPath, string folder, string fighter,
                                   string state, int fps, bool loop)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
        if (tex == null)
        {
            Debug.LogWarning($"[Setup Liga] Falta {sheetPath}, se salta {state}.");
            return null;
        }

        SliceSheet(sheetPath, tex.width / Cell);

        string clipPath = $"{folder}/{fighter}_{state}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip { name = $"{fighter}_{state}", frameRate = fps };
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        var binding = new EditorCurveBinding
        {
            path = "",
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite",
        };
        var keys = new ObjectReferenceKeyframe[tex.width / Cell];
        Object[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        var frames = new List<Sprite>();
        foreach (Object o in sprites)
            if (o is Sprite s) frames.Add(s);
        frames.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));

        for (int i = 0; i < keys.Length && i < frames.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / (float)fps, value = frames[i] };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        if (loop)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Sprite Mode: Multiple con un SpriteRect por celda de 64x64.
    // En Unity 6, TextureImporter.spritesheet está obsoleto y
    // SpriteMetaData.alignment ya no acepta el enum: se usa
    // ISpriteEditorDataProvider.
    static void SliceSheet(string path, int frames)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null || frames <= 0) return;

        // Las hojas llegaron como Texture Type Default, no Sprite:
        // sin esto el corte no se aplica y el prefab queda invisible.
        // 32 PPU: cada frame de 64px mide 2 unidades de alto.
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        if (importer.spritePixelsPerUnit != 32f)
        {
            importer.spritePixelsPerUnit = 32f;
            importer.SaveAndReimport();
        }
        // Suavizado bilinear: el luchador se ve pintado y no con el
        // pixel duro de antes al escalar en pantalla.
        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        var factory = new SpriteDataProviderFactories();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) return;
        provider.InitSpriteEditorDataProvider();

        importer.spriteImportMode = SpriteImportMode.Multiple;
        var existing = provider.GetSpriteRects();
        if (existing != null && existing.Length == frames) return;

        var rects = new List<SpriteRect>();
        for (int i = 0; i < frames; i++)
        {
            rects.Add(new SpriteRect
            {
                name = $"frame_{i}",
                rect = new Rect(i * Cell, 0, Cell, Cell),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(28f / Cell, 4f / Cell),
                border = Vector4.zero,
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();
    }

    static AnimatorController BuildController(string folder, string fighter,
                                              Dictionary<string, AnimationClip> clips)
    {
        string path = $"{folder}/{fighter}.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.name = fighter;

        // Limpiar lo de corridas anteriores: cada corrida de Setup
        // Animaciones agregaba estados y transiciones encima de los
        // viejos, y con varias corridas el juego se hacía lento.
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        sm.anyStateTransitions = new AnimatorStateTransition[0];
        sm.entryTransitions = new AnimatorTransition[0];
        sm.states = new ChildAnimatorState[0];
        controller.parameters = new AnimatorControllerParameter[0];

        AddParam(controller, "Speed", AnimatorControllerParameterType.Float);
        AddParam(controller, "IsGrounded", AnimatorControllerParameterType.Bool);
        AddParam(controller, "IsCrouching", AnimatorControllerParameterType.Bool);
        foreach (string t in new[] { "LightAttack", "Kick", "AirAttack", "AirKick", "CrouchAttack", "CrouchKick", "Jump", "TeamSuper", "Hurt", "KO", "AssistAttack", "Block", "Victory" })
            AddParam(controller, t, AnimatorControllerParameterType.Trigger);

        var states = new Dictionary<string, AnimatorState>();
        foreach (var kv in clips)
        {
            AnimatorState st = sm.AddState(kv.Key);
            st.motion = kv.Value;
            states[kv.Key] = st;
        }
        // Patada: no hay hoja propia, reutiliza el clip de puño.
        if (!states.ContainsKey("Kick") && clips.TryGetValue("LightAttack", out var lightClip))
        {
            AnimatorState kickSt = sm.AddState("Kick");
            kickSt.motion = lightClip;
            states["Kick"] = kickSt;
        }
        // Ataques en el aire reutilizan puño/patada. Los agachados
        // ya tienen hoja propia (puño bajo y barrida); solo caen al
        // clip de pie si falta la hoja.
        if (clips.TryGetValue("LightAttack", out var la))
        {
            if (!states.ContainsKey("CrouchAttack")) { var s = sm.AddState("CrouchAttack"); s.motion = la; states["CrouchAttack"] = s; }
            if (!states.ContainsKey("AirAttack")) { var s = sm.AddState("AirAttack"); s.motion = la; states["AirAttack"] = s; }
        }
        if (states.TryGetValue("Kick", out var kickState))
        {
            if (!states.ContainsKey("CrouchKick")) { var s = sm.AddState("CrouchKick"); s.motion = kickState.motion; states["CrouchKick"] = s; }
            if (!states.ContainsKey("AirKick")) { var s = sm.AddState("AirKick"); s.motion = kickState.motion; states["AirKick"] = s; }
        }

        if (states.TryGetValue("Idle", out var idle))
            sm.defaultState = idle;

        // Idle <-> Walk según Speed, solo en el suelo.
        if (states.TryGetValue("Idle", out var sIdle) && states.TryGetValue("Walk", out var sWalk))
        {
            var toWalk = sIdle.AddTransition(sWalk);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.01f, "Speed");
            toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            toWalk.hasExitTime = false;

            var toIdle = sWalk.AddTransition(sIdle);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.01f, "Speed");
            toIdle.hasExitTime = false;
        }

        // Idle/Walk <-> Crouch según IsCrouching en el suelo: la
        // pose agachada es dibujada, sin aplastar la imagen.
        if (states.TryGetValue("Crouch", out var sCrouch))
        {
            foreach (string fromName in new[] { "Idle", "Walk" })
            {
                if (!states.TryGetValue(fromName, out var from)) continue;
                var toCrouch = from.AddTransition(sCrouch);
                toCrouch.AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");
                toCrouch.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
                toCrouch.hasExitTime = false;
            }
            if (states.TryGetValue("Idle", out var sIdle3))
            {
                var stand = sCrouch.AddTransition(sIdle3);
                stand.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrouching");
                stand.hasExitTime = false;
            }
        }

        // Triggers desde Any State; al terminar vuelven a Idle.
        LinkTrigger(sm, states, "LightAttack", "LightAttack");
        LinkTrigger(sm, states, "Kick", "Kick");
        LinkTrigger(sm, states, "AirAttack", "AirAttack");
        LinkTrigger(sm, states, "AirKick", "AirKick");
        LinkTrigger(sm, states, "CrouchAttack", "CrouchAttack");
        LinkTrigger(sm, states, "CrouchKick", "CrouchKick");
        LinkTrigger(sm, states, "Jump", "Jump");
        LinkTrigger(sm, states, "Block", "Block");
        LinkTrigger(sm, states, "Victory", "Victory");
        LinkTrigger(sm, states, "TeamSuper", "TeamSuper");
        LinkTrigger(sm, states, "Hurt", "Hurt");
        LinkTrigger(sm, states, "AssistAttack", "AssistAttack");

        // KO es final: no regresa a Idle.
        if (states.TryGetValue("KO", out var sKO))
        {
            var toKO = sm.AddAnyStateTransition(sKO);
            toKO.AddCondition(AnimatorConditionMode.If, 0f, "KO");
            toKO.hasExitTime = false;
        }

        // Al aterrizar, Jump vuelve a Idle.
        if (states.TryGetValue("Jump", out var sJump) && states.TryGetValue("Idle", out var sIdle2))
        {
            var land = sJump.AddTransition(sIdle2);
            land.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            land.hasExitTime = false;
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static void LinkTrigger(AnimatorStateMachine sm, Dictionary<string, AnimatorState> states,
                            string stateName, string trigger)
    {
        if (!states.TryGetValue(stateName, out var st)) return;
        var to = sm.AddAnyStateTransition(st);
        to.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        to.hasExitTime = false;
        to.canTransitionToSelf = false;

        if (states.TryGetValue("Idle", out var idle) && stateName != "Jump")
        {
            var back = st.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
        }
    }

    static void AddParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (var p in controller.parameters)
            if (p.name == name) return;
        controller.AddParameter(name, type);
    }

    static void AssignToFighterData(string fighter, AnimatorController controller)
    {
        // Busca en la ruta nueva (Resources) y en la vieja, por si
        // el usuario aún no ha vuelto a correr Setup Completo.
        foreach (string searchPath in new[] { FightersDataPath, FightersDataPathOld })
        {
            foreach (string guid in AssetDatabase.FindAssets("t:FighterData", new[] { searchPath }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<FighterData>(path);
                if (data != null && data.fighterId == fighter)
                {
                    data.animatorController = controller;
                    EditorUtility.SetDirty(data);
                    Debug.Log($"[Setup Liga] {fighter}: controller asignado en {path}.");
                    return;
                }
            }
        }
        Debug.LogWarning($"[Setup Liga] {fighter}: no se encontró su FighterData en {FightersDataPath}; " +
                         "corre primero Liga de las Cenizas > Setup Completo.");
    }
}
