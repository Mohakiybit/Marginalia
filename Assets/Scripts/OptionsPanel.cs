using UnityEngine;

/// <summary>
/// The Options screen (tabs: Video, Audio, Controls, Gameplay), shared by the main menu and the pause menu.
/// Everything is saved with PlayerPrefs. Not a component: the host menu calls Show(), Close() and Draw() from OnGUI.
/// </summary>
public static class OptionsPanel
{
    const string KRes = "opt_res", KFs = "opt_fs", KVsync = "opt_vsync", KAa = "opt_aa", KFps = "opt_fps";
    const string KVol = "opt_volume", KSens = "opt_sens", KNoise = "opt_noise", KMap = "opt_minimap", KHint = "opt_hint";

    static readonly string[] TabNames = { "VIDEO", "AUDIO", "CONTROLS", "GAMEPLAY" };
    static readonly int[] FpsValues = { 30, 60, 120, -1 };
    static readonly string[] FpsLabels = { "30", "60", "120", "Unlimited" };
    static readonly int[] AaValues = { 1, 2, 4, 8 };
    static readonly string[] AaLabels = { "Off", "2x", "4x", "8x" };

    static readonly string[] ControlLines =
    {
        "WASD  move          Shift  sprint (loud)          Ctrl  crouch (quiet)",
        "E  use / open       Q  inspect                    1 to 5  choose item",
        "Left click  use item (hold for beams)             C  combine items",
        "F  flashlight       Tab  journal                  Esc  pause"
    };

    static Resolution[] resolutions;
    static int tab;

    public static bool Open { get; private set; }

    // ---------- Read by other scripts ----------
    public static float SensitivityMultiplier { get { return PlayerPrefs.GetInt(KSens, 5) / 5f; } }
    public static bool ShowNoiseMeter { get { return PlayerPrefs.GetInt(KNoise, 1) == 1; } }
    public static bool ShowMinimap { get { return PlayerPrefs.GetInt(KMap, 1) == 1; } }
    public static bool ShowChaseHint { get { return PlayerPrefs.GetInt(KHint, 1) == 1; } }

    public static void Show()
    {
        BuildResolutions();
        tab = 0;
        Open = true;
    }

    public static void Close()
    {
        if (Open) PlayerPrefs.Save();
        Open = false;
    }

    /// <summary>Applies the saved settings. Called when the main menu and the game scene start.</summary>
    public static void ApplySaved()
    {
        BuildResolutions();
        AudioListener.volume = PlayerPrefs.GetInt(KVol, 8) / 10f;
        QualitySettings.vSyncCount = PlayerPrefs.GetInt(KVsync, 1);
        Application.targetFrameRate = FpsValues[Mathf.Clamp(PlayerPrefs.GetInt(KFps, 1), 0, FpsValues.Length - 1)];
        ApplyAa(PlayerPrefs.GetInt(KAa, 0));
        if (PlayerPrefs.HasKey(KRes)) ApplyResolution();
    }

    static void BuildResolutions()
    {
        if (resolutions != null && resolutions.Length > 0) return;

        var list = new System.Collections.Generic.List<Resolution>();
        foreach (Resolution r in Screen.resolutions)
        {
            bool dup = false;
            foreach (Resolution e in list)
            {
                if (e.width == r.width && e.height == r.height) { dup = true; break; }
            }
            if (!dup) list.Add(r);
        }
        if (list.Count == 0) list.Add(Screen.currentResolution);
        resolutions = list.ToArray();
    }

