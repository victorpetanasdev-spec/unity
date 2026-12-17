using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sprites de pixel art generados por código (los objetos que no existen en los packs de arte):
/// pinchos, muelle, faro, reliquia, corazón, orbe de habilidad, portal, brillos y una textura blanca para la UI.
/// Se dibujan con la misma escala de píxel que el resto del juego (1 píxel = PixelSize unidades).
/// </summary>
public static class PixelArt
{
    /// <summary>Tamaño de un píxel del arte en unidades de mundo (igual que DuskScale.PixelScale / 100).</summary>
    public const float PixelSize = 0.051113f;
    public static float PPU => 1f / PixelSize;

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Texture2D white;

    static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
    {
        { 'k', new Color32(20, 16, 28, 255) },     // contorno
        { 'g', new Color32(92, 96, 112, 255) },    // gris oscuro
        { 'G', new Color32(168, 176, 196, 255) },  // gris claro
        { 'w', new Color32(244, 244, 255, 255) },  // blanco
        { 'r', new Color32(200, 40, 60, 255) },    // rojo
        { 'R', new Color32(255, 96, 110, 255) },   // rojo claro
        { 'o', new Color32(232, 120, 32, 255) },   // naranja
        { 'y', new Color32(255, 214, 70, 255) },   // amarillo
        { 'Y', new Color32(255, 248, 170, 255) },  // amarillo claro
        { 'b', new Color32(60, 90, 200, 255) },    // azul
        { 'c', new Color32(80, 220, 255, 255) },   // cian
        { 'C', new Color32(200, 250, 255, 255) },  // cian claro
        { 'p', new Color32(150, 70, 220, 255) },   // morado
        { 'P', new Color32(220, 150, 255, 255) },  // morado claro
        { 'n', new Color32(110, 70, 40, 255) },    // marrón
        { 'N', new Color32(170, 120, 70, 255) },   // marrón claro
        { 'e', new Color32(60, 200, 110, 255) },   // verde
        { 'E', new Color32(170, 255, 180, 255) },  // verde claro
    };

    // ------------------------------------------------------------------ Dibujos (fila 0 = arriba)
    static readonly string[] SpikeArt =
    {
        "................",
        "................",
        "................",
        "................",
        "...w.......w....",
        "...G.......G....",
        "..wGg.....wGg...",
        "..GGg.....GGg...",
        ".wGGgg...wGGgg..",
        ".GGGgg...GGGgg..",
        "wGGGggg.wGGGggg.",
        "GGGGgggkGGGGgggk",
        "kgggggkkkgggggkk",
        "kkkkkkkkkkkkkkkk",
        "................",
        "................",
    };

    static readonly string[] SpringArt =
    {
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "kkkkkkkkkkkkkkkk",
        "kRRRRRRRRRRRRRRk",
        "krrrrrrrrrrrrrrk",
        "kkkkkkkkkkkkkkkk",
        "...kGGGGGGGGk...",
        "...kgggggggk....",
        "....kGGGGGGGk...",
        "..kkkkkkkkkkkk..",
        "..kggggggggggk..",
    };

    static readonly string[] SpringPressedArt =
    {
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "kkkkkkkkkkkkkkkk",
        "kRRRRRRRRRRRRRRk",
        "krrrrrrrrrrrrrrk",
        "kkkkkkkkkkkkkkkk",
        "..kkkkkkkkkkkk..",
        "..kggggggggggk..",
    };

    static readonly string[] BeaconOffArt =
    {
        "......kkkk......",
        ".....kggggk.....",
        "....kgGGGGgk....",
        "....kgGkkGgk....",
        "....kgk..kgk....",
        "....kgk..kgk....",
        "....kgGkkGgk....",
        "....kgGGGGgk....",
        ".....kggggk.....",
        "......kggk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        ".....kGGggk.....",
        "....kGGGgggk....",
        "...kkkkkkkkkk...",
        "...kggggggggk...",
        "..kGGGGGGGGggk..",
        "..kkkkkkkkkkkk..",
    };

    static readonly string[] BeaconOnArt =
    {
        "......kkkk......",
        ".....kggggk.....",
        "....kgYYYYgk....",
        "....kgYwwYgk....",
        "....kgywwygk....",
        "....kgyYYygk....",
        "....kgoyyogk....",
        "....kgGooGgk....",
        ".....kggggk.....",
        "......kggk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        "......kGgk......",
        ".....kGGggk.....",
        "....kGGGgggk....",
        "...kkkkkkkkkk...",
        "...kggggggggk...",
        "..kGGGGGGGGggk..",
        "..kkkkkkkkkkkk..",
    };

    static readonly string[] RelicArt =
    {
        "......kk......",
        ".....kCCk.....",
        "....kCwcck....",
        "...kCwcccbk...",
        "..kCwcccccbk..",
        ".kCwccccccbbk.",
        "kCcccccccccbbk",
        ".kbcccccccbbk.",
        "..kbccccccbk..",
        "...kbbccbbk...",
        "....kbbbbk....",
        ".....kbbk.....",
        "......kk......",
    };

