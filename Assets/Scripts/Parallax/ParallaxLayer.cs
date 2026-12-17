using UnityEngine;

/// <summary>
/// Efecto parallax para una capa 2D.
///
/// Idea física: los objetos lejanos parecen moverse menos que los cercanos cuando cambia el punto de vista.
/// Cada capa sigue a la cámara una fracción "parallaxFactor" del desplazamiento que ha hecho la cámara
/// desde que empezó la escena:
///   factor = 1  -> la capa acompaña a la cámara (se ve quieta: infinitamente lejos)
///   factor = 0  -> la capa se queda anclada al mundo (se mueve igual que el primer plano)
///
/// Si "infiniteHorizontal" está activo, la capa se repite sin fin: se crean copias a ambos lados
/// (las necesarias para cubrir la pantalla) y se reposiciona la capa una anchura cada vez que hace falta.
/// </summary>
[ExecuteAlways]
public class ParallaxLayer : MonoBehaviour
{
    [Header("Parallax")]
    [Tooltip("Cámara a seguir. Si está vacía se usa Camera.main.")]
    public Transform cameraTransform;

    [Range(0f, 1f)]
    [Tooltip("1 = muy lejos (casi no se mueve en pantalla), 0 = pegado al mundo.")]
    public float parallaxFactor = 0.5f;

    public bool affectVertical = false;
    [Range(0f, 1f)] public float verticalFactor = 0.2f;

    [Header("Repetición infinita (eje X)")]
    public bool infiniteHorizontal = true;

    [Header("Desplazamiento automático (nubes, niebla...)")]
    [Tooltip("Unidades por segundo. Positivo = hacia la derecha.")]
    public float autoScrollSpeed = 0f;

    Vector3 startPos;
    Vector3 cameraStartPos;
    float spriteWidth;       // ancho de UNA copia en unidades de mundo
    float autoOffset;
    bool initialized;

    void OnEnable() { Init(); }

    void Init()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        startPos = transform.position;
        cameraStartPos = cameraTransform != null ? cameraTransform.position : Vector3.zero;
        autoOffset = 0f;

        var sr = GetComponent<SpriteRenderer>();
        spriteWidth = sr != null && sr.sprite != null ? sr.sprite.bounds.size.x * Mathf.Abs(transform.lossyScale.x) : 0f;

        if (Application.isPlaying && infiniteHorizontal && spriteWidth > 0f)
            CreateSideCopies(sr);

        initialized = true;
    }

    // Crea las copias laterales necesarias para que nunca se vea el borde, aunque la capa sea estrecha.
    void CreateSideCopies(SpriteRenderer source)
    {
        if (transform.Find("_copyL1") != null) return;

        float viewWidth = 40f;   // valor por defecto generoso
        var cam = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
        if (cam != null && cam.orthographic)
            viewWidth = 2f * cam.orthographicSize * Mathf.Max(cam.aspect, 2.4f);

        // Una capa con factor < 1 se aleja del centro de la cámara al moverse, así que hay margen extra.
        int n = Mathf.Max(1, Mathf.CeilToInt(viewWidth * 0.5f / spriteWidth) + 1);
        float localWidth = source.sprite.bounds.size.x;

        for (int i = 1; i <= n; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                var go = new GameObject(side < 0 ? $"_copyL{i}" : $"_copyR{i}");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(side * i * localWidth, 0f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = source.sprite;
                sr.sharedMaterial = source.sharedMaterial;
                sr.color = source.color;
                sr.sortingLayerID = source.sortingLayerID;
                sr.sortingOrder = source.sortingOrder;
            }
    }

    void LateUpdate()
    {
        if (!initialized || cameraTransform == null) return;

        if (Application.isPlaying) autoOffset += autoScrollSpeed * Time.deltaTime;

        Vector3 delta = cameraTransform.position - cameraStartPos;
        float x = startPos.x + delta.x * parallaxFactor + autoOffset;
        float y = startPos.y + (affectVertical ? delta.y * verticalFactor : 0f);

        if (infiniteHorizontal && spriteWidth > 0f)
        {
            // Posición de la cámara relativa a la capa; al pasar una anchura completa, reajustamos.
            float relative = cameraTransform.position.x - x;
            x += Mathf.Round(relative / spriteWidth) * spriteWidth;
        }

        transform.position = new Vector3(x, y, startPos.z);
    }
}
