using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Un nivel en juego: lo construye a partir de LevelData (trozos de texto) y lleva la cuenta de gemas,
/// reliquias, faros, muertes y tiempo. GameFlow lo crea y lo destruye.
/// </summary>
public class LevelRuntime : MonoBehaviour
{
    public const float Cell = 16 * PixelArt.PixelSize;   // 0.818 unidades

    // ---------- Estado público (lo lee la interfaz) ----------
    public LevelDef Def { get; private set; }
    public int LevelIndex { get; private set; }
    public PlayerController2D Player { get; private set; }
    public GameDatabase.HeroDef Hero { get; private set; }
    public int Gems { get; private set; }
    public int TotalGems { get; private set; }
    public bool[] Relics { get; } = new bool[3];
    public int RelicCount { get { int n = 0; foreach (var r in Relics) if (r) n++; return n; } }
    public int Deaths { get; private set; }
    public int Kills { get; private set; }
    public float TimeElapsed { get; private set; }
    public bool Finished { get; private set; }
    public bool Ready { get; private set; }
    public string CurrentTip { get; private set; }
    public Health Boss { get; private set; }
    public string BossName { get; private set; }
    public float Width => width * Cell;

    public bool PlayerAlive => Player != null && Player.Health != null && !Player.Health.IsDead;
    public Bounds PlayerBounds { get; private set; }

    GameDatabase db;
    char[,] map;
    int width;
    float killY;
    float tipUntil;
    GoalPortal portal;
    readonly List<Vector3> beaconSpawns = new List<Vector3>();
    Light2D globalLight;
    GameObject lightTemplate;
    readonly Dictionary<string, int> enemyCycle = new Dictionary<string, int>();
    System.Random rng;
    bool falling;

    // ================================================================== Construcción
    public static LevelRuntime Create(GameDatabase db, int index, GameDatabase.HeroDef hero, Light2D globalLight, GameObject lightTemplate)
    {
        var go = new GameObject("Level " + LevelData.Levels[index].id);
        var lvl = go.AddComponent<LevelRuntime>();
        lvl.db = db;
        lvl.LevelIndex = index;
        lvl.Def = LevelData.Levels[index];
        lvl.Hero = hero;
        lvl.globalLight = globalLight;
        lvl.lightTemplate = lightTemplate;
        lvl.rng = new System.Random(index * 7919 + 17);
        lvl.StartCoroutine(lvl.BuildRoutine());
        return lvl;
    }

    IEnumerator BuildRoutine()
    {
        ComposeMap();
        var theme = db.GetTheme(Def.theme);

        var cam = GameCamera.Instance;
        if (cam != null)
        {
            cam.Cam.backgroundColor = theme != null ? theme.background : Color.black;
            cam.bounds = new Rect(0f, -2.5f, width * Cell, LevelData.Height * Cell + 4f);
        }
        if (globalLight != null) globalLight.intensity = Def.light;

        BuildTiles(theme);
        yield return null;   // deja que la física registre los colisionadores del suelo

        SpawnObjects();
        if (cam != null)
        {
            cam.target = Player != null ? Player.transform : null;
            cam.Snap();
            if (theme != null) ParallaxBackground.Build(theme, cam.transform, 3 * Cell, transform);
        }
        Ready = true;
        GameAudio.PlayMusic(Def.music);
    }

    void ComposeMap()
    {
        var cols = new List<string>();
        foreach (var name in Def.chunks)
        {
            if (!LevelData.Chunks.TryGetValue(name, out var rows)) { Debug.LogError("Trozo de nivel desconocido: " + name); continue; }
            int w = rows[0].Length;
            for (int x = 0; x < w; x++)
            {
                var col = new char[LevelData.Height];
                for (int r = 0; r < LevelData.Height; r++) col[r] = x < rows[r].Length ? rows[r][x] : '.';
                cols.Add(new string(col));
            }
        }
        width = cols.Count;
        map = new char[width, LevelData.Height];
        for (int x = 0; x < width; x++)
            for (int r = 0; r < LevelData.Height; r++)
                map[x, LevelData.Height - 1 - r] = cols[x][r];   // y = 0 es la fila de abajo
        killY = -3.5f;
    }