    static readonly string[] HeartArt =
    {
        ".kkk...kkk.",
        "kRRrk.kRrrk",
        "kRwRrkrrrrk",
        "kRRrrrrrrrk",
        "krrrrrrrrrk",
        ".krrrrrrrk.",
        "..krrrrrk..",
        "...krrrk...",
        "....krk....",
        ".....k.....",
    };

    static readonly string[] HeartEmptyArt =
    {
        ".kkk...kkk.",
        "kgggk.kgggk",
        "kg..gkg..gk",
        "kg.......gk",
        "kg.......gk",
        ".kg.....gk.",
        "..kg...gk..",
        "...kg.gk...",
        "....kgk....",
        ".....k.....",
    };

    static readonly string[] OrbArt =
    {
        "....kkkkk....",
        "..kkPPPPPkk..",
        ".kPPwwPPPPpk.",
        ".kPwwPPPPPpk.",
        "kPPwPPPPPPppk",
        "kPPPPPPPPPppk",
        "kPPPPPPPPpppk",
        "kpPPPPPPPpppk",
        "kppPPPPPppppk",
        ".kpppppppppk.",
        ".kkppppppppk.",
        "..kkpppppkk..",
        "....kkkkk....",
    };

    static readonly string[] DustArt =
    {
        ".ww.",
        "wwww",
        "wwww",
        ".ww.",
    };

    // ------------------------------------------------------------------ API
    public static Sprite Spike => Get("spike", SpikeArt, new Vector2(0.5f, 0f));
    public static Sprite Spring => Get("spring", SpringArt, new Vector2(0.5f, 0f));
    public static Sprite SpringPressed => Get("spring_p", SpringPressedArt, new Vector2(0.5f, 0f));
    public static Sprite BeaconOff => Get("beacon_off", BeaconOffArt, new Vector2(0.5f, 0f));
    public static Sprite BeaconOn => Get("beacon_on", BeaconOnArt, new Vector2(0.5f, 0f));
    public static Sprite Relic => Get("relic", RelicArt, new Vector2(0.5f, 0.5f));
    public static Sprite Heart => Get("heart", HeartArt, new Vector2(0.5f, 0.5f));
    public static Sprite HeartEmpty => Get("heart_e", HeartEmptyArt, new Vector2(0.5f, 0.5f));
    public static Sprite Orb => Get("orb", OrbArt, new Vector2(0.5f, 0.5f));
    public static Sprite Dust => Get("dust", DustArt, new Vector2(0.5f, 0.5f));

    /// <summary>Textura blanca de 1x1 (fondos de la interfaz).</summary>
    public static Texture2D White
    {
        get
        {
            if (white == null)
            {
                white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            return white;
        }
    }

    /// <summary>Círculo de luz suave (para brillos aditivos y halos).</summary>
    public static Sprite Glow
    {
        get
        {
            if (cache.TryGetValue("glow", out var s) && s != null) return s;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)(255f * d * d);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 2f);   // 2 unidades de diámetro
            s.hideFlags = HideFlags.DontSave;
            cache["glow"] = s;
            return s;
        }
    }

    /// <summary>Anillo del portal (fotograma i de n): espiral de píxeles que gira.</summary>
    public static Sprite PortalFrame(int i, int frames)
    {
        string key = "portal" + i;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        const int w = 32, h = 48;
        var tex = NewTexture(w, h);
        var px = new Color32[w * h];
        float phase = i / (float)frames * Mathf.PI * 2f;
        Color32 c1 = Palette['P'], c2 = Palette['p'], c3 = Palette['c'], c4 = Palette['w'];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f - w / 2f) / (w / 2f), ny = (y + 0.5f - h / 2f) / (h / 2f);
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r > 1f) continue;
                float ang = Mathf.Atan2(ny, nx);
                float swirl = Mathf.Sin(ang * 3f + r * 9f - phase * 1f);
                Color32 c;
                if (r > 0.86f) c = r > 0.94f ? Palette['k'] : c3;
                else if (r < 0.25f) c = c4;
                else c = swirl > 0.35f ? c1 : (swirl > -0.3f ? c2 : new Color32(70, 30, 120, 255));
                px[y * w + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), PPU);
        s.hideFlags = HideFlags.DontSave;
        cache[key] = s;
        return s;
    }

    // ------------------------------------------------------------------ Interno
    static Texture2D NewTexture(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
        };
    }

    static Sprite Get(string key, string[] art, Vector2 pivot)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int h = art.Length, w = 0;
        foreach (var row in art) w = Mathf.Max(w, row.Length);
        var tex = NewTexture(w, h);
        var px = new Color32[w * h];
        for (int row = 0; row < h; row++)
        {
            string line = art[row];
            int y = h - 1 - row;   // la fila 0 del dibujo es la de arriba
            for (int x = 0; x < w; x++)
            {
                char ch = x < line.Length ? line[x] : '.';
                px[y * w + x] = Palette.TryGetValue(ch, out var c) ? c : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PPU);
        s.hideFlags = HideFlags.DontSave;
        cache[key] = s;
        return s;
    }

    /// <summary>Textura del sprite para dibujarlo en la interfaz (IMGUI) con sus coordenadas UV.</summary>
    public static Rect UV(Sprite s)
    {
        var t = s.texture;
        var r = s.textureRect;
        return new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height);
    }
}
