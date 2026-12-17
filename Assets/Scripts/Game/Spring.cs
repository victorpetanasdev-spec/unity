using UnityEngine;

public class Spring : LevelObject
{
    public float bounceHeight = 8f;
    float pressedUntil;

    void Update()
    {
        if (level == null) return;
        sr.sprite = Time.time < pressedUntil ? PixelArt.SpringPressed : PixelArt.Spring;
        if (!level.PlayerAlive) return;

        var pc = level.Player;
        var p = transform.position;
        float top = p.y + 9 * PixelArt.PixelSize;
        var zone = new Rect(p.x - 0.55f, top - 0.35f, 1.1f, 0.6f);
        var b = level.PlayerBounds;
        bool feetIn = b.min.y > zone.yMin - 0.2f && b.min.y < zone.yMax && b.max.x > zone.xMin && b.min.x < zone.xMax;
        if (feetIn && pc.Body.linearVelocity.y <= 0.5f)
        {
            pc.Bounce(bounceHeight);
            pressedUntil = Time.time + 0.18f;
            GameAudio.Play(Sfx.Spring);
            Fx.Burst(new Vector3(p.x, top, 0f), new Color(1f, 0.9f, 0.6f, 0.9f), 8, 4f, 6f, 0.35f);
        }
    }
}
