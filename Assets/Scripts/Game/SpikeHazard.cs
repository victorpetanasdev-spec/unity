using UnityEngine;

public class SpikeHazard : LevelObject
{
    public Rect area;

    void Update()
    {
        if (level == null || !level.PlayerAlive) return;
        // Solo la mitad baja de la celda hace daño (perdona los roces con las puntas)
        if (!PlayerTouches(level, area)) return;
        var pc = level.Player;
        if (pc.Health.IsInvulnerable || pc.IsDashing) return;
        Vector2 source = new Vector2(pc.transform.position.x - pc.FacingDir * 0.5f, area.yMin - 1f);
        if (pc.Health.TakeDamage(1, source, 6f)) pc.Bounce(1.6f);
    }
}