    static int ResolutionIndex()
    {
        if (PlayerPrefs.HasKey(KRes)) return Mathf.Clamp(PlayerPrefs.GetInt(KRes), 0, resolutions.Length - 1);
        for (int i = 0; i < resolutions.Length; i++)
        {
            if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height) return i;
        }
        return resolutions.Length - 1;
    }

    static void ApplyResolution()
    {
        BuildResolutions();
        Resolution r = resolutions[ResolutionIndex()];
        FullScreenMode mode = PlayerPrefs.GetInt(KFs, 1) == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(r.width, r.height, mode);
    }

    static void ApplyAa(int index)
    {
        index = Mathf.Clamp(index, 0, AaValues.Length - 1);
        QualitySettings.antiAliasing = AaValues[index] == 1 ? 0 : AaValues[index];
#if !UNITY_EDITOR
        // In the editor this would change your project's URP asset on disk, so it only runs in builds.
        var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset;
        if (urp != null) urp.msaaSampleCount = AaValues[index];
#endif
    }

    static int Cycle(int current, int count, int delta)
    {
        return (current + delta + count) % count;
    }

    // ---------- Drawing ----------
    public static void Draw()
    {
        if (!Open) return;
        BuildResolutions();

        UIStyle.Dim(0.88f);

        float w = Mathf.Min(Screen.width * 0.7f, UIStyle.S(1040f));
        float h = Mathf.Min(Screen.height * 0.78f, UIStyle.S(620f));
        Rect panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        UIStyle.Panel(panel);

        // Title sits on the top border
        Rect titleRect = new Rect(panel.center.x - UIStyle.S(150f), panel.y - UIStyle.S(28f), UIStyle.S(300f), UIStyle.S(56f));
        UIStyle.Fill(titleRect, Color.black);
        GUI.Label(titleRect, "OPTIONS", UIStyle.Label(40f, true, TextAnchor.MiddleCenter));

        // Tabs
        float tabW = (panel.width - UIStyle.S(80f)) / TabNames.Length;
        for (int i = 0; i < TabNames.Length; i++)
        {
            Rect t = new Rect(panel.x + UIStyle.S(40f) + i * tabW, panel.y + UIStyle.S(44f), tabW, UIStyle.S(44f));
            bool hover = t.Contains(Event.current.mousePosition);
            GUI.color = (i == tab) ? Color.white : (hover ? UIStyle.C4 : UIStyle.C3);
            GUI.Label(t, TabNames[i], UIStyle.Label(26f, true, TextAnchor.MiddleCenter));
            GUI.color = Color.white;
            if (GUI.Button(t, GUIContent.none, GUIStyle.none)) tab = i;
        }

        Rect rows = new Rect(panel.x + UIStyle.S(60f), panel.y + UIStyle.S(120f), panel.width - UIStyle.S(120f), panel.height - UIStyle.S(200f));
        switch (tab)
        {
            case 0: DrawVideo(rows); break;
            case 1: DrawAudio(rows); break;
            case 2: DrawControls(rows); break;
            default: DrawGameplay(rows); break;
        }

        Rect back = new Rect(panel.x + UIStyle.S(40f), panel.yMax - UIStyle.S(70f), UIStyle.S(300f), UIStyle.S(48f));
        if (UIStyle.MenuButton(back, "BACK", back.Contains(Event.current.mousePosition), 28f)) Close();
    }

    // One row: label on the left, < value > on the right. Returns -1, 0 or +1.
    static int Row(Rect area, int index, string label, string value)
    {
        float rowH = UIStyle.S(52f);
        Rect row = new Rect(area.x, area.y + index * rowH, area.width, rowH - UIStyle.S(6f));
        bool hover = row.Contains(Event.current.mousePosition);

        GUI.color = hover ? Color.white : UIStyle.C4;
        GUI.Label(new Rect(row.x, row.y, row.width * 0.45f, row.height), label, UIStyle.Label(26f, true));
        GUI.color = Color.white;

        float cx = row.x + row.width * 0.72f;
        float a = UIStyle.S(26f);
        int d = 0;
        if (UIStyle.Arrow(new Rect(cx - UIStyle.S(150f), row.y + (row.height - a) / 2f, a, a), true)) d = -1;
        GUI.color = hover ? Color.white : new Color(0.8f, 0.8f, 0.8f);
        GUI.Label(new Rect(cx - UIStyle.S(120f), row.y, UIStyle.S(240f), row.height), value, UIStyle.Label(24f, false, TextAnchor.MiddleCenter));
        GUI.color = Color.white;
        if (UIStyle.Arrow(new Rect(cx + UIStyle.S(124f), row.y + (row.height - a) / 2f, a, a), false)) d = 1;
        return d;
    }

    static void DrawVideo(Rect rows)
    {
        int res = ResolutionIndex();
        int d = Row(rows, 0, "Resolution", resolutions[res].width + " x " + resolutions[res].height);
        if (d != 0)
        {
            PlayerPrefs.SetInt(KRes, Cycle(res, resolutions.Length, d));
            ApplyResolution();
        }

        bool fs = PlayerPrefs.GetInt(KFs, 1) == 1;
        d = Row(rows, 1, "Window Mode", fs ? "Fullscreen" : "Windowed");
        if (d != 0)
        {
            PlayerPrefs.SetInt(KFs, fs ? 0 : 1);
            PlayerPrefs.SetInt(KRes, ResolutionIndex());
            ApplyResolution();
        }

        bool vs = PlayerPrefs.GetInt(KVsync, 1) == 1;
        d = Row(rows, 2, "Vertical Sync", vs ? "On" : "Off");
        if (d != 0)
        {
            PlayerPrefs.SetInt(KVsync, vs ? 0 : 1);
            QualitySettings.vSyncCount = vs ? 0 : 1;
        }

        int aa = Mathf.Clamp(PlayerPrefs.GetInt(KAa, 0), 0, AaValues.Length - 1);
        d = Row(rows, 3, "Anti-Aliasing", AaLabels[aa]);
        if (d != 0)
        {
            aa = Cycle(aa, AaValues.Length, d);
            PlayerPrefs.SetInt(KAa, aa);
            ApplyAa(aa);
        }

        int fps = Mathf.Clamp(PlayerPrefs.GetInt(KFps, 1), 0, FpsValues.Length - 1);
        d = Row(rows, 4, "FPS Limit", FpsLabels[fps]);
        if (d != 0)
        {
            fps = Cycle(fps, FpsValues.Length, d);
            PlayerPrefs.SetInt(KFps, fps);
            Application.targetFrameRate = FpsValues[fps];
        }
    }

    static void DrawAudio(Rect rows)
    {
        int vol = PlayerPrefs.GetInt(KVol, 8);
        int d = Row(rows, 0, "Master Volume", vol.ToString() + " / 10");
        if (d != 0)
        {
            vol = Mathf.Clamp(vol + d, 0, 10);
            PlayerPrefs.SetInt(KVol, vol);
            AudioListener.volume = vol / 10f;
        }
    }

    static void DrawControls(Rect rows)
    {
        int sens = PlayerPrefs.GetInt(KSens, 5);
        int d = Row(rows, 0, "Mouse Sensitivity", sens.ToString() + " / 10");
        if (d != 0) PlayerPrefs.SetInt(KSens, Mathf.Clamp(sens + d, 1, 10));

        GUI.color = UIStyle.C4;
        for (int i = 0; i < ControlLines.Length; i++)
        {
            Rect line = new Rect(rows.x, rows.y + UIStyle.S(80f) + i * UIStyle.S(40f), rows.width, UIStyle.S(36f));
            GUI.Label(line, ControlLines[i], UIStyle.Label(20f));
        }
        GUI.color = Color.white;
    }

    static void DrawGameplay(Rect rows)
    {
        if (Toggle(rows, 0, "Noise Meter", KNoise)) { }
        if (Toggle(rows, 1, "Minimap", KMap)) { }
        if (Toggle(rows, 2, "Safe Room Hint", KHint)) { }
    }

    static bool Toggle(Rect rows, int index, string label, string key)
    {
        bool on = PlayerPrefs.GetInt(key, 1) == 1;
        int d = Row(rows, index, label, on ? "On" : "Off");
        if (d == 0) return false;
        PlayerPrefs.SetInt(key, on ? 0 : 1);
        return true;
    }
}
