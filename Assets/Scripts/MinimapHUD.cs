using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Minimap in the top right corner (style guide HUD): light grey rooms and doorways on dark, a white arrow for the player,
/// and a red dot for the Curator when he is close.
/// The map is built from the RoomNode and Door objects, so it follows the level automatically.
/// Can be switched off in Options > Gameplay.
/// Setup: add to the Player object (the level builder does this).
/// </summary>
public class MinimapHUD : MonoBehaviour
{
    [Tooltip("The Curator only shows on the map when he is this close (meters). 0 = never shown.")]
    [SerializeField] float enemyRevealRange = 14f;
    [Tooltip("Size of the map at 1080p.")]
    [SerializeField] Vector2 mapSize = new Vector2(260f, 130f);

    class Block
    {
        public Rect world;   // x = world X, y = world Z
        public bool safe;
    }

    readonly List<Block> rooms = new List<Block>();
    readonly List<Vector3> doors = new List<Vector3>();
    float minX, maxX, minZ, maxZ;
    bool built;

    void Build(RoomGraph graph)
    {
        built = true;
        rooms.Clear();
        doors.Clear();
        bool first = true;

        foreach (RoomNode r in graph.Rooms)
        {
            if (r == null) continue;
            Vector3 p = r.transform.position;
            Rect w = new Rect(p.x - r.size.x / 2f, p.z - r.size.z / 2f, r.size.x, r.size.z);
            rooms.Add(new Block { world = w, safe = r.isSafe });

            if (first) { minX = w.xMin; maxX = w.xMax; minZ = w.yMin; maxZ = w.yMax; first = false; }
            else
            {
                minX = Mathf.Min(minX, w.xMin); maxX = Mathf.Max(maxX, w.xMax);
                minZ = Mathf.Min(minZ, w.yMin); maxZ = Mathf.Max(maxZ, w.yMax);
            }
        }

        foreach (Door d in FindUtil.All<Door>())
        {
            // The door object is the hinge; the middle of the doorway is half a door width along its local X.
            doors.Add(d.transform.TransformPoint(new Vector3(1.1f, 0f, 0f)));
        }
    }

    void OnGUI()
    {
        if (PauseMenu.Paused || UIFocus.Active || GameManager.Won || !OptionsPanel.ShowMinimap) return;
        RoomGraph graph = RoomGraph.Instance;
        if (graph == null) return;
        if (!built) Build(graph);
        if (rooms.Count == 0) return;

        float w = UIStyle.S(mapSize.x), h = UIStyle.S(mapSize.y), margin = UIStyle.S(24f), pad = UIStyle.S(10f);
        Rect box = new Rect(Screen.width - margin - w, margin, w, h);
        UIStyle.Fill(box, UIStyle.C3);

        float worldW = Mathf.Max(1f, maxX - minX), worldH = Mathf.Max(1f, maxZ - minZ);
        float scale = Mathf.Min((w - 2f * pad) / worldW, (h - 2f * pad) / worldH);
        float originX = box.x + (w - worldW * scale) / 2f;
        float originY = box.y + (h - worldH * scale) / 2f;

        // Rooms (shrunk a little so the dark walls show between them)
        foreach (Block b in rooms)
        {
            float inset = 0.35f;
            Rect r = new Rect(
                originX + (b.world.xMin + inset - minX) * scale,
                originY + (maxZ - (b.world.yMax - inset)) * scale,
                (b.world.width - 2f * inset) * scale,
                (b.world.height - 2f * inset) * scale);
            UIStyle.Fill(r, b.safe ? new Color(0.78f, 0.78f, 0.78f) : UIStyle.C4);
        }

        // Doorways
        float side = Mathf.Max(3f, 2.4f * scale);
        foreach (Vector3 d in doors)
        {
            Vector2 p = new Vector2(originX + (d.x - minX) * scale, originY + (maxZ - d.z) * scale);
            UIStyle.Fill(new Rect(p.x - side / 2f, p.y - side / 2f, side, side), UIStyle.C4);
        }

        // The Curator, only when close
        if (enemyRevealRange > 0f)
        {
            float dot = UIStyle.S(11f);
            foreach (CuratorAI c in CuratorAI.All)
            {
                if (c == null) continue;
                Vector3 cp = c.transform.position;
                if ((cp - transform.position).sqrMagnitude > enemyRevealRange * enemyRevealRange) continue;
                Vector2 p = new Vector2(originX + (cp.x - minX) * scale, originY + (maxZ - cp.z) * scale);
                UIStyle.DrawCircle(new Rect(p.x - dot / 2f, p.y - dot / 2f, dot, dot), UIStyle.Red);
            }
        }

        // The player: a white arrow pointing the way you face (north is up)
        Vector3 pp = transform.position;
        Vector2 pg = new Vector2(originX + (pp.x - minX) * scale, originY + (maxZ - pp.z) * scale);
        float arrow = UIStyle.S(16f);
        Matrix4x4 old = GUI.matrix;
        GUIUtility.RotateAroundPivot(transform.eulerAngles.y, pg);
        UIStyle.DrawTriangleUp(new Rect(pg.x - arrow / 2f, pg.y - arrow / 2f, arrow, arrow), Color.white);
        GUI.matrix = old;

        // Room name under the map
        RoomNode here = graph.RoomAt(transform.position);
        if (here != null)
        {
            GUI.color = UIStyle.C4;
            GUI.Label(new Rect(box.x, box.yMax + UIStyle.S(4f), w, UIStyle.S(26f)), here.roomName.ToUpperInvariant(), UIStyle.Label(16f, true, TextAnchor.MiddleRight));
            GUI.color = Color.white;
        }
    }
}
