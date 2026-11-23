using UnityEngine;

/// <summary>
/// Tracks whether a full-screen panel (journal, note, puzzle, win screen) is open.
/// While one is open, movement, mouse look, weapons, interaction and the 1 to 5 keys
/// are ignored, and the mouse cursor is free so panels can have clickable buttons.
/// Open() and Close() must be called in pairs.
/// </summary>
public static class UIFocus
{
    static int count;

    public static bool Active => count > 0;

    public static void Open()
    {
        count++;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Close()
    {
        count = Mathf.Max(0, count - 1);
        if (count == 0 && !PauseMenu.Paused)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    /// <summary>Called when a game scene starts, so a leftover count never locks the controls.</summary>
    public static void Reset()
    {
        count = 0;
    }
}
