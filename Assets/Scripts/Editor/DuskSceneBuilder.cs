#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Menús:
///   Tools > Dusk Scenes > Build All Scenes        (crea 8 escenas jugables; si faltan, genera antes paletas y personajes)
///   Tools > Dusk Scenes > Add Hotkeys To Current Scene   (F1..F9 para cambiar de escena)
///
/// Cada escena contiene: cámara con seguimiento, luz global 2D, fondo con parallax, suelo y plataformas pintados
/// con una paleta de tiles (Tilemap con colisión), el jugador del tema y 8 enemigos (prefabs).
/// Los datos de cada tema están en DuskSceneData.cs (generado). Ejecutarlo de nuevo SOBRESCRIBE las escenas.
/// </summary>
public static class DuskSceneBuilder
{
    const string SceneFolder = "Assets/Scenes";
    const string TilesRoot = "Assets/Tilesets/Dusk/Tiles";
    const string EnemiesFolder = "Assets/Prefabs/Enemies";
    const string PlayerFolder = "Assets/Prefabs/Player";

    const float CamStartY = 1.5f;     // la cámara se coloca 1.5 u por encima del jugador (igual que CameraFollow2D)
    const float ViewH = 10f;          // altura visible (orthographicSize = 5)
    const float FillExtra = 3f;       // margen extra de las capas "Fill" para que no se vea el borde al saltar
    const float BottomY = -0.5f;      // las capas apoyadas en el suelo arrancan un poco bajo la superficie

    // Personajes cuyo origen está en el centro del cuerpo (voladores): se colocan en el aire.
    static readonly HashSet<string> Flyers = new HashSet<string> { "Crow", "Ghost", "AlienFlyer", "Bird", "EyeDemon", "FireSkull" };

    // Plataformas flotantes (x0, x1, fila). Las filas 2 y 4 se alcanzan saltando (salto del jugador ≈ 2.9 u = 3.5 celdas).
    static readonly (int x0, int x1, int y)[] Platforms =
    {
        (-32, -28, 2), (-26, -22, 4), (-14, -10, 2), (8, 12, 2), (15, 19, 4), (26, 30, 2), (33, 37, 4)
    };
    static readonly float[] EnemyX = { 10f, -12f, 18f, -20f, 26f, -28f, 34f, -34f };

    [MenuItem("Tools/Dusk Scenes/Build All Scenes")]
    public static void BuildAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string original = EditorSceneManager.GetActiveScene().path;

        EnsureAssets();
        Directory.CreateDirectory(SceneFolder);

        var created = new List<string>();
        foreach (var theme in DuskSceneData.Themes)
        {
            string path = $"{SceneFolder}/{theme.name}.unity";
            if (BuildScene(theme, path)) created.Add(path);
        }

        // Registrar en Build Settings (se conservan las escenas que ya hubiera)
        var list = EditorBuildSettings.scenes.ToList();
        foreach (var p in created)
            if (!list.Any(s => s.path == p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(original) && File.Exists(original))
            EditorSceneManager.OpenScene(original);
        else if (created.Count > 0)
            EditorSceneManager.OpenScene(created[0]);

        Debug.Log($"Escenas creadas ({created.Count}): {string.Join(", ", created.Select(Path.GetFileNameWithoutExtension))}. " +
                  "Pulsa Play y usa F1..F9 para cambiar de escena.");
    }

