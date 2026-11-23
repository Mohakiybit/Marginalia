using UnityEngine;

/// <summary>
/// The in-game HUD from the GDD, kept mostly empty on purpose:
///   - selected weapon icon and its charges, bottom right
///   - health as scratches on the screen edge (more scratches = more hits taken)
///   - a small noise meter (GDD marks this "maybe", so it can be switched off)
/// The crosshair, prompts and inspect panel stay in InteractionHUD.
/// Drawn with OnGUI like the rest of the placeholder UI.
/// Setup: add to the Main Camera. Everything is found automatically.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [SerializeField] bool showNoiseMeter = true;
    [SerializeField] bool showScratches = true;
    [Tooltip("Noise value that fills the bar (the tuning fork, 10, is the loudest in the GDD).")]
    [SerializeField] float maxNoiseForBar = 10f;

    struct Scratch
    {
        public Vector2 pos;        // 0 to 1 across the screen, on an edge
        public float angle;        // degrees, GUI rotation (0 = pointing right)
        public float lengthFactor; // fraction of screen height
    }

    const int ScratchesPerHit = 4;

    Inventory inventory;
    PlayerMovement movement;
    PlayerHealth health;
    Scratch[] scratches;
    GUIStyle nameStyle, smallStyle;
    float shownNoise;

    void Awake()
    {
        inventory = GetComponentInParent<Inventory>();
        movement = GetComponentInParent<PlayerMovement>();
        health = GetComponentInParent<PlayerHealth>();
        BuildScratches();
    }

    // Fixed random positions, so the same scratches appear for the 1st, 2nd... hit every time.
    void BuildScratches()
    {
        int hits = health != null ? Mathf.Max(1, health.MaxHits) : 3;
        scratches = new Scratch[hits * ScratchesPerHit];
        var rng = new System.Random(1913);

        for (int i = 0; i < scratches.Length; i++)
        {
            int edge = rng.Next(4);
            float along = 0.1f + (float)rng.NextDouble() * 0.8f;
            float inset = (float)rng.NextDouble() * 0.04f;
            float jitter = ((float)rng.NextDouble() - 0.5f) * 70f;

            Scratch s = new Scratch();
            switch (edge)
            {
                case 0: s.pos = new Vector2(inset, along);        s.angle = 0f + jitter;   break; // left edge, points right
                case 1: s.pos = new Vector2(1f - inset, along);   s.angle = 180f + jitter; break; // right edge, points left
                case 2: s.pos = new Vector2(along, inset);        s.angle = 90f + jitter;  break; // top edge, points down
                default: s.pos = new Vector2(along, 1f - inset);  s.angle = 270f + jitter; break; // bottom edge, points up
            }
            s.lengthFactor = 0.12f + (float)rng.NextDouble() * 0.12f;
            scratches[i] = s;
        }
    }

    void Update()
    {
        if (movement != null)
            shownNoise = Mathf.MoveTowards(shownNoise, movement.CurrentNoise, Time.unscaledDeltaTime * 25f);
    }

    void OnGUI()
    {
        if (PauseMenu.Paused) return;

        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label) { font = UIStyle.Font, fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            smallStyle = new GUIStyle(GUI.skin.label) { font = UIStyle.Font, fontSize = 13, normal = { textColor = Color.white } };
        }

        if (showScratches && health != null && !health.IsDead) DrawScratches();
        if (inventory != null) DrawWeaponSlot();
        if (showNoiseMeter && OptionsPanel.ShowNoiseMeter && movement != null) DrawNoiseMeter();
        if (OptionsPanel.ShowChaseHint) DrawChaseHint();

        GUI.color = Color.white;
    }

    // ---------- Chase hint: how many doors to the nearest safe room (BFS) ----------
    void DrawChaseHint()
    {
        if (movement == null || RoomGraph.Instance == null) return;

        bool chased = false;
        foreach (CuratorAI c in CuratorAI.All)
        {
            if (c != null && c.State == CuratorState.Chase) { chased = true; break; }
        }
        if (!chased) return;

        RoomNode here = RoomGraph.Instance.RoomAt(movement.transform.position);
        if (here != null && here.isSafe) return;

        RoomNode safe = RoomGraph.Instance.NearestSafeRoom(here, out int doors);
        if (safe == null) return;

        GUI.color = Color.white;
        string text = doors <= 0 ? "SAFE ROOM: " + safe.roomName.ToUpperInvariant() : "NEAREST SAFE ROOM: " + safe.roomName.ToUpperInvariant() + "  (" + doors + (doors == 1 ? " DOOR)" : " DOORS)");
        GUI.Label(new Rect(0f, Screen.height * 0.12f, Screen.width, UIStyle.S(32f)), text, UIStyle.Label(22f, true, TextAnchor.MiddleCenter));
        GUI.color = Color.white;
    }

    // ---------- Health as scratches ----------
    void DrawScratches()
    {
        int count = Mathf.Min(health.HitsTaken * ScratchesPerHit, scratches.Length);
        if (count <= 0) return;

        Matrix4x4 old = GUI.matrix;
        for (int i = 0; i < count; i++)
        {
            Scratch s = scratches[i];
            float len = s.lengthFactor * Screen.height;
            float rad = s.angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 start = new Vector2(s.pos.x * Screen.width, s.pos.y * Screen.height);
            Vector2 center = start + dir * len * 0.5f;

            // Three thin parallel lines look like claw marks.
            for (int line = -1; line <= 1; line++)
            {
                Vector2 c = center + perp * (line * 6f);
                float l = (line == 0) ? len : len * 0.75f;

                GUI.matrix = old;
                GUIUtility.RotateAroundPivot(s.angle, c);
                GUI.color = new Color(0.62f, 0f, 0f, 0.75f);
                GUI.DrawTexture(new Rect(c.x - l * 0.5f, c.y - 1.5f, l, 3f), Texture2D.whiteTexture);
            }
        }
        GUI.matrix = old;
    }

    // ---------- Selected weapon, bottom right (big box = selected, small box = next item) ----------
    void DrawWeaponSlot()
    {
        float big = UIStyle.S(100f), small = UIStyle.S(64f), margin = UIStyle.S(28f), gap = UIStyle.S(8f);
        Rect bigBox = new Rect(Screen.width - margin - big, Screen.height - margin - big - UIStyle.S(36f), big, big);
        Rect smallBox = new Rect(bigBox.x - gap - small, bigBox.yMax - small, small, small);

        ItemEntry sel = inventory.GetSelected();
        ItemEntry other = null;
        if (inventory.SelectedSlot >= 0)
        {
            for (int step = 1; step < Inventory.MaxSlots && other == null; step++)
                other = inventory.GetSlot((inventory.SelectedSlot + step) % Inventory.MaxSlots);
        }

        if (other != null) DrawItemBox(smallBox, other, false);
        DrawItemBox(bigBox, sel, true);

        // Name and state above the boxes
        if (sel != null)
        {
            string status;
            if (sel.state == ItemState.Raw) status = "RAW  -  INSPECT (Q)";
            else if (sel.data.armedCharges > 0) status = "CHARGES " + sel.charges;
            else status = "READY";

            GUI.color = (sel.state == ItemState.Armed && sel.data.armedCharges > 0 && sel.charges <= 0) ? UIStyle.Red : UIStyle.C4;
            GUI.Label(new Rect(Screen.width - margin - UIStyle.S(420f), bigBox.y - UIStyle.S(34f), UIStyle.S(420f), UIStyle.S(28f)),
                sel.data.displayName.ToUpperInvariant() + "   " + status, UIStyle.Label(18f, true, TextAnchor.MiddleRight));
            GUI.color = Color.white;
        }

        // Key tag under the big box
        Rect tag = new Rect(bigBox.center.x - UIStyle.S(44f), bigBox.yMax + UIStyle.S(8f), UIStyle.S(88f), UIStyle.S(26f));
        UIStyle.Border(tag, UIStyle.C4, Mathf.Max(1f, UIStyle.S(1.5f)));
        GUI.color = UIStyle.C4;
        string key = (sel != null && sel.state == ItemState.Armed) ? "LMB" : "1 - 5";
        GUI.Label(tag, key, UIStyle.Label(15f, true, TextAnchor.MiddleCenter));
        GUI.color = Color.white;
    }

    static void DrawItemBox(Rect r, ItemEntry e, bool selected)
    {
        UIStyle.Fill(r, new Color(0.08f, 0.08f, 0.08f, selected ? 0.85f : 0.6f));
        UIStyle.Border(r, selected ? Color.white : UIStyle.C3, Mathf.Max(1.5f, UIStyle.S(selected ? 2.5f : 1.5f)));
        if (e == null) return;

        float alpha = selected ? (e.state == ItemState.Armed ? 1f : 0.55f) : 0.45f;
        Rect icon = new Rect(r.x + r.width * 0.12f, r.y + r.height * 0.12f, r.width * 0.76f, r.height * 0.76f);
        if (e.data.icon != null)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawSprite(icon, e.data.icon);
        }
        else
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            string letter = string.IsNullOrEmpty(e.data.displayName) ? "?" : e.data.displayName.Substring(0, 1);
            GUI.Label(r, letter, UIStyle.Label(selected ? 48f : 30f, true, TextAnchor.MiddleCenter));
        }
        GUI.color = Color.white;
    }

    static void DrawSprite(Rect r, Sprite s)
    {
        Texture2D t = s.texture;
        Rect tr = s.textureRect;
        GUI.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
    }

    // ---------- Noise meter ----------
    void DrawNoiseMeter()
    {
        float t = Mathf.Clamp01(shownNoise / Mathf.Max(0.01f, maxNoiseForBar));
        float cx = Screen.width / 2f;
        Rect bar = new Rect(cx - UIStyle.S(70f), Screen.height - UIStyle.S(34f), UIStyle.S(140f), UIStyle.S(6f));

        UIStyle.Fill(bar, new Color(1f, 1f, 1f, 0.15f));
        UIStyle.Fill(new Rect(bar.x, bar.y, bar.width * t, bar.height), Color.Lerp(UIStyle.C4, UIStyle.Red, t));
    }
}
