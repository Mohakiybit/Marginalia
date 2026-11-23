using UnityEngine;

/// <summary>
/// A key item that is not an inventory item: the Vault key.
/// Taking it sets a progress flag (the exit door checks that flag).
/// Optionally it sounds an alarm: very loud noise, and the Curator is enraged for a while.
/// </summary>
public class FlagPickup : MonoBehaviour, IInteractable
{
    [SerializeField] string displayName = "Vault key";
    [SerializeField] string flagName = "vault_key";
    [TextArea(1, 4)] [SerializeField] string message = "You take the key. Somewhere, a bell begins to ring.";
    [SerializeField] AudioClip pickupSound;

    [Header("Alarm")]
    [SerializeField] bool raiseAlarm = true;
    [SerializeField] float enrageSeconds = 25f;
    [SerializeField] AudioClip alarmSound;

    public string Prompt => $"[E] Take {displayName}";

    public void Interact(Interactor who)
    {
        GameProgress.SetFlag(flagName);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 1f);
        who.ShowMessage(message, 5f);

        if (raiseAlarm)
        {
            if (alarmSound != null) AudioSource.PlayClipAtPoint(alarmSound, transform.position, 1f);
            NoiseSystem.Emit(transform.position, NoiseLevels.TuningFork, who.transform.root.gameObject);
            foreach (CuratorAI c in CuratorAI.All) c.Enrage(enrageSeconds);
        }

        Destroy(gameObject);
    }
}
