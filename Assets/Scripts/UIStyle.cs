using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared look for every screen: the greyscale palette from the style guide
/// (#000000 #141414 #292929 #3d3d3d #858585), left-aligned menu buttons with a fading highlight,
/// thin white frames, and a red accent used only for the enemy.
/// All sizes are written for a 1080p screen and scale with the window height.
/// Optional font: put any .ttf/.otf at Assets/Resources/UIFont (for example a free Google Font such as Lexend or Outfit).
/// Only call the drawing helpers from OnGUI.
/// </summary>
public static class UIStyle
{
    public static readonly Color C0 = new Color32(0, 0, 0, 255);
    public static readonly Color C1 = new Color32(20, 20, 20, 255);
    public static readonly Color C2 = new Color32(41, 41, 41, 255);
    public static readonly Color C3 = new Color32(61, 61, 61, 255);
    public static readonly Color C4 = new Color32(133, 133, 133, 255);
    public static readonly Color Red = new Color(0.9f, 0.1f, 0.1f, 1f);

    static Font font;
    static bool fontLoaded;
    static readonly Dictionary<string, GUIStyle> labels = new Dictionary<string, GUIStyle>();
    static Texture2D gradient, gradientBlack, triUp, triLeft, triRight, circle;

    public static Font Font
    {
        get
        {
            if (!fontLoaded)
            {
                font = Resources.Load<Font>("UIFont");
                fontLoaded = true;
            }
            return font;
        }
    }

    /// <summary>Scales a 1080p pixel size to the current window height.</summary>
    public static float S(float v)
    {
        return v * Screen.height / 1080f;
    }

    public static GUIStyle Label(float basePx, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        int px = Mathf.Max(10, Mathf.RoundToInt(S(basePx)));
        string key = px + "|" + bold + "|" + align;
        if (labels.TryGetValue(key, out GUIStyle cached) && cached != null) return cached;

        var style = new GUIStyle(GUI.skin.label)
        {
            font = Font,
            fontSize = px,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = align,
            wordWrap = false
        };
        style.normal.textColor = Color.white;
        labels[key] = style;
        return style;
    }

    public static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public static void Border(Rect r, Color c, float t)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    /// <summary>Dark panel with a thin light frame (options, journal, puzzles).</summary>
    public static void Panel(Rect r)
    {
        Fill(r, new Color(0.04f, 0.04f, 0.04f, 0.96f));
        Border(r, Color.white, Mathf.Max(1.5f, S(2f)));
    }

    /// <summary>Full-screen dim.</summary>
    public static void Dim(float alpha)
    {
        Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, alpha));
    }

    /// <summary>Black that fades to nothing from left to right (menu backdrop).</summary>
    public static void LeftFade(float widthFraction, float alpha)
    {
        if (gradientBlack == null) gradientBlack = MakeGradient(Color.black, 0f, 1f);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width * widthFraction, Screen.height), gradientBlack);
        GUI.color = Color.white;
    }

    /// <summary>
    /// Left-aligned menu entry. When highlighted the text turns white and bold with a fading bar behind it.
    /// Returns true when clicked.
    /// </summary>
    public static bool MenuButton(Rect r, string text, bool highlighted, float size = 30f)
    {
        if (highlighted)
        {
            if (gradient == null) gradient = MakeGradient(C3, 0.95f, 0f);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.x - S(40f), r.y, r.width + S(40f), r.height), gradient);
        }
        GUI.color = highlighted ? Color.white : C4;
        GUI.Label(new Rect(r.x + S(8f), r.y, r.width, r.height), text, Label(size, highlighted));
        GUI.color = Color.white;
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    public static bool Arrow(Rect r, bool left)
    {
        EnsureShapes();
        bool hover = r.Contains(Event.current.mousePosition);
        GUI.color = hover ? Color.white : C4;
        GUI.DrawTexture(r, left ? triLeft : triRight);
        GUI.color = Color.white;
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    public static void DrawTriangleUp(Rect r, Color c)
    {
        EnsureShapes();
        GUI.color = c;
        GUI.DrawTexture(r, triUp);
        GUI.color = Color.white;
    }

    public static void DrawCircle(Rect r, Color c)
    {
        EnsureShapes();
        GUI.color = c;
        GUI.DrawTexture(r, circle);
        GUI.color = Color.white;
    }

    // ---------- Textures made in code ----------

    static void EnsureShapes()
    {
        if (triUp == null) triUp = MakeShape((x, y, w, h) => Mathf.Abs(x + 0.5f - w / 2f) <= (w / 2f) * (1f - y / (float)h) ? 1f : 0f);
        if (triLeft == null) triLeft = MakeShape((x, y, w, h) => Mathf.Abs(y + 0.5f - h / 2f) <= (h / 2f) * (x / (float)w) ? 1f : 0f);
        if (triRight == null) triRight = MakeShape((x, y, w, h) => Mathf.Abs(y + 0.5f - h / 2f) <= (h / 2f) * (1f - x / (float)w) ? 1f : 0f);
        if (circle == null)
        {
            circle = MakeShape((x, y, w, h) =>
            {
                float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return Mathf.Clamp01((1f - d) * 8f);
            });
        }
    }

    delegate float ShapeFunc(int x, int y, int w, int h);

    static Texture2D MakeShape(ShapeFunc f)
    {
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = new Color(1f, 1f, 1f, f(x, y, n, n));
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D MakeGradient(Color c, float leftAlpha, float rightAlpha)
    {
        const int n = 128;
        var t = new Texture2D(n, 1, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.HideAndDontSave;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        for (int x = 0; x < n; x++)
        {
            float a = Mathf.Lerp(leftAlpha, rightAlpha, x / (float)(n - 1));
            t.SetPixel(x, 0, new Color(c.r, c.g, c.b, a));
        }
        t.Apply();
        return t;
    }
}
