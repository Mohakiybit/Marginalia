using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One carried item and its current state.</summary>
public class ItemEntry
{
    public ItemData data;
    public ItemState state = ItemState.Raw;
    public int charges;
}

/// <summary>
/// Player inventory. A Dictionary (itemId -> entry) gives fast lookups,
/// and a List keeps slot order for the 1 to 5 keys.
/// A second Dictionary holds the combine recipes (GDD: Dictionary for combining).
/// Put on the Player object.
/// </summary>
public class Inventory : MonoBehaviour
{
    public const int MaxSlots = 5;

    [Tooltip("Optional. Lets two armed items combine into a new weapon.")]
    [SerializeField] RecipeBook recipeBook;

    readonly Dictionary<string, ItemEntry> items = new Dictionary<string, ItemEntry>();
    readonly List<string> slotOrder = new List<string>();
    readonly Dictionary<string, ItemData> recipeMap = new Dictionary<string, ItemData>();

    public int SelectedSlot { get; private set; } = -1;
    public int Count => slotOrder.Count;

    /// <summary>Fires whenever items, state, charges or selection change.</summary>
    public event Action OnChanged;

    void Awake()
    {
        if (recipeBook == null || recipeBook.recipes == null) return;
        foreach (RecipeBook.Recipe r in recipeBook.recipes)
        {
            if (r == null || r.result == null || string.IsNullOrEmpty(r.itemA) || string.IsNullOrEmpty(r.itemB)) continue;
            recipeMap[RecipeKey(r.itemA, r.itemB)] = r.result;
        }
    }

    void Update()
    {
        if (PauseMenu.Paused || UIFocus.Active || PlayerHealth.Frozen) return;

        // Keys 1 to 5 select a slot (GDD controls)
        for (int i = 0; i < MaxSlots; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(i);
        }
    }

    // "a+b" and "b+a" give the same key.
    static string RecipeKey(string a, string b)
    {
        return string.CompareOrdinal(a, b) <= 0 ? a + "+" + b : b + "+" + a;
    }

    public bool Has(string id) => items.ContainsKey(id);

    public bool TryGet(string id, out ItemEntry entry) => items.TryGetValue(id, out entry);

    public ItemEntry GetSlot(int slot)
    {
        if (slot < 0 || slot >= slotOrder.Count) return null;
        return items[slotOrder[slot]];
    }

    public ItemEntry GetSelected() => GetSlot(SelectedSlot);

    public bool Add(ItemData data)
    {
        if (data == null || items.ContainsKey(data.itemId)) return false;
        if (slotOrder.Count >= MaxSlots) return false;

        items[data.itemId] = new ItemEntry { data = data, state = ItemState.Raw, charges = 0 };
        slotOrder.Add(data.itemId);

        if (SelectedSlot < 0) SelectedSlot = 0; // auto-select the first item

        // A puzzle may have been solved before you found the item: it arrives already working.
        if (GameProgress.ConsumePreArm(data.itemId)) Arm(data.itemId);

        OnChanged?.Invoke();
        return true;
    }

    public void Select(int slot)
    {
        if (slot < 0 || slot >= slotOrder.Count) return;
        SelectedSlot = slot;
        OnChanged?.Invoke();
    }

    /// <summary>
    /// Call this from a puzzle when the clue is solved.
    /// Example: inventory.Arm("camera");
    /// </summary>
    public bool Arm(string id)
    {
        if (!items.TryGetValue(id, out ItemEntry entry) || entry.state == ItemState.Armed) return false;
        entry.state = ItemState.Armed;
        entry.charges = entry.data.armedCharges;
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Spend one charge of the selected item. Returns false if it can't be used.</summary>
    public bool UseSelected() => UseEntry(GetSelected());

    /// <summary>Spend one charge of a specific item (used by the Mirror, which stays raised while you swap slots).</summary>
    public bool UseEntry(ItemEntry entry)
    {
        if (entry == null || entry.state != ItemState.Armed) return false;

        if (entry.data.armedCharges > 0)
        {
            if (entry.charges <= 0) return false;
            entry.charges--;
            OnChanged?.Invoke();
        }
        return true;
    }

    /// <summary>
    /// Combine two armed items into the weapon listed in the RecipeBook.
    /// Both items are removed and the result is added already armed.
    /// Returns a short message for the player either way.
    /// </summary>
    public bool TryCombine(int slotA, int slotB, out string message)
    {
        message = "Nothing happens.";
        ItemEntry a = GetSlot(slotA);
        ItemEntry b = GetSlot(slotB);
        if (a == null || b == null || a == b) return false;

        if (a.state != ItemState.Armed || b.state != ItemState.Armed)
        {
            message = "Both items need to work first.";
            return false;
        }

        if (!recipeMap.TryGetValue(RecipeKey(a.data.itemId, b.data.itemId), out ItemData result))
        {
            message = "Those don't fit together.";
            return false;
        }
        if (items.ContainsKey(result.itemId))
        {
            message = "You already have that.";
            return false;
        }

        items.Remove(a.data.itemId);
        items.Remove(b.data.itemId);
        slotOrder.Remove(a.data.itemId);
        slotOrder.Remove(b.data.itemId);

        Add(result);
        Arm(result.itemId);
        SelectedSlot = slotOrder.IndexOf(result.itemId);
        OnChanged?.Invoke();

        message = $"Combined into: {result.displayName}";
        return true;
    }
}
