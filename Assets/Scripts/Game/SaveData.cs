using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Progreso guardado con PlayerPrefs: mundos desbloqueados, héroe elegido y récords de cada nivel.</summary>
public static class SaveData
{
    const string P = "ecos.";

    public static int Unlocked
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(P + "unlocked", 1), 1, LevelData.Levels.Length);
        set { PlayerPrefs.SetInt(P + "unlocked", Mathf.Clamp(value, 1, LevelData.Levels.Length)); PlayerPrefs.Save(); }
    }

    public static string Hero
    {
        get => PlayerPrefs.GetString(P + "hero", "Guardian");
        set { PlayerPrefs.SetString(P + "hero", value); PlayerPrefs.Save(); }
    }

    public static bool Completed(int level) => PlayerPrefs.GetInt(P + "done" + level, 0) == 1;
    public static int BestGems(int level) => PlayerPrefs.GetInt(P + "gems" + level, 0);
    public static float BestTime(int level) => PlayerPrefs.GetFloat(P + "time" + level, 0f);
    public static int RelicMask(int level) => PlayerPrefs.GetInt(P + "relics" + level, 0);
    public static bool GameFinished => PlayerPrefs.GetInt(P + "finished", 0) == 1;

    public static int RelicCount(int level)
    {
        int m = RelicMask(level), n = 0;
        for (int i = 0; i < 3; i++) if ((m & (1 << i)) != 0) n++;
        return n;
    }

    public static int TotalRelics()
    {
        int n = 0;
        for (int i = 0; i < LevelData.Levels.Length; i++) n += RelicCount(i);
        return n;
    }

    public static bool HasDoubleJump => Completed(0);
    public static bool HasDash => Completed(2);

    /// <summary>Guarda el resultado de un nivel. Devuelve true si es un nuevo récord de gemas.</summary>
    public static bool Record(int level, int gems, float time, bool[] relics)
    {
        bool record = gems > BestGems(level);
        PlayerPrefs.SetInt(P + "done" + level, 1);
        if (record) PlayerPrefs.SetInt(P + "gems" + level, gems);
        float bt = BestTime(level);
        if (bt <= 0f || time < bt) PlayerPrefs.SetFloat(P + "time" + level, time);
        int mask = RelicMask(level);
        for (int i = 0; i < relics.Length && i < 3; i++) if (relics[i]) mask |= 1 << i;
        PlayerPrefs.SetInt(P + "relics" + level, mask);
        if (level + 2 > Unlocked) Unlocked = level + 2;
        if (level == LevelData.Levels.Length - 1) PlayerPrefs.SetInt(P + "finished", 1);
        PlayerPrefs.Save();
        return record;
    }

    public static void ResetAll()
    {
        float sfx = PlayerPrefs.GetFloat(P + "sfx", 0.8f), music = PlayerPrefs.GetFloat(P + "music", 0.45f);
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetFloat(P + "sfx", sfx);
        PlayerPrefs.SetFloat(P + "music", music);
        PlayerPrefs.Save();
    }
}

/// <summary>Entrada de los menús con teclado o mando (se lee directamente del Input System).</summary>
public static class MenuInput
{
    static float lastStickY, lastStickX;
    static int frame = -1;
    static bool up, down, left, right;

    static void Refresh()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        up = down = left = right = false;
        var kb = Keyboard.current;
        if (kb != null)
        {
            up |= kb[Key.UpArrow].wasPressedThisFrame || kb[Key.W].wasPressedThisFrame;
            down |= kb[Key.DownArrow].wasPressedThisFrame || kb[Key.S].wasPressedThisFrame;
            left |= kb[Key.LeftArrow].wasPressedThisFrame || kb[Key.A].wasPressedThisFrame;
            right |= kb[Key.RightArrow].wasPressedThisFrame || kb[Key.D].wasPressedThisFrame;
        }
        var gp = Gamepad.current;
        if (gp != null)
        {
            up |= gp.dpad.up.wasPressedThisFrame;
            down |= gp.dpad.down.wasPressedThisFrame;
            left |= gp.dpad.left.wasPressedThisFrame;
            right |= gp.dpad.right.wasPressedThisFrame;
            Vector2 s = gp.leftStick.ReadValue();
            if (s.y > 0.6f && lastStickY <= 0.6f) up = true;
            if (s.y < -0.6f && lastStickY >= -0.6f) down = true;
            if (s.x < -0.6f && lastStickX >= -0.6f) left = true;
            if (s.x > 0.6f && lastStickX <= 0.6f) right = true;
            lastStickY = s.y;
            lastStickX = s.x;
        }
    }

    public static bool Up { get { Refresh(); return up; } }
    public static bool Down { get { Refresh(); return down; } }
    public static bool Left { get { Refresh(); return left; } }
    public static bool Right { get { Refresh(); return right; } }

    public static bool Confirm
    {
        get
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && (kb[Key.Enter].wasPressedThisFrame || kb[Key.Space].wasPressedThisFrame ||
                                   kb[Key.NumpadEnter].wasPressedThisFrame || kb[Key.C].wasPressedThisFrame)) ||
                   (gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame));
        }
    }

    public static bool Back
    {
        get
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && (kb[Key.Escape].wasPressedThisFrame || kb[Key.Backspace].wasPressedThisFrame)) ||
                   (gp != null && gp.buttonEast.wasPressedThisFrame);
        }
    }

    public static bool Pause
    {
        get
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && (kb[Key.Escape].wasPressedThisFrame || kb[Key.P].wasPressedThisFrame)) ||
                   (gp != null && gp.startButton.wasPressedThisFrame);
        }
    }
}
