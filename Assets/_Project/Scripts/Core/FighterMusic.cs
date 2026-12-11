using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Música del juego: cinco temas generados por código, en bucle,
/// sin archivos de audio. Cada tema se sintetiza la primera vez que
/// suena (bajo, batería, acordes y melodía) y queda en caché.
///
/// 1. Menú: tema tranquilo y épico (también suena en la derrota).
/// 2. Ruleta y orden de pelea: tema tenso de selección.
/// 3. Batalla I: rock directo para las primeras tercias.
/// 4. Batalla II: tema rápido tipo synthwave para las de en medio.
/// 5. Batalla III: tema épico para las últimas tercias del ciclo.
///
/// La música cambia sola según la escena, con fundido entre temas,
/// baja de volumen en pausa y se silencia todo con la tecla M.
/// Este objeto también atiende F11 para pantalla completa.
/// </summary>
public class FighterMusic : MonoBehaviour
{
    private static FighterMusic instance;
    private static bool subscribed;

    private readonly Dictionary<string, AudioClip> cache =
        new Dictionary<string, AudioClip>();
    private AudioSource sourceA;
    private AudioSource sourceB;
    private AudioSource activeSource;
    private AudioListener ownListener;
    private string currentTrack;
    private bool muted;

    private const float MusicVolume = 0.34f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        // Por si una sesión anterior quedó silenciada con M.
        AudioListener.volume = 1f;
        EnsureInstance();
        if (!subscribed)
        {
            subscribed = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        if (instance != null)
            instance.PlayForScene(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureInstance();
        if (instance != null) instance.PlayForScene(scene);
    }

    static void EnsureInstance()
    {
        if (instance != null) return;
        var go = new GameObject("FighterMusic");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FighterMusic>();
        instance.sourceA = CreateSource(go);
        instance.sourceB = CreateSource(go);
    }

    static AudioSource CreateSource(GameObject go)
    {
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    void PlayForScene(Scene scene)
    {
        EnsureAudioListener();
        switch (scene.name)
        {
            case "MainMenu":
            case "Results":
                PlayTrack("menu");
                break;
            case "CharacterSelect":
                PlayTrack("select");
                break;
            case "Battle":
                PlayTrack(BattleTrackForStage());
                break;
            // Loading y Bootstrap: sigue sonando lo que ya sonaba.
        }
    }

    // Las escenas se crean por código y su cámara no trae
    // AudioListener: sin ese componente Unity no reproduce ningún
    // sonido, ni música ni efectos. Aquí se pone uno propio que
    // vive entre escenas, y se apaga si la escena ya trae el suyo
    // para no tener dos a la vez.
    void EnsureAudioListener()
    {
        bool sceneHasListener = false;
        var listeners = FindObjectsByType<AudioListener>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var listener in listeners)
        {
            if (listener != null && listener.gameObject != gameObject && listener.enabled)
                sceneHasListener = true;
        }

        if (ownListener == null)
            ownListener = gameObject.AddComponent<AudioListener>();
        ownListener.enabled = !sceneHasListener;
    }

    // La batalla se pone más intensa conforme avanzas en el ciclo.
    static string BattleTrackForStage()
    {
        var gm = GameManager.Instance;
        int stage = gm != null && gm.arcadeActive ? gm.arcadeStage : 1;
        if (stage <= 2) return "battle1";
        if (stage <= 4) return "battle2";
        return "battle3";
    }

    void PlayTrack(string track)
    {
        if (track == currentTrack && activeSource != null && activeSource.isPlaying)
            return;
        currentTrack = track;

        var clip = GetTrack(track);
        var next = activeSource == sourceA ? sourceB : sourceA;
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        activeSource = next;
    }

    void Update()
    {
        // F11 alterna pantalla completa en el juego compilado.
        // En el editor no aplica: ahí se maximiza la vista Game.
        if (Input.GetKeyDown(KeyCode.F11))
            Screen.fullScreen = !Screen.fullScreen;

        // M silencia o reactiva todo el sonido del juego.
        if (Input.GetKeyDown(KeyCode.M))
        {
            muted = !muted;
            AudioListener.volume = muted ? 0f : 1f;
            Debug.Log(muted ? "Sonido silenciado (M para reactivar)."
                            : "Sonido activado.");
        }

        // Fundido entre temas y volumen bajo durante la pausa.
        float target = Time.timeScale == 0f ? MusicVolume * 0.3f : MusicVolume;
        FadeSource(sourceA, sourceA == activeSource ? target : 0f);
        FadeSource(sourceB, sourceB == activeSource ? target : 0f);
    }

    static void FadeSource(AudioSource source, float target)
    {
        if (source == null) return;
        source.volume = Mathf.MoveTowards(
            source.volume, target, Time.unscaledDeltaTime * 0.5f);
        if (target == 0f && source.volume <= 0.001f && source.isPlaying)
            source.Stop();
    }

    AudioClip GetTrack(string track)
    {
        if (cache.TryGetValue(track, out var clip) && clip != null) return clip;
        clip = BuildTrack(track);
        cache[track] = clip;
        return clip;
    }

    // ================================================================
    // Composición de los cinco temas
    // ================================================================

    enum Wave { Sine, Triangle, SoftSaw, SoftSquare, Pad }
    enum BassStyle { HalfNotes, Pulse, Gallop, SixteenthOctave, Epic }
    enum DrumStyle { Soft, Select, Rock, Fast, Epic }

    sealed class TrackDef
    {
        public string name;
        public float bpm;
        public int[] chordRoots;      // raíz del acorde de cada compás (MIDI, bajo)
        public bool[] chordMinor;
        public int leadBaseMidi;      // nota base de la melodía
        public float[][] melody;      // {beat, semitonos desde la base, duración en beats}
        public BassStyle bassStyle;
        public DrumStyle drumStyle;
        public Wave bassWave = Wave.SoftSaw;
        public Wave leadWave = Wave.Triangle;
        public Wave arpWave = Wave.Triangle;
        public float padAmp = 0.16f;
        public float arpAmp = 0.12f;
        public float bassAmp = 0.32f;
        public float leadAmp = 0.26f;
        public float drumAmp = 0.5f;
        public int arpStepsPerBeat = 2; // 2 = corcheas, 4 = semicorcheas
        public bool powerStabs;
    }

    static AudioClip BuildTrack(string track)
    {
        TrackDef def;
        switch (track)
        {
            case "select":
                def = new TrackDef
                {
                    name = "select", bpm = 116f,
                    chordRoots = new[] { 38, 34, 41, 33 },       // Dm Bb F A
                    chordMinor = new[] { true, false, false, false },
                    leadBaseMidi = 62,
                    bassStyle = BassStyle.Pulse, drumStyle = DrumStyle.Select,
                    leadWave = Wave.SoftSquare, arpWave = Wave.SoftSquare,
                    padAmp = 0.10f, arpAmp = 0.10f, leadAmp = 0.18f, drumAmp = 0.42f,
                    melody = new[]
                    {
                        N(0, 12, 0.5f), N(0.5f, 12, 0.5f), N(1, 15, 0.5f), N(1.5f, 14, 0.5f),
                        N(2, 12, 1), N(4, 10, 0.5f), N(4.5f, 10, 0.5f), N(5, 13, 0.5f), N(5.5f, 12, 0.5f),
                        N(6, 10, 1), N(8, 15, 0.5f), N(8.5f, 15, 0.5f), N(9, 19, 0.5f), N(9.5f, 17, 0.5f),
                        N(10, 15, 1), N(12, 14, 0.5f), N(12.5f, 14, 0.5f), N(13, 13, 0.5f), N(13.5f, 11, 0.5f),
                        N(14, 12, 2),
                        N(16, 12, 0.5f), N(16.5f, 12, 0.5f), N(17, 15, 0.5f), N(17.5f, 14, 0.5f),
                        N(18, 12, 1), N(20, 10, 0.5f), N(20.5f, 10, 0.5f), N(21, 13, 0.5f), N(21.5f, 12, 0.5f),
                        N(22, 10, 1), N(24, 19, 0.5f), N(24.5f, 17, 0.5f), N(25, 15, 0.5f), N(25.5f, 14, 0.5f),
                        N(26, 15, 1), N(28, 14, 0.5f), N(28.5f, 13, 0.5f), N(29, 11, 0.5f), N(29.5f, 8, 0.5f),
                        N(30, 12, 2)
                    }
                };
                break;

            case "battle1":
                def = new TrackDef
                {
                    name = "battle1", bpm = 144f,
                    chordRoots = new[] { 40, 40, 36, 38 },       // Em Em C D
                    chordMinor = new[] { true, true, false, false },
                    leadBaseMidi = 64,
                    bassStyle = BassStyle.Gallop, drumStyle = DrumStyle.Rock,
                    leadWave = Wave.SoftSaw, arpWave = Wave.SoftSquare,
                    padAmp = 0.07f, arpAmp = 0.07f, bassAmp = 0.36f, leadAmp = 0.24f,
                    drumAmp = 0.55f, powerStabs = true,
                    melody = new[]
                    {
                        N(0, 12, 0.5f), N(0.5f, 12, 0.5f), N(1, 15, 0.5f), N(1.5f, 12, 0.5f),
                        N(2, 10, 1), N(3, 7, 1),
                        N(4, 12, 0.5f), N(4.5f, 12, 0.5f), N(5, 17, 0.5f), N(5.5f, 15, 0.5f),
                        N(6, 12, 1.5f), N(7.5f, 10, 0.5f),
                        N(8, 7, 1), N(9, 10, 1), N(10, 12, 1), N(11, 15, 1),
                        N(12, 14, 1), N(13, 12, 1), N(14, 10, 2),
                        N(16, 12, 0.5f), N(16.5f, 12, 0.5f), N(17, 15, 0.5f), N(17.5f, 12, 0.5f),
                        N(18, 10, 1), N(19, 7, 1),
                        N(20, 19, 0.5f), N(20.5f, 17, 0.5f), N(21, 15, 0.5f), N(21.5f, 12, 0.5f),
                        N(22, 15, 1.5f), N(23.5f, 17, 0.5f),
                        N(24, 19, 1), N(25, 17, 1), N(26, 15, 1), N(27, 12, 1),
                        N(28, 14, 1), N(29, 10, 1), N(30, 12, 2)
                    }
                };
                break;

            case "battle2":
                def = new TrackDef
                {
                    name = "battle2", bpm = 156f,
                    chordRoots = new[] { 42, 38, 45, 40 },       // F#m D A E
                    chordMinor = new[] { true, false, false, false },
                    leadBaseMidi = 66,
                    bassStyle = BassStyle.SixteenthOctave, drumStyle = DrumStyle.Fast,
                    bassWave = Wave.SoftSquare, leadWave = Wave.SoftSquare,
                    arpWave = Wave.SoftSaw, arpStepsPerBeat = 4,
                    padAmp = 0.08f, arpAmp = 0.08f, bassAmp = 0.30f, leadAmp = 0.22f,
                    drumAmp = 0.52f,
                    melody = new[]
                    {
                        N(0, 12, 1), N(1, 15, 0.5f), N(1.5f, 19, 0.5f), N(2, 17, 1), N(3, 15, 1),
                        N(4, 15, 1), N(5, 14, 0.5f), N(5.5f, 12, 0.5f), N(6, 12, 2),
                        N(8, 15, 1), N(9, 19, 0.5f), N(9.5f, 22, 0.5f), N(10, 19, 1), N(11, 17, 1),
                        N(12, 17, 1), N(13, 14, 0.5f), N(13.5f, 12, 0.5f), N(14, 14, 2),
                        N(16, 12, 1), N(17, 15, 0.5f), N(17.5f, 19, 0.5f), N(18, 24, 1), N(19, 22, 1),
                        N(20, 19, 1), N(21, 17, 0.5f), N(21.5f, 15, 0.5f), N(22, 17, 2),
                        N(24, 19, 0.5f), N(24.5f, 17, 0.5f), N(25, 15, 0.5f), N(25.5f, 14, 0.5f),
                        N(26, 12, 1), N(27, 10, 1), N(28, 12, 4)
                    }
                };
                break;

            case "battle3":
                def = new TrackDef
                {
                    name = "battle3", bpm = 128f,
                    chordRoots = new[] { 36, 44, 39, 46 },       // Cm Ab Eb Bb
                    chordMinor = new[] { true, false, false, false },
                    leadBaseMidi = 60,
                    bassStyle = BassStyle.Epic, drumStyle = DrumStyle.Epic,
                    leadWave = Wave.SoftSaw, arpWave = Wave.Triangle,
                    padAmp = 0.18f, arpAmp = 0.09f, bassAmp = 0.36f, leadAmp = 0.28f,
                    drumAmp = 0.58f, powerStabs = true,
                    melody = new[]
                    {
                        N(0, 12, 2), N(2, 15, 1), N(3, 19, 1),
                        N(4, 22, 2), N(6, 19, 1), N(7, 15, 1),
                        N(8, 19, 2), N(10, 15, 1), N(11, 12, 1),
                        N(12, 14, 2), N(14, 10, 2),
                        N(16, 12, 2), N(18, 15, 1), N(19, 19, 1),
                        N(20, 24, 2), N(22, 22, 1), N(23, 19, 1),
                        N(24, 22, 1), N(25, 19, 1), N(26, 15, 1), N(27, 19, 1),
                        N(28, 17, 2), N(30, 12, 2)
                    }
                };
                break;

            default: // menu
                def = new TrackDef
                {
                    name = "menu", bpm = 92f,
                    chordRoots = new[] { 45, 41, 48, 43 },       // Am F C G
                    chordMinor = new[] { true, false, false, false },
                    leadBaseMidi = 57,
                    bassStyle = BassStyle.HalfNotes, drumStyle = DrumStyle.Soft,
                    bassWave = Wave.Triangle, leadWave = Wave.Triangle,
                    arpWave = Wave.Sine,
                    padAmp = 0.17f, arpAmp = 0.13f, bassAmp = 0.30f, leadAmp = 0.26f,
                    drumAmp = 0.34f,
                    melody = new[]
                    {
                        N(0, 12, 2), N(2, 15, 1), N(3, 19, 2), N(5, 17, 1), N(6, 15, 2),
                        N(8, 19, 2), N(10, 15, 1), N(11, 19, 1), N(12, 14, 2), N(14, 12, 2),
                        N(16, 12, 2), N(18, 15, 1), N(19, 19, 2), N(21, 22, 1), N(22, 19, 2),
                        N(24, 17, 2), N(26, 15, 1), N(27, 14, 1), N(28, 12, 4)
                    }
                };
                break;
        }

        return new Renderer(def).Render();
    }

    static float[] N(float beat, float semitones, float durationBeats)
    {
        return new[] { beat, semitones, durationBeats };
    }

    // ================================================================
    // Render del tema: se escriben las notas sobre un búfer circular
    // de 8 compases, así el bucle queda perfecto, sin cortes.
    // ================================================================

    sealed class Renderer
    {
        private const int SampleRate = 22050;
        private const int Bars = 8;
        private const int BeatsPerBar = 4;

        private readonly TrackDef def;
        private readonly float secondsPerBeat;
        private readonly float[] buffer;
        private readonly System.Random rng;

        public Renderer(TrackDef def)
        {
            this.def = def;
            secondsPerBeat = 60f / def.bpm;
            int length = Mathf.RoundToInt(Bars * BeatsPerBar * secondsPerBeat * SampleRate);
            buffer = new float[length];
            rng = new System.Random(def.name.GetHashCode());
        }

        public AudioClip Render()
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int chordIndex = bar % def.chordRoots.Length;
                int root = def.chordRoots[chordIndex];
                bool minor = def.chordMinor[chordIndex];
                float barBeat = bar * BeatsPerBar;

                RenderPad(barBeat, root, minor);
                RenderBass(barBeat, root);
                RenderArp(barBeat, root, minor);
                RenderDrums(bar, barBeat);
                if (def.powerStabs) RenderPowerStabs(barBeat, root);
            }

            foreach (var note in def.melody)
            {
                Tone(note[0], note[2], def.leadBaseMidi + Mathf.RoundToInt(note[1]),
                     def.leadAmp, def.leadWave, attack: 0.015f, decay: 1.2f);
            }

            ApplyEcho();
            Normalize();

            var clip = AudioClip.Create(def.name, buffer.Length, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }

        void RenderPad(float barBeat, int root, bool minor)
        {
            int third = minor ? 3 : 4;
            Tone(barBeat, BeatsPerBar, root + 12, def.padAmp, Wave.Pad, attack: 0.25f);
            Tone(barBeat, BeatsPerBar, root + 12 + third, def.padAmp * 0.8f, Wave.Pad, attack: 0.25f);
            Tone(barBeat, BeatsPerBar, root + 19, def.padAmp * 0.8f, Wave.Pad, attack: 0.25f);
        }

        void RenderBass(float barBeat, int root)
        {
            switch (def.bassStyle)
            {
                case BassStyle.HalfNotes:
                    Tone(barBeat, 2f, root, def.bassAmp, def.bassWave, decay: 1.5f);
                    Tone(barBeat + 2f, 2f, root + 7, def.bassAmp * 0.85f, def.bassWave, decay: 1.5f);
                    break;
                case BassStyle.Pulse:
                    for (int i = 0; i < 8; i++)
                        Tone(barBeat + i * 0.5f, 0.45f, root + (i % 4 == 3 ? 12 : 0),
                             def.bassAmp, def.bassWave, decay: 6f);
                    break;
                case BassStyle.Gallop:
                    int[] gallop = { 0, 0, 12, 0, 7, 0, 10, 12 };
                    for (int i = 0; i < 8; i++)
                        Tone(barBeat + i * 0.5f, 0.45f, root + gallop[i],
                             def.bassAmp, def.bassWave, decay: 5f);
                    break;
                case BassStyle.SixteenthOctave:
                    for (int i = 0; i < 16; i++)
                        Tone(barBeat + i * 0.25f, 0.22f, root + (i % 2 == 1 ? 12 : 0),
                             def.bassAmp, def.bassWave, decay: 8f);
                    break;
                case BassStyle.Epic:
                    Tone(barBeat, 1f, root, def.bassAmp, def.bassWave, decay: 3f);
                    Tone(barBeat + 1.5f, 0.5f, root, def.bassAmp, def.bassWave, decay: 4f);
                    Tone(barBeat + 2f, 1f, root + 7, def.bassAmp * 0.9f, def.bassWave, decay: 3f);
                    Tone(barBeat + 3.5f, 0.5f, root + 12, def.bassAmp * 0.9f, def.bassWave, decay: 4f);
                    break;
            }
        }

        void RenderArp(float barBeat, int root, bool minor)
        {
            int third = minor ? 3 : 4;
            int[] tones = { 12, 12 + third, 19, 24, 19, 12 + third };
            int steps = BeatsPerBar * def.arpStepsPerBeat;
            float stepBeats = 1f / def.arpStepsPerBeat;
            for (int i = 0; i < steps; i++)
            {
                Tone(barBeat + i * stepBeats, stepBeats * 1.8f,
                     root + tones[i % tones.Length],
                     def.arpAmp, def.arpWave, attack: 0.005f, decay: 7f);
            }
        }

        void RenderPowerStabs(float barBeat, int root)
        {
            foreach (float offset in new[] { 0f, 2.5f })
            {
                Tone(barBeat + offset, 0.4f, root + 12, 0.14f, Wave.SoftSaw, decay: 7f);
                Tone(barBeat + offset, 0.4f, root + 19, 0.12f, Wave.SoftSaw, decay: 7f);
                Tone(barBeat + offset, 0.4f, root + 24, 0.10f, Wave.SoftSaw, decay: 7f);
            }
        }

        void RenderDrums(int bar, float barBeat)
        {
            float amp = def.drumAmp;
            switch (def.drumStyle)
            {
                case DrumStyle.Soft:
                    Kick(barBeat, amp * 0.8f);
                    Kick(barBeat + 2f, amp * 0.7f);
                    Snare(barBeat + 1f, amp * 0.35f);
                    Snare(barBeat + 3f, amp * 0.35f);
                    for (int i = 0; i < 8; i++)
                        Hat(barBeat + i * 0.5f, amp * (i % 2 == 1 ? 0.35f : 0.18f), open: false);
                    break;
                case DrumStyle.Select:
                    for (int beat = 0; beat < 4; beat++) Kick(barBeat + beat, amp);
                    Snare(barBeat + 1f, amp * 0.8f);
                    Snare(barBeat + 3f, amp * 0.8f);
                    for (int i = 0; i < 16; i++)
                        Hat(barBeat + i * 0.25f, amp * (i % 4 == 2 ? 0.5f : 0.22f), open: false);
                    break;
                case DrumStyle.Rock:
                    Kick(barBeat, amp);
                    Kick(barBeat + 1.75f, amp * 0.9f);
                    Kick(barBeat + 2f, amp);
                    Kick(barBeat + 3.5f, amp * 0.9f);
                    Snare(barBeat + 1f, amp);
                    Snare(barBeat + 3f, amp);
                    for (int i = 0; i < 8; i++)
                        Hat(barBeat + i * 0.5f, amp * (i % 2 == 1 ? 0.55f : 0.3f), open: i == 7);
                    break;
                case DrumStyle.Fast:
                    for (int beat = 0; beat < 4; beat++) Kick(barBeat + beat, amp);
                    Snare(barBeat + 1f, amp);
                    Snare(barBeat + 3f, amp);
                    for (int i = 0; i < 4; i++)
                        Hat(barBeat + i + 0.5f, amp * 0.6f, open: i == 3);
                    break;
                case DrumStyle.Epic:
                    Kick(barBeat, amp * 1.15f);
                    Kick(barBeat + 1.5f, amp);
                    Kick(barBeat + 2f, amp * 1.1f);
                    Kick(barBeat + 3.5f, amp);
                    Snare(barBeat + 1f, amp * 0.9f);
                    Snare(barBeat + 3f, amp * 0.9f);
                    for (int i = 0; i < 8; i++)
                        Hat(barBeat + i * 0.5f, amp * 0.28f, open: false);
                    if (bar % 4 == 0) Crash(barBeat, amp * 0.7f);
                    break;
            }

            // Redoble al final de la vuelta, para que el bucle respire.
            if (bar == Bars - 1 && def.drumStyle != DrumStyle.Soft)
            {
                for (int i = 0; i < 4; i++)
                    Snare(barBeat + 3f + i * 0.25f, amp * (0.5f + i * 0.15f));
            }
        }

        // ---- Instrumentos ----

        void Tone(float startBeat, float durationBeats, int midi, float amp, Wave wave,
                  float attack = 0.008f, float decay = 0f)
        {
            float freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            int start = Mathf.RoundToInt(startBeat * secondsPerBeat * SampleRate);
            int count = Mathf.RoundToInt(durationBeats * secondsPerBeat * SampleRate);
            float durationSec = count / (float)SampleRate;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                phase += freq / SampleRate;
                float envelope = Mathf.Clamp01(t / attack)
                               * Mathf.Clamp01((durationSec - t) / 0.03f)
                               * Mathf.Exp(-decay * t);
                Add(start + i, WaveSample(wave, phase) * amp * envelope);
            }
        }

