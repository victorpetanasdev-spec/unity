using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Control del jugador: movimiento horizontal, salto con "coyote time" y "jump buffer", ataque con espada,
/// muerte y reaparición.
///
/// ENTRADA: usa el nuevo Input System con acciones (InputAction). Las teclas NO están en este script: se definen en
/// el asset "InputSystem_Actions" (Assets/Settings), mapa "Player": Move, Jump y Attack. Para cambiar teclas o
/// mandos basta con editar ese asset (doble clic) sin tocar código. Si faltan las referencias, el script crea
/// unas acciones de emergencia (A/D, Espacio, J, clic, mando) y avisa en la consola.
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

    Rigidbody2D rb;
    Collider2D col;
    Health health;

    // Acciones en uso (las de las referencias, o las de emergencia si faltan)
    InputAction move, jump, attack;
    bool usingFallback;
    readonly List<InputAction> enabledByUs = new List<InputAction>();

    float moveInput;
    bool jumpCutRequested;
    float lastGroundedTime = -10f, lastJumpPressedTime = -10f;
    float nextAttackTime, attackLockUntil;
    bool grounded, respawning;
    int facingDir = 1;
    Vector3 spawnPoint;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        spawnPoint = transform.position;
        ResolveActions();
    }

    void OnEnable()
    {
        // Se activan solo las acciones que aún no lo estaban (el proyecto puede activarlas ya de forma global).
        foreach (var a in new[] { move, jump, attack })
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
        if (move != null && jump != null && attack != null) return;

        Debug.LogWarning($"[{name}] Faltan referencias de entrada (Move/Jump/Attack): se usan controles de emergencia. " +
                         "Regenera el prefab con 'Tools > Dusk Characters > Build Player And Enemy Prefabs' o asígnalas a mano.");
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
        attack.AddBinding("<Keyboard>/j"); attack.AddBinding("<Mouse>/leftButton"); attack.AddBinding("<Gamepad>/buttonWest");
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
        if (usingFallback) { move?.Dispose(); jump?.Dispose(); attack?.Dispose(); }   // acciones creadas por código
    }

    // ---------- Entrada (cada frame) ----------
    void Update()
    {
        if (health.IsDead) { moveInput = 0f; UpdateAnimator(); return; }

        // Lectura de las acciones (no importa qué tecla o botón las dispare: eso lo define el asset de acciones)
        float h = move.ReadValue<Vector2>().x;
        bool jumpDown = jump.WasPressedThisFrame();
        bool jumpUp = jump.WasReleasedThisFrame();
        bool attackPressed = attack.WasPressedThisFrame();

        moveInput = Mathf.Clamp(h, -1f, 1f);
        if (jumpDown) lastJumpPressedTime = Time.time;
        if (jumpUp) jumpCutRequested = true;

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
        grounded = GroundProbe.IsGrounded(col);
        if (grounded) lastGroundedTime = Time.time;

        Vector2 v = rb.linearVelocity;

        if (health.IsDead)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, acceleration * Time.fixedDeltaTime);
        }
        else if (!health.IsStunned)
        {
            bool attacking = Time.time < attackLockUntil;
            float target = moveInput * moveSpeed * (attacking && grounded ? 0.25f : 1f);
            v.x = Mathf.MoveTowards(v.x, target, acceleration * Time.fixedDeltaTime);

            if (moveInput != 0f && !attacking)
            {
                facingDir = moveInput > 0f ? 1 : -1;
                if (facing != null) facing.SetFacing(facingDir);
            }

            // Salto: pulsación reciente (buffer) + suelo reciente (coyote).
            if (Time.time - lastJumpPressedTime <= jumpBuffer && Time.time - lastGroundedTime <= coyoteTime)
            {
                v.y = Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale * jumpHeight);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                jumpCutRequested = false;
            }
            // Salto variable: soltar el botón corta la subida.
            if (jumpCutRequested)
            {
                if (v.y > 0f) v.y *= 0.5f;
                jumpCutRequested = false;
            }
        }

        rb.linearVelocity = v;

        if (!health.IsDead && transform.position.y < spawnPoint.y - fallLimit) health.Kill();
    }

    // ---------- Ataque ----------
    IEnumerator AttackRoutine()
    {
        nextAttackTime = Time.time + attackCooldown;
        attackLockUntil = Time.time + attackCooldown * 0.8f;
        if (animator != null) animator.SetTrigger("Attack");

        yield return new WaitForSeconds(attackHitDelay);
        if (health.IsDead) yield break;

        Vector2 center = (Vector2)transform.position + new Vector2(attackBoxOffset.x * facingDir, attackBoxOffset.y);
        var already = new HashSet<Health>();
        foreach (var hit in Physics2D.OverlapBoxAll(center, attackBoxSize, 0f))
        {
            var target = hit.GetComponentInParent<Health>();
            if (target == null || target.team == Team.Player || !already.Add(target)) continue;
            target.TakeDamage(attackDamage, transform.position, attackKnockback);
        }
    }

    // ---------- Muerte ----------
    void OnDied()
    {
        if (animator != null) animator.SetBool("Dead", true);
        if (!respawning) StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        respawning = true;
        yield return new WaitForSeconds(respawnDelay);
        transform.position = spawnPoint;
        rb.linearVelocity = Vector2.zero;
        health.Revive();
        if (animator != null) animator.SetBool("Dead", false);
        respawning = false;
    }

    void OnGUI()
    {
        if (health != null) GUI.Label(new Rect(12, 10, 240, 24), $"Vida: {health.CurrentHealth} / {health.maxHealth}");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        int d = Application.isPlaying ? facingDir : 1;
        Vector2 c = (Vector2)transform.position + new Vector2(attackBoxOffset.x * d, attackBoxOffset.y);
        Gizmos.DrawWireCube(c, attackBoxSize);
    }
}