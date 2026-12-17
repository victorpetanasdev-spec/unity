using System.Collections;
using UnityEngine;

/// <summary>
/// Enemigo terrestre configurable. Con distintos valores sirve para el perro infernal (rápido, solo contacto),
/// el hombre lobo (salta sobre el jugador) y el ogro (lento, ataque cuerpo a cuerpo con animación).
///
/// Máquina de estados:  Patrol ⇄ Wait → Chase → (Attack | Leap) → Chase → Patrol
/// </summary>
public class GroundEnemy : EnemyBase
{
    [Header("Movimiento")]
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 4f;
    public float patrolDistance = 4f;
    public float waitTime = 1f;
    public bool turnAtEdges = true;

    [Header("Ataque cuerpo a cuerpo (con animación)")]
    public bool hasMeleeAttack = false;
    public float attackRange = 1.8f;
    public int attackDamage = 2;
    public float attackWindup = 0.3f;     // segundos hasta que el golpe hace daño
    public float attackDuration = 0.7f;   // duración total de la animación
    public float attackCooldown = 1.8f;
    public Vector2 attackBoxSize = new Vector2(2f, 1.5f);
    public Vector2 attackBoxOffset = new Vector2(1f, 0.8f);   // relativo a los pies, mirando a la derecha
    public float attackKnockback = 9f;

    [Header("Salto sobre el jugador")]
    public bool canLeap = false;
    public float leapRange = 4.5f;
    public float leapCooldown = 2.5f;
    public Vector2 leapVelocity = new Vector2(7f, 9f);

    enum State { Patrol, Wait, Chase, Attack, Leap }
    State state = State.Patrol;

    float originX, stateTimer, nextAttackTime, nextLeapTime, leapStartTime;
    int patrolDir = 1;

    protected override void Start()
    {
        base.Start();
        originX = transform.position.x;
        patrolDir = Random.value < 0.5f ? -1 : 1;
        Face(patrolDir);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (dead) return;

        bool grounded = GroundProbe.IsGrounded(col);
        animator.SetBool("Grounded", grounded);
        animator.SetFloat("VelY", rb.linearVelocity.y);
        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool("Chasing", state == State.Chase || state == State.Attack || state == State.Leap);

        if (health.IsStunned) return;   // dejamos que actúe el retroceso

        switch (state)
        {
            case State.Patrol: DoPatrol(grounded); break;
            case State.Wait: DoWait(); break;
            case State.Chase: DoChase(grounded); break;
            case State.Leap: DoLeap(grounded); break;
            case State.Attack: SetVelocityX(0f); break;
        }
    }

    // ---------- Estados ----------
    void DoPatrol(bool grounded)
    {
        if (CanSeeTarget(detectRange)) { state = State.Chase; return; }

        float x = transform.position.x;
        bool beyondLimit = (patrolDir > 0 && x >= originX + patrolDistance) || (patrolDir < 0 && x <= originX - patrolDistance);
        if (beyondLimit || (grounded && BlockedAhead(patrolDir)))
        {
            patrolDir = -patrolDir;
            Face(patrolDir);
            state = State.Wait;
            stateTimer = waitTime;
            SetVelocityX(0f);
            return;
        }
        Face(patrolDir);
        SetVelocityX(patrolDir * patrolSpeed);
    }

    void DoWait()
    {
        SetVelocityX(0f);
        if (CanSeeTarget(detectRange)) { state = State.Chase; return; }
        stateTimer -= Time.fixedDeltaTime;
        if (stateTimer <= 0f) state = State.Patrol;
    }

    void DoChase(bool grounded)
    {
        if (!HasTarget || !CanSeeTarget(loseRange))
        {
            originX = transform.position.x;   // vuelve a patrullar desde donde está
            state = State.Patrol;
            return;
        }

        float dx = target.position.x - transform.position.x;
        int dir = dx >= 0f ? 1 : -1;
        Face(dir);

        if (hasMeleeAttack && grounded && Mathf.Abs(dx) <= attackRange && Time.time >= nextAttackTime)
        {
            StartCoroutine(AttackRoutine());
            return;
        }
        if (canLeap && grounded && Mathf.Abs(dx) <= leapRange && Mathf.Abs(dx) > 1f && Time.time >= nextLeapTime)
        {
            nextLeapTime = Time.time + leapCooldown;
            leapStartTime = Time.time;
            rb.linearVelocity = new Vector2(dir * leapVelocity.x, leapVelocity.y);
            state = State.Leap;
            return;
        }

        bool stop = Mathf.Abs(dx) < 0.4f || (grounded && BlockedAhead(dir));
        SetVelocityX(stop ? 0f : dir * chaseSpeed);
    }

    void DoLeap(bool grounded)
    {
        // El salto termina al volver a tocar el suelo (tras un pequeño margen para despegar).
        if (grounded && Time.time > leapStartTime + 0.2f) state = State.Chase;
    }

    IEnumerator AttackRoutine()
    {
        state = State.Attack;
        SetVelocityX(0f);
        animator.SetTrigger("Attack");

        yield return new WaitForSeconds(attackWindup);
        if (!dead)
        {
            int d = facing != null ? facing.Dir : 1;
            Vector2 center = (Vector2)transform.position + new Vector2(attackBoxOffset.x * d, attackBoxOffset.y);
            foreach (var hit in Physics2D.OverlapBoxAll(center, attackBoxSize, 0f))
            {
                var hp = hit.GetComponentInParent<Health>();
                if (hp != null && hp.team == Team.Player)
                    hp.TakeDamage(attackDamage, transform.position, attackKnockback);
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - attackWindup));
        nextAttackTime = Time.time + attackCooldown;
        if (!dead) state = State.Chase;
    }

    // ---------- Utilidades ----------
    void SetVelocityX(float vx)
    {
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    /// <summary>Pared delante o (si turnAtEdges) vacío delante de los pies.</summary>
    bool BlockedAhead(int dir)
    {
        Bounds b = col.bounds;
        float ex = b.extents.x;

        Vector2 wallOrigin = new Vector2(b.center.x, b.min.y + b.size.y * 0.3f);
        if (GroundProbe.Raycast(wallOrigin, Vector2.right * dir, ex + 0.2f)) return true;

        if (turnAtEdges)
        {
            Vector2 edgeOrigin = new Vector2(b.center.x + dir * (ex + 0.15f), b.min.y + 0.1f);
            if (!GroundProbe.Raycast(edgeOrigin, Vector2.down, 0.6f)) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        if (hasMeleeAttack)
        {
            Gizmos.color = Color.red;
            int d = facing != null ? facing.Dir : 1;
            Gizmos.DrawWireCube((Vector2)transform.position + new Vector2(attackBoxOffset.x * d, attackBoxOffset.y), attackBoxSize);
        }
    }
}
