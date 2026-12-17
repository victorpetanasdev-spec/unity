using UnityEngine;

/// <summary>
/// Enemigo volador (cuervo). Espera posado hasta ver al jugador; entonces vuela sobre él y se lanza en picado.
/// Tras el picado se retira hacia arriba y vuelve a intentarlo. Si pierde al jugador, regresa a su sitio.
///
/// Estados:  Perched → Hover → Dive → Retreat → Hover ... → Home → Perched
/// </summary>
public class FlyingEnemy : EnemyBase
{
    [Header("Vuelo")]
    public float hoverSpeed = 3.5f;
    public float diveSpeed = 10f;
    public float retreatSpeed = 5f;
    public float hoverHeight = 3.5f;       // altura sobre el jugador al acechar
    public float diveCooldown = 2.5f;
    public float diveMaxTime = 1.1f;
    public float bobAmplitude = 0.25f;
    public float bobFrequency = 3f;

    enum State { Perched, Hover, Dive, Retreat, Home }
    State state = State.Perched;

    Vector2 home;
    Vector2 diveDir;
    float nextDiveTime, stateEndTime;

    protected override void Start()
    {
        base.Start();
        home = transform.position;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (dead) return;

        animator.SetBool("Flying", state != State.Perched);
        if (health.IsStunned) return;

        switch (state)
        {
            case State.Perched: DoPerched(); break;
            case State.Hover: DoHover(); break;
            case State.Dive: DoDive(); break;
            case State.Retreat: DoRetreat(); break;
            case State.Home: DoHome(); break;
        }
    }

    void DoPerched()
    {
        rb.linearVelocity = Vector2.zero;
        if (CanSeeTarget(detectRange)) state = State.Hover;
    }

    void DoHover()
    {
        if (!HasTarget || !CanSeeTargetAnyHeight(loseRange)) { state = State.Home; return; }

        // Se coloca sobre el jugador, oscilando de lado a lado para ser menos predecible.
        Vector2 dest = new Vector2(
            target.position.x + Mathf.Sin(Time.time * 0.9f) * hoverHeight,
            target.position.y + hoverHeight);
        dest.y += Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;

        Vector2 to = dest - (Vector2)transform.position;
        rb.linearVelocity = Vector2.ClampMagnitude(to * 2f, hoverSpeed);
        Face(target.position.x - transform.position.x);

        if (Time.time >= nextDiveTime && to.magnitude < hoverHeight * 0.6f)
        {
            Vector2 aim = (Vector2)target.position + Vector2.up * 0.8f;
            diveDir = (aim - (Vector2)transform.position).normalized;
            stateEndTime = Time.time + diveMaxTime;
            state = State.Dive;
        }
    }

    void DoDive()
    {
        rb.linearVelocity = diveDir * diveSpeed;
        Face(diveDir.x);

        Bounds b = col.bounds;
        bool hitScenery = GroundProbe.Raycast(b.center, diveDir, b.extents.magnitude + 0.15f);
        if (Time.time >= stateEndTime || hitScenery)
        {
            nextDiveTime = Time.time + diveCooldown;
            stateEndTime = Time.time + 0.8f;
            state = State.Retreat;
        }
    }

    void DoRetreat()
    {
        Vector2 away = new Vector2(Mathf.Sign(diveDir.x) * 0.6f, 1f).normalized;
        rb.linearVelocity = away * retreatSpeed;
        Face(away.x);
        if (Time.time >= stateEndTime) state = State.Hover;
    }

    void DoHome()
    {
        Vector2 to = home - (Vector2)transform.position;
        if (to.magnitude < 0.3f) { state = State.Perched; return; }
        rb.linearVelocity = to.normalized * hoverSpeed;
        Face(to.x);
        if (CanSeeTarget(detectRange)) state = State.Hover;
    }

    // Para el vuelo importa la distancia total, no solo la altura.
    bool CanSeeTargetAnyHeight(float range)
    {
        return HasTarget && Vector2.Distance(target.position, transform.position) <= range * 1.5f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
    }
}