    public bool IsSolidCell(int x, int y)
    {
        if (x < 0 || x >= width) return true;
        if (y >= LevelData.Height) return false;
        if (y < 0) return map[x, 0] == '#' && y >= -6;
        return map[x, y] == '#';
    }

    TileBase Pick(TileBase[] options, int x, int y)
    {
        if (options == null || options.Length == 0) return null;
        int h = (x * 73856093) ^ (y * 19349663);
        return options[(h & 0x7fffffff) % options.Length];
    }

    void BuildTiles(GameDatabase.ThemeDef theme)
    {
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(transform, false);
        gridGo.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0f);

        // Decoración (hierba, flores...): sin colisión, detrás de los personajes
        var decoGo = new GameObject("Deco");
        decoGo.transform.SetParent(gridGo.transform, false);
        var deco = decoGo.AddComponent<Tilemap>();
        decoGo.AddComponent<TilemapRenderer>().sortingOrder = 1;

        var solidGo = new GameObject("Solid");
        solidGo.transform.SetParent(gridGo.transform, false);
        var tm = solidGo.AddComponent<Tilemap>();
        solidGo.AddComponent<TilemapRenderer>().sortingOrder = 0;

        if (theme != null)
        {
            var pos = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            var dpos = new List<Vector3Int>();
            var dtiles = new List<TileBase>();
            for (int x = 0; x < width; x++)
                for (int y = -6; y < LevelData.Height; y++)
                {
                    if (!IsSolidCell(x, y)) continue;
                    bool top = !IsSolidCell(x, y + 1) && y + 1 < LevelData.Height;
                    var t = top ? Pick(theme.top, x, y) : Pick(theme.fill, x, y);
                    if (t == null) t = Pick(theme.fill, x, y) ?? Pick(theme.top, x, y);
                    if (t == null) continue;
                    pos.Add(new Vector3Int(x, y, 0));
                    tiles.Add(t);
                    // Decoración encima de algunas superficies libres
                    if (top && theme.deco != null && theme.deco.Length > 0 && y + 1 < LevelData.Height && map[x, y + 1] == '.')
                    {
                        int hsh = ((x * 92821) ^ (y * 68917)) & 0x7fffffff;
                        if (hsh % 100 < 28) { dpos.Add(new Vector3Int(x, y + 1, 0)); dtiles.Add(Pick(theme.deco, x * 3, y)); }
                    }
                }
            tm.SetTiles(pos.ToArray(), tiles.ToArray());
            if (dpos.Count > 0) deco.SetTiles(dpos.ToArray(), dtiles.ToArray());
        }

        // Colisión: cajas exactas por filas de celdas (no la forma de los dibujos de los tiles),
        // fusionadas en un único colisionador compuesto sin juntas.
        var body = solidGo.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var composite = solidGo.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        for (int y = -6; y < LevelData.Height; y++)
        {
            int x = 0;
            while (x < width)
            {
                if (!IsSolidCell(x, y)) { x++; continue; }
                int x0 = x;
                while (x + 1 < width && IsSolidCell(x + 1, y)) x++;
                var bc = solidGo.AddComponent<BoxCollider2D>();
                bc.offset = new Vector2((x0 + x + 1) * 0.5f * Cell, (y + 0.5f) * Cell);
                bc.size = new Vector2((x - x0 + 1) * Cell, Cell);
                bc.compositeOperation = Collider2D.CompositeOperation.Merge;
                x++;
            }
        }
        composite.GenerateGeometry();

