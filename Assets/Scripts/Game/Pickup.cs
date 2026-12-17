using UnityEngine;

public class Pickup : LevelObject
{
    public enum Kind { Gem, BigGem, Heart, Relic }

    public Kind kind;
    public int relicIndex;
    public bool dropped;          // soltado por un enemigo: sale disparado y luego vuela hacia el jugador

    Sprite[] frames;
    float fps = 10f, phase, born;
    Vector3 basePos;
    Vector2 vel;
    float size = 0.55f;
    SpriteRenderer glow;

    public void Setup(LevelRuntime runtime, Kind k, Sprite[] animFrames, Sprite still)
    {
        Init(runtime);
        kind = k;
        frames = animFrames;
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = frames != null && frames.Length > 0 ? frames[0] : still;
        sr.sortingOrder = 30;
        if (sr.sprite != null && sr.sprite.pixelsPerUnit > 0f)
            transform.localScale = Vector3.one * (PixelArt.PPU / sr.sprite.pixelsPerUnit);
        basePos = transform.position;
        phase = Random.Range(0f, 10f);
        born = Time.time;

        if (k == Kind.Relic || k == Kind.Heart)
        {
            // halo suave para que destaquen
            var g = new GameObject("glow");
            g.transform.SetParent(transform, false);
            glow = g.AddComponent<SpriteRenderer>();
            glow.sprite = PixelArt.Glow;
            glow.sortingOrder = 29;
            glow.color = k == Kind.Relic ? new Color(0.4f, 0.9f, 1f, 0.45f) : new Color(1f, 0.4f, 0.45f, 0.35f);
            g.transform.localScale = Vector3.one * (k == Kind.Relic ? 0.9f : 0.6f);
            size = 0.7f;
        }
    }

    public void Launch(Vector2 velocity)
    {
        dropped = true;
        vel = velocity;
        born = Time.time;
    }

    void Update()
    {
        if (level == null) return;
        float t = Time.time + phase;
        if (frames != null && frames.Length > 1) sr.sprite = frames[(int)(t * fps) % frames.Length];

        if (dropped)
        {
            float age = Time.time - born;
            if (age < 0.35f)
            {
                vel.y -= 18f * Time.deltaTime;
                transform.position += (Vector3)(vel * Time.deltaTime);
            }
            else if (level.PlayerAlive)
            {
                // Imán: vuela hacia el jugador cada vez más rápido
                Vector3 target = level.PlayerBounds.center;
                float speed = 6f + (age - 0.35f) * 30f;
                transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            }
        }
        else
        {
            float bob = kind == Kind.Relic ? 0.18f : 0.08f;
            transform.position = basePos + Vector3.up * Mathf.Sin(t * 3f) * bob;
            if (glow != null) glow.transform.localScale = Vector3.one * ((kind == Kind.Relic ? 0.9f : 0.6f) + Mathf.Sin(t * 4f) * 0.08f);
        }

        var p = transform.position;
        if (PlayerTouches(level, new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size)))
        {
            level.Collect(this);
            Destroy(gameObject);
        }
    }
}
