using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Old VHS tape look: heavy grain, scanlines, colour bleed, wobble, a rolling tracking bar,
/// and a camcorder overlay (PLAY, REC dot, running timestamp).
/// Creates itself when the game starts. Press F7 to turn it on/off.
/// </summary>
public class VHSFilter : MonoBehaviour
{
    [Header("Strength")]
    [Range(0f, 1f)] public float noise = 0.16f;          // static speckle
    [Range(0f, 1f)] public float scanlines = 0.22f;
    [Range(0f, 1f)] public float trackingBar = 0.5f;     // the rolling distortion band
    [Range(0f, 1f)] public float colorBleed = 0.45f;     // chromatic fringing
    [Range(0f, 1f)] public float wobble = 0.12f;         // lens warp
    public bool showOverlay = true;                      // PLAY / REC / timestamp

    Volume volume;
    VolumeProfile profile;
    FilmGrain film;
    ChromaticAberration chroma;
    LensDistortion lens;
    ColorAdjustments color;
    Vignette vig;

    Texture2D noiseTex, lineTex, whiteTex;
    float nextNoise;
    bool on = true;
    GUIStyle bigStyle, smallStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindFirstObjectByType<VHSFilter>() != null) return;
        new GameObject("VHS Filter").AddComponent<VHSFilter>();
    }

    void Awake()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        film = profile.Add<FilmGrain>(true);
        film.type.Override(FilmGrainLookup.Large02);
        film.intensity.Override(0.9f);
        film.response.Override(0.3f);

        chroma = profile.Add<ChromaticAberration>(true);
        lens = profile.Add<LensDistortion>(true);
        lens.scale.Override(1.03f);

        color = profile.Add<ColorAdjustments>(true);
        color.saturation.Override(-18f);
        color.contrast.Override(-8f);
        color.colorFilter.Override(new Color(0.96f, 1f, 0.94f));

        vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.3f);
        vig.smoothness.Override(0.5f);

        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 60f;
        volume.sharedProfile = profile;

        noiseTex = new Texture2D(160, 90, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        lineTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        lineTex.SetPixels(new[] { new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), new Color(0, 0, 0, 1), new Color(0, 0, 0, 1) });
        lineTex.Apply();
        whiteTex = Texture2D.whiteTexture;
        Refresh();
    }

    void OnDestroy()
    {
        if (profile != null) Destroy(profile);
        if (noiseTex != null) Destroy(noiseTex);
        if (lineTex != null) Destroy(lineTex);
    }

    void Refresh()
    {
        chroma.intensity.Override(colorBleed);
        lens.intensity.Override(-wobble);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F7)) { on = !on; volume.enabled = on; }
        if (!on) return;

        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null && !data.renderPostProcessing) data.renderPostProcessing = true;
        }

        // Slight breathing in the picture, like a tape that is not quite steady.
        lens.intensity.Override(-wobble + Mathf.Sin(Time.unscaledTime * 1.7f) * 0.03f);
        chroma.intensity.Override(colorBleed * (0.85f + 0.3f * Mathf.PerlinNoise(Time.unscaledTime * 3f, 0.5f)));

        if (Time.unscaledTime >= nextNoise)
        {
            nextNoise = Time.unscaledTime + 0.05f;   // 20 noise frames a second
            RegenerateNoise();
        }
    }

    void RegenerateNoise()
    {
        Color32[] px = new Color32[noiseTex.width * noiseTex.height];
        for (int i = 0; i < px.Length; i++)
        {
            byte v = (byte)Random.Range(0, 256);
            byte a = (byte)(Random.value < 0.5f ? Random.Range(0, 255) : 0);
            px[i] = new Color32(v, v, v, a);
        }
        noiseTex.SetPixels32(px);
        noiseTex.Apply(false);
    }

    void OnGUI()
    {
        if (!on) return;
        GUI.depth = 1000;   // behind the game's own UI
        float w = Screen.width, h = Screen.height;
        Matrix4x4 old = GUI.matrix;

        // Static noise.
        Color c = GUI.color;
        GUI.color = new Color(1, 1, 1, noise);
        GUI.DrawTexture(new Rect(0, 0, w, h), noiseTex, ScaleMode.StretchToFill);

        // Scanlines.
        GUI.color = new Color(1, 1, 1, scanlines);
        GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), lineTex, new Rect(0, 0, 1, h / 4f));

        // Rolling tracking bar: a soft bright band with a jittery noisy strip under it.
        if (trackingBar > 0f)
        {
            float t = Time.unscaledTime;
            float y = ((t * 0.16f) % 1.25f - 0.1f) * h;
            float bandH = h * 0.07f;
            GUI.color = new Color(1, 1, 1, 0.05f * trackingBar);
            GUI.DrawTexture(new Rect(0, y, w, bandH), whiteTex);
            float jitter = (Mathf.PerlinNoise(t * 30f, 1f) - 0.5f) * 40f * trackingBar;
            GUI.color = new Color(1, 1, 1, 0.35f * trackingBar);
            GUI.DrawTextureWithTexCoords(new Rect(jitter, y + bandH, w, h * 0.012f), noiseTex, new Rect(0, 0, 1, 0.15f));
            // Rare full-width glitch tear.
            if (Mathf.PerlinNoise(t * 0.7f, 9f) > 0.82f)
            {
                float ty = Random.value * h;
                GUI.color = new Color(1, 1, 1, 0.25f * trackingBar);
                GUI.DrawTextureWithTexCoords(new Rect(Random.Range(-30f, 30f), ty, w, Random.Range(3f, 9f)), noiseTex, new Rect(0, 0, 1, 0.1f));
            }
        }
        GUI.color = c;

        if (showOverlay) DrawOverlay(w, h);
        GUI.matrix = old;
    }

    void DrawOverlay(float w, float h)
    {
        if (bigStyle == null)
        {
            bigStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 0.95f, 0.92f, 0.9f) } };
            smallStyle = new GUIStyle(bigStyle);
        }
        bigStyle.fontSize = Mathf.RoundToInt(h * 0.04f);
        smallStyle.fontSize = Mathf.RoundToInt(h * 0.03f);
        float m = h * 0.05f;

        GUI.Label(new Rect(m, m * 0.7f, w * 0.3f, h * 0.06f), "PLAY ▶", bigStyle);

        // Blinking REC dot.
        if (((int)(Time.unscaledTime * 1.2f)) % 2 == 0)
        {
            Color c = GUI.color;
            GUI.color = new Color(0.9f, 0.05f, 0.05f, 0.95f);
            float d = h * 0.028f;
            GUI.DrawTexture(new Rect(w - m - w * 0.09f - d * 1.4f, m * 0.7f + h * 0.012f, d, d), whiteTex);
            GUI.color = c;
        }
        GUI.Label(new Rect(w - m - w * 0.09f, m * 0.7f, w * 0.1f, h * 0.06f), "REC", bigStyle);

        // Running timestamp, bottom left.
        int t = (int)Time.timeSinceLevelLoad;
        string stamp = "SP  0:" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00") + "\nNOV. 30 1994";
        GUI.Label(new Rect(m, h - m * 2.4f, w * 0.4f, h * 0.12f), stamp, smallStyle);
    }
}
