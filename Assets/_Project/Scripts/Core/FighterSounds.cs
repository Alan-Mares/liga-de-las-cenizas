using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos de sonido de la pelea, generados por código.
///
/// No hay archivos de audio en el proyecto: cada sonido se sintetiza
/// la primera vez que se usa (golpe, patada, bloqueo, K.O., el poder
/// de cada elemento y el grito del compañero de apoyo) y queda en
/// caché. Así viaja en el código, sin binarios que subir, y suena
/// igual en cualquier PC.
///
/// - Puño: golpe seco y corto.
/// - Patada: golpe más grave, pesado y largo que el puño.
/// - Poder: un sonido por elemento (fuego crepita, agua salpica,
///   trueno truena, hielo tintinea, oscuridad baja grave, etc.).
/// - Apoyo: al entrar, el compañero pega un grito; el tono cambia
///   según el personaje (los grandotes más grave, ellas más agudo).
/// </summary>
public static class FighterSounds
{
    private const int SampleRate = 44100;

    private static readonly Dictionary<string, AudioClip> cache =
        new Dictionary<string, AudioClip>();
    private static readonly List<AudioSource> sources = new List<AudioSource>();
    private static int nextSource;

    // ================================================================
    // API pública
    // ================================================================

    public static void PlayPunchHit()
    {
        Play(GetClip("punch", BuildPunchHit), 0.8f, UnityEngine.Random.Range(0.95f, 1.05f));
    }

    public static void PlayKickHit()
    {
        Play(GetClip("kick", BuildKickHit), 0.9f, UnityEngine.Random.Range(0.95f, 1.03f));
    }

    public static void PlayBlock()
    {
        Play(GetClip("block", BuildBlock), 0.5f, UnityEngine.Random.Range(0.97f, 1.05f));
    }

    public static void PlayKO()
    {
        Play(GetClip("ko", BuildKO), 0.9f, 1f);
    }

    // Sonido del poder al lanzarlo, según el elemento del luchador.
    // Sirve para el poder del apoyo (L) y para el Súper con P.
    public static void PlayElementPower(string element, float volume = 0.75f, float pitch = 1f)
    {
        string key = NormalizeElement(element);
        Play(GetClip("element_" + key, () => BuildElementPower(key)), volume, pitch);
    }

    // Grito del luchador: al entrar como apoyo y al lanzar el Súper.
    // Cada personaje tiene su tono: se calcula de su id, con ajuste
    // por tamaño.
    public static void PlayShout(FighterData fighter, float volume = 0.8f)
    {
        if (fighter == null) return;
        string id = string.IsNullOrEmpty(fighter.fighterId) ? fighter.displayName : fighter.fighterId;
        if (string.IsNullOrEmpty(id)) id = "Apoyo";
        float basePitch = ShoutPitchFor(id);
        Play(GetClip("shout_" + id, () => BuildShout(basePitch)), volume, 1f);
    }

    static float ShoutPitchFor(string id)
    {
        // Variación estable por personaje, para que no todos suenen igual.
        int hash = 0;
        foreach (char c in id) hash = hash * 31 + c;
        float variation = (Mathf.Abs(hash) % 40) - 20f; // -20..+19 Hz

        switch (id)
        {
            // Grandotes: grito grave.
            case "Brax":
            case "Titan":
            case "Ren":
            case "Volkan":
                return 105f + variation * 0.5f;
            // Ellas: grito más agudo.
            case "Mira":
            case "Yuna":
            case "Luna":
            case "Nia":
            case "Aria":
            case "Ivy":
            case "Saya":
            case "Ember":
            case "Vera":
                return 265f + variation;
            default:
                return 165f + variation;
        }
    }

    static string NormalizeElement(string element)
    {
        if (string.IsNullOrEmpty(element)) return "energia";
        return element.Trim().ToLowerInvariant()
            .Replace("á", "a").Replace("é", "e").Replace("í", "i")
            .Replace("ó", "o").Replace("ú", "u");
    }

    // ================================================================
    // Reproducción: un puñado de AudioSource que se turnan, para que
    // varios sonidos puedan sonar a la vez (grito + poder, etc.).
    // ================================================================

