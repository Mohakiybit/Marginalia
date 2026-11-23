using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The piano in the Reading Room (Music Box puzzle).
/// Play the melody from the sheet music. Each key you press goes on a Stack (so Undo can take the last one back),
/// when you have pressed enough keys, they are compared with a Queue holding the right melody.
/// </summary>
public class MelodyPuzzle : PanelPuzzle
{
    [Header("Melody")]
    [Tooltip("Letters from C D E G A. The sheet music notes show this melody.")]
    [SerializeField] string melody = "EGECD";

    static readonly string[] KeyNames = { "C", "D", "E", "G", "A" };
    static readonly float[] KeyFreq = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f };

    readonly Stack<int> played = new Stack<int>();
    AudioClip[] clips;
    string status = "";

    void Awake()
    {
        if (string.IsNullOrEmpty(panelHint))
            panelHint = "Play the melody from the sheet music. Undo takes back your last key.";
    }

    void BuildClips()
    {
        if (clips != null) return;
        clips = new AudioClip[KeyNames.Length];
        for (int i = 0; i < clips.Length; i++) clips[i] = ToneUtil.Make("piano_" + KeyNames[i], KeyFreq[i], 0.9f);
    }

    protected override void OnOpened()
    {
        BuildClips();
        played.Clear();
        status = "";
    }

    void Press(int key)
    {
        ToneUtil.PlayAt(clips[key], transform.position, 0.9f);
        NoiseSystem.Emit(transform.position, NoiseLevels.Puzzle, user != null ? user.transform.root.gameObject : null);
        played.Push(key);
        status = "";

        if (played.Count >= melody.Length) Check();
    }

    void Undo()
    {
        if (played.Count > 0) played.Pop();
        status = "";
    }

    void Check()
    {
        // The Stack gives the newest key first, so flip it to get the order they were played.
        int[] order = played.ToArray();
        Array.Reverse(order);

        Queue<char> expected = new Queue<char>(melody.ToUpperInvariant());
        bool ok = true;
        foreach (int key in order)
        {
            if (expected.Count == 0 || expected.Dequeue() != KeyNames[key][0]) { ok = false; break; }
        }

        if (ok)
        {
            ClosePanel();
            Solve(user);
        }
        else
        {
            played.Clear();
            status = "Wrong. The piano goes quiet. Try again.";
        }
    }

    protected override void DrawPanel(Rect panel)
    {
        // Played keys
        string shown = "";
        int[] order = played.ToArray();
        Array.Reverse(order);
        foreach (int k in order) shown += KeyNames[k] + " ";
        for (int i = order.Length; i < melody.Length; i++) shown += "_ ";
        GUI.Label(new Rect(panel.x, panel.y + 110, panel.width, 60), shown, BigStyle);

        // Keys
        float keyW = 80f, gap = 10f;
        float total = KeyNames.Length * keyW + (KeyNames.Length - 1) * gap;
        float x = panel.x + (panel.width - total) / 2f;
        float y = panel.y + 200f;
        for (int i = 0; i < KeyNames.Length; i++)
        {
            if (GUI.Button(new Rect(x + i * (keyW + gap), y, keyW, 110), KeyNames[i], ButtonStyle)) Press(i);
        }

        if (GUI.Button(new Rect(panel.x + panel.width / 2f - 70, y + 130, 140, 40), "Undo", ButtonStyle)) Undo();

        GUI.Label(new Rect(panel.x + 20, panel.y + 190 + 190, panel.width - 40, 30), status, TextStyle);
    }
}
