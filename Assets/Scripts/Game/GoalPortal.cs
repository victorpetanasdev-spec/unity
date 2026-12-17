using UnityEngine;

public class GoalPortal : LevelObject
{
    public bool open = true;
    bool used;
    float t;
    SpriteRenderer glow;
    const int Frames = 8;

    public override void Init(LevelRuntime runtime)
    {
        base.Init(runtime);
        sr.sortingOrder = 4;
        var g = new GameObject("glow");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 24 * PixelArt.PixelSize, 0f);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = PixelArt.Glow;
        glow.sortingOrder = 3;
        glow.color = new Color(0.7f, 0.5f, 1f, 0.5f);
        g.transform.localScale = Vector3.one * 1.8f;
        level.AttachLight(transform, new Vector3(0f, 1.2f, 0f), new Color(0.75f, 0.55f, 1f), 6f, 1.2f);
        SetOpen(open);
    }

    public void SetOpen(bool value)
    {
        open = value;
        gameObject.SetActive(value);
    }

    void Update()
    {
        if (level == null || !open) return;
        t += Time.deltaTime;
        sr.sprite = PixelArt.PortalFrame((int)(t * 10f) % Frames, Frames);
        if (glow != null) glow.color = new Color(0.7f, 0.5f, 1f, 0.4f + Mathf.Sin(t * 3f) * 0.12f);
        if (Random.value < 0.2f)
            Fx.Burst(transform.position + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 2.2f), 0f),
                     new Color(0.8f, 0.6f, 1f, 0.8f), 1, 0.8f, -1.5f, 0.8f, 0.8f);
        if (used) return;
        var p = transform.position;
        if (PlayerTouches(level, new Rect(p.x - 0.5f, p.y + 0.2f, 1f, 2f)))
        {
            used = true;
            level.ReachGoal(this);
        }
    }
}