    static void Play(AudioClip clip, float volume, float pitch)
    {
        if (clip == null) return;
        EnsureSources();
        if (sources.Count == 0) return;

        var source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Count;
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
    }

    static void EnsureSources()
    {
        // Limpia fuentes destruidas al cambiar de escena.
        sources.RemoveAll(s => s == null);
        if (sources.Count > 0) return;

        var go = new GameObject("FighterSounds");
        UnityEngine.Object.DontDestroyOnLoad(go);
        // Sin AudioListener en la escena no se escucha nada. La
        // música ya pone uno, pero por si un efecto suena antes,
        // aquí también se asegura que exista.
        if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
            go.AddComponent<AudioListener>();
        for (int i = 0; i < 8; i++)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D: se escucha igual en toda la pantalla
            sources.Add(source);
        }
    }

    // ================================================================
    // Síntesis
    // ================================================================

    static AudioClip GetClip(string key, Func<AudioClip> build)
    {
        if (cache.TryGetValue(key, out var clip) && clip != null) return clip;
        clip = build();
        cache[key] = clip;
        return clip;
    }

    // Crea un clip mono a partir de una función muestra(tiempo).
    // La función se llama en orden, así que puede guardar estado
    // (filtros, ruido) en variables capturadas.
    static AudioClip MakeClip(string name, float seconds, Func<float, float> sampleAt)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
        var samples = new float[count];
        float peak = 0f;
        for (int i = 0; i < count; i++)
        {
            float value = sampleAt(i / (float)SampleRate);
            samples[i] = value;
            peak = Mathf.Max(peak, Mathf.Abs(value));
        }
        // Normaliza para que ningún sonido sature ni quede muy bajo.
        if (peak > 0.001f)
        {
            float gain = 0.92f / peak;
            for (int i = 0; i < count; i++) samples[i] *= gain;
        }

        var clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Fase (en ciclos) de un tono que barre de f0 a f1 en "seconds".
    static float SweepPhase(float t, float f0, float f1, float seconds)
    {
        if (Mathf.Abs(f1 - f0) < 0.01f) return f0 * t;
        float ratio = f1 / f0;
        return f0 * seconds / Mathf.Log(ratio) * (Mathf.Pow(ratio, t / seconds) - 1f);
    }

    static float Tone(float t, float f0, float f1, float seconds)
    {
        return Mathf.Sin(2f * Mathf.PI * SweepPhase(t, f0, f1, seconds));
    }

    static float Decay(float t, float rate)
    {
        return Mathf.Exp(-rate * t);
    }

    // ---- Golpes ----

    static AudioClip BuildPunchHit()
    {
        var rng = new System.Random(101);
        float low = 0f;
        return MakeClip("punch", 0.14f, t =>
        {
            // Chasquido del impacto: ruido agudo que se apaga rápido.
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.25f * (noise - low);
            float snap = (noise - low) * Decay(t, 55f);
            // Cuerpo del golpe: tono grave que baja.
            float thump = Tone(t, 165f, 68f, 0.14f) * Decay(t, 30f);
            return snap * 0.8f + thump * 0.9f;
        });
    }

    static AudioClip BuildKickHit()
    {
        var rng = new System.Random(202);
        float low = 0f;
        return MakeClip("kick", 0.24f, t =>
        {
            // La patada pesa más: ruido grave y tono más bajo y largo.
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.12f * (noise - low);
            float body = low * Decay(t, 22f);
            float thump = Tone(t, 112f, 42f, 0.24f) * Decay(t, 15f);
            float snap = (noise - low) * Decay(t, 70f) * 0.35f;
            return body * 1.1f + thump + snap;
        });
    }

    static AudioClip BuildBlock()
    {
        var rng = new System.Random(303);
        return MakeClip("block", 0.09f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float tick = Tone(t, 720f, 480f, 0.09f) * Decay(t, 65f);
            return tick * 0.7f + noise * Decay(t, 90f) * 0.3f;
        });
    }

    static AudioClip BuildKO()
    {
        var rng = new System.Random(404);
        float low = 0f;
        return MakeClip("ko", 0.65f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.08f * (noise - low);
            float boom = Tone(t, 95f, 30f, 0.65f) * Decay(t, 7f);
            float crash = low * Decay(t, 9f);
            float snap = (noise - low) * Decay(t, 40f) * 0.4f;
            return boom + crash * 0.9f + snap;
        });
    }

    // ---- Grito del apoyo ----

    static AudioClip BuildShout(float basePitch)
    {
        var rng = new System.Random(505);
        float phase = 0f;
        return MakeClip("shout", 0.42f, t =>
        {
            float x = t / 0.42f;
            // El tono sube al gritar y baja al final: "¡HA!".
            float pitchCurve = x < 0.3f
                ? Mathf.Lerp(0.82f, 1.28f, x / 0.3f)
                : Mathf.Lerp(1.28f, 0.78f, (x - 0.3f) / 0.7f);
            float freq = basePitch * pitchCurve;
            phase += freq / SampleRate;

            // Voz: armónicos con énfasis en formantes de vocal abierta,
            // para que suene a garganta y no a pitido.
            float voice = 0f;
            for (int harmonic = 1; harmonic <= 8; harmonic++)
            {
                float harmonicFreq = freq * harmonic;
                float formant = Mathf.Exp(-Mathf.Pow((harmonicFreq - 750f) / 420f, 2f))
                              + 0.7f * Mathf.Exp(-Mathf.Pow((harmonicFreq - 1150f) / 500f, 2f));
                float weight = (0.25f + formant) / harmonic;
                voice += Mathf.Sin(2f * Mathf.PI * phase * harmonic) * weight;
            }

            float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.05f;
            // Ataque rápido, cuerpo sostenido y cierre suave.
            float envelope = Mathf.Clamp01(t / 0.03f)
                           * Mathf.Clamp01((0.42f - t) / 0.14f);
            // Pequeña caída a la mitad, como dos sílabas: "¡va-MOS!".
            envelope *= 1f - 0.35f * Mathf.Exp(-Mathf.Pow((x - 0.48f) / 0.07f, 2f));
            return (voice + breath) * envelope;
        });
    }

    // ---- Poderes por elemento ----

    static AudioClip BuildElementPower(string element)
    {
        switch (element)
        {
            case "fuego": return BuildFire(deep: false);
            case "magma": return BuildFire(deep: true);
            case "agua": return BuildWater();
            case "luz": return BuildChime(bright: true);
            case "luna": return BuildChime(bright: false);
            case "oscuridad": return BuildDarkness();
            case "trueno": return BuildThunder();
            case "hielo": return BuildIce();
            case "tierra": return BuildEarth(rocky: false);
            case "roca": return BuildEarth(rocky: true);
            case "acero": return BuildSteel();
            case "naturaleza": return BuildNature(plant: false);
            case "planta": return BuildNature(plant: true);
            case "bestia": return BuildBeast();
            case "ceniza": return BuildAsh();
            default: return BuildEnergy();
        }
    }

    // Fuego: llamarada que crepita. Magma: lo mismo, más grave y burbujeante.
    static AudioClip BuildFire(bool deep)
    {
        var rng = new System.Random(deep ? 612 : 611);
        float low = 0f;
        return MakeClip(deep ? "magma" : "fuego", 0.55f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            // El filtro se abre al salir la llamarada.
            float cutoff = Mathf.Lerp(0.03f, deep ? 0.16f : 0.3f, Mathf.Clamp01(t / 0.18f));
            low += cutoff * (noise - low);
            float whoosh = low * Mathf.Clamp01(t / 0.05f) * Decay(t, 5.5f);
            // Crepitación: chispas al azar.
            float crackle = rng.NextDouble() > 0.997 ? (float)rng.NextDouble() : 0f;
            float rumble = Tone(t, deep ? 58f : 78f, deep ? 40f : 55f, 0.55f) * Decay(t, 6f) * 0.5f;
            // Burbujas del magma.
            float bubble = deep
                ? Tone(t, 180f + 140f * Mathf.Sin(t * 40f), 180f, 0.55f) * Decay(t, 8f) * 0.18f
                : 0f;
            return whoosh * 1.4f + crackle * Decay(t, 4f) * 0.5f + rumble + bubble;
        });
    }

    // Agua: salpicadura con burbujas que bajan de tono.
    static AudioClip BuildWater()
    {
        var rng = new System.Random(621);
        float low = 0f;
        return MakeClip("agua", 0.5f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.2f * (noise - low);
            float splash = (noise - low) * Decay(t, 14f) * 0.5f + low * Decay(t, 7f) * 0.6f;
            // Burbujas: tonos cortos que caen, como "blup blup".
            float bubbles = 0f;
            for (int i = 0; i < 4; i++)
            {
                float start = i * 0.09f;
                if (t < start) continue;
                float local = t - start;
                bubbles += Tone(local, 950f - i * 110f, 380f, 0.16f) * Decay(local, 26f) * 0.35f;
            }
            return splash + bubbles;
        });
    }

    // Luz: campanitas brillantes que suben. Luna: las mismas, suaves.
    static AudioClip BuildChime(bool bright)
    {
        float[] notes = bright
            ? new[] { 1318f, 1760f, 2349f, 3136f }
            : new[] { 880f, 1175f, 1568f, 2093f };
        return MakeClip(bright ? "luz" : "luna", 0.6f, t =>
        {
            float value = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * (bright ? 0.07f : 0.11f);
                if (t < start) continue;
                float local = t - start;
                float attack = bright ? 1f : Mathf.Clamp01(local / 0.04f);
                value += Tone(local, notes[i], notes[i], 0.6f)
                       * Decay(local, bright ? 9f : 6f) * attack * 0.4f;
                value += Tone(local, notes[i] * 2f, notes[i] * 2f, 0.6f)
                       * Decay(local, 14f) * attack * 0.12f;
            }
            // Brillo final.
            value += Tone(t, bright ? 4200f : 3200f, bright ? 5200f : 3800f, 0.6f)
                   * Decay(t, 5f) * 0.06f;
            return value;
        });
    }

    // Oscuridad: zumbido grave y desafinado que se hunde.
    static AudioClip BuildDarkness()
    {
        var rng = new System.Random(631);
        float low = 0f;
        return MakeClip("oscuridad", 0.6f, t =>
        {
            float value = 0f;
            for (int harmonic = 1; harmonic <= 5; harmonic++)
            {
                float detune = 1f + (harmonic % 2 == 0 ? 0.006f : -0.004f);
                value += Tone(t, 220f * harmonic * detune, 55f * harmonic * detune, 0.6f)
                       / harmonic * 0.4f;
            }
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.05f * (noise - low);
            float envelope = Mathf.Clamp01(t / 0.04f) * Decay(t, 4.5f);
            return value * envelope + low * Decay(t, 5f) * 0.5f;
        });
    }

    // Trueno: chasquido eléctrico y retumbo.
    static AudioClip BuildThunder()
    {
        var rng = new System.Random(641);
        float low = 0f;
        return MakeClip("trueno", 0.6f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.06f * (noise - low);
            float crack = (noise - low) * Decay(t, 60f);
            float rumble = low * Decay(t, 6f) * 1.3f;
            float zap = Tone(t, 1900f, 180f, 0.18f) * Decay(t, 22f) * 0.35f;
            return crack + rumble + zap;
        });
    }

    // Hielo: cristales que tintinean agudo.
    static AudioClip BuildIce()
    {
        var rng = new System.Random(651);
        float low = 0f;
        float[] pings = { 2637f, 3520f, 4699f, 6272f };
        return MakeClip("hielo", 0.55f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.5f * (noise - low);
            float sparkle = (noise - low) * Decay(t, 18f) * 0.25f;
            float value = sparkle;
            for (int i = 0; i < pings.Length; i++)
            {
                float start = i * 0.06f;
                if (t < start) continue;
                float local = t - start;
                value += Tone(local, pings[i], pings[i] * 0.99f, 0.55f)
                       * Decay(local, 16f) * 0.35f;
            }
            return value;
        });
    }

    // Tierra: retumbo de suelo. Roca: retumbo con piedras que chocan.
    static AudioClip BuildEarth(bool rocky)
    {
        var rng = new System.Random(rocky ? 662 : 661);
        float low = 0f;
        return MakeClip(rocky ? "roca" : "tierra", 0.55f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.07f * (noise - low);
            float rumble = low * Decay(t, 7f) * 1.4f;
            float thump = Tone(t, 68f, 38f, 0.55f) * Decay(t, 9f) * 0.8f;
            float clacks = 0f;
            if (rocky)
            {
                for (int i = 0; i < 4; i++)
                {
                    float start = 0.03f + i * 0.09f;
                    if (t < start) continue;
                    float local = t - start;
                    clacks += Tone(local, 340f + i * 60f, 210f, 0.08f)
                            * Decay(local, 55f) * 0.4f;
                }
            }
            return rumble + thump + clacks;
        });
    }

    // Acero: golpe metálico con parciales inarmónicos, como una campana.
    static AudioClip BuildSteel()
    {
        float[] partials = { 617f, 925f, 1543f, 2311f, 3089f };
        return MakeClip("acero", 0.6f, t =>
        {
            float value = 0f;
            for (int i = 0; i < partials.Length; i++)
            {
                value += Tone(t, partials[i], partials[i], 0.6f)
                       * Decay(t, 7f + i * 3f) * (0.45f / (i + 1));
            }
            return value;
        });
    }

    // Naturaleza: hojas y un trino. Planta: hojas y notas de madera.
    static AudioClip BuildNature(bool plant)
    {
        var rng = new System.Random(plant ? 672 : 671);
        float low = 0f;
        return MakeClip(plant ? "planta" : "naturaleza", 0.55f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.35f * (noise - low);
            float leaves = (noise - low) * Mathf.Clamp01(t / 0.06f) * Decay(t, 7f) * 0.45f;
            float value = leaves;
            if (plant)
            {
                float[] notes = { 523f, 659f, 784f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float start = i * 0.1f;
                    if (t < start) continue;
                    float local = t - start;
                    value += Tone(local, notes[i], notes[i], 0.55f) * Decay(local, 18f) * 0.4f;
                    value += Tone(local, notes[i] * 3f, notes[i] * 3f, 0.55f) * Decay(local, 30f) * 0.1f;
                }
            }
            else
            {
                // Trino: dos barridos agudos hacia arriba.
                for (int i = 0; i < 2; i++)
                {
                    float start = 0.05f + i * 0.16f;
                    if (t < start) continue;
                    float local = t - start;
                    if (local > 0.13f) continue;
                    value += Tone(local, 1750f, 2650f, 0.13f)
                           * Mathf.Sin(Mathf.PI * local / 0.13f) * 0.3f;
                }
            }
            return value;
        });
    }

    // Bestia: gruñido grave con vibración.
    static AudioClip BuildBeast()
    {
        var rng = new System.Random(681);
        float phase = 0f;
        return MakeClip("bestia", 0.55f, t =>
        {
            float freq = Mathf.Lerp(95f, 62f, t / 0.55f);
            phase += freq / SampleRate;
            float growl = 0f;
            for (int harmonic = 1; harmonic <= 6; harmonic++)
                growl += Mathf.Sin(2f * Mathf.PI * phase * harmonic) / harmonic;
            // La vibración rápida de garganta del gruñido.
            float tremolo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 26f * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.08f;
            float envelope = Mathf.Clamp01(t / 0.04f) * Decay(t, 4f);
            return (growl * tremolo + noise) * envelope;
        });
    }

    // Ceniza: soplido suave de polvo y humo.
    static AudioClip BuildAsh()
    {
        var rng = new System.Random(691);
        float low = 0f;
        return MakeClip("ceniza", 0.55f, t =>
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += 0.18f * (noise - low);
            float hiss = (noise - low) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f)) * 0.6f;
            float puff = low * Decay(t, 8f) * 0.7f;
            return hiss + puff;
        });
    }

    // Sin elemento conocido: barrido de energía genérico.
    static AudioClip BuildEnergy()
    {
        return MakeClip("energia", 0.45f, t =>
            Tone(t, 320f, 1280f, 0.45f) * Decay(t, 6f) * 0.6f
            + Tone(t, 640f, 2560f, 0.45f) * Decay(t, 8f) * 0.25f);
    }
}
