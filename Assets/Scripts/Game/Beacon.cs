using UnityEngine;

public class Beacon : LevelObject
{
    public bool lit;
    GameObject lightObj;
    SpriteRenderer flame;

    public override void Init(LevelRuntime runtime)
    {
        base.Init(runtime);
        sr.sprite = PixelArt.BeaconOff;
        sr.sortingOrder = 5;
    }

    void Update()
    {
        if (level == null) return;
        if (flame != null)
        {
            float t = Time.time;
            flame.color = new Color(1f, 0.75f, 0.35f, 0.55f + Mathf.Sin(t * 9f) * 0.08f + Mathf.Sin(t * 23f) * 0.05f);
            flame.transform.localScale = Vector3.one * (0.9f + Mathf.Sin(t * 7f) * 0.06f);
        }
        if (lit) return;
        var p = transform.position;
        if (PlayerTouches(level, new Rect(p.x - 0.6f, p.y, 1.2f, 1.6f))) Light();
    }

    void Light()
    {
        lit = true;
        sr.sprite = PixelArt.BeaconOn;
        Vector3 top = transform.position + Vector3.up * 20 * PixelArt.PixelSize;
        var g = new GameObject("flame");
        g.transform.SetParent(transform, false);
        g.transform.position = top;
        flame = g.AddComponent<SpriteRenderer>();
        flame.sprite = PixelArt.Glow;
        flame.sortingOrder = 6;
        lightObj = level.AttachLight(transform, top - transform.position, new Color(1f, 0.7f, 0.35f), 5f, 1.1f);
        level.ReachCheckpoint(this);
        Fx.Burst(top, new Color(1f, 0.85f, 0.4f), 18, 5f, 2f, 0.8f);
        Fx.Text("¡Faro encendido!", top + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.5f), 22, 1.4f);
        GameAudio.Play(Sfx.Checkpoint);
    }
}
