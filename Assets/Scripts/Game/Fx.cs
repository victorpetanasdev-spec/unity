using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos visuales ligeros con reciclado de objetos: animaciones de sprites (impactos, explosiones),
/// partículas simples (polvo, chispas), textos flotantes y "hit stop" (congelar un instante al golpear).
/// </summary>
public class Fx : MonoBehaviour
{
    public static Fx Instance { get; private set; }

    class Particle
    {
        public Transform tr;
        public SpriteRenderer sr;
        public Vector2 vel;
        public float gravity, life, maxLife, spin, startScale, endScale;
        public Color color;
        public Sprite[] frames;
        public float fps;
        public bool active;
    }

    public class FloatingText
    {
        public string text;
        public Vector3 world;
        public Color color;
        public float born, life;
        public int size;
    }

    readonly List<Particle> particles = new List<Particle>();
    public readonly List<FloatingText> texts = new List<FloatingText>();
    float hitStopUntil;
    bool hitStopping;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; if (hitStopping) Time.timeScale = 1f; }

    // ------------------------------------------------------------------ API estática
    /// <summary>Animación de sprites que se reproduce una vez y desaparece.</summary>
    public static void Anim(Sprite[] frames, Vector3 pos, float fps = 18f, float scale = 1f, bool flip = false, Color? color = null, int order = 40)
    {
        if (Instance == null || frames == null || frames.Length == 0) return;
        // Normaliza el tamaño: 1 píxel del sprite = 1 píxel del juego, sea cual sea su "pixels per unit"
        if (frames[0] != null && frames[0].pixelsPerUnit > 0f) scale *= PixelArt.PPU / frames[0].pixelsPerUnit;
        var p = Instance.Get(order);
        p.frames = frames; p.fps = fps;
        p.maxLife = p.life = frames.Length / fps;
        p.vel = Vector2.zero; p.gravity = 0f; p.spin = 0f;
        p.startScale = p.endScale = scale;
        p.color = color ?? Color.white;
        p.tr.position = pos;
        p.tr.rotation = Quaternion.identity;
        p.sr.flipX = flip;
        p.sr.sprite = frames[0];
    }

    /// <summary>Puñado de partículas cuadradas (polvo, chispas, trozos).</summary>
    public static void Burst(Vector3 pos, Color color, int count, float speed, float gravity = 8f, float life = 0.5f, float size = 1f, Vector2? bias = null)
    {
        if (Instance == null) return;
        for (int i = 0; i < count; i++)
        {
            var p = Instance.Get(45);
            p.frames = null;
            p.sr.sprite = PixelArt.Dust;
            p.sr.flipX = false;
            float a = Random.Range(0f, Mathf.PI * 2f);
            float s = speed * Random.Range(0.4f, 1f);
            p.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s + (bias ?? Vector2.zero);
            p.gravity = gravity;
            p.maxLife = p.life = life * Random.Range(0.7f, 1.2f);
            p.spin = Random.Range(-360f, 360f);
            p.startScale = size * Random.Range(0.7f, 1.3f);
            p.endScale = 0f;
            p.color = color;
            p.tr.position = pos + (Vector3)(Random.insideUnitCircle * 0.15f);
            p.tr.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
        }
    }

    /// <summary>Polvo a los pies (saltos, aterrizajes, dash).</summary>
    public static void Dust(Vector3 feet, int count = 6, float dir = 0f)
    {
        Burst(feet + Vector3.up * 0.1f, new Color(1f, 1f, 1f, 0.55f), count, 2.2f, -1.5f, 0.45f, 1.1f, new Vector2(dir * 1.5f, 0.6f));
    }

    public static void Text(string text, Vector3 world, Color color, int size = 22, float life = 0.9f)
    {
        if (Instance == null) return;
        Instance.texts.Add(new FloatingText { text = text, world = world, color = color, born = Time.time, life = life, size = size });
    }

    /// <summary>Congela el juego unos milisegundos: da peso a los golpes.</summary>
    public static void HitStop(float seconds)
    {
        if (Instance == null || Time.timeScale == 0f) return;
        Instance.hitStopUntil = Mathf.Max(Instance.hitStopUntil, Time.unscaledTime + seconds);
        if (!Instance.hitStopping) Instance.StartCoroutine(Instance.HitStopRoutine());
    }

    IEnumerator HitStopRoutine()
    {
        hitStopping = true;
        Time.timeScale = 0.05f;
        while (Time.unscaledTime < hitStopUntil)
        {
            if (Time.timeScale == 0f) break;   // se ha abierto la pausa: la pausa manda
            yield return null;
        }
        if (Time.timeScale > 0f) Time.timeScale = 1f;
        hitStopping = false;
    }

    /// <summary>Quita todos los efectos (al cambiar de nivel).</summary>
    public static void Clear()
    {
        if (Instance == null) return;
        foreach (var p in Instance.particles) { p.active = false; p.tr.gameObject.SetActive(false); }
        Instance.texts.Clear();
    }

    // ------------------------------------------------------------------ Interno
    Particle Get(int order)
    {
        Particle p = null;
        foreach (var q in particles) if (!q.active) { p = q; break; }
        if (p == null)
        {
            if (particles.Count >= 400) p = particles[Random.Range(0, particles.Count)];
            else
            {
                var go = new GameObject("fx");
                go.transform.SetParent(transform, false);
                p = new Particle { tr = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                particles.Add(p);
            }
        }
        p.active = true;
        p.sr.sortingOrder = order;
        p.tr.gameObject.SetActive(true);
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var p in particles)
        {
            if (!p.active) continue;
            p.life -= dt;
            if (p.life <= 0f) { p.active = false; p.tr.gameObject.SetActive(false); continue; }
            float k = 1f - p.life / p.maxLife;   // 0 -> 1
            if (p.frames != null)
            {
                int f = Mathf.Min(p.frames.Length - 1, (int)(k * p.frames.Length));
                p.sr.sprite = p.frames[f];
                p.sr.color = p.color;
            }
            else
            {
                p.vel.y -= p.gravity * dt;
                p.vel *= 1f - 1.5f * dt;
                p.tr.position += (Vector3)(p.vel * dt);
                p.tr.Rotate(0f, 0f, p.spin * dt);
                var c = p.color; c.a *= 1f - k * k;
                p.sr.color = c;
            }
            p.tr.localScale = Vector3.one * Mathf.Lerp(p.startScale, p.endScale, k);
        }
        texts.RemoveAll(t => Time.time - t.born > t.life);
    }
}
