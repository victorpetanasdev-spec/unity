using UnityEngine;

/// <summary>
/// Consultas de física que ignoran a los propios personajes: solo cuenta el escenario
/// (colliders sólidos que no pertenecen a ningún Health).
/// </summary>
public static class GroundProbe
{
    public static bool IsSolid(Collider2D c)
    {
        return c != null && !c.isTrigger && c.GetComponentInParent<Health>() == null;
    }

    /// <summary>¿Hay suelo justo bajo los pies del collider?</summary>
    public static bool IsGrounded(Collider2D col, float skin = 0.1f)
    {
        Bounds b = col.bounds;
        var center = new Vector2(b.center.x, b.min.y - skin * 0.25f);
        var size = new Vector2(b.size.x * 0.9f, skin);
        foreach (var h in Physics2D.OverlapBoxAll(center, size, 0f))
            if (IsSolid(h)) return true;
        return false;
    }

    /// <summary>¿Golpea el rayo contra el escenario?</summary>
    public static bool Raycast(Vector2 origin, Vector2 direction, float distance)
    {
        foreach (var hit in Physics2D.RaycastAll(origin, direction, distance))
            if (IsSolid(hit.collider)) return true;
        return false;
    }
}
