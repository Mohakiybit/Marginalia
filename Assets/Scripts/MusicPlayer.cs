using UnityEngine;

/// <summary>
/// Background music. Loads Resources/Music/BGMusic (the file is at Assets/Audio/Resources/Music/BGMusic.mp3),
/// loops it quietly under the game, and keeps playing across scenes.
/// Creates itself at start: no scene setup needed. Press F8 to mute / unmute.
/// </summary>
public class MusicPlayer : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.3f;
    [Tooltip("Volume while the game is paused or a note is open.")]
    [Range(0f, 1f)] public float pausedVolume = 0.12f;

    static MusicPlayer instance;
    AudioSource source;
    bool muted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (instance != null) return;
        new GameObject("Music Player").AddComponent<MusicPlayer>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        AudioClip clip = Resources.Load<AudioClip>("Music/BGMusic");
        if (clip == null)
        {
            Debug.LogWarning("MusicPlayer: BGMusic not found. Put it at Assets/Audio/Resources/Music/BGMusic.mp3");
            return;
        }
        source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.volume = volume;
        source.Play();
    }

    void Update()
    {
        if (source == null) return;
        if (Input.GetKeyDown(KeyCode.F8)) muted = !muted;
        float target = muted ? 0f : (PauseMenu.Paused ? pausedVolume : volume);
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 0.5f);
    }
}
