using UnityEngine;

/// <summary>
/// A puzzle that is solved by having the right things, not by a panel:
/// a progress flag and/or a collected count (for example three map pins, or three bell parts).
/// Use Grant Counter on the base Puzzle to hand out a new part when it is solved.
/// Optionally enrages every Curator for a while (ringing the bell).
/// </summary>
public class SocketPuzzle : Puzzle
{
    [Header("Needs")]
    [SerializeField] string promptText = "Examine";
    [Tooltip("Progress flag you must have. Empty = none.")]
    [SerializeField] string requiredFlag = "";
    [Tooltip("Counter you must have enough of (for example pin, bellpart). Empty = none.")]
    [SerializeField] string requiredCounter = "";
    [SerializeField] int requiredCount = 1;
    [TextArea(1, 4)] [SerializeField] string missingMessage = "Something is missing.";

    [Header("Extra")]
    [Tooltip("Seconds every Curator is enraged when this is solved. 0 = none.")]
    [SerializeField] float enrageSeconds = 0f;

    public override string Prompt => Solved ? "" : $"[E] {promptText}";

    public override void Interact(Interactor who)
    {
        if (Solved) return;

        if (!string.IsNullOrEmpty(requiredFlag) && !GameProgress.HasFlag(requiredFlag))
        {
            who.ShowMessage(missingMessage, 4f);
            return;
        }

        if (!string.IsNullOrEmpty(requiredCounter))
        {
            int have = GameProgress.GetCounter(requiredCounter);
            if (have < requiredCount)
            {
                who.ShowMessage($"{missingMessage} ({have} / {requiredCount})", 4f);
                return;
            }
        }

        Solve(who);

        if (enrageSeconds > 0f)
        {
            foreach (CuratorAI c in CuratorAI.All) c.Enrage(enrageSeconds);
        }
    }
}