        // Muros invisibles en los extremos del nivel
        AddWall(-0.5f);
        AddWall(width * Cell + 0.5f);
    }

    void AddWall(float x)
    {
        var w = new GameObject("Wall");
        w.transform.SetParent(transform, false);
        w.transform.position = new Vector3(x, LevelData.Height * Cell * 0.5f, 0f);
        var bc = w.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(1f, LevelData.Height * Cell + 40f);
    }

    Vector3 CellBottom(int x, int y) => new Vector3((x + 0.5f) * Cell, y * Cell, 0f);
    static Vector3 CellFeet(Vector3 p) => new Vector3(p.x, Mathf.Floor(p.y / Cell + 0.01f) * Cell, 0f);
    Vector3 CellCenter(int x, int y) => new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, 0f);

    void SpawnObjects()
    {
        var objects = new GameObject("Objects").transform;
        objects.SetParent(transform, false);
        var relicPositions = new List<Vector3>();
        Vector3 playerStart = CellBottom(1, 3);
        Vector3? bossPos = null;

        for (int x = 0; x < width; x++)
            for (int y = 0; y < LevelData.Height; y++)
            {
                char c = map[x, y];
                switch (c)
                {
                    case 'o': SpawnPickup(objects, Pickup.Kind.Gem, CellCenter(x, y)); TotalGems++; break;
                    case 'H': SpawnPickup(objects, Pickup.Kind.Heart, CellCenter(x, y)); break;
                    case 'R': relicPositions.Add(CellCenter(x, y)); break;
                    case 'P': playerStart = CellBottom(x, y); break;
                    case 'C': Spawn<Beacon>(objects, "Beacon", CellBottom(x, y)); break;
                    case 'S':
                    {
                        var s = Spawn<Spring>(objects, "Spring", CellBottom(x, y));
                        s.GetComponent<SpriteRenderer>().sprite = PixelArt.Spring;
                        break;
                    }
                    case 'G':
                        portal = Spawn<GoalPortal>(objects, "Portal", CellBottom(x, y), false);
                        portal.open = string.IsNullOrEmpty(Def.boss);
                        portal.Init(this);
                        break;
                    case '^':
                    {
                        // Agrupa los pinchos seguidos en una sola zona de daño
                        if (x > 0 && map[x - 1, y] == '^') break;
                        int x1 = x;
                        while (x1 + 1 < width && map[x1 + 1, y] == '^') x1++;
                        var hz = Spawn<SpikeHazard>(objects, "Spikes", CellBottom(x, y), false);
                        hz.area = new Rect(x * Cell + 0.15f, y * Cell, (x1 - x + 1) * Cell - 0.3f, Cell * 0.45f);
                        hz.Init(this);
                        for (int i = x; i <= x1; i++)
                        {
                            var s = new GameObject("spike");
                            s.transform.SetParent(hz.transform, false);
                            s.transform.position = CellBottom(i, y);
                            var r = s.AddComponent<SpriteRenderer>();
                            r.sprite = PixelArt.Spike;
                            r.sortingOrder = 3;
                        }
                        break;
                    }
                    case 'b': bossPos = CellBottom(x, y); break;
                    default:
                        if (c >= '1' && c <= '9' && Def.tips != null && Def.tips.TryGetValue(c, out var tip))
                        {
                            var tz = Spawn<TipZone>(objects, "Tip", CellBottom(x, y), false);
                            tz.text = tip;
                            tz.Init(this);
                        }
                        break;
                }
            }

        relicPositions.Sort((a, b) => a.x.CompareTo(b.x));
        for (int i = 0; i < relicPositions.Count && i < 3; i++)
        {
            var p = SpawnPickup(objects, Pickup.Kind.Relic, relicPositions[i]);
            p.relicIndex = i;
        }

        SpawnPlayer(playerStart);

        // Enemigos (después del jugador para que ya tengan a quién buscar)
        var enemies = new GameObject("Enemies").transform;
        enemies.SetParent(transform, false);
        for (int x = 0; x < width; x++)
            for (int y = 0; y < LevelData.Height; y++)
            {
                char c = map[x, y];
                if (c == 'e') SpawnEnemy(enemies, NextEnemy(Def.groundEnemies, "g"), CellBottom(x, y), false);
                else if (c == 'f') SpawnEnemy(enemies, NextEnemy(Def.flyingEnemies, "f"), CellCenter(x, y), true);
            }
        if (bossPos.HasValue && !string.IsNullOrEmpty(Def.boss)) SpawnBoss(enemies, bossPos.Value);
    }

    string NextEnemy(string[] pool, string key)
    {
        if (pool == null || pool.Length == 0) return null;
        enemyCycle.TryGetValue(key, out int i);
        enemyCycle[key] = i + 1;
        return pool[i % pool.Length];
    }

    T Spawn<T>(Transform parent, string name, Vector3 pos, bool init = true) where T : LevelObject
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<SpriteRenderer>();
        var comp = go.AddComponent<T>();
        if (init) comp.Init(this);
        return comp;
    }

    Pickup SpawnPickup(Transform parent, Pickup.Kind kind, Vector3 pos)
    {
        var go = new GameObject(kind.ToString());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<SpriteRenderer>();
        var p = go.AddComponent<Pickup>();
        switch (kind)
        {
            case Pickup.Kind.Gem: p.Setup(this, kind, db.gemFrames, null); break;
            case Pickup.Kind.BigGem: p.Setup(this, kind, db.blueGemFrames, null); break;
            case Pickup.Kind.Heart: p.Setup(this, kind, null, PixelArt.Heart); break;
            case Pickup.Kind.Relic: p.Setup(this, kind, null, PixelArt.Relic); break;
        }
        if (kind == Pickup.Kind.Heart) go.transform.localScale *= 1.3f;
        return p;
    }

    // ================================================================== Personajes
    /// <summary>Distancia desde el origen del objeto hasta la base de su colisionador (los pies).</summary>
    public static float FeetOffset(GameObject go)
    {
        var box = go.GetComponent<BoxCollider2D>();
        float sy = go.transform.lossyScale.y;
        if (box != null) return (box.offset.y - box.size.y * 0.5f) * sy;
        var col = go.GetComponent<Collider2D>();
        return col != null ? col.bounds.min.y - go.transform.position.y : 0f;
    }

    void SpawnPlayer(Vector3 feet)
    {
        if (Hero == null || Hero.prefab == null) { Debug.LogError("No hay héroe configurado en la base de datos."); return; }
        var go = Instantiate(Hero.prefab, transform);
        go.name = "Player";
        go.transform.position = feet - Vector3.up * (FeetOffset(go) - 0.02f);
        Player = go.GetComponent<PlayerController2D>();
        GameFlow.ConfigurePlayer(Player, Hero, LevelIndex);
        Player.SetSpawnPoint(go.transform.position);
        PlayerBounds = Player.Collider.bounds;

        // Efectos y sonido del jugador
        Player.Jumped += () => { GameAudio.Play(Sfx.Jump); Fx.Dust(FeetPos(), 5); };
        Player.DoubleJumped += () =>
        {
            GameAudio.Play(Sfx.DoubleJump);
            Fx.Burst(FeetPos(), new Color(0.75f, 0.9f, 1f, 0.9f), 10, 3.5f, 0f, 0.35f);
        };
        Player.Landed += speed =>
        {
            if (speed > 9f) { GameAudio.Play(Sfx.Land, Mathf.Clamp01(speed / 20f)); Fx.Dust(FeetPos(), 6); }
        };
        Player.Dashed += () =>
        {
            GameAudio.Play(Sfx.Dash);
            Player.Health.GrantInvulnerability(Player.dashDuration + 0.05f);
            Fx.Dust(FeetPos(), 6, -Player.FacingDir);
            StartCoroutine(DashTrail());
        };
        Player.Attacked += OnPlayerAttack;
        Player.HitTarget += h =>
        {
            Fx.HitStop(0.05f);
            GameCamera.Shake(0.12f, 0.12f);
        };
        Player.Health.onDamaged.AddListener(hp =>
        {
            GameAudio.Play(Sfx.Hurt);
            GameCamera.Shake(0.25f, 0.25f);
            Fx.Burst(Player.Collider.bounds.center, new Color(1f, 0.3f, 0.3f), 10, 5f, 6f, 0.5f);
        });
        Player.Health.onDied.AddListener(() =>
        {
            Deaths++;
            GameAudio.Play(Sfx.PlayerDie);
            Fx.Burst(Player.Collider.bounds.center, Color.white, 20, 6f, 4f, 0.8f);
        });
        Player.Respawned += () =>
        {
            GameCamera.Instance?.Snap();
            Fx.Burst(Player.Collider.bounds.center, new Color(1f, 0.9f, 0.6f), 16, 4f, -1f, 0.7f);
            Player.Health.GrantInvulnerability(1.5f);
        };

        // Luz que acompaña al jugador en los niveles oscuros
        if (Def.light < 0.8f) AttachLight(go.transform, new Vector3(0f, -FeetOffset(go) + 1f, 0f), new Color(1f, 0.92f, 0.8f), 8f, 1f - Def.light * 0.6f);
    }

    Vector3 FeetPos()
    {
        if (Player == null) return Vector3.zero;
        var b = Player.Collider.bounds;
        return new Vector3(b.center.x, b.min.y, 0f);
    }

    IEnumerator DashTrail()
    {
        var src = Player != null ? Player.facing != null ? Player.facing.sprite : null : null;
        for (int i = 0; i < 4 && src != null; i++)
        {
            var g = new GameObject("trail");
            g.transform.SetParent(transform, false);
            g.transform.position = src.transform.position;
            g.transform.localScale = src.transform.lossyScale;
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite;
            r.flipX = src.flipX;
            r.sortingOrder = src.sortingOrder - 1;
            r.color = new Color(0.6f, 0.85f, 1f, 0.5f);
            StartCoroutine(FadeOut(r, 0.25f));
            yield return new WaitForSeconds(0.035f);
        }
    }

    static IEnumerator FadeOut(SpriteRenderer r, float time)
    {
        float t = 0f;
        Color c = r.color;
        while (t < time && r != null)
        {
            t += Time.deltaTime;
            r.color = new Color(c.r, c.g, c.b, c.a * (1f - t / time));
            yield return null;
        }
        if (r != null) Destroy(r.gameObject);
    }

    void OnPlayerAttack()
    {
        if (Player == null) return;
        int dir = Player.FacingDir;
        Vector3 center = Player.AttackCenter;
        if (Hero != null && Hero.ranged)
        {
            GameAudio.Play(Sfx.Shoot);
            var b = Player.Collider.bounds;
            Vector3 muzzle = new Vector3(dir > 0 ? b.max.x : b.min.x, b.center.y + b.extents.y * 0.25f, 0f);
            float reach = Player.attackBoxSize.x * 0.5f + Player.attackBoxOffset.x;
            StartCoroutine(Beam(muzzle, muzzle + Vector3.right * dir * (reach - 0.4f)));
            Fx.Anim(db.boltFrames, muzzle + Vector3.right * dir * 0.3f, 24f, 1f, dir < 0);
        }
        else
        {
            GameAudio.Play(Sfx.Swing);
            Fx.Anim(db.slashFrames, center + Vector3.up * 0.1f, 22f, 1f, dir < 0, new Color(1f, 1f, 1f, 0.9f));
        }
    }

    IEnumerator Beam(Vector3 from, Vector3 to)
    {
        var g = new GameObject("beam");
        g.transform.SetParent(transform, false);
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = PixelArt.Dust;
        r.sortingOrder = 41;
        r.color = new Color(1f, 0.95f, 0.6f, 0.95f);
        float len = Mathf.Abs(to.x - from.x);
        g.transform.position = (from + to) * 0.5f;
        float dustW = PixelArt.Dust.bounds.size.x;
        float t = 0f;
        while (t < 0.09f)
        {
            t += Time.deltaTime;
            float k = 1f - t / 0.09f;
            g.transform.localScale = new Vector3(len / dustW, 0.6f * k + 0.1f, 1f);
            yield return null;
        }
        Destroy(g);
    }

    void SpawnEnemy(Transform parent, string id, Vector3 pos, bool flyer)
    {
        if (string.IsNullOrEmpty(id)) return;
        var def = db.GetEnemy(id);
        if (def == null || def.prefab == null) { Debug.LogWarning("Enemigo no configurado: " + id); return; }
        var go = Instantiate(def.prefab, parent);
        // Los voladores se colocan por su centro; los de tierra, con los pies sobre la celda
        go.transform.position = def.flyer ? pos : CellFeet(pos) - Vector3.up * (FeetOffset(go) - 0.02f);
        HookEnemy(go, def.flyer ? 2 : 3);
    }

    /// <summary>Efectos, sonido y recompensas al golpear o derrotar a un enemigo.</summary>
    public void HookEnemy(GameObject go, int gemDrop)
    {
        var h = go.GetComponent<Health>();
        var col = go.GetComponent<Collider2D>();
        if (h == null) return;
        h.onDamaged.AddListener(hp =>
        {
            if (hp <= 0) return;
            var c = col != null ? col.bounds.center : go.transform.position;
            Fx.Anim(db.hitFrames, c, 24f, 1f);
            GameAudio.Play(Sfx.Hit);
        });
        h.onDied.AddListener(() =>
        {
            var c = col != null ? col.bounds.center : go.transform.position;
            Kills++;
            GameAudio.Play(Sfx.EnemyDie);
            Fx.Anim(db.enemyDeathFrames, c, 16f, 1.2f);
            Fx.Burst(c, new Color(1f, 0.85f, 0.5f), 12, 5f, 6f, 0.6f);
            GameCamera.Shake(0.15f, 0.15f);
            for (int i = 0; i < gemDrop; i++)
            {
                var p = SpawnPickup(transform, Pickup.Kind.Gem, c);
                p.Launch(new Vector2(Random.Range(-3f, 3f), Random.Range(4f, 7f)));
            }
        });
    }

    void SpawnBoss(Transform parent, Vector3 feet)
    {
        var def = db.GetEnemy(Def.boss);
        if (def == null || def.prefab == null) { Debug.LogWarning("Jefe no configurado: " + Def.boss); OpenPortal(); return; }
        var go = Instantiate(def.prefab, parent);
        go.name = "Boss";
        go.transform.localScale = Vector3.one * BossController.Scale;
        go.transform.position = feet - Vector3.up * (FeetOffset(go) - 0.02f);
        var boss = go.AddComponent<BossController>();
        boss.Init(this, Def.bossMinions);
        Boss = go.GetComponent<Health>();
        BossName = "Guardián del Crepúsculo";
        HookEnemy(go, 0);
        Boss.onDied.AddListener(() => StartCoroutine(BossDefeated(go.transform.position)));
    }

    IEnumerator BossDefeated(Vector3 pos)
    {
        GameAudio.Play(Sfx.Explosion);
        for (int i = 0; i < 6; i++)
        {
            Fx.Anim(db.explosionFrames, pos + new Vector3(Random.Range(-2f, 2f), Random.Range(0.5f, 4f), 0f), 16f, 1.5f);
            GameCamera.Shake(0.4f, 0.3f);
            if (i % 2 == 0) GameAudio.Play(Sfx.Explosion, 0.8f);
            yield return new WaitForSeconds(0.18f);
        }
        for (int i = 0; i < 20; i++)
        {
            var p = SpawnPickup(transform, Pickup.Kind.BigGem, pos + Vector3.up * 2f);
            p.Launch(new Vector2(Random.Range(-6f, 6f), Random.Range(5f, 11f)));
        }
        Boss = null;
        yield return new WaitForSeconds(0.8f);
        OpenPortal();
    }

    void OpenPortal()
    {
        if (portal == null) return;
        portal.SetOpen(true);
        GameAudio.Play(Sfx.Portal);
        Fx.Text("¡El portal se ha abierto!", portal.transform.position + Vector3.up * 3f, new Color(0.85f, 0.7f, 1f), 26, 2f);
    }

    // ================================================================== Luces
    public GameObject AttachLight(Transform parent, Vector3 localPos, Color color, float radius, float intensity)
    {
        if (lightTemplate == null) return null;
        var go = Instantiate(lightTemplate, parent);
        go.name = "Light";
        go.transform.localPosition = localPos;
        // compensa la escala del padre para que el radio sea en unidades de mundo
        var s = parent.lossyScale;
        go.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f);
        go.SetActive(true);
        var l = go.GetComponent<Light2D>();
        if (l != null)
        {
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.intensity = intensity;
        }
        return go;
    }

    // ================================================================== Juego
    void Update()
    {
        if (!Ready || Player == null) return;
        PlayerBounds = Player.Collider.bounds;

        if (!Finished && Time.timeScale > 0f) TimeElapsed += Time.deltaTime;
        if (Time.time > tipUntil) CurrentTip = null;

        // Caída al vacío: pierde un corazón y vuelve al último faro
        if (!falling && PlayerAlive && PlayerBounds.max.y < killY) StartCoroutine(FallRoutine());
    }

    IEnumerator FallRoutine()
    {
        falling = true;
        GameAudio.Play(Sfx.Hurt);
        GameCamera.Shake(0.3f, 0.2f);
        var h = Player.Health;
        if (h.CurrentHealth <= 1)
        {
            h.Kill();   // reaparece solo en el último faro
        }
        else
        {
            h.LoseHealth(1);
            yield return new WaitForSeconds(0.35f);
            if (Player != null && !h.IsDead)
            {
                Player.Teleport(Player.SpawnPoint);
                h.GrantInvulnerability(1.2f);
                GameCamera.Instance?.Snap();
                Fx.Burst(Player.Collider.bounds.center, new Color(1f, 0.9f, 0.6f), 12, 4f, -1f, 0.6f);
            }
        }
        yield return new WaitForSeconds(0.3f);
        falling = false;
    }

    public void ShowTip(string text)
    {
        CurrentTip = text;
        tipUntil = Time.time + 0.2f;
    }

    public void Collect(Pickup p)
    {
        var pos = p.transform.position;
        switch (p.kind)
        {
            case Pickup.Kind.Gem:
                Gems++;
                GameAudio.Play(Sfx.Gem, 0.7f, 1f + (Gems % 5) * 0.04f);
                Fx.Burst(pos, new Color(0.5f, 1f, 0.8f), 4, 2.5f, 0f, 0.3f, 0.7f);
                break;
            case Pickup.Kind.BigGem:
                Gems += 5;
                GameAudio.Play(Sfx.Gem, 0.8f, 0.8f);
                Fx.Burst(pos, new Color(0.6f, 0.7f, 1f), 6, 3f, 0f, 0.35f, 0.8f);
                break;
            case Pickup.Kind.Heart:
                if (!Player.Health.Heal(2)) { Gems += 5; Fx.Text("+5", pos, new Color(0.6f, 1f, 0.8f)); }
                else Fx.Text("+2 vida", pos, new Color(1f, 0.5f, 0.55f));
                GameAudio.Play(Sfx.Heal);
                Fx.Burst(pos, new Color(1f, 0.4f, 0.5f), 12, 4f, 0f, 0.5f);
                break;
            case Pickup.Kind.Relic:
                if (p.relicIndex >= 0 && p.relicIndex < Relics.Length) Relics[p.relicIndex] = true;
                GameAudio.Play(Sfx.Relic);
                Fx.Burst(pos, new Color(0.5f, 0.95f, 1f), 26, 6f, 1f, 0.9f);
                Fx.Text($"¡Reliquia {RelicCount}/3!", pos + Vector3.up * 0.8f, new Color(0.6f, 0.95f, 1f), 28, 1.8f);
                GameCamera.Shake(0.1f, 0.2f);
                break;
        }
    }

    public void ReachCheckpoint(Beacon b)
    {
        if (Player == null) return;
        var feet = b.transform.position;
        Player.SetSpawnPoint(feet - Vector3.up * (FeetOffset(Player.gameObject) - 0.05f));
        Player.Health.Heal(Player.Health.maxHealth);
        beaconSpawns.Add(feet);
    }

    public void ReachGoal(GoalPortal p)
    {
        if (Finished) return;
        Finished = true;
        StartCoroutine(GoalRoutine(p));
    }

    IEnumerator GoalRoutine(GoalPortal p)
    {
        GameAudio.Play(Sfx.Portal);
        if (Player != null)
        {
            Player.inputLocked = true;
            Player.Health.invulnerable = true;
            var vis = Player.facing != null && Player.facing.sprite != null ? Player.facing.sprite.transform : Player.transform;
            Vector3 start = vis.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.9f;
                vis.localScale = start * Mathf.Lerp(1f, 0.05f, t * t);
                var rb = Player.Body;
                rb.linearVelocity = Vector2.zero;
                rb.gravityScale = 0f;
                Player.transform.position = Vector3.Lerp(Player.transform.position,
                    p.transform.position + Vector3.up * (1.1f - FeetOffset(Player.gameObject)), Time.deltaTime * 4f);
                yield return null;
            }
            vis.gameObject.SetActive(false);
        }
        yield return new WaitForSeconds(0.4f);
        GameFlow.Instance?.OnLevelComplete(this);
    }

    void OnDestroy()
    {
        Fx.Clear();
    }
}
