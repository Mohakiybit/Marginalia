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

        float w = Mathf.Min(720f, Screen.width - 40f);
        float h = Mathf.Min(520f, Screen.height - 40f);
        Rect page = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

        UIStyle.Panel(page);

        GUI.Label(new Rect(page.x + 24, page.y + 12, page.width - 48, 20), header, smallStyle);

        if (note == null)
        {
            GUI.Label(new Rect(page.x + 24, page.y + 60, page.width - 48, 40), "No notes found yet.", titleStyle);
        }
        else
        {
            GUI.Label(new Rect(page.x + 24, page.y + 36, page.width - 48, 40), note.title, titleStyle);

            string text = note.DisplayBody(UVReveal.Active);
            Rect view = new Rect(page.x + 24, page.y + 84, page.width - 48, page.height - 150);
            float contentHeight = Mathf.Max(view.height, bodyStyle.CalcHeight(new GUIContent(text), view.width - 20f) + 10f);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 20f, contentHeight));
            GUI.Label(new Rect(0, 0, view.width - 20f, contentHeight), text, bodyStyle);
            GUI.EndScrollView();
        }

        GUI.Label(new Rect(page.x + 24, page.yMax - 56, page.width - 200, 24), footer, smallStyle);

        if (reading)
        {
            if (GUI.Button(new Rect(page.xMax - 150, page.yMax - 56, 126, 32), "Continue", buttonStyle)) AdvanceReading();
        }
        else
        {
            if (GUI.Button(new Rect(page.xMax - 150, page.yMax - 56, 126, 32), "Close", buttonStyle)) CloseJournal();
            if (GUI.Button(new Rect(page.xMax - 260, page.yMax - 56, 40, 32), "<", buttonStyle)) Previous();
            if (GUI.Button(new Rect(page.xMax - 214, page.yMax - 56, 40, 32), ">", buttonStyle)) Next();
        }
    }
}
