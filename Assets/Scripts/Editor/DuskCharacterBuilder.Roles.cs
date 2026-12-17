#if UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Configuración por ROL para los personajes nuevos (ver DuskCharacterBuilder.Extra.cs).
/// Los roles reutilizan los mismos scripts de comportamiento que los personajes originales.
/// </summary>
public static partial class DuskCharacterBuilder
{
    static void ConfigureByRole(CharDef def, GameObject root, Health health, SpriteRenderer sr, Animator animator,
                                SpriteFacing2D facing, Rigidbody2D rb, float k, float s, float bodyW, float bodyH)
    {
        switch (def.role)
        {
            case "player":
            {
                root.tag = "Player";
                health.team = Team.Player; health.maxHealth = def.hp; health.invulnerabilityTime = 1f; health.stunTime = 0.2f;
                var pc = root.AddComponent<PlayerController2D>();
                pc.animator = animator; pc.facing = facing;
                AssignInput(pc);
                pc.moveSpeed = 6f * k; pc.acceleration = 60f * k; pc.jumpHeight = 2.6f * k;
                float reach = def.reachPx * s;
                pc.attackBoxSize = new Vector2(reach + bodyW * 0.5f, bodyH * 1.15f);
                pc.attackBoxOffset = new Vector2((reach - bodyW * 0.5f) * 0.5f, bodyH * 0.5f);
                pc.attackHitDelay = 2f / 16f; pc.attackCooldown = 0.4f; pc.attackKnockback = 7f * k;
                pc.fallLimit = 40f * k;
                break;
            }
            case "ground":   // patrulla y persigue a velocidad media
                ConfigureEnemy(root, health, sr, animator, facing, def.hp, 0.3f, 0.25f);
                ConfigureGround(root, k, patrol: 1.4f, chase: 3.2f, patrolDist: 4f, detect: 7f, lose: 11f, contact: 1);
                break;
            case "fast":     // rápido y frágil
                ConfigureEnemy(root, health, sr, animator, facing, def.hp, 0.3f, 0.3f);
                ConfigureGround(root, k, patrol: 1.8f, chase: 5f, patrolDist: 5f, detect: 8f, lose: 12f, contact: 1);
                break;
            case "heavy":    // lento y resistente
                ConfigureEnemy(root, health, sr, animator, facing, def.hp, 0.4f, 0.1f);
                ConfigureGround(root, k, patrol: 0.9f, chase: 1.8f, patrolDist: 3f, detect: 7f, lose: 10f, contact: 1);
                break;
            case "leaper":   // no camina: salta hacia el jugador
            {
                ConfigureEnemy(root, health, sr, animator, facing, def.hp, 0.3f, 0.25f);
                var g = ConfigureGround(root, k, patrol: 0f, chase: 0f, patrolDist: 0f, detect: 8f, lose: 12f, contact: 1);
                g.canLeap = true; g.leapRange = 8f * k; g.leapCooldown = 1.6f; g.leapVelocity = new Vector2(6f * k, 10f * k);
                break;
            }
            case "flyer":
            {
                ConfigureEnemy(root, health, sr, animator, facing, def.hp, 0.3f, 0.2f);
                rb.gravityScale = 0f;
                var f = root.AddComponent<FlyingEnemy>();
                f.animator = animator; f.facing = facing; f.sprite = sr;
                f.detectRange = 9f * k; f.loseRange = 14f * k; f.verticalRange = 6f * k;
                f.hoverSpeed = 3.2f * k; f.diveSpeed = 9f * k; f.retreatSpeed = 5f * k; f.hoverHeight = 3.5f * k;
                f.contactDamage = 1; f.contactKnockback = 6f * k;
                break;
            }
            default:
                Debug.LogWarning($"[{def.name}] sin rol; se deja sin comportamiento.");
                break;
        }
    }
}
#endif
