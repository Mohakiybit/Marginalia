using UnityEngine;

/// <summary>
/// Base class for puzzles with their own on-screen panel (piano, locker, tone panel).
/// While the panel is open, the player's controls are paused and the mouse is free.
/// Esc closes the panel without solving it.
/// </summary>
public abstract class PanelPuzzle : Puzzle
{
    [SerializeField] protected string panelTitle = "Puzzle";
    [TextArea(1, 5)] [SerializeField] protected string panelHint = "";

    protected Interactor user;
    bool open;
    GUIStyle titleStyle, textStyle, bigStyle, buttonStyle;

    protected bool IsOpen => open;

    public override string Prompt => Solved ? "" : $"[E] {panelTitle}";

    public override void Interact(Interactor who)
    {
        if (Solved || open) return;
        user = who;
        open = true;
        UIFocus.Open();
        OnOpened();
    }

    protected void ClosePanel()
    {
        if (!open) return;
        open = false;
        UIFocus.Close();
    }

    void OnDisable()
    {
        ClosePanel();
    }

    void Update()
    {
        if (!open) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
            return;
        }
        OnPanelUpdate();
    }

    protected virtual void OnOpened() { }
    protected virtual void OnPanelUpdate() { }

    /// <summary>Draw the puzzle inside the panel rectangle.</summary>
    protected abstract void DrawPanel(Rect panel);

    protected GUIStyle TextStyle { get { EnsureStyles(); return textStyle; } }
    protected GUIStyle BigStyle { get { EnsureStyles(); return bigStyle; } }
    protected GUIStyle ButtonStyle { get { EnsureStyles(); return buttonStyle; } }

    void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        textStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 16,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.8f, 0.8f, 0.8f) }
        };
        bigStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 40,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        buttonStyle = new GUIStyle(GUI.skin.button) { font = UIStyle.Font, fontSize = 22, fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        if (!open) return;
        EnsureStyles();

        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        float w = Mathf.Min(560f, Screen.width - 40f);
        float h = Mathf.Min(470f, Screen.height - 40f);
        Rect panel = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

        UIStyle.Panel(panel);

        GUI.Label(new Rect(panel.x, panel.y + 12, panel.width, 36), panelTitle, titleStyle);
        if (!string.IsNullOrEmpty(panelHint))
            GUI.Label(new Rect(panel.x + 30, panel.y + 50, panel.width - 60, 50), panelHint, textStyle);

        DrawPanel(panel);

        GUI.Label(new Rect(panel.x, panel.yMax - 30, panel.width, 24), "[Esc] Step away", textStyle);
    }
}
