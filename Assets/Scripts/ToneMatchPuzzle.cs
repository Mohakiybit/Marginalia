using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tuning Fork puzzle in the Flooded Basement.
/// The panel plays three tones one at a time. The wall chart tells which coloured door each pitch belongs to
/// (low = Green, mid = Red, high = Blue). Answer with the colours in order.
/// The tones wait in a Queue, so the first one played is the first one you answer.
/// </summary>
public class ToneMatchPuzzle : PanelPuzzle
{
    // 0 = low, 1 = mid, 2 = high
    [Tooltip("Tone sequence: 0 low, 1 mid, 2 high.")]
    [SerializeField] int[] sequence = { 1, 2, 0 };

    static readonly float[] Freq = { 180f, 330f, 660f };
    static readonly string[] ColorNames = { "Green", "Red", "Blue" }; // answer for low, mid, high
    static readonly Color[] ColorValues =
    {
        new Color(0.2f, 0.7f, 0.3f), new Color(0.8f, 0.2f, 0.2f), new Color(0.25f, 0.4f, 0.9f)
    };

    readonly Queue<int> remaining = new Queue<int>();
    AudioClip[] clips;
    string status = "";
    int solvedCount;

    void Awake()
    {
        if (string.IsNullOrEmpty(panelHint))
            panelHint = "Listen to the tone, then pick the door colour from the wall chart.";
    }

    protected override void OnOpened()
    {
        if (clips == null)
        {
            clips = new AudioClip[Freq.Length];
            for (int i = 0; i < Freq.Length; i++) clips[i] = ToneUtil.Make("tone_" + i, Freq[i], 1.0f);
        }
        Restart();
    }

    void Restart()
    {
        remaining.Clear();
        foreach (int s in sequence) remaining.Enqueue(s);
        solvedCount = 0;
        status = "Press Play tone.";
    }

    void PlayCurrent()
    {
        if (remaining.Count == 0) return;
        ToneUtil.PlayAt(clips[remaining.Peek()], transform.position, 1f);
        // Noisy on purpose: the Tuning Fork rings out (GDD noise table: 10).
        NoiseSystem.Emit(transform.position, NoiseLevels.Puzzle, user != null ? user.transform.root.gameObject : null);
    }

    void Answer(int colorIndex)
    {
        if (remaining.Count == 0) return;

        int tone = remaining.Peek();
        if (tone == colorIndex) // colour index matches tone index: low = Green (0), mid = Red (1), high = Blue (2)
        {
            remaining.Dequeue();
            solvedCount++;
            if (remaining.Count == 0)
            {
                ClosePanel();
                Solve(user);
            }
            else status = "Correct. Next tone.";
        }
        else
        {
            Restart();
            status = "Wrong door. The water ripples. Start over.";
        }
    }

    protected override void DrawPanel(Rect panel)
    {
        GUI.Label(new Rect(panel.x, panel.y + 105, panel.width, 50), $"Tone {Mathf.Min(solvedCount + 1, sequence.Length)} of {sequence.Length}", BigStyle);

        if (GUI.Button(new Rect(panel.x + panel.width / 2f - 90, panel.y + 170, 180, 46), "Play tone", ButtonStyle)) PlayCurrent();

        float w = 130f, gap = 12f;
        float total = 3 * w + 2 * gap;
        float x = panel.x + (panel.width - total) / 2f;
        for (int i = 0; i < 3; i++)
        {
            GUI.color = ColorValues[i];
            if (GUI.Button(new Rect(x + i * (w + gap), panel.y + 250, w, 80), ColorNames[i], ButtonStyle)) Answer(i);
        }
        GUI.color = Color.white;

        GUI.Label(new Rect(panel.x + 20, panel.yMax - 90, panel.width - 40, 40), status, TextStyle);
    }
}
