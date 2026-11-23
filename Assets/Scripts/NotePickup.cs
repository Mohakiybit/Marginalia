using UnityEngine;

/// <summary>
/// A note lying in the world. Press E to read it. It is added to the journal.
/// Setup: put on an object with a Collider and fill in the text.
/// </summary>
public class NotePickup : MonoBehaviour, IInteractable
{
    [SerializeField] string noteId = "note";
    [SerializeField] string title = "A note";
    [TextArea(3, 12)] [SerializeField] string body = "";
    [Tooltip("Text only visible with the armed UV Lantern. Leave empty for none.")]
    [TextArea(1, 6)] [SerializeField] string hiddenInk = "";
    [Tooltip("Written backwards. The player reads it in the mirror.")]
    [SerializeField] bool backwards;
    [SerializeField] AudioClip pickupSound;

    public string Prompt => "[E] Read note";

    public void Interact(Interactor who)
    {
        Journal journal = Journal.Instance;
        if (journal == null)
        {
            who.ShowMessage("There is no journal in the scene (add Journal to the Player).");
            return;
        }

        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.8f);

        journal.Collect(new Note
        {
            id = noteId,
            title = title,
            body = body,
            hiddenInk = hiddenInk,
            backwards = backwards
        });
        Destroy(gameObject);
    }
}
