using UnityEngine;

/// <summary>
/// Anything the player can look at and press E on (items, doors, lamps...).
/// </summary>
public interface IInteractable
{
    string Prompt { get; }
    void Interact(Interactor who);
}

/// <summary>
/// Put on a world object (with a Collider) to make it a pickup.
/// Assign an ItemData asset.
/// </summary>
public class PickupItem : MonoBehaviour, IInteractable
{
    [SerializeField] ItemData item;

    public ItemData Item => item;
    public string Prompt => item != null ? $"[E] Pick up {item.displayName}   [Q] Inspect" : "[E] (no Item assigned on " + name + ")";

    void Awake()
    {
        // Safety net: if the Item slot is empty (old scene, lost reference), find the asset by id.
        // The id comes from the object name, e.g. "Pickup_camera" -> "camera".
        if (item == null)
        {
            string id = name.StartsWith("Pickup_") ? name.Substring(7) : name;
            foreach (ItemData d in Resources.LoadAll<ItemData>("Items"))
                if (d != null && d.itemId == id) { item = d; break; }
        }
    }

    void Start()
    {
        if (item == null)
            Debug.LogError("PickupItem on '" + name + "' has no ItemData assigned. Select it in the Hierarchy and drag an asset from Assets/Resources/Items into the Item slot, or re-run Tools > Marginalia > Build Everything.", this);
    }

    public void Interact(Interactor who)
    {
        if (item == null) { who.ShowMessage("This pickup has no item assigned (see Console)."); return; }
        if (who.Inventory == null)
        {
            Debug.LogError("The Interactor has no Inventory. Add an Inventory component to the Player (same object as Interactor).", who);
            who.ShowMessage("The player has no Inventory component (see Console).");
            return;
        }

        if (who.Inventory.Has(item.itemId))
        {
            who.ShowMessage("You already have this.");
            return;
        }

        if (who.Inventory.Add(item))
        {
            who.ShowMessage($"Picked up: {item.displayName}");
            Destroy(gameObject);
        }
        else
        {
            who.ShowMessage("Your hands are full.");
        }
    }
}
