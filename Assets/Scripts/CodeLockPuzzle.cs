using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A locker with a number pad (Mirror puzzle: the code is in the backwards note, read it in the mirror).
/// Digits go on a Stack, so "Undo" removes the last digit.
/// </summary>
public class CodeLockPuzzle : PanelPuzzle
{
    [SerializeField] string code = "417";

    readonly Stack<int> digits = new Stack<int>();
    string status = "";

    void Awake()
    {
        if (string.IsNullOrEmpty(panelHint))
            panelHint = "Enter the code. Undo removes the last digit.";
    }

    protected override void OnOpened()
    {
        digits.Clear();
        status = "";
    }

    string Entered()
    {
        int[] order = digits.ToArray();
        Array.Reverse(order);
        string s = "";
        foreach (int d in order) s += d;
        return s;
    }

    void Press(int d)
    {
        digits.Push(d);
        status = "";
        if (digits.Count < code.Length) return;

        if (Entered() == code)
        {
            ClosePanel();
            Solve(user);
        }
        else
        {
            digits.Clear();
            status = "Click. The locker stays shut.";
            NoiseSystem.Emit(transform.position, NoiseLevels.OpenDoor, user != null ? user.transform.root.gameObject : null);
        }
    }

    protected override void DrawPanel(Rect panel)
    {
        string shown = Entered().PadRight(code.Length, '_');
        string spaced = "";
        foreach (char c in shown) spaced += c + " ";
        GUI.Label(new Rect(panel.x, panel.y + 100, panel.width, 60), spaced, BigStyle);

        float size = 64f, gap = 8f;
        float startX = panel.x + (panel.width - (3 * size + 2 * gap)) / 2f;
        float startY = panel.y + 170f;

        for (int n = 1; n <= 9; n++)
        {
            int col = (n - 1) % 3, row = (n - 1) / 3;
            if (GUI.Button(new Rect(startX + col * (size + gap), startY + row * (size + gap), size, size), n.ToString(), ButtonStyle)) Press(n);
        }

        float lastY = startY + 3 * (size + gap);
        if (GUI.Button(new Rect(startX, lastY, size, size), "Undo", ButtonStyle) && digits.Count > 0) { digits.Pop(); status = ""; }
        if (GUI.Button(new Rect(startX + size + gap, lastY, size, size), "0", ButtonStyle)) Press(0);

        GUI.Label(new Rect(panel.x + 20, panel.yMax - 62, panel.width - 40, 26), status, TextStyle);
    }
}
