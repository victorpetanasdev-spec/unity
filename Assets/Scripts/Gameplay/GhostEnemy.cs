using UnityEngine;

/// <summary>
/// Fantasma. Flota en el sitio hasta ver al jugador, lanza un chillido y lo persigue atravesando paredes.
/// Cada cierto tiempo se desvanece (invulnerable e intangible), reaparece cerca del jugador y sigue persiguiendo.
///
/// Estados:  Idle → Shriek → Chase → Vanishing → Hidden → Appearing → Chase ...
/// El collider es un trigger y el Rigidbody2D es Kinematic, por eso no le afectan los muros.
/// </summary>
public class GhostEnemy : EnemyBase
{
    [Header("Movimiento")]
    public float floatSpeed = 2.3f;
    public float bobAmplitude = 0.25f;
    public float bobFrequency = 1.5f;

    [Header("Desaparición")]
    public float vanishInterval = 6f;
    public float vanishAnimTime = 0.7f;
    public float hiddenTime = 1.2f;
    public float appearAnimTime = 0.6f;
    public float reappearDistance = 3.5f;
    public float shriekTime = 0.7f;

    enum State { Idle, Shriek, Chase, Vanishing, Hidden, Appearing }
    State state = State.Idle;

    Vector2 home;
    float stateEndTime, nextVanishTime;

    protected override void Start()
    {
        base.Start();
        home = transform.position;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (dead) return;

        animator.SetBool("Chasing", state == State.Chase);
        if (health.IsStunned) { rb.linearVelocity = Vector2.zero; return; }

        switch (state)
        {
            case State.Idle: DoIdle(); break;
            case State.Shriek: DoShriek(); break;
            case State.Chase: DoChase(); break;
            case State.Vanishing: DoVanishing(); break;
            case State.Hidden: DoHidden(); break;
            case State.Appearing: DoAppearing(); break;
        }
    }

    void DoIdle()
    {
        // Flota arriba y abajo alrededor de su posición inicial.
        float y = home.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        rb.linearVelocity = new Vector2(0f, (y - transform.position.y) * 4f);

        if (CanSeeTarget(detectRange))
        {
            state = State.Shriek;
            stateEndTime = Time.time + shriekTime;
            rb.linearVelocity = Vector2.zero;
            animator.SetTrigger("Shriek");
            Face(DirToTarget());
        }
    }

    void DoShriek()
    {
        rb.linearVelocity = Vector2.zero;
        if (Time.time >= stateEndTime)
        {
            state = State.Chase;
            nextVanishTime = Time.time + vanishInterval;
        }
    }

    void DoChase()
    {
        if (!HasTarget || Vector2.Distance(target.position, transform.position) > loseRange)
        {
            home = transform.position;
            state = State.Idle;
            return;
        }

        Vector2 aim = (Vector2)target.position + Vector2.up * 0.9f;
        Vector2 to = aim - (Vector2)transform.position;
        Vector2 vel = to.normalized * floatSpeed;
        vel.y += Mathf.Cos(Time.time * bobFrequency * 2f) * bobAmplitude * 2f;
        rb.linearVelocity = to.magnitude > 0.3f ? vel : Vector2.zero;
        Face(to.x);

        if (Time.time >= nextVanishTime)
        {
            state = State.Vanishing;
            stateEndTime = Time.time + vanishAnimTime;
            health.invulnerable = true;
            rb.linearVelocity = Vector2.zero;
            animator.SetTrigger("Vanish");
        }
    }

    void DoVanishing()
    {
        rb.linearVelocity = Vector2.zero;
        if (Time.time >= stateEndTime)
        {
            state = State.Hidden;
            stateEndTime = Time.time + hiddenTime;
            sprite.enabled = false;
            col.enabled = false;
            contactEnabled = false;
        }
    }

    void DoHidden()
    {
        if (Time.time < stateEndTime) return;

        // Reaparece a un lado del jugador, algo por encima del suelo.
        if (HasTarget)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector2 pos = (Vector2)target.position + new Vector2(side * reappearDistance, 1.2f);
            transform.position = pos;
            rb.position = pos;
        }
        sprite.enabled = true;
        col.enabled = true;
        animator.SetTrigger("Appear");
        state = State.Appearing;
        stateEndTime = Time.time + appearAnimTime;
    }

    void DoAppearing()
    {
        rb.linearVelocity = Vector2.zero;
        if (HasTarget) Face(DirToTarget());
        if (Time.time >= stateEndTime)
        {
            health.invulnerable = false;
            contactEnabled = true;
            nextVanishTime = Time.time + vanishInterval;
            state = State.Chase;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectRange);
    }
}
