using System.Collections;
using UnityEngine;

/// <summary>
/// Base común de todos los enemigos: referencias, búsqueda del jugador, daño por contacto y muerte.
/// Cada tipo de enemigo hereda de esta clase y añade su propio comportamiento (patrulla, vuelo, etc.).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;
    public SpriteFacing2D facing;
    public SpriteRenderer sprite;

    [Header("Daño por contacto")]
    public int contactDamage = 1;
    public float contactKnockback = 6f;

    [Header("Detección (unidades de mundo)")]
    public float detectRange = 8f;
    public float loseRange = 12f;
    [Tooltip("Diferencia máxima de altura para detectar al jugador.")]
    public float verticalRange = 3.5f;

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected Health health;
    protected Transform target;
    protected Health targetHealth;
    protected bool dead;
    protected bool contactEnabled = true;

    protected bool HasTarget => target != null && targetHealth != null && !targetHealth.IsDead;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();
    }

    protected virtual void Start()
    {
        health.onDied.AddListener(OnDied);
    }

    protected virtual void FixedUpdate()
    {
        if (dead) return;
        FindTarget();
        TickContactDamage();
    }

    protected void FindTarget()
    {
        if (HasTarget) return;
        var p = PlayerController2D.Instance;
        if (p != null) { target = p.transform; targetHealth = p.GetComponent<Health>(); }
    }

    /// <summary>¿Está el jugador a menos de "range" en horizontal y dentro del rango vertical?</summary>
    protected bool CanSeeTarget(float range)
    {
        if (!HasTarget) return false;
        Vector2 d = target.position - transform.position;
        return Mathf.Abs(d.x) <= range && Mathf.Abs(d.y) <= verticalRange;
    }

    protected float DirToTarget()
    {
        return HasTarget ? Mathf.Sign(target.position.x - transform.position.x) : 0f;
    }

    protected void Face(float dx)
    {
        if (facing != null && Mathf.Abs(dx) > 0.05f) facing.SetFacing(dx > 0f ? 1 : -1);
    }

    void TickContactDamage()
    {
        if (contactDamage <= 0 || !contactEnabled || !HasTarget) return;
        Bounds b = col.bounds;
        foreach (var hit in Physics2D.OverlapBoxAll(b.center, b.size, 0f))
        {
            var hp = hit.GetComponentInParent<Health>();
            if (hp != null && hp.team == Team.Player)
                hp.TakeDamage(contactDamage, transform.position, contactKnockback);
        }
    }

    protected virtual void OnDied()
    {
        dead = true;
        rb.linearVelocity = Vector2.zero;
        col.enabled = false;
        rb.simulated = false;
        if (sprite != null && !sprite.enabled) sprite.enabled = true;
        StartCoroutine(FadeAndDestroy());
    }

    IEnumerator FadeAndDestroy()
    {
        const float duration = 0.6f;
        float t = 0f;
        Color c = sprite != null ? sprite.color : Color.white;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (sprite != null)
            {
                c.a = 1f - t / duration;
                sprite.color = c;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
