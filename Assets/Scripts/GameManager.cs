using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Starts a play-through (resets progress) and shows the win screen when the
/// player escapes through the vault exit (GDD: find the vault key and escape).
/// Setup: add to one object in the game scene (for example "Managers").
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>True once the player has escaped.</summary>
    public static bool Won { get; private set; }

    [SerializeField] string mainMenuScene = "MainMenu";
    [SerializeField] AudioClip winSound;

    float finishSeconds;
    AudioSource audioSource;

    void Awake()
    {
        Instance = this;
        Won = false;
        GameProgress.Reset();
        UIFocus.Reset();
        OptionsPanel.ApplySaved();
        Time.timeScale = 1f;
        AudioListener.pause = false;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (NavMesh.CalculateTriangulation().vertices.Length == 0)
            Debug.LogWarning("GameManager: the NavMesh is empty, so the Curator cannot move. " +
                             "Check that the RuntimeNavMesh object has Level Root assigned.");
    }

    /// <summary>Called by the exit door.</summary>
    public static void Win()
    {
        if (Instance != null && !Won) Instance.DoWin();
    }

    void DoWin()
    {
        Won = true;
        finishSeconds = Time.time - GameProgress.StartTime;
        if (winSound != null) audioSource.PlayOneShot(winSound);

        UIFocus.Open();
        Time.timeScale = 0f;
    }

    void OnGUI()
    {
        if (!Won) return;

        UIStyle.Fill(new Rect(0f, 0f, Screen.width, Screen.height), UIStyle.C0);
        UIStyle.LeftFade(0.7f, 0.0f);

        float x = UIStyle.S(110f);
        float y = Screen.height * 0.2f;
        GUI.Label(new Rect(x, y, Screen.width * 0.8f, UIStyle.S(100f)), "YOU ESCAPED", UIStyle.Label(88f, true));
        y += UIStyle.S(120f);

        int minutes = Mathf.FloorToInt(finishSeconds / 60f);
        int seconds = Mathf.FloorToInt(finishSeconds % 60f);
        int notes = Journal.Instance != null ? Journal.Instance.NoteCount : 0;

        GUI.color = UIStyle.C4;
        GUI.Label(new Rect(x + UIStyle.S(6f), y, UIStyle.S(900f), UIStyle.S(40f)), "TIME IN THE HOLLOW ARCHIVE   " + minutes + ":" + seconds.ToString("00"), UIStyle.Label(26f));
        y += UIStyle.S(40f);
        GUI.Label(new Rect(x + UIStyle.S(6f), y, UIStyle.S(900f), UIStyle.S(40f)), "NOTES FOUND   " + notes, UIStyle.Label(26f));
        y += UIStyle.S(40f);
        if (GameProgress.HasFlag("curator_banished"))
        {
            GUI.Label(new Rect(x + UIStyle.S(6f), y, UIStyle.S(900f), UIStyle.S(40f)), "THE CURATOR WAS BANISHED", UIStyle.Label(26f));
        }
        GUI.color = Color.white;
        y += UIStyle.S(90f);

        Rect menu = new Rect(x, y, UIStyle.S(440f), UIStyle.S(52f));
        if (UIStyle.MenuButton(menu, "MAIN MENU", menu.Contains(Event.current.mousePosition), 32f))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
            return;
        }
        Rect quit = new Rect(x, y + UIStyle.S(60f), UIStyle.S(440f), UIStyle.S(52f));
        if (UIStyle.MenuButton(quit, "QUIT", quit.Contains(Event.current.mousePosition), 32f)) PauseMenu.QuitGame();
    }
}
