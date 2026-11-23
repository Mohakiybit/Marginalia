using UnityEngine;

/// <summary>
/// A small pickup that is counted rather than placed in the inventory: film pieces, batteries.
/// Optionally arms an item when the count reaches a number (2 batteries arm the UV Lantern).
/// </summary>
public class CollectiblePickup : MonoBehaviour, IInteractable
{
    [SerializeField] string displayName = "Film";
    [SerializeField] string counterName = "film";
    [Tooltip("Total of this kind in the level, only used for the message (1 / 3).")]
    [SerializeField] int totalInLevel = 3;

    [Header("Optional: arm an item at this count")]
    [SerializeField] string armItemId = "";
    [SerializeField] int armAtCount = 0;

    [SerializeField] AudioClip pickupSound;

    public string Prompt => $"[E] Take {displayName}";

    public void Interact(Interactor who)
    {
        int count = GameProgress.AddCounter(counterName, 1);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.8f);

        string msg = $"{displayName}: {count} / {totalInLevel}";

        if (!string.IsNullOrEmpty(armItemId) && armAtCount > 0 && count >= armAtCount)
        {
            Inventory inv = who.Inventory;
            if (inv == null || !inv.Arm(armItemId)) GameProgress.PreArm(armItemId);
            msg += "  (something is now ready to use)";
        }

        who.ShowMessage(msg, 3f);
        Destroy(gameObject);
    }
}
