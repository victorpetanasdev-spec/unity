using UnityEngine;

public class TipZone : LevelObject
{
    public string text;
    public float radius = 3.5f;

    void Update()
    {
        if (level == null || !level.PlayerAlive) return;
        if (Mathf.Abs(level.PlayerBounds.center.x - transform.position.x) < radius) level.ShowTip(text);
    }
}
