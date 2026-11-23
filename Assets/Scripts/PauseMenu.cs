using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Esc opens the pause menu (GDD): Resume, Main Menu, Quit.
/// Freezes time, pauses audio and frees the mouse cursor.
/// Setup: add to any object in the game scene (for example an empty "Managers" object).
/// The main menu scene must be in Build Settings and its name must match Main Menu Scene.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    /// <summary>True while the pause menu is open. MouseLook, WeaponUser and GameHUD check this.</summary>
    public static bool Paused { get; private set; }

    [SerializeField] string mainMenuScene = "MainMenu";


    void Awake()
    {
        SetPaused(false); // always start unpaused, even after a scene reload
    }

    void OnDestroy()
    {
        if (Paused) SetPaused(false);
    }

    static readonly string[] Items = { "RESUME", "OPTIONS", "MAIN MENU", "QUIT" };
    int selected;
    bool mouseMode;

    void Update()
    {
        if (Paused)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (OptionsPanel.Open) OptionsPanel.Close();
                else SetPaused(false);
                return;
            }
            if (OptionsPanel.Open) return;

            if (Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y")) > 0.01f) mouseMode = true;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) { selected = (selected + 1) % Items.Length; mouseMode = false; }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) { selected = (selected + Items.Length - 1) % Items.Length; mouseMode = false; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Activate(selected);
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (PlayerHealth.Frozen || Interactor.IsInspecting || UIFocus.Active || GameManager.Won) return;
        SetPaused(true);
    }

    void Activate(int index)
    {
        if (index == 0) SetPaused(false);
        else if (index == 1) OptionsPanel.Show();
        else if (index == 2)
        {
            SetPaused(false);
            SceneManager.LoadScene(mainMenuScene);
        }
        else QuitGame();
    }

    void SetPaused(bool paused)
    {
        Paused = paused;
        if (paused) { selected = 0; mouseMode = false; }
        else OptionsPanel.Close();
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    void OnGUI()
    {
        if (!Paused) return;

        UIStyle.Dim(0.82f);
        UIStyle.LeftFade(0.6f, 0.9f);

        if (OptionsPanel.Open)
        {
            OptionsPanel.Draw();
            return;
        }

        float x = UIStyle.S(110f);
        GUI.Label(new Rect(x, Screen.height * 0.22f, Screen.width * 0.5f, UIStyle.S(90f)), "PAUSED", UIStyle.Label(72f, true));

        float y = Screen.height * 0.42f;
        for (int i = 0; i < Items.Length; i++)
        {
            Rect r = new Rect(x, y + i * UIStyle.S(60f), UIStyle.S(440f), UIStyle.S(52f));
            bool highlight = mouseMode ? r.Contains(Event.current.mousePosition) : selected == i;
            if (UIStyle.MenuButton(r, Items[i], highlight, 32f)) Activate(i);
        }

        GUI.color = UIStyle.C4;
        GUI.Label(new Rect(Screen.width - UIStyle.S(260f), Screen.height - UIStyle.S(56f), UIStyle.S(230f), UIStyle.S(30f)), "[ESC] RESUME", UIStyle.Label(18f, false, TextAnchor.MiddleRight));
        GUI.color = Color.white;
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
