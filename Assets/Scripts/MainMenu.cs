using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main menu: Play, Options, Quit. Left-aligned list in the style guide look.
/// W/S or the arrow keys and Enter work, and so does the mouse.
/// Setup: new scene called MainMenu with a Camera and one empty object that has this script (the level builder does this).
/// Optional: put a picture at Assets/Resources/MenuBackground (png/jpg) to show it on the right.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "SampleScene";
    [Tooltip("Optional. If empty, Assets/Resources/MenuBackground is used when it exists.")]
    [SerializeField] Texture2D background;

    static readonly string[] Items = { "PLAY", "OPTIONS", "QUIT" };
    int selected;
    bool mouseMode;

    void Start()
    {
        // Coming back from a paused game, so reset everything the pause menu changed.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        OptionsPanel.Close();
        OptionsPanel.ApplySaved();
        if (background == null) background = Resources.Load<Texture2D>("MenuBackground");
    }

    void Update()
    {
        if (OptionsPanel.Open)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) OptionsPanel.Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape)) { PauseMenu.QuitGame(); return; }

        if (Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y")) > 0.01f) mouseMode = true;

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            selected = (selected + 1) % Items.Length;
            mouseMode = false;
        }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
        {
            selected = (selected + Items.Length - 1) % Items.Length;
            mouseMode = false;
        }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Activate(selected);
    }

    void Activate(int index)
    {
        if (index == 0) SceneManager.LoadScene(gameScene);
        else if (index == 1) OptionsPanel.Show();
        else PauseMenu.QuitGame();
    }

    void OnGUI()
    {
        // Backdrop
        UIStyle.Fill(new Rect(0f, 0f, Screen.width, Screen.height), UIStyle.C1);
        if (background != null)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), background, ScaleMode.ScaleAndCrop);
            UIStyle.Dim(0.35f);
        }
        UIStyle.LeftFade(0.7f, 1f);

        if (OptionsPanel.Open)
        {
            OptionsPanel.Draw();
            return;
        }

        float x = UIStyle.S(110f);
        GUI.Label(new Rect(x, Screen.height * 0.17f, Screen.width * 0.6f, UIStyle.S(110f)), "MARGINALIA", UIStyle.Label(92f, true));
        GUI.color = UIStyle.C4;
        GUI.Label(new Rect(x + UIStyle.S(6f), Screen.height * 0.17f + UIStyle.S(104f), UIStyle.S(600f), UIStyle.S(36f)), "CASE FILE No. 0001", UIStyle.Label(22f));
        GUI.color = Color.white;

        float y = Screen.height * 0.47f;
        for (int i = 0; i < Items.Length; i++)
        {
            Rect r = new Rect(x, y + i * UIStyle.S(60f), UIStyle.S(440f), UIStyle.S(52f));
            bool highlight = mouseMode ? r.Contains(Event.current.mousePosition) : selected == i;
            if (UIStyle.MenuButton(r, Items[i], highlight, 32f)) Activate(i);
        }

        GUI.color = UIStyle.C4;
        GUI.Label(new Rect(Screen.width - UIStyle.S(260f), Screen.height - UIStyle.S(56f), UIStyle.S(230f), UIStyle.S(30f)), "[ESC] EXIT", UIStyle.Label(18f, false, TextAnchor.MiddleRight));
        GUI.color = Color.white;
    }
}
