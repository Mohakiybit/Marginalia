using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Notes and the journal (GDD):
///   - Notes you pick up are shown IN ORDER, one at a time  (Queue)
///   - Every note found is kept in the journal, oldest to newest (linked list)
/// Tab opens the journal. A / D or the arrow keys flip between notes. Space continues when reading.
/// Setup: add to the Player object.
/// </summary>
public class Journal : MonoBehaviour
{
    public static Journal Instance { get; private set; }

    readonly LinkedList<Note> notes = new LinkedList<Note>();
    readonly Queue<Note> readQueue = new Queue<Note>();
    LinkedListNode<Note> current;

    bool reading;
    bool journalOpen;
    int readTotal;
    int readDone;
    Vector2 scroll;

    GUIStyle titleStyle, bodyStyle, smallStyle, buttonStyle;

    public int NoteCount => notes.Count;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Adding notes ----------

    /// <summary>Adds a note to the journal and shows it.</summary>
    public void Collect(Note note)
    {
        if (note == null) return;
        if (FindById(note.id) == null) notes.AddLast(note);
        EnqueueForReading(note);
    }

    /// <summary>Shows text that is not kept in the journal (for example what the mirror shows).</summary>
    public void ShowTemporary(string title, string body)
    {
        EnqueueForReading(new Note { id = "", title = title, body = body });
    }

    public Note FindById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Note n in notes)
        {
            if (n.id == id) return n;
        }
        return null;
    }

    public Note FindBackwardsNote()
    {
        foreach (Note n in notes)
        {
            if (n.backwards) return n;
        }
        return null;
    }

    void EnqueueForReading(Note note)
    {
        readQueue.Enqueue(note);
        if (reading)
        {
            readTotal++;
            return;
        }

        reading = true;
        readTotal = readQueue.Count;
        readDone = 0;
        scroll = Vector2.zero;
        UIFocus.Open();
    }

    // ---------- Input ----------

    void Update()
    {
        if (PauseMenu.Paused || GameManager.Won) return;

        if (reading)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                AdvanceReading();
            return;
        }

        if (journalOpen)
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)) CloseJournal();
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Previous();
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Next();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab) && !UIFocus.Active && !PlayerHealth.Frozen) OpenJournal();
    }

    void AdvanceReading()
    {
        if (readQueue.Count > 0)
        {
            readQueue.Dequeue();
            readDone++;
            scroll = Vector2.zero;
        }

        if (readQueue.Count == 0)
        {
            reading = false;
            UIFocus.Close();
        }
    }

    void OpenJournal()
    {
        journalOpen = true;
        current = notes.Last;
        scroll = Vector2.zero;
        UIFocus.Open();
    }

    void CloseJournal()
    {
        journalOpen = false;
        UIFocus.Close();
    }

    void Previous()
    {
        if (current != null && current.Previous != null)
        {
            current = current.Previous;
            scroll = Vector2.zero;
        }
    }

    void Next()
    {
        if (current != null && current.Next != null)
        {
            current = current.Next;
            scroll = Vector2.zero;
        }
    }

    // ---------- Drawing ----------

    [Tooltip("Multiplies the size of note and journal text. 1 = default (large), 1.3 = larger.")]
    [SerializeField] float textScale = 1f;

    void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 26,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 19,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.88f, 0.88f, 0.88f) }
        };
        smallStyle = new GUIStyle(GUI.skin.label)
        {
            font = UIStyle.Font, fontSize = 14,
            normal = { textColor = UIStyle.C4 }
        };
        buttonStyle = new GUIStyle(GUI.skin.button) { font = UIStyle.Font, fontSize = 16 };
    }

    void OnGUI()
    {
        if (PauseMenu.Paused || (!reading && !journalOpen)) return;
        EnsureStyles();

        // Everything scales with the screen so notes are easy to read at any resolution.
        float u = Mathf.Max(0.8f, Screen.height / 1080f) * textScale;
        titleStyle.fontSize = Mathf.RoundToInt(44f * u);
        bodyStyle.fontSize = Mathf.RoundToInt(32f * u);
        smallStyle.fontSize = Mathf.RoundToInt(22f * u);
        buttonStyle.fontSize = Mathf.RoundToInt(26f * u);

        Note note;
        string header;
        string footer;

        if (reading)
        {
            note = readQueue.Count > 0 ? readQueue.Peek() : null;
            header = readTotal > 1 ? $"Note {readDone + 1} of {readTotal}" : "A note";
            footer = "[Space] Continue";
        }
        else
        {
            note = current != null ? current.Value : null;
            int index = 1;
            for (LinkedListNode<Note> n = notes.First; n != null && n != current; n = n.Next) index++;
            header = notes.Count > 0 ? $"Journal    {index} / {notes.Count}" : "Journal";
            footer = "[A] / [D] or arrow keys: browse      [Tab] Close";
        }

        // Dim the world and draw the page
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        float w = Mathf.Min(Screen.width * 0.82f, 1300f * u);
        float h = Mathf.Min(Screen.height * 0.86f, 900f * u);
        Rect page = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

        UIStyle.Panel(page);

        float pad = 36f * u;
        GUI.Label(new Rect(page.x + pad, page.y + 14f * u, page.width - pad * 2f, 34f * u), header, smallStyle);

        float footerY = page.yMax - 80f * u;
        if (note == null)
        {
            GUI.Label(new Rect(page.x + pad, page.y + 90f * u, page.width - pad * 2f, 70f * u), "No notes found yet.", titleStyle);
        }
        else
        {
            GUI.Label(new Rect(page.x + pad, page.y + 54f * u, page.width - pad * 2f, 70f * u), note.title, titleStyle);

            string text = note.DisplayBody(UVReveal.Active);
            Rect view = new Rect(page.x + pad, page.y + 134f * u, page.width - pad * 2f, footerY - (page.y + 134f * u) - 10f * u);
            float contentHeight = Mathf.Max(view.height, bodyStyle.CalcHeight(new GUIContent(text), view.width - 30f * u) + 10f);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 30f * u, contentHeight));
            GUI.Label(new Rect(0, 0, view.width - 30f * u, contentHeight), text, bodyStyle);
            GUI.EndScrollView();
        }

        float bw = 190f * u, bh = 52f * u, sm = 62f * u;
        GUI.Label(new Rect(page.x + pad, footerY + 10f * u, page.width - bw - sm * 2f - pad * 2f - 30f * u, 40f * u), footer, smallStyle);

        if (reading)
        {
            if (GUI.Button(new Rect(page.xMax - pad - bw, footerY + 6f * u, bw, bh), "Continue", buttonStyle)) AdvanceReading();
        }
        else
        {
            if (GUI.Button(new Rect(page.xMax - pad - bw, footerY + 6f * u, bw, bh), "Close", buttonStyle)) CloseJournal();
            if (GUI.Button(new Rect(page.xMax - pad - bw - sm * 2f - 12f * u, footerY + 6f * u, sm, bh), "<", buttonStyle)) Previous();
            if (GUI.Button(new Rect(page.xMax - pad - bw - sm - 6f * u, footerY + 6f * u, sm, bh), ">", buttonStyle)) Next();
        }
    }
}
