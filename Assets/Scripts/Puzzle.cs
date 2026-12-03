using UnityEngine;

/// <summary>
/// Base class for every puzzle (GDD: "solve the clue and the item becomes a weapon").
/// When solved a puzzle can: arm an item, unlock doors, set a progress flag.
/// Solving is loud (noise 6, GDD noise table), so the Curator may come to check.
/// </summary>
public abstract class Puzzle : MonoBehaviour, IInteractable
{
    [Header("When solved")]
    [Tooltip("Id of the item to arm, for example camera. Empty = none.")]
    [SerializeField] protected string armItemId = "";
    [Tooltip("Doors that unlock.")]
    [SerializeField] protected Door[] unlocks;
    [Tooltip("Progress flag to set. Empty = none.")]
    [SerializeField] protected string setFlag = "";
    [Tooltip("Counter to raise when solved (for example bellpart). Empty = none.")]
    [SerializeField] protected string grantCounter = "";
    [SerializeField] protected int grantAmount = 1;
    [SerializeField] protected AudioClip solvedSound;
    [TextArea(1, 4)] [SerializeField] protected string solvedMessage = "Solved.";

    public bool Solved { get; private set; }

    public virtual string Prompt => Solved ? "" : "[E] Examine";

    public abstract void Interact(Interactor who);

    protected void Solve(Interactor who)
    {
        if (Solved) return;
        Solved = true;

        if (!string.IsNullOrEmpty(armItemId))
        {
            Inventory inventory = who != null ? who.Inventory : null;
            // If you don't have the item yet, it arms the moment you pick it up.
            if (inventory == null || !inventory.Arm(armItemId)) GameProgress.PreArm(armItemId);
        }

        if (unlocks != null)
        {
            foreach (Door d in unlocks)
            {
                if (d != null) d.Unlock();
            }
        }

        GameProgress.SetFlag(setFlag);
        if (!string.IsNullOrEmpty(grantCounter)) GameProgress.AddCounter(grantCounter, grantAmount);

        GameObject source = who != null ? who.transform.root.gameObject : null;
        NoiseSystem.Emit(transform.position, NoiseLevels.Puzzle, source);

        if (solvedSound != null) AudioSource.PlayClipAtPoint(solvedSound, transform.position, 1f);
        if (who != null) who.ShowMessage(solvedMessage, 5f);

        OnSolved();
    }

    protected virtual void OnSolved() { }
}
