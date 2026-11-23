using UnityEngine;

/// <summary>
/// The mirror in the Stacks. Looking in it shows a backwards note the right way round
/// (Mirror Shard clue: "read it in the mirror to get a locker code").
/// </summary>
public class MirrorSurface : MonoBehaviour, IInteractable
{
    public string Prompt => "[E] Look in the mirror";

    public void Interact(Interactor who)
    {
        Journal journal = Journal.Instance;
        Note backwards = journal != null ? journal.FindBackwardsNote() : null;

        if (backwards == null)
        {
            who.ShowMessage("Your own pale face looks back. You have nothing to read here yet.");
            return;
        }

        journal.ShowTemporary("In the mirror: " + backwards.title, backwards.body);
        GameProgress.SetFlag("read_mirror");
    }
}
