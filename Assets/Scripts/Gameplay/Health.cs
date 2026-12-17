using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum Team { Player, Enemy }

/// <summary>
/// Vida de cualquier personaje. Gestiona daño, invulnerabilidad temporal, aturdimiento (stun),
/// retroceso (knockback), parpadeo de color y muerte.
/// Además hace que los personajes NO colisionen físicamente entre sí (solo con el escenario):
/// el daño se resuelve por código, no por choques de física.
/// </summary>
[DisallowMultipleComponent]
public class Health : MonoBehaviour
{
    public Team team = Team.Enemy;
    public int maxHealth = 3;
    [Tooltip("Segundos de invulnerabilidad tras recibir un golpe.")]
    public float invulnerabilityTime = 0.5f;
    [Tooltip("Segundos durante los que el personaje no puede moverse tras un golpe.")]
    public float stunTime = 0.25f;
    [Tooltip("Invulnerable por script (p. ej. el fantasma mientras se desvanece).")]
    public bool invulnerable;
    [Range(0f, 1f)] [Tooltip("0 = recibe todo el retroceso, 1 = no se mueve al recibir golpes (jefes).")]
    public float knockbackResistance;

    public SpriteRenderer flashRenderer;
    public Color flashColor = new Color(1f, 0.35f, 0.35f, 1f);

    public UnityEvent<int> onDamaged = new UnityEvent<int>();   // parámetro: vida restante
    public UnityEvent onDied = new UnityEvent();

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsStunned => Time.time < stunUntil;

    float invulnUntil, stunUntil;
    Rigidbody2D rb;
    Collider2D col;
    Color baseColor = Color.white;

    static readonly List<Health> all = new List<Health>();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        CurrentHealth = maxHealth;
        if (flashRenderer != null) baseColor = flashRenderer.color;
    }

    void OnEnable()
    {
        // Ningún personaje choca físicamente con otro personaje.
        foreach (var other in all)
            if (other != null && other.col != null && col != null)
                Physics2D.IgnoreCollision(col, other.col, true);
        all.Add(this);
    }

    void OnDisable() { all.Remove(this); }

    /// <returns>true si el golpe se ha aplicado.</returns>
    public bool TakeDamage(int amount, Vector2 sourcePosition, float knockback = 6f)
    {
        if (IsDead || invulnerable || Time.time < invulnUntil) return false;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        invulnUntil = Time.time + invulnerabilityTime;
        stunUntil = Time.time + stunTime;

        knockback *= 1f - knockbackResistance;
        if (rb != null && knockback > 0.01f && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
            if (dir == 0f) dir = 1f;
            rb.linearVelocity = new Vector2(dir * knockback, knockback * 0.6f);
        }

        onDamaged.Invoke(CurrentHealth);
        if (flashRenderer != null && gameObject.activeInHierarchy) StartCoroutine(Flash());

        if (CurrentHealth <= 0) Die();
        return true;
    }

    /// <summary>Mata al personaje ignorando la invulnerabilidad (caída al vacío, etc.).</summary>
    public void Kill()
    {
        if (IsDead) return;
        CurrentHealth = 0;
        Die();
    }

    void Die()
    {
        IsDead = true;
        onDied.Invoke();
    }

    /// <summary>Quita vida ignorando la invulnerabilidad y sin retroceso (caídas al vacío). Mata si llega a 0.</summary>
    public void LoseHealth(int amount)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        onDamaged.Invoke(CurrentHealth);
        if (CurrentHealth <= 0) Die();
    }

    /// <summary>Cura sin superar la vida máxima. Devuelve true si ha curado algo.</summary>
    public bool Heal(int amount)
    {
        if (IsDead || CurrentHealth >= maxHealth) return false;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        return true;
    }

    /// <summary>Cambia la vida máxima y rellena la vida (al crear el personaje con otras estadísticas).</summary>
    public void SetMaxHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        CurrentHealth = maxHealth;
    }

    /// <summary>Invulnerable durante unos segundos (al reaparecer, tras un dash...).</summary>
    public void GrantInvulnerability(float seconds)
    {
        invulnUntil = Mathf.Max(invulnUntil, Time.time + seconds);
    }

    public bool IsInvulnerable => invulnerable || Time.time < invulnUntil;

    public void Revive()
    {
        IsDead = false;
        CurrentHealth = maxHealth;
        invulnUntil = Time.time + 1f;
        if (flashRenderer != null) flashRenderer.color = baseColor;
    }

    IEnumerator Flash()
    {
        flashRenderer.color = flashColor;
        yield return new WaitForSeconds(0.1f);
        if (flashRenderer != null && !IsDead) flashRenderer.color = baseColor;
    }
}
