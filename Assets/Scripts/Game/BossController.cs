using System.Collections;
using UnityEngine;

/// <summary>
/// Jefe final: un enemigo de tierra gigante (reutiliza GroundEnemy) con mucha vida, saltos que hacen temblar
/// el suelo e invocaciones de esbirros voladores. Al bajar de la mitad de la vida se enfurece.
/// </summary>
[RequireComponent(typeof(GroundEnemy))]
public class BossController : MonoBehaviour
{
    public const float Scale = 1.7f;

    public int maxHealth = 40;
    public float summonInterval = 9f;

    LevelRuntime level;
    string[] minions;
    GroundEnemy ai;
    Health health;
    Rigidbody2D rb;
    SpriteRenderer sprite;
    bool enraged, awake, wasGrounded = true;
    float nextSummon;
    int alive;

    public void Init(LevelRuntime runtime, string[] minionIds)
    {
        level = runtime;
        minions = minionIds;
        ai = GetComponent<GroundEnemy>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        sprite = ai.sprite;

        health.SetMaxHealth(maxHealth);
        health.knockbackResistance = 1f;
        health.invulnerabilityTime = 0.12f;
        health.stunTime = 0f;

        ai.detectRange = 14f;
        ai.loseRange = 60f;
        ai.verticalRange = 12f;
        ai.chaseSpeed = 2.6f;
        ai.patrolSpeed = 1.2f;
        ai.hasMeleeAttack = true;
        ai.attackDamage = 2;
        ai.attackRange = 3.2f;
        ai.attackBoxSize *= Scale;
        ai.attackBoxOffset *= Scale;
        ai.attackCooldown = 1.6f;
        ai.canLeap = true;
        ai.leapRange = 10f;
        ai.leapCooldown = 4.5f;
        ai.leapVelocity = new Vector2(6f, 13f);
        ai.contactDamage = 1;
        ai.turnAtEdges = false;

        health.onDamaged.AddListener(OnDamaged);
        nextSummon = Time.time + 5f;
    }

    void OnDamaged(int hp)
    {
        if (!enraged && hp > 0 && hp <= maxHealth / 2)
        {
            enraged = true;
            ai.chaseSpeed = 3.6f;
            ai.leapCooldown = 3f;
            ai.attackCooldown = 1.1f;
            summonInterval = 6.5f;
            if (sprite != null) sprite.color = new Color(1f, 0.75f, 0.7f);
            GameAudio.Play(Sfx.BossRoar);
            GameCamera.Shake(0.4f, 0.6f);
            Fx.Text("¡El Guardián se enfurece!", transform.position + Vector3.up * 6f, new Color(1f, 0.5f, 0.4f), 28, 2f);
        }
    }

    void Update()
    {
        if (level == null || health == null || health.IsDead || !level.PlayerAlive) return;

        if (!awake)
        {
            // Despierta cuando el jugador entra en la arena
            if (Mathf.Abs(level.PlayerBounds.center.x - transform.position.x) < 13f)
            {
                awake = true;
                GameAudio.Play(Sfx.BossRoar);
                GameAudio.PlayMusic("Boss");
                GameCamera.Shake(0.35f, 0.8f);
                nextSummon = Time.time + 6f;
            }
            return;
        }

        // Temblor al aterrizar de un salto
        bool grounded = GroundProbe.IsGrounded(GetComponent<Collider2D>());
        if (grounded && !wasGrounded)
        {
            GameCamera.Shake(0.35f, 0.25f);
            GameAudio.Play(Sfx.Explosion, 0.5f, 0.7f);
            var b = GetComponent<Collider2D>().bounds;
            Fx.Dust(new Vector3(b.center.x - b.extents.x * 0.6f, b.min.y, 0f), 8, -1f);
            Fx.Dust(new Vector3(b.center.x + b.extents.x * 0.6f, b.min.y, 0f), 8, 1f);
        }
        wasGrounded = grounded;

        if (Time.time >= nextSummon)
        {
            nextSummon = Time.time + summonInterval;
            if (alive < 3 && minions != null && minions.Length > 0) StartCoroutine(Summon());
        }
    }

    IEnumerator Summon()
    {
        GameAudio.Play(Sfx.BossRoar, 0.7f, 1.2f);
        if (sprite != null) sprite.color = new Color(1f, 0.5f, 1f);
        yield return new WaitForSeconds(0.5f);
        if (sprite != null) sprite.color = enraged ? new Color(1f, 0.75f, 0.7f) : Color.white;
        if (health.IsDead) yield break;

        var db = GameFlow.Instance != null ? GameFlow.Instance.Database : null;
        if (db == null) yield break;
        int count = enraged ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            var def = db.GetEnemy(minions[Random.Range(0, minions.Length)]);
            if (def == null || def.prefab == null) continue;
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 pos = transform.position + new Vector3(side * 4f, 6f, 0f);
            pos.x = Mathf.Clamp(pos.x, 4f, level.Width - 4f);
            var go = Instantiate(def.prefab, level.transform);
            go.transform.position = pos;
            Fx.Anim(GameFlow.Instance.Database.energyFieldFrames, pos, 18f, 1.2f);
            level.HookEnemy(go, 1);
            alive++;
            var h = go.GetComponent<Health>();
            if (h != null) h.onDied.AddListener(() => alive--);
            // los esbirros persiguen al jugador desde el principio
            var fe = go.GetComponent<FlyingEnemy>();
            if (fe != null) { fe.detectRange = 30f; fe.verticalRange = 20f; }
        }
    }
}
