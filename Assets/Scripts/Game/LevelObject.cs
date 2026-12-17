using UnityEngine;

/// <summary>Objetos interactivos del nivel. Todos detectan al jugador comparando cajas (sin triggers de física).</summary>
public abstract class LevelObject : MonoBehaviour
{
    protected LevelRuntime level;
    protected SpriteRenderer sr;

    public virtual void Init(LevelRuntime runtime)
    {
        level = runtime;
        sr = GetComponent<SpriteRenderer>();
    }

    protected static bool PlayerTouches(LevelRuntime lvl, Rect r)
    {
        if (lvl == null || !lvl.PlayerAlive) return false;
        var b = lvl.PlayerBounds;
        return b.max.x > r.xMin && b.min.x < r.xMax && b.max.y > r.yMin && b.min.y < r.yMax;
    }
}
