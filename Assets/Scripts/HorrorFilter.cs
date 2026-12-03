using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Horror look: dark vignette, film grain, drained cold colour, slight lens fringing.
/// When the Curator is chasing, the vignette closes in and pulses like a heartbeat.
/// Creates itself when the game starts: no scene setup needed. Press F6 to turn it on/off.
/// </summary>
public class HorrorFilter : MonoBehaviour
{
    [Header("Base look")]
    [Range(0f, 1f)] public float vignette = 0.42f;
    [Range(0f, 1f)] public float grain = 0.55f;
    [Range(-100f, 0f)] public float saturation = -38f;
    [Range(0f, 50f)] public float contrast = 18f;
    [Range(-2f, 0.5f)] public float exposure = -0.35f;
    [Range(0f, 1f)] public float fringing = 0.12f;
    [Header("Chase")]
    [Range(0f, 1f)] public float chaseVignette = 0.62f;
    public float chasePulseSpeed = 5f;

    Volume volume;
    VolumeProfile profile;
    Vignette vig;
    FilmGrain film;
    ColorAdjustments color;
    ChromaticAberration chroma;
    Bloom bloom;
    bool on = true;
    float chase;      // 0..1 smoothed

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindFirstObjectByType<HorrorFilter>() != null) return;
        new GameObject("Horror Filter").AddComponent<HorrorFilter>();
    }

    void Awake()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();

        vig = profile.Add<Vignette>(true);
        vig.active = true;
        vig.color.Override(new Color(0.05f, 0f, 0f));
        vig.smoothness.Override(0.55f);
        vig.rounded.Override(false);

        film = profile.Add<FilmGrain>(true);
        film.type.Override(FilmGrainLookup.Thin2);

        color = profile.Add<ColorAdjustments>(true);
        color.colorFilter.Override(new Color(0.82f, 0.92f, 0.95f));

        chroma = profile.Add<ChromaticAberration>(true);

        bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.25f);
        bloom.threshold.Override(1.1f);
        bloom.tint.Override(new Color(0.85f, 0.95f, 1f));

        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;
        volume.sharedProfile = profile;

        Apply(0f);
    }

    void OnDestroy()
    {
        if (profile != null) Destroy(profile);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F6)) { on = !on; volume.enabled = on; }
        if (!on) return;

        // Make sure the main camera renders post-processing.
        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null && !data.renderPostProcessing) data.renderPostProcessing = true;
        }

        bool chasing = false;
        foreach (CuratorAI c in CuratorAI.All)
            if (c != null && c.State == CuratorState.Chase) { chasing = true; break; }
        chase = Mathf.MoveTowards(chase, chasing ? 1f : 0f, Time.unscaledDeltaTime * (chasing ? 1.5f : 0.5f));

        Apply(chase);
    }

    void Apply(float c)
    {
        float pulse = c > 0f ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * chasePulseSpeed)) * 0.08f * c : 0f;
        vig.intensity.Override(Mathf.Lerp(vignette, chaseVignette, c) + pulse);
        film.intensity.Override(Mathf.Lerp(grain, Mathf.Min(1f, grain + 0.3f), c));
        color.saturation.Override(Mathf.Lerp(saturation, saturation - 25f, c));
        color.contrast.Override(contrast);
        color.postExposure.Override(exposure);
        chroma.intensity.Override(Mathf.Lerp(fringing, 0.45f, c));
    }
}
