using UnityEngine;

/// <summary>
/// Toda la interfaz (IMGUI): título, opciones, elección de héroe, mapa de mundos, HUD, pausa, resultados y final.
/// Se diseña sobre una pantalla virtual de 720 px de alto y se escala a cualquier resolución.
/// </summary>
public class GameUI : MonoBehaviour
{
    const float VH = 720f;
    float scale, VW;
    GUIStyle label;
    Font font;

    static readonly Color Gold = new Color(1f, 0.86f, 0.45f);
    static readonly Color Soft = new Color(0.85f, 0.88f, 1f);
    static readonly Color Dim = new Color(0.6f, 0.62f, 0.72f);
    static readonly Color Panel = new Color(0.05f, 0.04f, 0.1f, 0.78f);
    static readonly Color Accent = new Color(0.62f, 0.45f, 1f);

    GameFlow Flow => GameFlow.Instance;

    void OnGUI()
    {
        if (Flow == null) return;
        scale = Screen.height / VH;
        VW = Screen.width / scale;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        if (Event.current.type == EventType.Repaint)
        {
            mouseMoved = (Event.current.mousePosition - lastMouse).sqrMagnitude > 4f && lastMouse != Vector2.zero;
            lastMouse = Event.current.mousePosition;
        }
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow };
            font = label.font;
        }

        switch (Flow.Current)
        {
            case GameFlow.State.Title: DrawTitle(false); break;
            case GameFlow.State.Options: DrawTitle(true); break;
            case GameFlow.State.HeroSelect: DrawHeroSelect(); break;
            case GameFlow.State.WorldMap: DrawWorldMap(); break;
            case GameFlow.State.Playing: DrawHud(); break;
            case GameFlow.State.Paused: DrawHud(); DrawPause(); break;
            case GameFlow.State.Results: DrawHud(); DrawResults(); break;
            case GameFlow.State.Ending: DrawEnding(); break;
        }
        DrawFloatingTexts();

        if (Flow.Fade > 0.001f) Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0f, Flow.Fade));
    }

    // ================================================================== Primitivas
    void Box(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, PixelArt.White);
        GUI.color = old;
    }

    void Frame(Rect r, Color fill, Color border)
    {
        Box(r, fill);
        Box(new Rect(r.x, r.y, r.width, 2), border);
        Box(new Rect(r.x, r.yMax - 2, r.width, 2), border);
        Box(new Rect(r.x, r.y, 2, r.height), border);
        Box(new Rect(r.xMax - 2, r.y, 2, r.height), border);
    }

    void Text(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false, float shadow = 2f)
    {
        label.fontSize = size;
        label.alignment = anchor;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.wordWrap = r.height > size * 1.8f;
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, color.a * 0.8f);
        GUI.Label(new Rect(r.x + shadow, r.y + shadow, r.width, r.height), text, label);
        GUI.color = color;
        GUI.Label(r, text, label);
        GUI.color = old;
    }

    void Icon(Rect r, Sprite s, Color tint)
    {
        if (s == null) return;
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(r, s.texture, PixelArt.UV(s));
        GUI.color = old;
    }

    /// <summary>Botón invisible sobre un rectángulo: permite usar el ratón en los menús.</summary>
    bool Click(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

    bool Hover(Rect r) => r.Contains(Event.current.mousePosition);

    // El ratón solo cambia la selección si se ha movido (así no pelea con el teclado o el mando).
    Vector2 lastMouse;
    bool mouseMoved;
    bool MouseMovedOver(Rect r) => mouseMoved && Event.current.type == EventType.Repaint && Hover(r);

    void MenuList(string[] items, int selected, float cx, float y, float w, System.Action<int> onClick, System.Action<int> onHover, System.Func<int, string> extra = null)
    {
        for (int i = 0; i < items.Length; i++)
        {
            var r = new Rect(cx - w / 2, y + i * 50, w, 44);
            bool sel = i == selected;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            if (sel) Frame(r, new Color(0.35f, 0.22f, 0.6f, 0.55f + pulse * 0.15f), new Color(0.85f, 0.75f, 1f, 0.9f));
            string t = items[i] + (extra != null ? extra(i) : "");
            Text(r, sel ? "›  " + t + "  ‹" : t, 26, sel ? Color.white : Soft, TextAnchor.MiddleCenter, sel);
            if (MouseMovedOver(r) && !sel) onHover?.Invoke(i);
            if (Click(r)) onClick?.Invoke(i);
        }
    }

    Vector2 WorldToGui(Vector3 world)
    {
        var cam = GameCamera.Instance != null ? GameCamera.Instance.Cam : Camera.main;
        if (cam == null) return Vector2.zero;
        var sp = cam.WorldToScreenPoint(world);
        return new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
    }

    // ================================================================== Título
    void DrawTitle(bool options)
    {
        Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0.05f, 0.25f));
        float t = Time.unscaledTime;
        float y = 90 + Mathf.Sin(t * 1.3f) * 6f;
        // Título con un halo pulsante
        var glow = new Color(0.65f, 0.45f, 1f, 0.35f + 0.15f * Mathf.Sin(t * 2f));
        Text(new Rect(0, y - 3, VW, 90), "ECOS DEL CREPÚSCULO", 74, glow, TextAnchor.MiddleCenter, true, 0f);
        Text(new Rect(0, y, VW, 90), "ECOS DEL CREPÚSCULO", 72, Gold, TextAnchor.MiddleCenter, true, 4f);
        Text(new Rect(0, y + 88, VW, 30), "Siete mundos. Una última luz.", 24, Soft, TextAnchor.MiddleCenter);

        if (!options)
        {
            MenuList(GameFlow.TitleItems, Flow.menuIndex, VW / 2, 330, 320, Flow.ActivateTitle, i => Flow.menuIndex = i);
            int relics = SaveData.TotalRelics();
            string progress = $"Mundos: {Mathf.Min(SaveData.Unlocked, LevelData.Levels.Length)}/{LevelData.Levels.Length}    Reliquias: {relics}/{LevelData.Levels.Length * 3}";
            Text(new Rect(0, VH - 70, VW, 26), progress, 20, Dim, TextAnchor.MiddleCenter);
            Text(new Rect(0, VH - 40, VW, 26), "Flechas / WASD para moverte por los menús  ·  ENTER o ESPACIO para elegir", 18, Dim, TextAnchor.MiddleCenter);
        }
        else
        {
            var audio = GameAudio.Instance;
            MenuList(GameFlow.OptionItems, Flow.menuIndex, VW / 2, 300, 460, Flow.ActivateOption, i => Flow.menuIndex = i, i =>
            {
                if (audio == null) return "";
                if (i == 0) return $":  ‹ {Mathf.RoundToInt(audio.musicVolume * 100)}% ›";
                if (i == 1) return $":  ‹ {Mathf.RoundToInt(audio.sfxVolume * 100)}% ›";
                if (i == 2 && Flow.ConfirmingReset) return "  (¿seguro? pulsa otra vez)";
                return "";
            });
            Text(new Rect(0, VH - 40, VW, 26), "Izquierda / Derecha cambian el volumen  ·  ESC para volver", 18, Dim, TextAnchor.MiddleCenter);
        }
    }

    // ================================================================== Héroes
    void DrawHeroSelect()
    {
        var db = Flow.Database;
        Text(new Rect(0, 36, VW, 50), "Elige a tu guardián", 44, Gold, TextAnchor.MiddleCenter, true, 3f);
        Text(new Rect(0, 86, VW, 30), "Cada héroe tiene su estilo. Puedes cambiarlo antes de cada partida.", 20, Soft, TextAnchor.MiddleCenter);

        for (int i = 0; i < db.heroes.Length && i < Flow.ShowcaseHeroes.Count; i++)
        {
            var go = Flow.ShowcaseHeroes[i];
            if (go == null) continue;
            var col = go.GetComponent<Collider2D>();
            Vector3 top = col != null ? new Vector3(col.bounds.center.x, col.bounds.max.y, 0f) : go.transform.position;
            Vector3 feet = col != null ? new Vector3(col.bounds.center.x, col.bounds.min.y, 0f) : go.transform.position;
            var a = WorldToGui(top);
            var f = WorldToGui(feet);
            bool sel = i == Flow.heroIndex;
            var hit = new Rect(a.x - 70, a.y - 40, 140, f.y - a.y + 60);
            if (Click(hit)) { if (sel) Flow.ConfirmHero(); else Flow.SelectHero(i, true); }
            Text(new Rect(a.x - 120, a.y - 44 - (sel ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 8f : 0f), 240, 30),
                 db.heroes[i].displayName, sel ? 26 : 18, sel ? Gold : Dim, TextAnchor.MiddleCenter, sel);
            if (sel) Box(new Rect(f.x - 50, f.y + 4, 100, 4), new Color(1f, 0.86f, 0.45f, 0.8f));
        }

        var h = db.heroes[Flow.heroIndex];
        var panel = new Rect(VW / 2 - 330, VH - 250, 660, 200);
        Frame(panel, Panel, new Color(h.color.r, h.color.g, h.color.b, 0.9f));
        Text(new Rect(panel.x + 24, panel.y + 14, 400, 40), h.displayName, 34, h.color, TextAnchor.UpperLeft, true);
        Text(new Rect(panel.x + 24, panel.y + 52, 400, 26), h.title, 20, Soft);
        Text(new Rect(panel.x + 24, panel.y + 84, 340, 100), h.description, 18, Soft);

        float sx = panel.x + 390, sy = panel.y + 24;
        Stat(sx, sy, "Vida", h.maxHealth / 7f, h.color);
        Stat(sx, sy + 36, "Velocidad", (h.moveSpeed - 5.5f) / 3f, h.color);
        Stat(sx, sy + 72, "Fuerza", h.damage / 3f, h.color);
        Stat(sx, sy + 108, "Alcance", h.ranged ? 1f : 0.4f, h.color);
        Text(new Rect(sx, sy + 140, 250, 24), h.ranged ? "Ataque a distancia" : "Ataque cuerpo a cuerpo", 16, Dim);

        Text(new Rect(0, VH - 40, VW, 26), "Izquierda / Derecha cambiar  ·  ENTER elegir  ·  ESC volver", 18, Dim, TextAnchor.MiddleCenter);
    }

    void Stat(float x, float y, string name, float v, Color c)
    {
        Text(new Rect(x, y, 110, 24), name, 18, Soft);
        Box(new Rect(x + 110, y + 6, 130, 12), new Color(1f, 1f, 1f, 0.12f));
        Box(new Rect(x + 110, y + 6, 130 * Mathf.Clamp01(v), 12), c);
    }

    // ================================================================== Mapa
    void DrawWorldMap()
    {
        Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0.05f, 0.3f));
        Text(new Rect(40, 26, 600, 50), "Mapa de los mundos", 40, Gold, TextAnchor.UpperLeft, true, 3f);

        int n = LevelData.Levels.Length;
        for (int i = 0; i < n; i++)
        {
            var lv = LevelData.Levels[i];
            bool unlocked = Flow.IsUnlocked(i);
            bool sel = i == Flow.worldIndex;
            var r = new Rect(40, 96 + i * 66, 420, 58);
            Frame(r, sel ? new Color(0.3f, 0.2f, 0.55f, 0.8f) : Panel, sel ? new Color(0.9f, 0.8f, 1f) : new Color(1f, 1f, 1f, 0.15f));
            Text(new Rect(r.x + 14, r.y + 6, 40, 44), (i + 1).ToString(), 30, unlocked ? Gold : Dim, TextAnchor.MiddleCenter, true);
            Text(new Rect(r.x + 60, r.y + 6, 300, 26), unlocked ? lv.name : "???", 22, unlocked ? Color.white : Dim, TextAnchor.UpperLeft, sel);
            string status = !unlocked ? "Bloqueado" : SaveData.Completed(i) ? "Completado" : "Nuevo";
            Text(new Rect(r.x + 60, r.y + 32, 200, 22), status, 16, SaveData.Completed(i) ? new Color(0.6f, 1f, 0.7f) : Dim);
            for (int k = 0; k < 3; k++)
            {
                bool got = (SaveData.RelicMask(i) & (1 << k)) != 0;
                Icon(new Rect(r.xMax - 96 + k * 28, r.y + 17, 24, 22), PixelArt.Relic, got ? Color.white : new Color(1f, 1f, 1f, 0.18f));
            }
            if (MouseMovedOver(r) && !sel) Flow.SelectWorld(i);
            if (Click(r)) { if (sel) Flow.PlayWorld(i); else Flow.SelectWorld(i); }
        }

        // Ficha del mundo elegido
        var cur = LevelData.Levels[Flow.worldIndex];
        bool open = Flow.IsUnlocked(Flow.worldIndex);
        var p = new Rect(VW - 470, 96, 430, 330);
        Frame(p, Panel, new Color(0.8f, 0.7f, 1f, 0.6f));
        Text(new Rect(p.x + 24, p.y + 18, 390, 40), open ? cur.name : "Mundo bloqueado", 32, Gold, TextAnchor.UpperLeft, true);
        Text(new Rect(p.x + 24, p.y + 62, 390, 50), open ? cur.subtitle : "Completa el mundo anterior para abrir este portal.", 20, Soft);
        if (open)
        {
            int i = Flow.worldIndex;
            string best = SaveData.Completed(i)
                ? $"Mejor marca: {SaveData.BestGems(i)} gemas  ·  {FormatTime(SaveData.BestTime(i))}"
                : "Aún sin explorar";
            Text(new Rect(p.x + 24, p.y + 124, 390, 26), best, 18, Dim);
            Text(new Rect(p.x + 24, p.y + 152, 390, 26), $"Reliquias encontradas: {SaveData.RelicCount(i)}/3", 18, Dim);
            string reward = cur.reward == "dj" ? "Recompensa: eco del DOBLE SALTO" : cur.reward == "dash" ? "Recompensa: eco del DASH" : !string.IsNullOrEmpty(cur.boss) ? "Te espera el Guardián del Crepúsculo" : "";
            Text(new Rect(p.x + 24, p.y + 190, 390, 26), reward, 18, new Color(0.75f, 0.65f, 1f));

            string abilities = "Tus ecos: " + (SaveData.HasDoubleJump || i >= 1 ? "Doble salto" : "—") + (SaveData.HasDash || i >= 3 ? "  ·  Dash" : "");
            Text(new Rect(p.x + 24, p.y + 228, 390, 26), abilities, 18, Soft);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            var play = new Rect(p.x + 24, p.yMax - 66, 382, 48);
            Frame(play, new Color(0.45f, 0.3f, 0.8f, 0.6f + 0.25f * pulse), Color.white);
            Text(play, "ENTRAR AL PORTAL", 24, Color.white, TextAnchor.MiddleCenter, true);
            if (Click(play)) Flow.PlayWorld(i);
        }
        var h = Flow.Database.heroes[Flow.heroIndex];
        Text(new Rect(VW - 470, 440, 430, 26), "Guardián: " + h.displayName, 20, h.color);
        Text(new Rect(0, VH - 40, VW, 26), "Arriba / Abajo elegir mundo  ·  ENTER jugar  ·  ESC cambiar de héroe", 18, Dim, TextAnchor.MiddleCenter);
    }

    static string FormatTime(float s)
    {
        int m = (int)(s / 60f);
        return $"{m}:{(int)(s % 60f):00}";
    }

    // ================================================================== HUD
    void DrawHud()
    {
        var lvl = Flow.Level;
        if (lvl == null || !lvl.Ready || lvl.Player == null) return;
        var hp = lvl.Player.Health;

        // Corazones
        for (int i = 0; i < hp.maxHealth; i++)
        {
            bool full = i < hp.CurrentHealth;
            float bounce = full && hp.CurrentHealth <= 1 ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 4f : 0f;
            Icon(new Rect(24 + i * 40, 22 - bounce, 36, 33), full ? PixelArt.Heart : PixelArt.HeartEmpty, Color.white);
        }

        // Gemas
        var gem = Flow.Database.gemFrames != null && Flow.Database.gemFrames.Length > 0 ? Flow.Database.gemFrames[0] : null;
        Icon(new Rect(26, 68, 30, 30), gem, Color.white);
        Text(new Rect(64, 66, 200, 34), $"{lvl.Gems}", 28, Color.white, TextAnchor.MiddleLeft, true);

        // Reliquias
        for (int i = 0; i < 3; i++)
            Icon(new Rect(VW - 130 + i * 36, 22, 30, 28), PixelArt.Relic, lvl.Relics[i] ? Color.white : new Color(1f, 1f, 1f, 0.2f));
        Text(new Rect(VW - 230, 58, 206, 30), FormatTime(lvl.TimeElapsed), 22, Soft, TextAnchor.MiddleRight);

        // Nombre del mundo al entrar
        float since = Flow.StateTime;
        if (since < 4f && Flow.Current == GameFlow.State.Playing)
        {
            float a = Mathf.Clamp01(since * 2f) * Mathf.Clamp01((4f - since) * 1.5f);
            Text(new Rect(0, 150, VW, 70), lvl.Def.name, 56, new Color(Gold.r, Gold.g, Gold.b, a), TextAnchor.MiddleCenter, true, 3f);
            Text(new Rect(0, 218, VW, 30), lvl.Def.subtitle, 24, new Color(Soft.r, Soft.g, Soft.b, a), TextAnchor.MiddleCenter);
        }

        // Consejo
        if (!string.IsNullOrEmpty(lvl.CurrentTip))
        {
            var r = new Rect(VW / 2 - 330, VH - 104, 660, 52);
            Frame(r, Panel, new Color(1f, 0.86f, 0.45f, 0.7f));
            Text(r, lvl.CurrentTip, 22, Color.white, TextAnchor.MiddleCenter);
        }

        // Jefe
        if (lvl.Boss != null && !lvl.Boss.IsDead && lvl.PlayerAlive &&
            Mathf.Abs(lvl.Boss.transform.position.x - lvl.PlayerBounds.center.x) < 16f)
        {
            float w = Mathf.Min(620f, VW - 80f);
            var r = new Rect(VW / 2 - w / 2, VH - 70, w, 22);
            Text(new Rect(r.x, r.y - 30, w, 28), lvl.BossName, 22, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleCenter, true);
            Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0f, 0f, 0f, 0.7f), new Color(1f, 0.6f, 0.5f, 0.8f));
            Box(new Rect(r.x, r.y, r.width * lvl.Boss.CurrentHealth / (float)lvl.Boss.maxHealth, r.height), new Color(0.85f, 0.15f, 0.2f));
        }

        // Muerte
        if (hp.IsDead)
            Text(new Rect(0, VH / 2 - 40, VW, 60), "¡Has caído! Volviendo al último faro...", 30, new Color(1f, 0.7f, 0.7f), TextAnchor.MiddleCenter, true);
    }

    void DrawFloatingTexts()
    {
        var fx = Fx.Instance;
        if (fx == null || Flow.Current == GameFlow.State.Paused) return;
        foreach (var ft in fx.texts)
        {
            float k = (Time.time - ft.born) / ft.life;
            var p = WorldToGui(ft.world + Vector3.up * k * 1.2f);
            var c = ft.color;
            c.a = Mathf.Clamp01((1f - k) * 3f);
            Text(new Rect(p.x - 250, p.y - 20, 500, 40), ft.text, ft.size, c, TextAnchor.MiddleCenter, true);
        }
    }

    // ================================================================== Pausa y resultados
    void DrawPause()
    {
        Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0.04f, 0.65f));
        Text(new Rect(0, 150, VW, 60), "Pausa", 52, Gold, TextAnchor.MiddleCenter, true, 3f);
        MenuList(GameFlow.PauseItems, Flow.menuIndex, VW / 2, 260, 360, Flow.ActivatePause, i => Flow.menuIndex = i);
        Text(new Rect(0, 450, VW, 140),
            "Moverse: A/D o flechas   ·   Saltar: ESPACIO   ·   Atacar: C / J / clic\n" +
            "Dash: SHIFT / K / X / clic derecho   ·   Pausa: ESC / P\n" +
            "Mando: stick, A saltar, X atacar, RB o B dash, START pausa", 18, Dim, TextAnchor.UpperCenter);
    }

    void DrawResults()
    {
        var r = Flow.LastResult;
        if (r == null) return;
        float t = Flow.StateTime;
        Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0.04f, Mathf.Clamp01(t * 2f) * 0.7f));
        var lv = LevelData.Levels[r.level];
        Text(new Rect(0, 70, VW, 60), "¡Mundo completado!", 52, Gold, TextAnchor.MiddleCenter, true, 3f);
        Text(new Rect(0, 130, VW, 34), lv.name, 26, Soft, TextAnchor.MiddleCenter);

        var p = new Rect(VW / 2 - 300, 190, 600, 290);
        Frame(p, Panel, new Color(0.8f, 0.7f, 1f, 0.7f));
        string[] rows =
        {
            $"Gemas:  {r.gems}" + (r.totalGems > 0 ? $"  (en el mapa: {r.totalGems})" : "") + (r.record ? "   ¡RÉCORD!" : ""),
            $"Reliquias:  {r.relics} / 3",
            $"Tiempo:  {FormatTime(r.time)}",
            $"Enemigos derrotados:  {r.kills}",
            $"Caídas:  {r.deaths}",
        };
        for (int i = 0; i < rows.Length; i++)
        {
            if (t < 0.3f + i * 0.15f) continue;
            Text(new Rect(p.x + 30, p.y + 24 + i * 44, 420, 34), rows[i], 24, Color.white);
        }
        if (t > 1.1f)
        {
            float s = Mathf.Lerp(2.2f, 1f, Mathf.Clamp01((t - 1.1f) * 4f));
            var rankColor = r.rank == "S" ? Gold : r.rank == "A" ? new Color(0.6f, 1f, 0.7f) : r.rank == "B" ? Soft : Dim;
            Text(new Rect(p.xMax - 150, p.y + 40, 130, 40), "Rango", 22, Dim, TextAnchor.MiddleCenter);
            Text(new Rect(p.xMax - 150, p.y + 80, 130, 130), r.rank, (int)(90 * s), rankColor, TextAnchor.MiddleCenter, true, 4f);
        }
        if (!string.IsNullOrEmpty(r.unlocked) && t > 1.4f)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            var u = new Rect(VW / 2 - 300, 496, 600, 76);
            Frame(u, new Color(0.35f, 0.2f, 0.6f, 0.8f), new Color(1f, 0.86f, 0.45f, 0.6f + 0.4f * pulse));
            Text(u, r.unlocked, 22, Color.white, TextAnchor.MiddleCenter, true);
        }
        if (t > 1f) Text(new Rect(0, VH - 60, VW, 30), "Pulsa ENTER para continuar", 22, new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f)), TextAnchor.MiddleCenter);
    }

    // ================================================================== Final
    void DrawEnding()
    {
        float t = Flow.StateTime;
        Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0.03f, 0.35f));
        float a = Mathf.Clamp01(t * 0.6f);
        Text(new Rect(0, 90, VW, 80), "La luz ha vuelto", 64, new Color(Gold.r, Gold.g, Gold.b, a), TextAnchor.MiddleCenter, true, 4f);
        Text(new Rect(VW / 2 - 400, 190, 800, 160),
            "El Guardián del Crepúsculo ha caído y los siete faros vuelven a brillar.\n" +
            "Los ecos que reuniste guardarán este mundo... hasta la próxima noche.",
            24, new Color(Soft.r, Soft.g, Soft.b, Mathf.Clamp01(t * 0.6f - 0.6f)), TextAnchor.UpperCenter);
        if (t > 2.5f)
        {
            int relics = SaveData.TotalRelics();
            int max = LevelData.Levels.Length * 3;
            Text(new Rect(0, 360, VW, 34), $"Reliquias: {relics} / {max}", 28, Color.white, TextAnchor.MiddleCenter, true);
            Text(new Rect(0, 400, VW, 30), relics >= max ? "¡Lo has encontrado todo! Eres leyenda." : "Aún quedan reliquias escondidas: vuelve a los mundos con tus nuevos ecos.", 20, Dim, TextAnchor.MiddleCenter);
        }
        if (t > 4f)
        {
            Text(new Rect(0, 480, VW, 120), "ECOS DEL CREPÚSCULO\nArte: packs de pixel art incluidos en el proyecto (Gothicvania, Warped)\nNiveles, música y efectos: creados para este juego", 18, Dim, TextAnchor.UpperCenter);
            Text(new Rect(0, VH - 60, VW, 30), "Pulsa ENTER para volver al título", 22, new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f)), TextAnchor.MiddleCenter);
        }
    }
}
