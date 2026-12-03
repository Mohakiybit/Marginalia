using UnityEngine;

/// <summary>
/// Placeholder HUD drawn with OnGUI so you can test without building Canvas UI.
/// Crosshair, interact prompt, inventory slots, and the inspect panel.
/// Setup: put on the Main Camera next to the Interactor.
/// Replace with real UI later (the GDD wants it mostly empty).
/// </summary>
[RequireComponent(typeof(Interactor))]
public class InteractionHUD : MonoBehaviour
{
    Interactor interactor;
    Inventory inventory;
    GUIStyle text, title, body, centered, prompt;
    [Tooltip("Interact prompt size as a fraction of screen height (0.035 = about 38 px at 1080p).")]
    [SerializeField] float promptSize = 0.035f;

    void Awake()
    {
        interactor = GetComponent<Interactor>();
        inventory = GetComponentInParent<Inventory>();
    }

    void BuildStyles()
    {
        text = new GUIStyle(GUI.skin.label) { font = UIStyle.Font, fontSize = 15, normal = { textColor = Color.white } };
        centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
        title = new GUIStyle(text) { font = UIStyle.Font, fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        body = new GUIStyle(text) { font = UIStyle.Font, fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft };
    }

    void OnGUI()
    {
        if (text == null) BuildStyles();
        float cx = Screen.width / 2f, cy = Screen.height / 2f;

        // Small crosshair
        GUI.color = new Color(1f, 1f, 1f, 0.7f);
        GUI.DrawTexture(new Rect(cx - 2, cy - 2, 4, 4), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (Interactor.IsInspecting)
        {
            DrawInspectPanel(cx, cy);
            return;
        }

        // Debug: hold F3 to see what the crosshair is pointing at.
        if (Input.GetKey(KeyCode.F3))
            GUI.Label(new Rect(cx - 250, cy + 90, 500, 28), "Looking at: " + (string.IsNullOrEmpty(interactor.LookingAt) ? "nothing" : interactor.LookingAt), centered);

        // Interact prompt and short messages: sized to the screen, with a shadow so they read on any wall.
        if (prompt == null) prompt = new GUIStyle(centered) { fontStyle = FontStyle.Bold };
        int ps = Mathf.Max(22, Mathf.RoundToInt(Screen.height * promptSize));
        prompt.fontSize = ps;
        float rowH = ps * 1.5f, boxW = Screen.width * 0.8f;
        if (!string.IsNullOrEmpty(interactor.CurrentPrompt))
            ShadowLabel(new Rect(cx - boxW / 2f, cy + ps * 1.2f, boxW, rowH), interactor.CurrentPrompt, prompt);
        if (interactor.HasMessage)
            ShadowLabel(new Rect(cx - boxW / 2f, cy + ps * 1.2f + rowH, boxW, rowH), interactor.Message, prompt);

        // The inventory is now drawn by GameHUD (weapon slot, bottom right).
    }

    static void ShadowLabel(Rect r, string t, GUIStyle style)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        float o = Mathf.Max(1.5f, style.fontSize * 0.07f);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), t, style);
        GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), t, style);
        GUI.color = old;
        GUI.Label(r, t, style);
    }

    void DrawInventory()
    {
        if (inventory == null) return;

        float x = Screen.width - 280f;
        float y = Screen.height - 20f - Inventory.MaxSlots * 24f;

        for (int i = 0; i < Inventory.MaxSlots; i++)
        {
            ItemEntry e = inventory.GetSlot(i);
            string line;
            if (e == null)
            {
                line = $"{i + 1}.  -";
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
            }
            else
            {
                string state = e.state == ItemState.Armed
                    ? (e.data.armedCharges > 0 ? $"Armed x{e.charges}" : "Armed")
                    : "Raw";
                line = $"{i + 1}.  {e.data.displayName}  [{state}]";
                GUI.color = (i == inventory.SelectedSlot) ? Color.yellow : Color.white;
            }
            GUI.Label(new Rect(x, y + i * 24f, 270, 24), line, text);
        }
        GUI.color = Color.white;
    }

    void DrawInspectPanel(float cx, float cy)
    {
        float u = Mathf.Max(0.8f, Screen.height / 1080f);
        title.fontSize = Mathf.RoundToInt(40f * u);
        body.fontSize = Mathf.RoundToInt(30f * u);
        centered.fontSize = Mathf.RoundToInt(24f * u);
        float w = Mathf.Min(Screen.width * 0.8f, 1100f * u), h = Mathf.Min(Screen.height * 0.8f, 720f * u);
        Rect panel = new Rect(cx - w / 2f, cy - h / 2f, w, h);
        UIStyle.Panel(panel);

        float pad = 36f * u;
        GUI.Label(new Rect(panel.x + pad, panel.y + 24f * u, panel.width - pad * 2f, 64f * u), interactor.InspectTitle, title);
        GUI.Label(new Rect(panel.x + pad, panel.y + 110f * u, panel.width - pad * 2f, panel.height - 190f * u), interactor.InspectBody, body);
        GUI.Label(new Rect(panel.x, panel.yMax - 64f * u, panel.width, 48f * u), "[Q] or [E] to close", centered);
    }
}
