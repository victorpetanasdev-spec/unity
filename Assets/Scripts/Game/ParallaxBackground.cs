using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fondo con parallax construido por código a partir de las capas de un tema (GameDatabase.ThemeDef).
/// Cada capa sigue a la cámara una fracción de su movimiento y se repite en horizontal sin fin.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    class Layer
    {
        public Transform tr;
        public float factor, width, auto, offset;
        public Vector3 start;
        public bool repeat;
    }

    readonly List<Layer> layers = new List<Layer>();
    Transform cam;
    Vector3 camStart;

    const float ViewH = 11.2f;      // alto visible aproximado (orthographicSize 5.6)

    /// <param name="groundY">altura del suelo del nivel (las capas "Bottom" se apoyan ahí)</param>
    public static ParallaxBackground Build(GameDatabase.ThemeDef theme, Transform camera, float groundY, Transform parent)
    {
        var go = new GameObject("Parallax " + theme.id);
        go.transform.SetParent(parent, false);
        var bg = go.AddComponent<ParallaxBackground>();
        bg.cam = camera;
        bg.camStart = camera.position;
        if (theme.layers == null) return bg;

        foreach (var l in theme.layers)
        {
            if (l == null || l.sprite == null) continue;
            float ppu = l.sprite.pixelsPerUnit;
            float h = l.sprite.bounds.size.y;
            float scale = PixelArt.PixelSize * ppu;     // 1 píxel del fondo = 1 píxel del juego
            Vector3 pos = new Vector3(camera.position.x, camera.position.y, 0f);

            switch (l.mode)
            {
                case GameDatabase.LayerMode.Fill:
                    scale = Mathf.Max(scale, (ViewH + 4f) / h);
                    break;
                case GameDatabase.LayerMode.Bottom:
                    pos.y = groundY - 0.6f - l.pad / ppu * scale + h * scale * 0.5f;
                    break;
                case GameDatabase.LayerMode.Float:
                    pos.y = camera.position.y + 1.5f;
                    break;
                case GameDatabase.LayerMode.Prop:
                    pos = new Vector3(camera.position.x + l.propPosition.x, camera.position.y + l.propPosition.y, 0f);
                    break;
            }

            var lgo = new GameObject(l.sprite.name);
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.position = pos;
            lgo.transform.localScale = Vector3.one * scale;
            var sr = lgo.AddComponent<SpriteRenderer>();
            sr.sprite = l.sprite;
            sr.sortingOrder = l.order;

            var layer = new Layer
            {
                tr = lgo.transform, factor = l.factor, auto = l.autoScroll, start = pos,
                repeat = l.mode != GameDatabase.LayerMode.Prop,
                width = l.sprite.bounds.size.x * scale
            };
            if (layer.repeat && layer.width > 0.01f)
            {
                // Copias a los lados para cubrir pantallas anchas
                int copies = Mathf.Max(1, Mathf.CeilToInt(ViewH * 2.4f / layer.width) + 1);
                float localW = l.sprite.bounds.size.x;
                for (int i = 1; i <= copies; i++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var c = new GameObject("copy");
                        c.transform.SetParent(lgo.transform, false);
                        c.transform.localPosition = new Vector3(side * i * localW, 0f, 0f);
                        var csr = c.AddComponent<SpriteRenderer>();
                        csr.sprite = l.sprite;
                        csr.sortingOrder = l.order;
                    }
            }
            bg.layers.Add(layer);
        }
        bg.LateUpdate();
        return bg;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - camStart;
        foreach (var l in layers)
        {
            if (l.tr == null) continue;
            l.offset += l.auto * Time.deltaTime;
            float x = l.start.x + delta.x * l.factor + l.offset;
            // Las capas lejanas siguen casi del todo a la cámara en vertical; las cercanas algo menos.
            float y = l.start.y + delta.y * Mathf.Lerp(0.6f, 1f, l.factor);
            if (l.repeat && l.width > 0.01f)
            {
                float rel = cam.position.x - x;
                x += Mathf.Round(rel / l.width) * l.width;
            }
            l.tr.position = new Vector3(x, y, 0f);
        }
    }
}
