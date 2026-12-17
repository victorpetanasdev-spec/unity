using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Flujo completo del juego en una sola escena:
/// Título → Elegir héroe → Mapa de mundos → Nivel → Resultados → ... → Final.
/// Los menús se dibujan en GameUI; aquí está la lógica, el decorado de fondo de los menús y la carga de niveles.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public enum State { Title, Options, HeroSelect, WorldMap, Playing, Paused, Results, Ending }

    public static GameFlow Instance { get; private set; }

    public GameDatabase Database { get; private set; }
    public State Current { get; private set; } = State.Title;
    public LevelRuntime Level { get; private set; }

    // Selecciones de los menús (las lee GameUI)
    public int menuIndex;
    public int heroIndex;
    public int worldIndex;
    public float StateTime => Time.unscaledTime - stateStart;
    public float Fade { get; private set; } = 1f;     // 1 = negro
    public bool Busy { get; private set; }

    // Resultado del último nivel
    public class Result
    {
        public int level, gems, totalGems, relics, deaths, kills;
        public float time;
        public bool record;
        public string rank;
        public string unlocked;
    }
    public Result LastResult { get; private set; }
    public readonly List<GameObject> ShowcaseHeroes = new List<GameObject>();

    Light2D globalLight;
    GameObject lightTemplate;
    GameObject scenery;
    string sceneryTheme;
    float stateStart;
    float fadeTarget;

    public static readonly string[] TitleItems = { "Jugar", "Opciones", "Salir" };
    public static readonly string[] PauseItems = { "Continuar", "Reiniciar nivel", "Volver al mapa" };
    public static readonly string[] OptionItems = { "Música", "Efectos", "Borrar progreso", "Volver" };

    public void Init(GameDatabase db, Light2D light, GameObject pointLightTemplate)
    {
        Instance = this;
        Database = db;
        globalLight = light;
        lightTemplate = pointLightTemplate;
        if (lightTemplate != null) lightTemplate.SetActive(false);
        heroIndex = Mathf.Max(0, System.Array.FindIndex(db.heroes, h => h.id == SaveData.Hero));
        worldIndex = Mathf.Clamp(SaveData.Unlocked - 1, 0, LevelData.Levels.Length - 1);
        GoTo(State.Title);
        fadeTarget = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    // ================================================================== Bucle
    void Update()
    {
        Fade = Mathf.MoveTowards(Fade, fadeTarget, Time.unscaledDeltaTime * 2.5f);
        if (Busy || Database == null) return;

        switch (Current)
        {
            case State.Title: UpdateTitle(); break;
            case State.Options: UpdateOptions(); break;
            case State.HeroSelect: UpdateHeroSelect(); break;
            case State.WorldMap: UpdateWorldMap(); break;
            case State.Playing:
                if (MenuInput.Pause && Level != null && Level.Ready && !Level.Finished) SetPaused(true);
                break;
            case State.Paused: UpdatePause(); break;
            case State.Results:
                if (StateTime > 1f && (MenuInput.Confirm || MenuInput.Back)) AfterResults();
                break;
            case State.Ending:
                if (StateTime > 4f && (MenuInput.Confirm || MenuInput.Back)) StartCoroutine(Transition(() => GoTo(State.Title)));
                break;
        }

        // Cámara del título: balanceo lento
        if (Current == State.Title || Current == State.Options)
            GameCamera.Instance?.LookAt(new Vector3(Mathf.Sin(Time.unscaledTime * 0.12f) * 8f, 3.2f, -10f), false);
    }

    void GoTo(State s)
    {
        Current = s;
        stateStart = Time.unscaledTime;
        menuIndex = 0;
        switch (s)
        {
            case State.Title:
            case State.Options:
                BuildScenery(LevelData.Levels[Mathf.Clamp(SaveData.Unlocked - 1, 0, LevelData.Levels.Length - 1)].theme, false);
                GameAudio.PlayMusic("Title");
                break;
            case State.HeroSelect:
                BuildScenery(LevelData.Levels[0].theme, true);
                GameAudio.PlayMusic("Title");
                SelectHero(heroIndex, false);
                break;
            case State.WorldMap:
                BuildScenery(LevelData.Levels[worldIndex].theme, false);
                GameAudio.PlayMusic("Title");
                break;
            case State.Ending:
                BuildScenery("NatureDay", false);
                GameAudio.PlayMusic("Victory");
                break;
        }
    }

    // ================================================================== Menús
    void UpdateTitle()
    {
        if (MenuInput.Up) { menuIndex = (menuIndex + TitleItems.Length - 1) % TitleItems.Length; GameAudio.Play(Sfx.UiMove); }
        if (MenuInput.Down) { menuIndex = (menuIndex + 1) % TitleItems.Length; GameAudio.Play(Sfx.UiMove); }
        if (MenuInput.Confirm) ActivateTitle(menuIndex);
    }

    public void ActivateTitle(int i)
    {
        if (Busy) return;
        menuIndex = i;
        GameAudio.Play(Sfx.UiSelect);
        switch (i)
        {
            case 0: StartCoroutine(Transition(() => GoTo(State.HeroSelect))); break;
            case 1: Current = State.Options; stateStart = Time.unscaledTime; menuIndex = 0; break;
            case 2:
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                break;
        }
    }

    bool confirmReset;
    public bool ConfirmingReset => confirmReset;

    void UpdateOptions()
    {
        var audio = GameAudio.Instance;
        if (MenuInput.Up) { menuIndex = (menuIndex + OptionItems.Length - 1) % OptionItems.Length; confirmReset = false; GameAudio.Play(Sfx.UiMove); }
        if (MenuInput.Down) { menuIndex = (menuIndex + 1) % OptionItems.Length; confirmReset = false; GameAudio.Play(Sfx.UiMove); }
        int delta = (MenuInput.Right ? 1 : 0) - (MenuInput.Left ? 1 : 0);
        if (delta != 0 && audio != null)
        {
            if (menuIndex == 0) audio.SetVolumes(audio.sfxVolume, Mathf.Round((audio.musicVolume + delta * 0.1f) * 10f) / 10f);
            if (menuIndex == 1) audio.SetVolumes(Mathf.Round((audio.sfxVolume + delta * 0.1f) * 10f) / 10f, audio.musicVolume);
            GameAudio.Play(Sfx.UiMove);
        }
        if (MenuInput.Back) { BackToTitle(); return; }
        if (MenuInput.Confirm) ActivateOption(menuIndex);
    }

    public void ActivateOption(int i)
    {
        menuIndex = i;
        if (i == 2)
        {
            if (!confirmReset) { confirmReset = true; GameAudio.Play(Sfx.UiMove); }
            else
            {
                SaveData.ResetAll();
                confirmReset = false;
                worldIndex = 0;
                GameAudio.Play(Sfx.UiBack);
                Fx.Text("Progreso borrado", Vector3.zero, Color.white);
            }
        }
        else if (i == 3) BackToTitle();
    }

    void BackToTitle()
    {
        confirmReset = false;
        GameAudio.Play(Sfx.UiBack);
        Current = State.Title;
        stateStart = Time.unscaledTime;
        menuIndex = 1;
    }

    void UpdateHeroSelect()
    {
        int n = Database.heroes.Length;
        if (MenuInput.Left) SelectHero((heroIndex + n - 1) % n, true);
        if (MenuInput.Right) SelectHero((heroIndex + 1) % n, true);
        if (MenuInput.Back) { GameAudio.Play(Sfx.UiBack); StartCoroutine(Transition(() => GoTo(State.Title))); return; }
        if (MenuInput.Confirm) ConfirmHero();
    }

    public void SelectHero(int i, bool sound)
    {
        heroIndex = Mathf.Clamp(i, 0, Database.heroes.Length - 1);
        if (sound) GameAudio.Play(Sfx.UiMove);
        if (heroIndex < ShowcaseHeroes.Count && ShowcaseHeroes[heroIndex] != null)
        {
            var anim = ShowcaseHeroes[heroIndex].GetComponent<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetTrigger("Attack");
        }
    }

    public void ConfirmHero()
    {
        if (Busy) return;
        SaveData.Hero = Database.heroes[heroIndex].id;
        GameAudio.Play(Sfx.UiSelect);
        worldIndex = Mathf.Clamp(SaveData.Unlocked - 1, 0, LevelData.Levels.Length - 1);
        StartCoroutine(Transition(() => GoTo(State.WorldMap)));
    }

    void UpdateWorldMap()
    {
        int n = LevelData.Levels.Length;
        int before = worldIndex;
        if (MenuInput.Up || MenuInput.Left) worldIndex = Mathf.Max(0, worldIndex - 1);
        if (MenuInput.Down || MenuInput.Right) worldIndex = Mathf.Min(n - 1, worldIndex + 1);
        if (before != worldIndex) { GameAudio.Play(Sfx.UiMove); BuildScenery(LevelData.Levels[worldIndex].theme, false); }
        if (MenuInput.Back) { GameAudio.Play(Sfx.UiBack); StartCoroutine(Transition(() => GoTo(State.HeroSelect))); return; }
        if (MenuInput.Confirm) PlayWorld(worldIndex);
    }

    public void SelectWorld(int i)
    {
        if (i == worldIndex) return;
        worldIndex = Mathf.Clamp(i, 0, LevelData.Levels.Length - 1);
        GameAudio.Play(Sfx.UiMove);
        BuildScenery(LevelData.Levels[worldIndex].theme, false);
    }

    public bool IsUnlocked(int i) => i < SaveData.Unlocked;

    public void PlayWorld(int i)
    {
        if (Busy) return;
        if (!IsUnlocked(i)) { GameAudio.Play(Sfx.UiBack); return; }
        GameAudio.Play(Sfx.UiSelect);
        StartCoroutine(Transition(() => StartLevel(i)));
    }

    // ================================================================== Niveles
    void StartLevel(int i)
    {
        DestroyScenery();
        DestroyLevel();
        Time.timeScale = 1f;
        worldIndex = i;
        var hero = Database.heroes[Mathf.Clamp(heroIndex, 0, Database.heroes.Length - 1)];
        Level = LevelRuntime.Create(Database, i, hero, globalLight, lightTemplate);
        Current = State.Playing;
        stateStart = Time.unscaledTime;
    }

    void DestroyLevel()
    {
        if (Level != null) Destroy(Level.gameObject);
        Level = null;
        Fx.Clear();
    }

    /// <summary>Ajusta las estadísticas del héroe y las habilidades desbloqueadas.</summary>
    public static void ConfigurePlayer(PlayerController2D pc, GameDatabase.HeroDef hero, int levelIndex)
    {
        if (pc == null || hero == null) return;
        pc.moveSpeed = hero.moveSpeed;
        pc.acceleration = hero.moveSpeed * 10f;
        pc.jumpHeight = 3.2f;
        pc.doubleJumpHeight = 2.4f;
        pc.coyoteTime = 0.12f;
        pc.jumpBuffer = 0.12f;
        pc.attackDamage = hero.damage;
        pc.attackCooldown = hero.attackCooldown;
        pc.respawnDelay = 1.6f;
        pc.fallLimit = 1000f;
        pc.canDoubleJump = levelIndex >= 1 || SaveData.HasDoubleJump;
        pc.canDash = levelIndex >= 3 || SaveData.HasDash;
        if (pc.Health != null)
        {
            pc.Health.SetMaxHealth(hero.maxHealth);
            pc.Health.invulnerabilityTime = 1f;
        }
    }

    public void OnLevelComplete(LevelRuntime lvl)
    {
        if (lvl == null || Current != State.Playing) return;
        int i = lvl.LevelIndex;
        bool hadDj = SaveData.HasDoubleJump, hadDash = SaveData.HasDash;
        bool record = SaveData.Record(i, lvl.Gems, lvl.TimeElapsed, lvl.Relics);

        string unlocked = null;
        if (!hadDj && SaveData.HasDoubleJump) unlocked = "Nuevo eco: DOBLE SALTO\nPulsa saltar otra vez en el aire.";
        else if (!hadDash && SaveData.HasDash) unlocked = "Nuevo eco: DASH\nShift, K, X o clic derecho (mando: RB / B).";
        else if (i + 1 < LevelData.Levels.Length && SaveData.Unlocked == i + 2 && !SaveData.Completed(i + 1))
            unlocked = "Nuevo mundo: " + LevelData.Levels[i + 1].name;

        float ratio = lvl.TotalGems > 0 ? lvl.Gems / (float)lvl.TotalGems : 1f;
        int score = (lvl.RelicCount == 3 ? 2 : lvl.RelicCount >= 1 ? 1 : 0) + (ratio >= 0.9f ? 2 : ratio >= 0.6f ? 1 : 0) + (lvl.Deaths == 0 ? 1 : 0);
        string rank = score >= 5 ? "S" : score >= 4 ? "A" : score >= 2 ? "B" : "C";

        LastResult = new Result
        {
            level = i, gems = lvl.Gems, totalGems = lvl.TotalGems, relics = lvl.RelicCount, deaths = lvl.Deaths,
            kills = lvl.Kills, time = lvl.TimeElapsed, record = record, rank = rank, unlocked = unlocked
        };
        Current = State.Results;
        stateStart = Time.unscaledTime;
        GameAudio.Play(unlocked != null ? Sfx.Unlock : Sfx.Relic);
        GameAudio.PlayMusic("Victory");
    }

    void AfterResults()
    {
        GameAudio.Play(Sfx.UiSelect);
        bool last = LastResult != null && LastResult.level == LevelData.Levels.Length - 1;
        StartCoroutine(Transition(() =>
        {
            DestroyLevel();
            if (last) GoTo(State.Ending);
            else
            {
                worldIndex = Mathf.Min(LevelData.Levels.Length - 1, (LastResult != null ? LastResult.level : 0) + 1);
                if (!IsUnlocked(worldIndex)) worldIndex = Mathf.Max(0, SaveData.Unlocked - 1);
                GoTo(State.WorldMap);
            }
        }));
    }

    // ================================================================== Pausa
    public void SetPaused(bool paused)
    {
        if (paused && Current == State.Playing)
        {
            Current = State.Paused;
            menuIndex = 0;
            stateStart = Time.unscaledTime;
            Time.timeScale = 0f;
            GameAudio.Play(Sfx.UiSelect);
        }
        else if (!paused && Current == State.Paused)
        {
            Current = State.Playing;
            Time.timeScale = 1f;
            GameAudio.Play(Sfx.UiBack);
        }
    }

    void UpdatePause()
    {
        if (MenuInput.Up) { menuIndex = (menuIndex + PauseItems.Length - 1) % PauseItems.Length; GameAudio.Play(Sfx.UiMove); }
        if (MenuInput.Down) { menuIndex = (menuIndex + 1) % PauseItems.Length; GameAudio.Play(Sfx.UiMove); }
        if (MenuInput.Back || (MenuInput.Pause && StateTime > 0.1f)) { SetPaused(false); return; }
        if (MenuInput.Confirm) ActivatePause(menuIndex);
    }

    public void ActivatePause(int i)
    {
        if (Busy) return;
        switch (i)
        {
            case 0: SetPaused(false); break;
            case 1:
                GameAudio.Play(Sfx.UiSelect);
                Time.timeScale = 1f;
                int lvl = Level != null ? Level.LevelIndex : worldIndex;
                StartCoroutine(Transition(() => StartLevel(lvl)));
                break;
            case 2:
                GameAudio.Play(Sfx.UiBack);
                Time.timeScale = 1f;
                StartCoroutine(Transition(() => { DestroyLevel(); GoTo(State.WorldMap); }));
                break;
        }
    }

    // ================================================================== Transiciones
    IEnumerator Transition(System.Action action)
    {
        Busy = true;
        fadeTarget = 1f;
        while (Fade < 1f) yield return null;
        Time.timeScale = 1f;
        action();
        yield return null;
        // Espera a que el nivel esté listo antes de mostrarlo
        float wait = 0f;
        while (Level != null && !Level.Ready && wait < 3f) { wait += Time.unscaledDeltaTime; yield return null; }
        fadeTarget = 0f;
        Busy = false;
    }

    // ================================================================== Decorado de los menús
    void DestroyScenery()
    {
        if (scenery != null) Destroy(scenery);
        scenery = null;
        sceneryTheme = null;
        ShowcaseHeroes.Clear();
    }

    void BuildScenery(string themeId, bool heroes)
    {
        if (scenery != null && sceneryTheme == themeId && !heroes && ShowcaseHeroes.Count == 0) return;
        DestroyScenery();
        DestroyLevel();
        sceneryTheme = themeId;
        scenery = new GameObject("Menu Scenery");
        var theme = Database.GetTheme(themeId);
        var cam = GameCamera.Instance;
        const float cell = LevelRuntime.Cell;
        if (globalLight != null) globalLight.intensity = 1f;

        if (cam != null)
        {
            cam.bounds = new Rect();
            cam.target = null;
            cam.LookAt(new Vector3(0f, 3.2f, -10f), true);
            cam.Cam.backgroundColor = theme != null ? theme.background : Color.black;
        }

        // Suelo
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(scenery.transform, false);
        gridGo.AddComponent<Grid>().cellSize = new Vector3(cell, cell, 0f);
        var tmGo = new GameObject("Ground");
        tmGo.transform.SetParent(gridGo.transform, false);
        var tm = tmGo.AddComponent<Tilemap>();
        tmGo.AddComponent<TilemapRenderer>().sortingOrder = 0;
        if (theme != null && theme.top != null && theme.top.Length > 0)
        {
            var pos = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            for (int x = -40; x < 40; x++)
                for (int y = -8; y < 3; y++)
                {
                    var arr = y == 2 ? theme.top : (theme.fill != null && theme.fill.Length > 0 ? theme.fill : theme.top);
                    pos.Add(new Vector3Int(x, y, 0));
                    tiles.Add(arr[((x * 31 + y * 17) & 0x7fffffff) % arr.Length]);
                }
            tm.SetTiles(pos.ToArray(), tiles.ToArray());
        }
        var body = tmGo.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var ground = tmGo.AddComponent<BoxCollider2D>();
        ground.offset = new Vector2(0f, -2f * cell);   // cara superior en y = 3 celdas, como los tiles
        ground.size = new Vector2(80f * cell, 10f * cell);

        if (theme != null && cam != null) ParallaxBackground.Build(theme, cam.transform, 3f * cell, scenery.transform);

        if (heroes)
        {
            float spacing = 4.2f;
            for (int i = 0; i < Database.heroes.Length; i++)
            {
                var def = Database.heroes[i];
                if (def.prefab == null) { ShowcaseHeroes.Add(null); continue; }
                var go = Instantiate(def.prefab, scenery.transform);
                go.name = "Showcase " + def.id;
                float x = (i - (Database.heroes.Length - 1) * 0.5f) * spacing;
                go.transform.position = new Vector3(x, 3f * cell + 0.05f - LevelRuntime.FeetOffset(go), 0f);
                var pc = go.GetComponent<PlayerController2D>();
                if (pc != null) { pc.inputLocked = true; ConfigurePlayer(pc, def, 0); }
                ShowcaseHeroes.Add(go);
            }
        }
    }
}
