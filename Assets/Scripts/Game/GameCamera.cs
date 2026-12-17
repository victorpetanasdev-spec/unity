using UnityEngine;

/// <summary>
/// Cámara del juego: sigue al jugador mirando un poco hacia donde corre, no se sale de los límites del nivel
/// y puede temblar (golpes, explosiones). Fuera del nivel (menús) se puede mover a un punto fijo.
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Camera))]
public class GameCamera : MonoBehaviour
{
    public static GameCamera Instance { get; private set; }

    public Transform target;
    public float smoothX = 0.18f, smoothY = 0.28f;
    public float lookAhead = 2.2f;
    public float verticalOffset = 1.2f;
    public float orthoSize = 5.6f;

    [Tooltip("Límites del nivel (mín x, mín y, máx x, máx y). Ancho 0 = sin límites.")]
    public Rect bounds;

    public Camera Cam { get; private set; }

    Vector3 velocity;
    float ahead, aheadVel;
    float shake, shakeTime;
    Vector3 basePos;
    Vector3? fixedPoint;

    void Awake()
    {
        Instance = this;
        Cam = GetComponent<Camera>();
        Cam.orthographic = true;
        Cam.orthographicSize = orthoSize;
        basePos = transform.position;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Shake(float amount, float time = 0.25f)
    {
        if (Instance == null) return;
        Instance.shake = Mathf.Max(Instance.shake, amount);
        Instance.shakeTime = Mathf.Max(Instance.shakeTime, time);
    }

    /// <summary>Coloca la cámara al instante sobre el objetivo (al empezar un nivel o reaparecer).</summary>
    public void Snap()
    {
        fixedPoint = null;
        if (target == null) return;
        ahead = 0f; aheadVel = 0f; velocity = Vector3.zero;
        basePos = Clamp(Desired());
        transform.position = basePos;
    }

    public void LookAt(Vector3 point, bool instant)
    {
        fixedPoint = new Vector3(point.x, point.y, -10f);
        target = null;
        if (instant) { basePos = fixedPoint.Value; transform.position = basePos; velocity = Vector3.zero; }
    }

    Vector3 Desired()
    {
        var p = target.position;
        return new Vector3(p.x + ahead, p.y + verticalOffset, -10f);
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale > 0f) dt = Time.deltaTime;

        if (fixedPoint.HasValue)
        {
            basePos = Vector3.SmoothDamp(basePos, fixedPoint.Value, ref velocity, 0.6f, Mathf.Infinity, Mathf.Max(dt, 0.0001f));
        }
        else if (target != null && dt > 0f)
        {
            // Mirar hacia delante según la dirección en la que se mueve/mira el jugador
            float dir = 0f;
            var pc = PlayerController2D.Instance;
            if (pc != null && pc.transform == target) dir = pc.FacingDir;
            ahead = Mathf.SmoothDamp(ahead, dir * lookAhead, ref aheadVel, 0.5f, Mathf.Infinity, dt);

            Vector3 d = Desired();
            float x = Mathf.SmoothDamp(basePos.x, d.x, ref velocity.x, smoothX, Mathf.Infinity, dt);
            float y = Mathf.SmoothDamp(basePos.y, d.y, ref velocity.y, smoothY, Mathf.Infinity, dt);
            basePos = Clamp(new Vector3(x, y, -10f));
        }

        Vector3 offset = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            offset = (Vector3)(Random.insideUnitCircle * shake);
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2f);
        }
        transform.position = basePos + offset;
    }

    Vector3 Clamp(Vector3 p)
    {
        if (bounds.width <= 0f) return p;
        float halfH = Cam.orthographicSize;
        float halfW = halfH * Cam.aspect;
        float minX = bounds.xMin + halfW, maxX = bounds.xMax - halfW;
        float minY = bounds.yMin + halfH, maxY = bounds.yMax - halfH;
        p.x = minX > maxX ? (bounds.xMin + bounds.xMax) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (bounds.yMin + bounds.yMax) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }
}
