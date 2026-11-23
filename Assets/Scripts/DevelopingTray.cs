using UnityEngine;

/// <summary>
/// Camera puzzle, in the Darkroom: collect the film pieces, then develop them here.
/// Developing takes a few seconds and is slightly noisy (puzzle noise at the end).
/// </summary>
public class DevelopingTray : Puzzle
{
    [Header("Film")]
    [SerializeField] string counterName = "film";
    [SerializeField] int filmNeeded = 3;
    [SerializeField] float developSeconds = 5f;

    bool developing;
    float timer;
    Interactor user;
    GUIStyle style;

    public override string Prompt
    {
        get
        {
            if (Solved) return "";
            if (developing) return "Developing...";
            int have = GameProgress.GetCounter(counterName);
            return have >= filmNeeded ? "[E] Develop the film" : $"[E] Developing tray ({have}/{filmNeeded} film)";
        }
    }

    public override void Interact(Interactor who)
    {
        if (Solved || developing) return;

        int have = GameProgress.GetCounter(counterName);
        if (have < filmNeeded)
        {
            who.ShowMessage($"The tray is ready, but you only have {have} of {filmNeeded} pieces of film.", 3f);
            return;
        }

        user = who;
        developing = true;
        timer = developSeconds;
        who.ShowMessage("You slide the film into the chemicals. Red light. Wait.", 3f);
    }

    void Update()
    {
        if (!developing) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            developing = false;
            Solve(user);
        }
    }

    void OnGUI()
    {
        if (!developing) return;
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, normal = { textColor = new Color(1f, 0.5f, 0.5f) } };

        float w = 300f;
        Rect bar = new Rect((Screen.width - w) / 2f, Screen.height * 0.7f, w, 14f);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = new Color(0.8f, 0.15f, 0.15f);
        float fraction = 1f - Mathf.Clamp01(timer / developSeconds);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * fraction, bar.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(bar.x, bar.y - 30, bar.width, 26), "Developing...", style);
    }
}
