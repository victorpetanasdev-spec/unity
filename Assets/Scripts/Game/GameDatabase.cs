using System;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Todos los recursos que usa el juego "Ecos del Crepúsculo": héroes, enemigos, temas (tiles + fondos) y efectos.
/// El asset vive en Assets/Resources/GameDatabase.asset y lo carga GameBootstrap.
/// </summary>
[CreateAssetMenu(menuName = "Ecos/Game Database", fileName = "GameDatabase")]
public class GameDatabase : ScriptableObject
{
    [Serializable]
    public class HeroDef
    {
        public string id;
        public string displayName;
        public string title;
        [TextArea] public string description;
        public GameObject prefab;
        public int maxHealth = 5;
        public float moveSpeed = 7f;
        public int damage = 1;
        public float attackCooldown = 0.4f;
        [Tooltip("true = ataque a distancia (dibuja un disparo).")]
        public bool ranged;
        public Color color = Color.white;
    }

    public enum LayerMode { Fill = 0, Bottom = 1, Float = 2, Prop = 3 }

    [Serializable]
    public class LayerDef
    {
        public Sprite sprite;
        [Range(0f, 1f)] public float factor = 0.5f;
        public int order = -50;
        public float autoScroll;
        public LayerMode mode = LayerMode.Fill;
        [Tooltip("Píxeles transparentes bajo el contenido (modo Bottom).")]
        public int pad;
        public Vector2 propPosition;
    }

    [Serializable]
    public class ThemeDef
    {
        public string id;
        public TileBase[] top;
        public TileBase[] fill;
        public TileBase[] deco;
        public Color background = Color.black;
        public LayerDef[] layers;
    }

    [Serializable]
    public class EnemyDef
    {
        public string id;
        public GameObject prefab;
        public bool flyer;
    }

    [Header("Personajes")]
    public HeroDef[] heroes;
    public EnemyDef[] enemies;

    [Header("Mundos")]
    public ThemeDef[] themes;

    [Header("Objetos y efectos (secuencias de fotogramas)")]
    public Sprite[] gemFrames;
    public Sprite[] blueGemFrames;
    public Sprite[] hitFrames;
    public Sprite[] enemyDeathFrames;
    public Sprite[] explosionFrames;
    public Sprite[] slashFrames;
    public Sprite[] boltFrames;
    public Sprite[] energyFieldFrames;

    public HeroDef GetHero(string id)
    {
        if (heroes == null || heroes.Length == 0) return null;
        foreach (var h in heroes) if (h != null && h.id == id) return h;
        return heroes[0];
    }

    public EnemyDef GetEnemy(string id)
    {
        if (enemies == null) return null;
        foreach (var e in enemies) if (e != null && e.id == id) return e;
        return null;
    }

    public ThemeDef GetTheme(string id)
    {
        if (themes == null || themes.Length == 0) return null;
        foreach (var t in themes) if (t != null && t.id == id) return t;
        return themes[0];
    }
}
