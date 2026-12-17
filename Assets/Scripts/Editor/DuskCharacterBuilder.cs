#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Menús:
///   Tools > Dusk Characters > Build Player And Enemy Prefabs
///   Tools > Dusk Characters > Add Player To Scene
///   Tools > Dusk Characters > Add Enemy Test Row To Scene
///
/// Para cada personaje genera: clips de animación (a partir de los frames sueltos), un Animator Controller con
/// sus transiciones, y un prefab listo para usar con collider, físicas, vida y script de comportamiento.
/// Es seguro volver a ejecutarlo: regenera clips, controladores y prefabs (los cambios manuales en ellos se pierden).
///
/// Escala: los sprites se amplían igual que el fondo y los tiles (se lee de "Parallax Background/sky").
/// </summary>
public static partial class DuskCharacterBuilder
{
    const string SpritesRoot = "Assets/Sprites/Gothicvania/Characters/";   // raíz por defecto de las definiciones originales
    const string AllSprites = "Assets/Sprites/";

    // Las definiciones nuevas indican la ruta completa desde Assets/Sprites (Warped/..., Gothicvania/...).
    static string SpriteDir(CharDef def) =>
        def.spriteRoot.StartsWith("Warped/") || def.spriteRoot.StartsWith("Gothicvania/")
            ? AllSprites + def.spriteRoot : SpritesRoot + def.spriteRoot;
    const string AnimRoot = "Assets/Animations/Characters";
    const string PrefabRoot = "Assets/Prefabs";
    const string PlayerPrefabPath = PrefabRoot + "/Player/Player.prefab";
    const string EnemiesFolder = PrefabRoot + "/Enemies";
    const string MaterialPath = PrefabRoot + "/Materials/NoFriction.physicsMaterial2D";

    // ------------------------------------------------------------------ Definiciones
    class Anim
    {
        public string state, folder; public float fps; public bool loop; public int maxFrames;   // maxFrames > 0: usa solo los N primeros frames
        public Anim(string state, string folder, float fps, bool loop = true, int maxFrames = 0) { this.state = state; this.folder = folder; this.fps = fps; this.loop = loop; this.maxFrames = maxFrames; }
    }
    class Cond
    {
        public string param; public AnimatorConditionMode mode; public float threshold;
        public Cond(string p, AnimatorConditionMode m, float t = 0f) { param = p; mode = m; threshold = t; }
    }
    class Tr { public string src, dst; public Cond[] conds; public bool exit; }

    class CharDef
    {
        public string name, spriteRoot;
        public bool facesRight;
        public int canvasW, canvasH;
        public int bx0, by0, bx1, by1;          // caja del cuerpo en píxeles (origen arriba-izquierda), medida en "idle"
        public float colW = 1f, colH = 1f;       // fracción de la caja usada como collider
        public bool originAtCenter;              // true = voladores (el origen es el centro del cuerpo); false = los pies
        public int sortingOrder = 10;
        public Anim[] anims;
        public (string name, AnimatorControllerParameterType type)[] parameters;
        public Tr[] transitions;
        // Datos para los personajes nuevos (la configuración por nombre original sigue funcionando):
        public string role;                      // "player", "ground", "fast", "leaper", "heavy", "flyer"
        public int hp = 2;
        public float reachPx = 45f;              // alcance del ataque del jugador, en píxeles del sprite
    }

    static Cond Gt(string p, float v) => new Cond(p, AnimatorConditionMode.Greater, v);
    static Cond Lt(string p, float v) => new Cond(p, AnimatorConditionMode.Less, v);
    static Cond Is(string p) => new Cond(p, AnimatorConditionMode.If);
    static Cond Not(string p) => new Cond(p, AnimatorConditionMode.IfNot);
    static Tr Go(string src, string dst, params Cond[] c) => new Tr { src = src, dst = dst, conds = c, exit = false };
    static Tr Done(string src, string dst) => new Tr { src = src, dst = dst, conds = new Cond[0], exit = true };

