using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sonido del juego generado por código (síntesis tipo chiptune): efectos y una música distinta para cada mundo.
/// No necesita archivos de audio. Uso: GameAudio.Play(Sfx.Jump);  GameAudio.PlayMusic("NatureDay");
/// </summary>
public enum Sfx
{
    Jump, DoubleJump, Land, Swing, Shoot, Hit, EnemyDie, Hurt, PlayerDie, Gem, Heal, Relic, Checkpoint,
    Spring, Dash, Portal, UiMove, UiSelect, UiBack, Unlock, BossRoar, Explosion
}

public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    const int Rate = 22050;

    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Range(0f, 1f)] public float musicVolume = 0.45f;

    readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    readonly Dictionary<string, AudioClip> songs = new Dictionary<string, AudioClip>();
    readonly List<AudioSource> pool = new List<AudioSource>();
    AudioSource musicA, musicB;
    bool aActive = true;
    float fade = 1f;
    readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

    public static void Play(Sfx s, float volume = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.PlayInternal(s, volume, pitch);
    }

    public static void PlayMusic(string themeId)
    {
        if (Instance != null) Instance.PlayMusicInternal(themeId);
    }

    public static void StopMusic()
    {
        if (Instance != null) Instance.PlayMusicInternal(null);
    }

    void Awake()
    {
        Instance = this;
        sfxVolume = PlayerPrefs.GetFloat("ecos.sfx", 0.8f);
        musicVolume = PlayerPrefs.GetFloat("ecos.music", 0.45f);
        for (int i = 0; i < 12; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            pool.Add(src);
        }
        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        foreach (var m in new[] { musicA, musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0f; }
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public void SetVolumes(float sfx, float music)
    {
        sfxVolume = Mathf.Clamp01(sfx);
        musicVolume = Mathf.Clamp01(music);
        PlayerPrefs.SetFloat("ecos.sfx", sfxVolume);
        PlayerPrefs.SetFloat("ecos.music", musicVolume);
    }

    void Update()
    {
        // Fundido cruzado entre las dos fuentes de música (con tiempo real: funciona en pausa).
        fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 1.2f);
        var on = aActive ? musicA : musicB;
        var off = aActive ? musicB : musicA;
        on.volume = musicVolume * fade;
        off.volume = musicVolume * (1f - fade);
        if (off.isPlaying && fade >= 1f) off.Stop();
    }

    void PlayInternal(Sfx s, float volume, float pitch)
    {
        // Evita que el mismo sonido se acumule muchas veces en el mismo instante.
        if (lastPlayed.TryGetValue(s, out float t) && Time.unscaledTime - t < 0.035f) return;
        lastPlayed[s] = Time.unscaledTime;

        if (!clips.TryGetValue(s, out var clip) || clip == null) { clip = Build(s); clips[s] = clip; }
        AudioSource src = null;
        foreach (var p in pool) if (!p.isPlaying) { src = p; break; }
        if (src == null) src = pool[Random.Range(0, pool.Count)];
        src.pitch = pitch * Random.Range(0.96f, 1.04f);
        src.PlayOneShot(clip, volume * sfxVolume);
    }

    void PlayMusicInternal(string themeId)
    {
        var current = aActive ? musicA : musicB;
        AudioClip clip = null;
        if (!string.IsNullOrEmpty(themeId))
        {
            if (!songs.TryGetValue(themeId, out clip) || clip == null) { clip = MusicSynth.Render(themeId, Rate); songs[themeId] = clip; }
            if (current.clip == clip && current.isPlaying) return;
        }
        aActive = !aActive;
        var next = aActive ? musicA : musicB;
        next.clip = clip;
        if (clip != null) next.Play(); else next.Stop();
        fade = 0f;
    }

    // ================================================================== Efectos
    delegate float Wave(float t, float progress);

    static AudioClip Make(string name, float seconds, Wave w)
    {
        int n = Mathf.Max(1, (int)(seconds * Rate));
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float p = i / (float)n;
            float env = Mathf.Min(1f, p * 60f) * Mathf.Min(1f, (1f - p) * 12f);   // sin chasquidos
            data[i] = Mathf.Clamp(w(t, p) * env, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Sq(float ph, float duty = 0.5f) => (ph - Mathf.Floor(ph)) < duty ? 1f : -1f;
    static float Tri(float ph) { float f = ph - Mathf.Floor(ph); return 4f * Mathf.Abs(f - 0.5f) - 1f; }
    static uint seed = 22222;
    static float Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

    static AudioClip Build(Sfx s)
    {
        switch (s)
        {
            case Sfx.Jump:
                return Make("jump", 0.16f, (t, p) => Sq(t * Mathf.Lerp(260f, 620f, p) , 0.25f) * 0.28f * (1f - p));
            case Sfx.DoubleJump:
                return Make("djump", 0.2f, (t, p) => (Sq(t * Mathf.Lerp(420f, 980f, p), 0.25f) * 0.22f + Tri(t * Mathf.Lerp(840f, 1960f, p)) * 0.12f) * (1f - p));
            case Sfx.Land:
                return Make("land", 0.09f, (t, p) => Noise() * 0.3f * (1f - p) * (1f - p));
            case Sfx.Swing:
            {
                float lp = 0f;
                return Make("swing", 0.14f, (t, p) => { lp += (Noise() - lp) * Mathf.Lerp(0.6f, 0.08f, p); return lp * 0.9f * Mathf.Sin(p * Mathf.PI); });
            }
            case Sfx.Shoot:
                return Make("shoot", 0.16f, (t, p) => Sq(t * Mathf.Lerp(1400f, 180f, Mathf.Sqrt(p)), 0.5f) * 0.22f * (1f - p));
            case Sfx.Hit:
                return Make("hit", 0.12f, (t, p) => (Noise() * 0.45f + Sq(t * Mathf.Lerp(180f, 60f, p)) * 0.3f) * (1f - p) * (1f - p));
            case Sfx.EnemyDie:
                return Make("edie", 0.38f, (t, p) => (Noise() * 0.4f * (1f - p) + Sq(t * Mathf.Lerp(500f, 60f, p), 0.5f) * 0.18f * (1f - p)));
            case Sfx.Explosion:
            {
                float lp = 0f;
                return Make("boom", 0.6f, (t, p) => { lp += (Noise() - lp) * 0.15f; return lp * 1.6f * (1f - p) * (1f - p); });
            }
            case Sfx.Hurt:
                return Make("hurt", 0.25f, (t, p) => Sq(t * Mathf.Lerp(320f, 120f, p), 0.5f) * 0.3f * (1f - p) + Noise() * 0.1f * (1f - p));
            case Sfx.PlayerDie:
                return Make("pdie", 0.9f, (t, p) => Sq(t * Mathf.Lerp(440f, 55f, p) * (1f + 0.03f * Mathf.Sin(t * 60f)), 0.5f) * 0.3f * (1f - p));
            case Sfx.Gem:
                return Make("gem", 0.18f, (t, p) => Sq(t * (p < 0.35f ? 988f : 1319f), 0.5f) * 0.18f * (1f - p));
            case Sfx.Heal:
                return Make("heal", 0.35f, (t, p) => Tri(t * (p < 0.33f ? 523f : p < 0.66f ? 659f : 784f)) * 0.35f * (1f - p * 0.6f));
            case Sfx.Relic:
                return Make("relic", 0.7f, (t, p) =>
                {
                    float[] notes = { 784f, 988f, 1175f, 1568f, 1976f };
                    int idx = Mathf.Min(notes.Length - 1, (int)(p * 6f));
                    return (Sq(t * notes[idx], 0.25f) * 0.14f + Tri(t * notes[idx] * 0.5f) * 0.18f) * (1f - p * 0.7f);
                });
            case Sfx.Checkpoint:
                return Make("check", 0.6f, (t, p) =>
                {
                    float f = p < 0.25f ? 523f : p < 0.5f ? 784f : 1047f;
                    return (Tri(t * f) * 0.35f + Sq(t * f * 2f, 0.125f) * 0.06f) * (1f - p * 0.8f);
                });
            case Sfx.Spring:
                return Make("spring", 0.3f, (t, p) => Sq(t * (300f + 500f * p + 60f * Mathf.Sin(t * 90f)), 0.5f) * 0.2f * (1f - p));
            case Sfx.Dash:
            {
                float lp = 0f;
                return Make("dash", 0.2f, (t, p) => { lp += (Noise() - lp) * Mathf.Lerp(0.05f, 0.5f, p); return lp * 1.2f * (1f - p) + Sq(t * Mathf.Lerp(200f, 900f, p), 0.5f) * 0.06f * (1f - p); });
            }
            case Sfx.Portal:
                return Make("portal", 1.3f, (t, p) => (Tri(t * Mathf.Lerp(200f, 1200f, p * p)) * 0.3f + Sq(t * Mathf.Lerp(400f, 2400f, p * p), 0.25f) * 0.06f) * Mathf.Sin(p * Mathf.PI));
            case Sfx.UiMove:
                return Make("uimove", 0.05f, (t, p) => Sq(t * 880f, 0.5f) * 0.12f);
            case Sfx.UiSelect:
                return Make("uisel", 0.14f, (t, p) => Sq(t * (p < 0.4f ? 660f : 990f), 0.5f) * 0.15f);
            case Sfx.UiBack:
                return Make("uiback", 0.12f, (t, p) => Sq(t * (p < 0.4f ? 660f : 440f), 0.5f) * 0.13f);
            case Sfx.Unlock:
                return Make("unlock", 1.4f, (t, p) =>
                {
                    float[] notes = { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f, 1319f };
                    int idx = Mathf.Min(notes.Length - 1, (int)(p * 9f));
                    return (Sq(t * notes[idx], 0.5f) * 0.12f + Tri(t * notes[idx] * 0.5f) * 0.25f) * (1f - p * 0.5f);
                });
            case Sfx.BossRoar:
            {
                float lp = 0f;
                return Make("roar", 1.1f, (t, p) => { lp += (Noise() - lp) * 0.1f; return (lp * 1.4f + Sq(t * (70f + 20f * Mathf.Sin(t * 25f)), 0.5f) * 0.2f) * Mathf.Sin(p * Mathf.PI); });
            }
        }
        return Make("silence", 0.05f, (t, p) => 0f);
    }
}

/// <summary>
/// Compositor de música procedural. Cada mundo tiene su tonalidad, tempo, progresión de acordes y timbres.
/// La melodía se construye con motivos que se repiten (A A' B A) para que suene compuesta y no aleatoria.
/// </summary>
public static class MusicSynth
{
    class Style
    {
        public int root;            // nota MIDI de la tónica
        public bool minor;
        public float bpm;
        public int[] progression;   // grados (0..6) de la escala
        public float leadDuty = 0.5f;
        public float swing;
        public bool drums = true;
        public bool busyHats;
        public int seed;
    }

    static Style StyleFor(string id)
    {
        switch (id)
        {
            case "Title":         return new Style { root = 57, minor = true, bpm = 84, progression = new[] { 0, 5, 2, 6 }, leadDuty = 0.25f, drums = false, seed = 7 };
            case "NatureDay":     return new Style { root = 60, minor = false, bpm = 124, progression = new[] { 0, 4, 5, 3 }, leadDuty = 0.5f, seed = 11 };
            case "HauntedForest": return new Style { root = 57, minor = true, bpm = 102, progression = new[] { 0, 5, 3, 4 }, leadDuty = 0.25f, swing = 0.12f, seed = 23 };
            case "Ocean":         return new Style { root = 62, minor = false, bpm = 112, progression = new[] { 0, 5, 3, 4 }, leadDuty = 0.125f, swing = 0.1f, seed = 31 };
            case "NightTown":     return new Style { root = 55, minor = true, bpm = 116, progression = new[] { 0, 6, 5, 4 }, leadDuty = 0.5f, seed = 43 };
            case "AlienWorld":    return new Style { root = 58, minor = true, bpm = 120, progression = new[] { 0, 1, 0, 6 }, leadDuty = 0.125f, busyHats = true, seed = 59 };
            case "Cyberpunk":     return new Style { root = 52, minor = true, bpm = 132, progression = new[] { 0, 5, 6, 4 }, leadDuty = 0.25f, busyHats = true, seed = 67 };
            case "LavaCaves":     return new Style { root = 50, minor = true, bpm = 140, progression = new[] { 0, 0, 5, 6 }, leadDuty = 0.5f, busyHats = true, seed = 71 };
            case "Boss":          return new Style { root = 50, minor = true, bpm = 152, progression = new[] { 0, 1, 0, 6 }, leadDuty = 0.25f, busyHats = true, seed = 97 };
            case "Victory":       return new Style { root = 60, minor = false, bpm = 108, progression = new[] { 0, 3, 4, 0 }, leadDuty = 0.5f, seed = 5 };
            default:              return new Style { root = 60, minor = false, bpm = 120, progression = new[] { 0, 4, 5, 3 }, seed = 1 };
        }
    }

    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };

    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    struct Note { public int step, len, midi; public float vol; }

    public static AudioClip Render(string id, int rate)
    {
        var st = StyleFor(id);
        var rng = new System.Random(st.seed);
        int[] scale = st.minor ? Minor : Major;

        const int stepsPerBar = 16;            // semicorcheas
        const int bars = 16;                   // 4 vueltas de la progresión
        int totalSteps = stepsPerBar * bars;
        float stepSec = 60f / st.bpm / 4f;
        int n = Mathf.CeilToInt(totalSteps * stepSec * rate);
        var buf = new float[n];

        int Degree(int deg, int octave = 0)
        {
            int o = Mathf.FloorToInt(deg / 7f);
            int d = deg - o * 7;
            return st.root + scale[d] + 12 * (o + octave);
        }

        // ---------- Melodía: motivo de 2 compases + variación ----------
        List<Note> MakeMotif(int chordA, int chordB)
        {
            var notes = new List<Note>();
            int[] rhythm = rng.Next(3) switch
            {
                0 => new[] { 0, 3, 6, 8, 12, 16, 19, 22, 24, 28 },
                1 => new[] { 0, 2, 4, 8, 10, 12, 16, 20, 22, 24, 26 },
                _ => new[] { 0, 4, 6, 8, 12, 14, 16, 18, 24 },
            };
            int prev = 4;
            for (int i = 0; i < rhythm.Length; i++)
            {
                int step = rhythm[i];
                int next = i + 1 < rhythm.Length ? rhythm[i + 1] : 32;
                int chord = step < 16 ? chordA : chordB;
                bool strong = step % 4 == 0;
                int deg;
                if (strong) { int[] tones = { 0, 2, 4 }; deg = chord + tones[rng.Next(3)]; }
                else deg = prev + (rng.Next(2) == 0 ? -1 : 1) * (1 + rng.Next(2));
                // Mantiene la melodía en un registro cómodo
                while (deg > 11) deg -= 7;
                while (deg < 2) deg += 7;
                prev = deg;
                notes.Add(new Note { step = step, len = Mathf.Max(1, Mathf.Min(next - step, 6) - 1), midi = Degree(deg, 1), vol = strong ? 1f : 0.8f });
            }
            return notes;
        }

        var prog = st.progression;
        var motifA = MakeMotif(prog[0], prog[1]);
        var motifB = MakeMotif(prog[2], prog[3]);
        var motifC = MakeMotif(prog[2], prog[3]);
        var melody = new List<Note>();
        void AddMotif(List<Note> m, int offsetSteps, int transpose = 0)
        {
            foreach (var nt in m) melody.Add(new Note { step = nt.step + offsetSteps, len = nt.len, midi = nt.midi + transpose, vol = nt.vol });
        }
        // Estructura: intro sin melodía (vuelta 1), A-B (vuelta 2), A-C (vuelta 3), A-B una octava arriba suave (vuelta 4)
        AddMotif(motifA, 64); AddMotif(motifB, 96);
        AddMotif(motifA, 128); AddMotif(motifC, 160);
        AddMotif(motifA, 192, 0); AddMotif(motifB, 224, 0);

        // ---------- Render ----------
        uint noiseSeed = (uint)(st.seed * 7919 + 1);
        float Noise() { noiseSeed = noiseSeed * 1664525u + 1013904223u; return (noiseSeed >> 8) / 8388608f - 1f; }

        float StepTime(int step)
        {
            float t = step * stepSec;
            if (st.swing > 0f && step % 2 == 1) t += stepSec * st.swing;
            return t;
        }

        void AddTone(int startStep, int lenSteps, float f, float vol, int kind, float duty)
        {
            int s0 = (int)(StepTime(startStep) * rate);
            int len = (int)(lenSteps * stepSec * rate);
            float ph = 0f, inc = f / rate;
            for (int i = 0; i < len + rate / 40 && s0 + i < n; i++)
            {
                float p = i / (float)len;
                float env = i < 60 ? i / 60f : (i < len ? Mathf.Lerp(1f, 0.6f, p) : Mathf.Max(0f, 0.6f * (1f - (i - len) / (rate / 40f))));
                ph += inc;
                float frac = ph - Mathf.Floor(ph);
                float w = kind == 0 ? (frac < duty ? 1f : -1f) : 4f * Mathf.Abs(frac - 0.5f) - 1f;
                if (kind == 0 && i < len) w *= 1f + 0.004f * Mathf.Sin(i * 0.002f);   // vibrato muy leve
                buf[s0 + i] += w * vol * env;
            }
        }

        void AddDrum(int step, int kind, float vol)
        {
            int s0 = (int)(StepTime(step) * rate);
            int len = kind == 0 ? rate / 6 : kind == 1 ? rate / 7 : rate / 30;
            float ph = 0f;
            for (int i = 0; i < len && s0 + i < n; i++)
            {
                float p = i / (float)len;
                float w;
                if (kind == 0) { ph += Mathf.Lerp(150f, 45f, Mathf.Sqrt(p)) / rate; w = Mathf.Sin(ph * Mathf.PI * 2f) * (1f - p); }   // bombo
                else if (kind == 1) w = Noise() * (1f - p) * (1f - p) * 0.8f;                                                       // caja
                else w = Noise() * (1f - p) * 0.5f;                                                                               // charles
                buf[s0 + i] += w * vol;
            }
        }

        for (int bar = 0; bar < bars; bar++)
        {
            int chord = prog[bar % prog.Length];
            int b0 = bar * stepsPerBar;
            // Bajo (triángulo): tónica en corcheas con salto de quinta
            for (int s = 0; s < 16; s += 2)
            {
                int deg = (s % 8 == 6) ? chord + 4 : chord;
                AddTone(b0 + s, 2, Freq(Degree(deg, -1)), 0.32f, 1, 0.5f);
            }
            // Arpegio suave (pulso estrecho)
            int[] arp = { 0, 2, 4, 7 };
            for (int s = 0; s < 16; s++)
            {
                if (bar < 2 && s % 2 == 1) continue;
                AddTone(b0 + s, 1, Freq(Degree(chord + arp[s % 4], 0)), 0.055f, 0, 0.125f);
            }
            // Batería (desde la segunda vuelta)
            if (st.drums && bar >= 4)
            {
                for (int s = 0; s < 16; s++)
                {
                    if (s == 0 || s == 8 || (s == 10 && bar % 2 == 1)) AddDrum(b0 + s, 0, 0.5f);
                    if (s == 4 || s == 12) AddDrum(b0 + s, 1, 0.22f);
                    if (st.busyHats ? true : s % 2 == 0) AddDrum(b0 + s, 2, s % 4 == 2 ? 0.1f : 0.06f);
                }
            }
        }
        foreach (var nt in melody) AddTone(nt.step, nt.len, Freq(nt.midi), 0.13f * nt.vol, 0, st.leadDuty);

        // Normaliza y suaviza un poco (paso bajo de un polo) para que no resulte estridente.
        float max = 0.001f, lp = 0f;
        for (int i = 0; i < n; i++) { lp += (buf[i] - lp) * 0.55f; buf[i] = lp; max = Mathf.Max(max, Mathf.Abs(lp)); }
        float gain = 0.85f / max;
        for (int i = 0; i < n; i++) buf[i] *= gain;

        var clip = AudioClip.Create("music_" + id, n, 1, rate, false);
        clip.SetData(buf, 0);
        return clip;
    }
}
