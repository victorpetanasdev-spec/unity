using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Control del jugador: movimiento horizontal, salto con "coyote time" y "jump buffer", doble salto, dash,
/// ataque, muerte y reaparición.
///
/// ENTRADA: usa el nuevo Input System con acciones (InputAction). Move, Jump y Attack vienen del asset
/// "InputSystem_Actions" (Assets/Settings), mapa "Player". El dash se crea por código (Shift, K, X o el botón
/// lateral/derecho del mando). Si faltan las referencias, el script crea unas acciones de emergencia.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class PlayerController2D : MonoBehaviour
{
    public static PlayerController2D Instance { get; private set; }

    [Header("Referencias")]
    public Animator animator;
    public SpriteFacing2D facing;

    [Header("Entrada (New Input System)")]
    [Tooltip("Player/Move (Vector2). Se usa el eje X.")] public InputActionReference moveAction;
    [Tooltip("Player/Jump (Button).")] public InputActionReference jumpAction;
    [Tooltip("Player/Attack (Button).")] public InputActionReference attackAction;

    [Header("Movimiento")]
    public float moveSpeed = 6f;
    public float acceleration = 60f;
    [Tooltip("Altura del salto en unidades de mundo.")]
    public float jumpHeight = 2.6f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;
    [Tooltip("Velocidad máxima de caída.")]
    public float maxFallSpeed = 22f;

    [Header("Habilidades (se desbloquean al avanzar)")]
    public bool canDoubleJump;
    public float doubleJumpHeight = 2.4f;
    public bool canDash;
    public float dashSpeed = 17f;
    public float dashDuration = 0.16f;
    public float dashCooldown = 0.45f;

    [Header("Ataque")]
    public int attackDamage = 1;
    public float attackCooldown = 0.4f;
    [Tooltip("Segundos desde que empieza la animación hasta que el golpe hace daño.")]
    public float attackHitDelay = 0.125f;
    public Vector2 attackBoxSize = new Vector2(2.2f, 1.9f);
    public Vector2 attackBoxOffset = new Vector2(0.8f, 0.9f);   // relativo a los pies, mirando a la derecha
    public float attackKnockback = 7f;

    [Header("Muerte y reaparición")]
    public float respawnDelay = 2f;
    public float fallLimit = 40f;   // si cae más de esto por debajo del punto inicial, muere

    // ---------- Eventos para efectos y sonido ----------
    public event Action Jumped;
    public event Action DoubleJumped;
    public event Action<float> Landed;          // parámetro: velocidad de caída al aterrizar
    public event Action Attacked;
    public event Action<Health> HitTarget;
    public event Action Dashed;
    public event Action Respawned;

    /// <summary>Bloquea la entrada (menús, final de nivel...). El personaje se frena solo.</summary>
    [NonSerialized] public bool inputLocked;

    public int FacingDir => facingDir;
    public bool IsGrounded => grounded;
    public bool IsDashing => Time.time < dashUntil;
    public Health Health => health;
    public Collider2D Collider => col;
    public Rigidbody2D Body => rb;

    Rigidbody2D rb;
    Collider2D col;
    Health health;

    // Acciones en uso (las de las referencias, o las de emergencia si faltan)
    InputAction move, jump, attack, dash;
    bool usingFallback;
    readonly List<InputAction> enabledByUs = new List<InputAction>();

    float moveInput;
    bool jumpCutRequested, dashRequested;
    float lastGroundedTime = -10f, lastJumpPressedTime = -10f;
    float nextAttackTime, attackLockUntil;
    float dashUntil, nextDashTime;
    bool airDashUsed, doubleJumpUsed;
    bool grounded, wasGrounded, respawning;
    float lastFallSpeed;
    float baseGravity;
    int facingDir = 1;
    Vector3 spawnPoint;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        baseGravity = rb.gravityScale;
        spawnPoint = transform.position;
        ResolveActions();
    }

    void OnEnable()
    {
        // Se activan solo las acciones que aún no lo estaban (el proyecto puede activarlas ya de forma global).
        foreach (var a in new[] { move, jump, attack, dash })
            if (a != null && !a.enabled) { a.Enable(); enabledByUs.Add(a); }
    }

    void OnDisable()
    {
        foreach (var a in enabledByUs) a.Disable();
        enabledByUs.Clear();
    }

    void ResolveActions()
    {
        move = moveAction != null ? moveAction.action : null;
        jump = jumpAction != null ? jumpAction.action : null;
        attack = attackAction != null ? attackAction.action : null;

        // El dash siempre se crea por código (no está en el asset de acciones).
        dash = new InputAction("Dash", InputActionType.Button);
        dash.AddBinding("<Keyboard>/leftShift");
        dash.AddBinding("<Keyboard>/rightShift");
        dash.AddBinding("<Keyboard>/k");
        dash.AddBinding("<Keyboard>/x");
        dash.AddBinding("<Mouse>/rightButton");
        dash.AddBinding("<Gamepad>/rightShoulder");
        dash.AddBinding("<Gamepad>/buttonEast");

        if (move != null && jump != null && attack != null) return;

        Debug.LogWarning($"[{name}] Faltan referencias de entrada (Move/Jump/Attack): se usan controles de emergencia.");
        usingFallback = true;
        move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        move.AddBinding("<Gamepad>/leftStick");
        jump = new InputAction("Jump", InputActionType.Button);
        jump.AddBinding("<Keyboard>/space"); jump.AddBinding("<Gamepad>/buttonSouth");
        attack = new InputAction("Attack", InputActionType.Button);
        attack.AddBinding("<Keyboard>/c"); attack.AddBinding("<Keyboard>/j");
        attack.AddBinding("<Mouse>/leftButton"); attack.AddBinding("<Gamepad>/buttonWest");
    }

    void Start()
    {
        health.onDied.AddListener(OnDied);
        health.onDamaged.AddListener(hp => { if (hp > 0 && animator != null) animator.SetTrigger("Hurt"); });
        if (facing != null) facing.SetFacing(1);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        dash?.Dispose();
        if (usingFallback) { move?.Dispose(); jump?.Dispose(); attack?.Dispose(); }   // acciones creadas por código
    }

    // ---------- API usada por el juego ----------
    public void SetSpawnPoint(Vector3 p) { spawnPoint = p; }
    public Vector3 SpawnPoint => spawnPoint;

    /// <summary>Lleva al jugador a un punto sin matarlo (caídas al vacío, inicio de nivel...).</summary>
    public void Teleport(Vector3 p)
    {
        transform.position = p;
        rb.position = p;
        rb.linearVelocity = Vector2.zero;
        dashUntil = 0f;
        rb.gravityScale = baseGravity;
        lastJumpPressedTime = -10f;
    }

    // ---------- Entrada (cada frame) ----------
    void Update()
    {
        if (health.IsDead || inputLocked || Time.timeScale == 0f)
        {
            moveInput = 0f;
            UpdateAnimator();
            return;
        }

        // Lectura de las acciones (no importa qué tecla o botón las dispare: eso lo define el asset de acciones)
        float h = move.ReadValue<Vector2>().x;
        bool jumpDown = jump.WasPressedThisFrame();
        bool jumpUp = jump.WasReleasedThisFrame();
        bool attackPressed = attack.WasPressedThisFrame();

        moveInput = Mathf.Abs(h) < 0.2f ? 0f : Mathf.Clamp(h, -1f, 1f);
        if (jumpDown) lastJumpPressedTime = Time.time;
        if (jumpUp) jumpCutRequested = true;
        if (canDash && dash.WasPressedThisFrame()) dashRequested = true;

        if (attackPressed && Time.time >= nextAttackTime && !health.IsStunned)
            StartCoroutine(AttackRoutine());

        UpdateAnimator();
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        animator.SetFloat("VelY", rb.linearVelocity.y);
        animator.SetBool("Grounded", grounded);
    }

    // ---------- Física (a intervalos fijos) ----------
    void FixedUpdate()
    {
        wasGrounded = grounded;
        // No cuenta como suelo mientras sube (así no se "pega" al atravesar el borde de una plataforma).
        grounded = rb.linearVelocity.y <= 0.5f && GroundProbe.IsGrounded(col);
        if (grounded)
        {
            lastGroundedTime = Time.time;
            airDashUsed = false;
            doubleJumpUsed = false;
            if (!wasGrounded) Landed?.Invoke(lastFallSpeed);
        }
        if (!grounded) lastFallSpeed = Mathf.Max(0f, -rb.linearVelocity.y);

        Vector2 v = rb.linearVelocity;

        if (health.IsDead)
        {
            EndDash();
            v.x = Mathf.MoveTowards(v.x, 0f, acceleration * Time.fixedDeltaTime);
        }
        else if (IsDashing)
        {
            v = new Vector2(facingDir * dashSpeed, 0f);
        }
        else
        {
            if (rb.gravityScale != baseGravity) EndDash();

            if (!health.IsStunned)
            {
                bool attacking = Time.time < attackLockUntil;
                float target = moveInput * moveSpeed * (attacking && grounded ? 0.3f : 1f);
                // Tras un dash se conserva el impulso unos instantes: se frena con menos fuerza.
                float accel = Mathf.Abs(v.x) > moveSpeed + 0.5f ? acceleration * 0.6f : acceleration;
                v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);

                if (moveInput != 0f && !attacking)
                {
                    facingDir = moveInput > 0f ? 1 : -1;
                    if (facing != null) facing.SetFacing(facingDir);
                }

                bool buffered = Time.time - lastJumpPressedTime <= jumpBuffer;
                // Salto: pulsación reciente (buffer) + suelo reciente (coyote).
                if (buffered && Time.time - lastGroundedTime <= coyoteTime)
                {
                    v.y = JumpVelocity(jumpHeight);
                    lastJumpPressedTime = -10f;
                    lastGroundedTime = -10f;
                    jumpCutRequested = false;
                    Jumped?.Invoke();
                }
                // Doble salto: una vez en el aire.
                else if (buffered && canDoubleJump && !grounded && !doubleJumpUsed)
                {
                    v.y = JumpVelocity(doubleJumpHeight);
                    doubleJumpUsed = true;
                    lastJumpPressedTime = -10f;
                    jumpCutRequested = false;
                    DoubleJumped?.Invoke();
                }
                // Salto variable: soltar el botón corta la subida.
                if (jumpCutRequested)
                {
                    if (v.y > 0f) v.y *= 0.5f;
                    jumpCutRequested = false;
                }

                // Dash: horizontal, ignora la gravedad un instante. Uno por salto.
                if (dashRequested)
                {
                    dashRequested = false;
                    if (canDash && Time.time >= nextDashTime && (grounded || !airDashUsed))
                    {
                        if (moveInput != 0f)
                        {
                            facingDir = moveInput > 0f ? 1 : -1;
                            if (facing != null) facing.SetFacing(facingDir);
                        }
                        dashUntil = Time.time + dashDuration;
                        nextDashTime = Time.time + dashCooldown;
                        if (!grounded) airDashUsed = true;
                        rb.gravityScale = 0f;
                        v = new Vector2(facingDir * dashSpeed, 0f);
                        Dashed?.Invoke();
                    }
                }
            }
            dashRequested = false;
        }

        if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
        rb.linearVelocity = v;

        if (!health.IsDead && transform.position.y < spawnPoint.y - fallLimit) health.Kill();
    }

    float JumpVelocity(float height)
    {
        return Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * baseGravity * height);
    }

    void EndDash()
    {
        dashUntil = 0f;
        rb.gravityScale = baseGravity;
    }

    /// <summary>Impulso hacia arriba (muelles, rebotes). Recupera el doble salto y el dash aéreo.</summary>
    public void Bounce(float height)
    {
        EndDash();
        var v = rb.linearVelocity;
        v.y = JumpVelocity(height);
        rb.linearVelocity = v;
        doubleJumpUsed = false;
        airDashUsed = false;
        lastGroundedTime = -10f;
        jumpCutRequested = false;
    }

    // ---------- Ataque ----------
    IEnumerator AttackRoutine()
    {
        nextAttackTime = Time.time + attackCooldown;
        attackLockUntil = Time.time + attackCooldown * 0.6f;
        if (animator != null) animator.SetTrigger("Attack");
        Attacked?.Invoke();

        yield return new WaitForSeconds(attackHitDelay);
        if (health.IsDead) yield break;

        Vector2 center = (Vector2)transform.position + new Vector2(attackBoxOffset.x * facingDir, attackBoxOffset.y);
        var already = new HashSet<Health>();
        foreach (var hit in Physics2D.OverlapBoxAll(center, attackBoxSize, 0f))
        {
            var target = hit.GetComponentInParent<Health>();
            if (target == null || target.team == Team.Player || !already.Add(target)) continue;
            if (target.TakeDamage(attackDamage, transform.position, attackKnockback))
                HitTarget?.Invoke(target);
        }
    }

    /// <summary>Centro de la caja de ataque en el mundo (para efectos).</summary>
    public Vector2 AttackCenter => (Vector2)transform.position + new Vector2(attackBoxOffset.x * facingDir, attackBoxOffset.y);

    // ---------- Muerte ----------
    void OnDied()
    {
        EndDash();
        if (animator != null) animator.SetBool("Dead", true);
        if (!respawning) StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        respawning = true;
        yield return new WaitForSeconds(respawnDelay);
        Teleport(spawnPoint);
        health.Revive();
        if (animator != null) animator.SetBool("Dead", false);
        respawning = false;
        Respawned?.Invoke();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        int d = Application.isPlaying ? facingDir : 1;
        Vector2 c = (Vector2)transform.position + new Vector2(attackBoxOffset.x * d, attackBoxOffset.y);
        Gizmos.DrawWireCube(c, attackBoxSize);
    }
}