    [MenuItem("Tools/Dusk Scenes/Add Hotkeys To Current Scene")]
    public static void AddHotkeys()
    {
        if (Object.FindFirstObjectByType<SceneHotkeys>() != null) return;
        var go = new GameObject("Scene Hotkeys");
        go.AddComponent<SceneHotkeys>();
        Undo.RegisterCreatedObjectUndo(go, "Add Scene Hotkeys");
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static void EnsureAssets()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tilesets/Dusk/Palettes/Gothic.prefab") == null)
            DuskTilemapBuilder.BuildPalettes();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerFolder + "/Detective.prefab") == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(EnemiesFolder + "/Mech.prefab") == null)
            DuskCharacterBuilder.BuildAll();
    }

    // ------------------------------------------------------------------ Una escena
    static bool BuildScene(DuskSceneData.Theme theme, string scenePath)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Cámara
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = ViewH / 2f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = theme.bg;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, CamStartY, -10f);

        // Luz global 2D (si no hay ninguna, el renderer 2D deja todo oscuro)
        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        BuildParallax(theme, cam);
        BuildTilemap(theme);

        // Jugador
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PlayerFolder}/{theme.player}.prefab");
        GameObject player = null;
        if (playerPrefab == null) Debug.LogError($"Falta el prefab del jugador {theme.player}");
        else
        {
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, 0.05f, 0f);
        }
        var follow = camGo.AddComponent<CameraFollow2D>();
        if (player != null) follow.target = player.transform;

        // Enemigos
        var enemies = new GameObject("Enemies");
        for (int i = 0; i < theme.enemies.Length * 2; i++)
        {
            string e = theme.enemies[i % theme.enemies.Length];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesFolder}/{e}.prefab");
            if (prefab == null) { Debug.LogError($"Falta el prefab del enemigo {e}"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemies.transform);
            go.transform.position = new Vector3(EnemyX[i % EnemyX.Length], Flyers.Contains(e) ? 3.5f : 0.05f, 0f);
        }

        new GameObject("Scene Hotkeys").AddComponent<SceneHotkeys>();

        return EditorSceneManager.SaveScene(scene, scenePath);
    }

    // ------------------------------------------------------------------ Parallax
    static void BuildParallax(DuskSceneData.Theme theme, Camera cam)
    {
        var root = new GameObject("Parallax Background");
        float pixel = DuskScale.PixelScale;

        foreach (var l in theme.layers)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/" + l.path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) { Debug.LogWarning("Capa no encontrada: " + l.path); continue; }

            float ppu = sprite.pixelsPerUnit;
            float heightUnits = sprite.bounds.size.y;               // alto con escala 1
            float scale = pixel * ppu / 100f;                       // 1 px del fondo = 1 px del resto del juego
            Vector3 pos = new Vector3(0f, CamStartY, 0f);

            switch (l.mode)
            {
                case "Fill":    // cubre toda la altura visible (más un margen)
                    scale = Mathf.Max(scale, (ViewH + FillExtra) / heightUnits);
                    break;
                case "Bottom":  // el contenido se apoya en BottomY
                    pos.y = BottomY - l.pad / ppu * scale + heightUnits * scale * 0.5f;
                    break;
                case "Prop":    // sprite suelto
                    pos = new Vector3(l.x, l.y, 0f);
                    break;
            }

            var go = new GameObject(Path.GetFileNameWithoutExtension(l.path));
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = l.order;

            var p = go.AddComponent<ParallaxLayer>();
            p.cameraTransform = cam.transform;
            p.parallaxFactor = l.factor;
            p.affectVertical = true;
            p.verticalFactor = l.factor;
            p.infiniteHorizontal = l.mode != "Prop";
            p.autoScrollSpeed = l.auto;
        }
    }

    // ------------------------------------------------------------------ Tilemap
    static Tile LoadTile(string pal, string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<Tile>($"{TilesRoot}/{pal}/{name}.asset");
        if (t == null) Debug.LogError($"Tile no encontrado: {pal}/{name}");
        return t;
    }

    static void BuildTilemap(DuskSceneData.Theme theme)
    {
        float cell = 16f / DuskTilemapBuilder.GetTilePPU();
        var gridGo = new GameObject("Level Grid");
        gridGo.AddComponent<Grid>().cellSize = new Vector3(cell, cell, 0f);

        var go = new GameObject("Platforms");
        go.transform.SetParent(gridGo.transform, false);
        var tilemap = go.AddComponent<Tilemap>();
        go.AddComponent<TilemapRenderer>().sortingOrder = 0;
        var body = go.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Static;
        go.AddComponent<CompositeCollider2D>();
        go.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;

        var top = LoadTile(theme.palette, theme.top);
        var fill = LoadTile(theme.palette, theme.fill);
        if (top == null || fill == null) return;

        var pos = new List<Vector3Int>(); var tiles = new List<TileBase>();
        void Put(int x, int y, TileBase t) { pos.Add(new Vector3Int(x, y, 0)); tiles.Add(t); }

        const int minX = -48, maxX = 47, depth = 6, wallHeight = 12;
        for (int x = minX; x <= maxX; x++)
        {
            Put(x, -1, top);                                        // la superficie queda en y = 0
            for (int d = 2; d <= depth; d++) Put(x, -d, fill);
        }
        for (int y = 0; y < wallHeight; y++) { Put(minX, y, fill); Put(maxX, y, fill); }   // muros de los extremos
        foreach (var pl in Platforms)
            for (int x = pl.x0; x <= pl.x1; x++) Put(x, pl.y - 1, top);                     // la cara superior queda a (y) celdas

        tilemap.SetTiles(pos.ToArray(), tiles.ToArray());
    }
}
#endif