        static float WaveSample(Wave wave, float phase)
        {
            float x = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Triangle:
                    return x < 0.5f ? 4f * x - 1f : 3f - 4f * x;
                case Wave.SoftSaw:
                    return (Mathf.Sin(2f * Mathf.PI * phase)
                          + 0.5f * Mathf.Sin(4f * Mathf.PI * phase)
                          + 0.33f * Mathf.Sin(6f * Mathf.PI * phase)
                          + 0.25f * Mathf.Sin(8f * Mathf.PI * phase)) * 0.55f;
                case Wave.SoftSquare:
                    return (Mathf.Sin(2f * Mathf.PI * phase)
                          + 0.33f * Mathf.Sin(6f * Mathf.PI * phase)
                          + 0.2f * Mathf.Sin(10f * Mathf.PI * phase)) * 0.7f;
                case Wave.Pad:
                    // Fundamental + octava con leve desafinación: coro suave.
                    return (Mathf.Sin(2f * Mathf.PI * phase)
                          + 0.5f * Mathf.Sin(4f * Mathf.PI * phase * 1.003f)) * 0.66f;
                default:
                    return Mathf.Sin(2f * Mathf.PI * phase);
            }
        }

        void Kick(float startBeat, float amp)
        {
            int start = Mathf.RoundToInt(startBeat * secondsPerBeat * SampleRate);
            int count = Mathf.RoundToInt(0.22f * SampleRate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(125f, 44f, Mathf.Clamp01(t / 0.1f));
                phase += freq / SampleRate;
                Add(start + i, Mathf.Sin(2f * Mathf.PI * phase) * amp * Mathf.Exp(-16f * t));
            }
        }

        void Snare(float startBeat, float amp)
        {
            int start = Mathf.RoundToInt(startBeat * secondsPerBeat * SampleRate);
            int count = Mathf.RoundToInt(0.16f * SampleRate);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += 0.35f * (noise - low);
                float body = Mathf.Sin(2f * Mathf.PI * 185f * t) * Mathf.Exp(-30f * t) * 0.5f;
                Add(start + i, ((noise - low) * 0.8f + body) * amp * Mathf.Exp(-20f * t));
            }
        }

        void Hat(float startBeat, float amp, bool open)
        {
            int start = Mathf.RoundToInt(startBeat * secondsPerBeat * SampleRate);
            float seconds = open ? 0.22f : 0.05f;
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += 0.55f * (noise - low);
                Add(start + i, (noise - low) * amp * Mathf.Exp(-(open ? 18f : 70f) * t));
            }
        }

        void Crash(float startBeat, float amp)
        {
            int start = Mathf.RoundToInt(startBeat * secondsPerBeat * SampleRate);
            int count = Mathf.RoundToInt(0.9f * SampleRate);
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += 0.4f * (noise - low);
                Add(start + i, (noise - low) * amp * Mathf.Exp(-4.5f * t));
            }
        }

        void Add(int index, float value)
        {
            int length = buffer.Length;
            buffer[((index % length) + length) % length] += value;
        }

        // Eco suave y circular: da espacio sin romper el bucle.
        void ApplyEcho()
        {
            int delay = Mathf.RoundToInt(0.75f * secondsPerBeat * SampleRate);
            var copy = (float[])buffer.Clone();
            int length = buffer.Length;
            for (int i = 0; i < length; i++)
            {
                buffer[i] += 0.20f * copy[((i - delay) % length + length) % length]
                           + 0.09f * copy[((i - 2 * delay) % length + length) % length];
            }
        }

        void Normalize()
        {
            float peak = 0f;
            foreach (float sample in buffer)
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            if (peak <= 0.001f) return;
            float gain = 0.85f / peak;
            for (int i = 0; i < buffer.Length; i++)
                buffer[i] *= gain;
        }
    }
}
