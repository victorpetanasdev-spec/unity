#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Menús:
///   Tools > Dusk Tilemaps > Build Palettes             (importa texturas, crea Tiles y 2 Tile Palettes)
///   Tools > Dusk Tilemaps > Add Platforms Tilemap       (crea Grid + Tilemap con colisión en la escena)
///
/// Escala: los fondos pixel-art se ven ampliados en la escena. Para que los píxeles de los tiles
/// tengan el MISMO tamaño que los del fondo, se lee la escala de "Parallax Background/sky".
/// Si no existe (escena sin guardar), se usa una escala por defecto (DefaultBackgroundScale).
/// Vuelve a ejecutar "Build Palettes" si cambias la escala del fondo (regenera las paletas).
/// </summary>
public static class DuskTilemapBuilder
{
    const string Root = "Assets/Tilesets/Dusk";
    const float TilePixels = 16f;
    const float DefaultBackgroundScale = 4.5f;   // escala aproximada de las capas si no se encuentra el fondo

    // Píxeles por unidad para que 1 px del tile mida lo mismo que 1 px del resto de elementos (ver DuskScale).
    public static float GetTilePPU()
    {
        return 100f / DuskScale.PixelScale;
    }

    [MenuItem("Tools/Dusk Tilemaps/Build Palettes")]
    public static void BuildPalettes()
    {
        float ppu = GetTilePPU();
        float cell = TilePixels / ppu;

        EnsureFolder(Root + "/Tiles");
        EnsureFolder(Root + "/Palettes");

        var byPalette = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<int>>();
        for (int i = 0; i < DuskTilesetData.Entries.Length; i++)
        {
            string pal = DuskTilesetData.Entries[i].palette;
            if (!byPalette.ContainsKey(pal)) byPalette[pal] = new System.Collections.Generic.List<int>();
            byPalette[pal].Add(i);
        }

        foreach (var kv in byPalette)
        {
            string pal = kv.Key;
            EnsureFolder(Root + "/Tiles/" + pal);
            var tiles = new System.Collections.Generic.Dictionary<int, Tile>();

            // Fase 1: ajustes de importación de todas las texturas en un único lote (mucho más rápido).
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (int i in kv.Value)
                {
                    string tp = $"{Root}/Textures/{pal}/{DuskTilesetData.Entries[i].tile}.png";
                    if (File.Exists(tp)) ConfigureImporter(tp, ppu);
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            foreach (int i in kv.Value)
            {
                var e = DuskTilesetData.Entries[i];
                string texPath = $"{Root}/Textures/{pal}/{e.tile}.png";
                if (!File.Exists(texPath)) { Debug.LogWarning("Falta la textura: " + texPath); continue; }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
                if (sprite == null) { Debug.LogWarning("No se pudo cargar el sprite: " + texPath); continue; }

                string tilePath = $"{Root}/Tiles/{pal}/{e.tile}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                bool isNew = tile == null;
                if (isNew) tile = ScriptableObject.CreateInstance<Tile>();

                tile.sprite = sprite;
                // Las piezas de cueva son decoración de interior: sin colisión. El resto es sólido.
                tile.colliderType = e.piece.StartsWith("cave") || e.piece.StartsWith("crystal")
                    ? Tile.ColliderType.None : Tile.ColliderType.Grid;

                if (isNew) AssetDatabase.CreateAsset(tile, tilePath);
                else EditorUtility.SetDirty(tile);
                tiles[i] = tile;
            }
            AssetDatabase.SaveAssets();

            // Se recrea la paleta para reflejar la escala actual (cualquier edición manual de la paleta se pierde).
            string palettePath = $"{Root}/Palettes/{pal}.prefab";
            if (File.Exists(palettePath)) AssetDatabase.DeleteAsset(palettePath);

            var created = GridPaletteUtility.CreateNewPalette(
                Root + "/Palettes", pal,
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual,
                new Vector3(cell, cell, 0f),
                GridLayout.CellSwizzle.XYZ);

            string path = AssetDatabase.GetAssetPath(created);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var grid = contents.GetComponent<Grid>();
                if (grid != null) grid.cellSize = new Vector3(cell, cell, 0f);

                var tilemap = contents.GetComponentInChildren<Tilemap>();
                foreach (var t in tiles)
                {
                    var e = DuskTilesetData.Entries[t.Key];
                    tilemap.SetTile(new Vector3Int(e.x, e.y, 0), t.Value);
                }
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Paletas creadas en {Root}/Palettes  (celda = {cell:0.###} u, PPU de los tiles = {ppu:0.##}). " +
                  "Ábrelas en Window > 2D > Tile Palette.");
    }

    [MenuItem("Tools/Dusk Tilemaps/Add Platforms Tilemap")]
    public static void AddPlatformsTilemap()
    {
        float cell = TilePixels / GetTilePPU();

        var gridGo = GameObject.Find("Level Grid");
        if (gridGo == null)
        {
            gridGo = new GameObject("Level Grid");
            Undo.RegisterCreatedObjectUndo(gridGo, "Create Level Grid");
            gridGo.AddComponent<Grid>().cellSize = new Vector3(cell, cell, 0f);
        }

        var existing = gridGo.transform.Find("Platforms");
        if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }

        var go = new GameObject("Platforms");
        Undo.RegisterCreatedObjectUndo(go, "Create Platforms Tilemap");
        go.transform.SetParent(gridGo.transform, false);

        go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = 0;                       // por delante de las capas del parallax (-60..-10)

        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        go.AddComponent<CompositeCollider2D>();
        var col = go.AddComponent<TilemapCollider2D>();
        col.compositeOperation = Collider2D.CompositeOperation.Merge;   // un único collider por plataforma

        Selection.activeGameObject = go;
        Debug.Log("Tilemap 'Platforms' creado. Abre Window > 2D > Tile Palette, elige una paleta y pinta.");
    }

    /// <summary>
    /// Los tiles de Dusk miden 16 px = 16/PPU unidades (≈ 0,8178). Si el Grid de la escena tiene otro tamaño de celda
    /// (por ejemplo 1, el valor por defecto de Unity), los tiles pintados no llenan la celda y quedan separados.
    /// </summary>
    [MenuItem("Tools/Dusk Tilemaps/Fix Grid Cell Size In Scene")]
    public static void FixGridCellSize()
    {
        float cell = TilePixels / GetTilePPU();
        int n = 0;
        foreach (var grid in Object.FindObjectsByType<Grid>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(grid, "Fix Grid Cell Size");
            grid.cellSize = new Vector3(cell, cell, 0f);
            grid.cellGap = Vector3.zero;
            EditorUtility.SetDirty(grid);
            n++;
        }
        if (n > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        Debug.Log($"{n} Grid(s) ajustado(s) a celda {cell:0.####} u.");
    }

    static void ConfigureImporter(string path, float ppu)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = FilterMode.Point;                 // pixel art nítido
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();   // dentro de StartAssetEditing: se difiere y se procesa en lote
    }

    static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(assetPath));
    }
}
#endif
