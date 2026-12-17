#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú: Tools > Parallax > Build Mountain Dusk (version A)
/// Crea en la escena activa una jerarquía "Parallax Background" con las 6 capas del pack,
/// ordenadas de lejos a cerca y con su factor de parallax ya configurado.
/// </summary>
public static class ParallaxSetupMenu
{
    const string Folder = "Assets/Sprites/Gothicvania/Environments/Mountain Dusk/version A/Layers/";

    // nombre, factor, orden de dibujado, autoscroll
    static readonly (string file, float factor, int order, float auto)[] Layers =
    {
        ("sky",           1.00f, -60, 0f),
        ("far-clouds",    0.90f, -50, 0.10f),
        ("far-mountains", 0.80f, -40, 0f),
        ("near-clouds",   0.65f, -30, 0.25f),
        ("mountains",     0.50f, -20, 0f),
        ("trees",         0.20f, -10, 0f),
    };

    [MenuItem("Tools/Parallax/Build Mountain Dusk (version A)")]
    public static void Build()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("No hay Main Camera en la escena."); return; }

        // El sprite estático original del fondo taparía el efecto: lo desactivamos (reversible).
        var old = GameObject.Find("Mountain-Dusk");
        if (old != null) { Undo.RecordObject(old, "Disable old background"); old.SetActive(false); }

        var existing = GameObject.Find("Parallax Background");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var root = new GameObject("Parallax Background");
        Undo.RegisterCreatedObjectUndo(root, "Create Parallax Background");
        // Centrado verticalmente respecto a la cámara
        root.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

        foreach (var l in Layers)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + l.file + ".png");
            if (sprite == null) { Debug.LogWarning("Sprite no encontrado: " + l.file); continue; }

            var go = new GameObject(l.file);
            go.transform.SetParent(root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = l.order;

            var p = go.AddComponent<ParallaxLayer>();
            p.cameraTransform = cam.transform;
            p.parallaxFactor = l.factor;
            p.autoScrollSpeed = l.auto;
        }

        if (cam.GetComponent<CameraDemoMover>() == null)
            Undo.AddComponent<CameraDemoMover>(cam.gameObject);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("Parallax Background creado. Pulsa Play y mueve la cámara con A/D.");
    }
}
#endif