    const AnimatorControllerParameterType F = AnimatorControllerParameterType.Float;
    const AnimatorControllerParameterType B = AnimatorControllerParameterType.Bool;
    const AnimatorControllerParameterType T = AnimatorControllerParameterType.Trigger;

    static (string, AnimatorControllerParameterType)[] GroundParams() =>
        new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Chasing", B), ("Attack", T) };

    static List<CharDef> AllDefinitions()
    {
        var all = Definitions();
        all.AddRange(ExtraDefinitions());
        return all;
    }

    static List<CharDef> Definitions()
    {
        return new List<CharDef>
        {
            new CharDef {
                name = "Player", spriteRoot = "Terrible Knight/Sprites/", facesRight = true,
                canvasW = 128, canvasH = 96, bx0 = 50, by0 = 55, bx1 = 79, by1 = 96, colW = 0.62f, colH = 0.97f, sortingOrder = 20,
                anims = new[] {
                    new Anim("Idle", "Idle", 6), new Anim("Run", "Run", 16), new Anim("Jump", "Jump", 10, false),
                    new Anim("Attack", "SwordSlash", 16, false), new Anim("AirAttack", "AirSwordSlash", 16, false),
                    new Anim("Hurt", "Hurt", 12, false), new Anim("Dead", "Hurt", 6, false) },
                parameters = new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Dead", B), ("Attack", T), ("Hurt", T) },
                transitions = new[] {
                    Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)),
                    Go("Idle", "Jump", Not("Grounded")), Go("Run", "Jump", Not("Grounded")),
                    Go("Jump", "Idle", Is("Grounded"), Lt("Speed", 0.1f)), Go("Jump", "Run", Is("Grounded"), Gt("Speed", 0.1f)),
                    Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Is("Grounded")),
                    Go("Any", "AirAttack", new Cond("Attack", AnimatorConditionMode.If), Not("Grounded")),
                    Done("Attack", "Idle"), Done("AirAttack", "Jump"),
                    Go("Any", "Hurt", new Cond("Hurt", AnimatorConditionMode.If)), Done("Hurt", "Idle"),
                    Go("Any", "Dead", Is("Dead")), Go("Dead", "Idle", Not("Dead")) } },

            new CharDef {
                name = "HellHound", spriteRoot = "Hell-Hound-Files/Sprites/", facesRight = false,
                canvasW = 64, canvasH = 48, bx0 = 9, by0 = 24, bx1 = 51, by1 = 48, colW = 0.9f, colH = 0.95f,
                anims = new[] { new Anim("Idle", "Idle", 8), new Anim("Walk", "Walk", 12), new Anim("Run", "Run", 12) },
                parameters = GroundParams(),
                transitions = new[] {
                    Go("Idle", "Walk", Gt("Speed", 0.1f), Not("Chasing")), Go("Idle", "Run", Gt("Speed", 0.1f), Is("Chasing")),
                    Go("Walk", "Idle", Lt("Speed", 0.1f)), Go("Walk", "Run", Is("Chasing")),
                    Go("Run", "Walk", Not("Chasing"), Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)) } },

            new CharDef {
                name = "Werewolf", spriteRoot = "WereWolf/Sprites/", facesRight = true,
                canvasW = 96, canvasH = 76, bx0 = 12, by0 = 37, bx1 = 69, by1 = 76, colW = 0.85f, colH = 0.95f,
                anims = new[] { new Anim("Idle", "Idle", 8), new Anim("Run", "run", 14), new Anim("Jump", "jump", 8, false), new Anim("Fall", "fall", 8) },
                parameters = GroundParams(),
                transitions = new[] {
                    Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)),
                    Go("Idle", "Jump", Not("Grounded"), Gt("VelY", 0.1f)), Go("Run", "Jump", Not("Grounded"), Gt("VelY", 0.1f)),
                    Go("Idle", "Fall", Not("Grounded"), Lt("VelY", -0.1f)), Go("Run", "Fall", Not("Grounded"), Lt("VelY", -0.1f)),
                    Go("Jump", "Fall", Lt("VelY", 0f)), Go("Jump", "Idle", Is("Grounded")), Go("Fall", "Idle", Is("Grounded")) } },

            new CharDef {
                name = "Ogre", spriteRoot = "Ogre/Sprites/", facesRight = false,
                canvasW = 144, canvasH = 80, bx0 = 27, by0 = 21, bx1 = 95, by1 = 80, colW = 0.55f, colH = 0.97f,
                anims = new[] { new Anim("Idle", "Idle", 6), new Anim("Walk", "walk", 8), new Anim("Attack", "Attack", 10, false) },
                parameters = GroundParams(),
                transitions = new[] {
                    Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)),
                    Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If)), Done("Attack", "Idle") } },

            new CharDef {
                name = "Crow", spriteRoot = "crow/Sprites/", facesRight = false, originAtCenter = true,
                canvasW = 48, canvasH = 48, bx0 = 10, by0 = 5, bx1 = 38, by1 = 34, colW = 0.8f, colH = 0.8f, sortingOrder = 12,
                anims = new[] { new Anim("Idle", "idle", 6), new Anim("Fly", "fly", 10) },
                parameters = new[] { ("Flying", B) },
                transitions = new[] { Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying")) } },

            new CharDef {
                name = "Ghost", spriteRoot = "Ghost-Files/Sprites/", facesRight = false, originAtCenter = true,
                canvasW = 64, canvasH = 80, bx0 = 18, by0 = 19, bx1 = 46, by1 = 66, colW = 0.9f, colH = 0.85f, sortingOrder = 12,
                anims = new[] {
                    new Anim("Idle", "Idle", 8), new Anim("Chase", "Chase", 8), new Anim("Appear", "Appear", 10, false),
                    new Anim("Vanish", "Vanish", 10, false), new Anim("Shriek", "Shriek", 8, false) },
                parameters = new[] { ("Chasing", B), ("Shriek", T), ("Vanish", T), ("Appear", T) },
                transitions = new[] {
                    Go("Idle", "Chase", Is("Chasing")), Go("Chase", "Idle", Not("Chasing")),
                    Go("Any", "Shriek", new Cond("Shriek", AnimatorConditionMode.If)), Done("Shriek", "Chase"),
                    Go("Any", "Vanish", new Cond("Vanish", AnimatorConditionMode.If)),
                    Go("Any", "Appear", new Cond("Appear", AnimatorConditionMode.If)), Done("Appear", "Chase") } },
        };
    }

    // ------------------------------------------------------------------ Menús
    [MenuItem("Tools/Dusk Characters/Build Player And Enemy Prefabs")]
    public static void BuildAll()
    {
        float ppu = DuskTilemapBuilder.GetTilePPU();
        float scale = 100f / ppu;       // ampliación de los sprites (igual que el fondo)

        EnsureFolder(AnimRoot);
        EnsureFolder(PrefabRoot + "/Player");
        EnsureFolder(EnemiesFolder);
        EnsureFolder(PrefabRoot + "/Materials");
        var material = GetOrCreateMaterial();

        foreach (var def in AllDefinitions())
        {
            EnsureFolder(AnimRoot + "/" + def.name);
            var clips = new Dictionary<string, AnimationClip>();
            Sprite firstFrame = null;
            foreach (var a in def.anims)
            {
                var frames = LoadFrames(SpriteDir(def) + a.folder);
                if (a.maxFrames > 0 && frames.Length > a.maxFrames) frames = frames.Take(a.maxFrames).ToArray();
                if (frames.Length == 0) { Debug.LogError($"[{def.name}] sin frames en {a.folder}"); continue; }
                if (firstFrame == null) firstFrame = frames[0];
                clips[a.state] = MakeClip($"{AnimRoot}/{def.name}/{def.name}_{a.state}.anim", frames, a.fps, a.loop);
            }
            var controller = MakeController($"{AnimRoot}/{def.name}/{def.name}.controller", def, clips);
            BuildPrefab(def, controller, firstFrame, scale, material);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Prefabs creados: {PlayerPrefabPath} y {EnemiesFolder}/*.prefab  (escala de sprites = {scale:0.##}).");
    }

    [MenuItem("Tools/Dusk Characters/Add Player To Scene")]
    public static void AddPlayerToScene()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null) { Debug.LogError("Primero ejecuta 'Build Player And Enemy Prefabs'."); return; }

        var cam = Camera.main;
        Vector3 pos = cam != null ? new Vector3(cam.transform.position.x, cam.transform.position.y, 0f) : Vector3.zero;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(go, "Add Player");
        go.transform.position = pos;

        if (cam != null)
        {
            var demo = cam.GetComponent<CameraDemoMover>();
            if (demo != null) Undo.DestroyObjectImmediate(demo);
            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = Undo.AddComponent<CameraFollow2D>(cam.gameObject);
            follow.target = go.transform;
        }
        Selection.activeGameObject = go;
    }

    [MenuItem("Tools/Dusk Characters/Add Enemy Test Row To Scene")]
    public static void AddEnemyTestRow()
    {
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { EnemiesFolder });
        if (guids.Length == 0) { Debug.LogError("Primero ejecuta 'Build Player And Enemy Prefabs'."); return; }

        var cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
        var parent = new GameObject("Enemy Test Row");
        Undo.RegisterCreatedObjectUndo(parent, "Add Enemy Test Row");

        int i = 0;
        foreach (var g in guids)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            go.transform.position = new Vector3(origin.x + 6f + i * 5f, origin.y, 0f);
            i++;
        }
        Selection.activeGameObject = parent;
    }

    // ------------------------------------------------------------------ Animación
    static Sprite[] LoadFrames(string folder)
    {
        if (!Directory.Exists(folder)) return new Sprite[0];
        return Directory.GetFiles(folder, "*.png")
            .Select(p => p.Replace('\\', '/'))
            .OrderBy(LastNumber).ThenBy(p => p)
            .Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().FirstOrDefault())
            .Where(s => s != null).ToArray();
    }

    static int LastNumber(string path)
    {
        var m = Regex.Matches(Path.GetFileNameWithoutExtension(path), @"\d+");
        return m.Count == 0 ? 0 : int.Parse(m[m.Count - 1].Value);
    }

    static AnimationClip MakeClip(string path, Sprite[] frames, float fps, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip(); else clip.ClearCurves();

        clip.frameRate = fps;
        // El Animator vive en la raíz; el SpriteRenderer está en el hijo "Visual".
        var binding = EditorCurveBinding.PPtrCurve("Visual", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        // Fotograma final extra para que el último frame dure lo mismo que los demás.
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = loop ? frames[0] : frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController MakeController(string path, CharDef def, Dictionary<string, AnimationClip> clips)
    {
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (var p in def.parameters) ctrl.AddParameter(p.name, p.type);

        var sm = ctrl.layers[0].stateMachine;
        var states = new Dictionary<string, AnimatorState>();
        foreach (var a in def.anims)
        {
            if (!clips.ContainsKey(a.state)) continue;
            var st = sm.AddState(a.state);
            st.motion = clips[a.state];
            states[a.state] = st;
        }
        sm.defaultState = states[def.anims[0].state];

        foreach (var tr in def.transitions)
        {
            if (!states.ContainsKey(tr.dst) || (tr.src != "Any" && !states.ContainsKey(tr.src))) continue;
            AnimatorStateTransition t = tr.src == "Any"
                ? sm.AddAnyStateTransition(states[tr.dst])
                : states[tr.src].AddTransition(states[tr.dst]);
            t.hasExitTime = tr.exit;
            t.exitTime = 1f;
            t.hasFixedDuration = true;
            t.duration = 0f;
            t.canTransitionToSelf = false;
            foreach (var c in tr.conds) t.AddCondition(c.mode, c.threshold, c.param);
        }
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ------------------------------------------------------------------ Prefabs
    static void BuildPrefab(CharDef def, AnimatorController controller, Sprite firstFrame, float scale, PhysicsMaterial2D material)
    {
        float s = scale / 100f;                 // unidades de mundo por píxel
        float k = scale / 4.5f;                 // factor para escalar velocidades y rangos
        float bodyW = (def.bx1 - def.bx0) * def.colW * s;
        float bodyH = (def.by1 - def.by0) * def.colH * s;

        // Posición del sprite para que el origen del prefab quede en los pies (o en el centro del cuerpo).
        float cx = def.canvasW / 2f, cy = def.canvasH / 2f;
        float ox = (def.bx0 + def.bx1) / 2f;
        float oy = def.originAtCenter ? (def.by0 + def.by1) / 2f : def.by1;
        var visualPos = new Vector3((cx - ox) * s, (oy - cy) * s, 0f);

        var root = new GameObject(def.name);

        // Visual (hijo con el SpriteRenderer)
        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * scale;
        visual.transform.localPosition = visualPos;
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = firstFrame;
        sr.sortingOrder = def.sortingOrder;

        var animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        var facing = root.AddComponent<SpriteFacing2D>();
        facing.sprite = sr;
        facing.spriteFacesRight = def.facesRight;
        facing.baseOffsetX = visualPos.x;

        // Físicas
        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var box = root.AddComponent<BoxCollider2D>();
        box.size = new Vector2(bodyW, bodyH);
        box.offset = def.originAtCenter ? Vector2.zero : new Vector2(0f, bodyH * 0.5f);
        box.sharedMaterial = material;

        var health = root.AddComponent<Health>();
        health.flashRenderer = sr;

        switch (def.name)
        {
            case "Player":
            {
                root.tag = "Player";
                health.team = Team.Player; health.maxHealth = 5; health.invulnerabilityTime = 1f; health.stunTime = 0.2f;
                var pc = root.AddComponent<PlayerController2D>();
                pc.animator = animator; pc.facing = facing;
                AssignInput(pc);
                pc.moveSpeed = 6f * k; pc.acceleration = 60f * k; pc.jumpHeight = 2.6f * k;
                float reach = 45f * s;                                    // alcance de la espada desde los pies
                pc.attackBoxSize = new Vector2(reach + bodyW * 0.5f, bodyH * 1.15f);
                pc.attackBoxOffset = new Vector2((reach - bodyW * 0.5f) * 0.5f, bodyH * 0.5f);
                pc.attackHitDelay = 2f / 16f; pc.attackCooldown = 0.4f; pc.attackKnockback = 7f * k;
                pc.fallLimit = 40f * k;
                break;
            }
            case "HellHound":
                ConfigureEnemy(root, health, sr, animator, facing, 2, 0.3f, 0.3f);
                ConfigureGround(root, k, patrol: 1.5f, chase: 4.5f, patrolDist: 4f, detect: 7f, lose: 11f, contact: 1);
                break;
            case "Werewolf":
            {
                ConfigureEnemy(root, health, sr, animator, facing, 4, 0.4f, 0.25f);
                var g = ConfigureGround(root, k, patrol: 1.8f, chase: 3.8f, patrolDist: 5f, detect: 8f, lose: 12f, contact: 1);
                g.canLeap = true; g.leapRange = 4.5f * k; g.leapCooldown = 2.5f; g.leapVelocity = new Vector2(7f * k, 9f * k);
                break;
            }
            case "Ogre":
            {
                ConfigureEnemy(root, health, sr, animator, facing, 6, 0.4f, 0.1f);
                var g = ConfigureGround(root, k, patrol: 1f, chase: 1.8f, patrolDist: 3f, detect: 7f, lose: 10f, contact: 0);
                g.hasMeleeAttack = true; g.attackRange = 45f * s; g.attackDamage = 2;
                g.attackWindup = 0.35f; g.attackDuration = 0.7f; g.attackCooldown = 1.8f;
                g.attackBoxSize = new Vector2(60f * s, bodyH * 1.1f);
                g.attackBoxOffset = new Vector2(30f * s, bodyH * 0.5f);
                g.attackKnockback = 10f * k;
                break;
            }
            case "Crow":
            {
                ConfigureEnemy(root, health, sr, animator, facing, 1, 0.3f, 0.2f);
                rb.gravityScale = 0f;
                var f = root.AddComponent<FlyingEnemy>();
                f.animator = animator; f.facing = facing; f.sprite = sr;
                f.detectRange = 9f * k; f.loseRange = 14f * k; f.verticalRange = 6f * k;
                f.hoverSpeed = 3.5f * k; f.diveSpeed = 10f * k; f.retreatSpeed = 5f * k; f.hoverHeight = 3.5f * k;
                f.contactDamage = 1; f.contactKnockback = 6f * k;
                break;
            }
            case "Ghost":
            {
                ConfigureEnemy(root, health, sr, animator, facing, 3, 0.4f, 0.15f);
                rb.bodyType = RigidbodyType2D.Kinematic;      // no le afecta la gravedad ni los muros
                rb.gravityScale = 0f;
                box.isTrigger = true;                         // atraviesa paredes
                var gh = root.AddComponent<GhostEnemy>();
                gh.animator = animator; gh.facing = facing; gh.sprite = sr;
                gh.detectRange = 8f * k; gh.loseRange = 14f * k; gh.verticalRange = 5f * k;
                gh.floatSpeed = 2.3f * k; gh.reappearDistance = 3.5f * k;
                gh.contactDamage = 1; gh.contactKnockback = 6f * k;
                break;
            }
            default:
                ConfigureByRole(def, root, health, sr, animator, facing, rb, k, s, bodyW, bodyH);
                break;
        }

        string path = def.name == "Player" ? PlayerPrefabPath
            : def.role == "player" ? $"{PrefabRoot}/Player/{def.name}.prefab"
            : $"{EnemiesFolder}/{def.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    static void ConfigureEnemy(GameObject root, Health health, SpriteRenderer sr, Animator animator, SpriteFacing2D facing,
                               int hp, float invuln, float stun)
    {
        health.team = Team.Enemy;
        health.maxHealth = hp;
        health.invulnerabilityTime = invuln;
        health.stunTime = stun;
    }

    static GroundEnemy ConfigureGround(GameObject root, float k, float patrol, float chase, float patrolDist,
                                       float detect, float lose, int contact)
    {
        var g = root.AddComponent<GroundEnemy>();
        g.animator = root.GetComponent<Animator>();
        g.facing = root.GetComponent<SpriteFacing2D>();
        g.sprite = root.GetComponentInChildren<SpriteRenderer>();
        g.patrolSpeed = patrol * k; g.chaseSpeed = chase * k; g.patrolDistance = patrolDist * k;
        g.detectRange = detect * k; g.loseRange = lose * k; g.verticalRange = 2.5f * k;
        g.contactDamage = contact; g.contactKnockback = 6f * k;
        return g;
    }

    // ------------------------------------------------------------------ Utilidades
    const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

    /// <summary>Enlaza el jugador con las acciones Player/Move, Player/Jump y Player/Attack del asset de acciones del proyecto.</summary>
    static void AssignInput(PlayerController2D pc)
    {
        var refs = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<UnityEngine.InputSystem.InputActionReference>().ToList();
        UnityEngine.InputSystem.InputActionReference Find(string action) =>
            refs.FirstOrDefault(r => r.name == "Player/" + action)
            ?? refs.FirstOrDefault(r => r.action != null && r.action.name == action && r.action.actionMap != null && r.action.actionMap.name == "Player");

        pc.moveAction = Find("Move");
        pc.jumpAction = Find("Jump");
        pc.attackAction = Find("Attack");
        if (pc.moveAction == null || pc.jumpAction == null || pc.attackAction == null)
            Debug.LogWarning("No se encontraron las InputActionReference de " + InputActionsPath +
                             ". El jugador usará controles de emergencia; asígnalas a mano en el prefab (Move, Jump, Attack).");
    }

    static PhysicsMaterial2D GetOrCreateMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
        if (mat != null) return mat;
        mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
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
