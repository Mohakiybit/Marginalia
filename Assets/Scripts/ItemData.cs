using UnityEngine;

public enum ItemState { Raw, Armed }

/// <summary>What happens when the player left-clicks with this item armed.</summary>
public enum WeaponType
{
    None,
    Flash,   // Evidence Camera: stuns the Curator in a cone
    Sleep,   // Music Box: puts the Curator to sleep (use a wide cone for "nearby")
    Mirror,  // Mirror Shard: raise it, it repels the next charge (one charge per block)
    Decoy,   // Tuning Fork: makes a loud noise where you aim
    Beam     // UV Lantern / Focused Beam: hold left-click, uses 1 charge per second, holds the Curator in its light
}

/// <summary>
/// Data for one clue-weapon (Evidence Camera, Music Box, Mirror Shard...).
/// Create in Unity: right-click in Project > Create > Marginalia > Item.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Marginalia/Item")]
public class ItemData : ScriptableObject
{
    [Tooltip("Unique key used by the inventory Dictionary, e.g. 'camera'.")]
    public string itemId = "item";
    public string displayName = "Item";
    public Sprite icon;

    [Header("Text shown when inspecting (Q)")]
    [TextArea(2, 6)] public string rawDescription = "It barely works.";
    [TextArea(2, 8)] public string clueText = "The clue goes here.";
    [TextArea(2, 6)] public string armedDescription = "It works now.";

    [Header("Weapon")]
    [Tooltip("Uses once armed. 0 = unlimited. Mirror Shard = 3 blocks, Camera = film count.")]
    public int armedCharges = 3;
    public WeaponType weaponType = WeaponType.None;
    [Tooltip("Flash/Sleep: seconds the Curator is out. Mirror: seconds the mirror stays raised.")]
    public float effectSeconds = 4f;
    [Tooltip("Flash/Sleep: reach in meters. Decoy: how far away the noise can be placed.")]
    public float effectRange = 12f;
    [Tooltip("Flash/Sleep cone (degrees, full angle). Use 360 for the Music Box.")]
    public float coneAngle = 60f;

    [Header("Beam / UV")]
    [Tooltip("While this item is selected and armed, hidden UV ink shows in notes (UV Lantern).")]
    public bool revealsInk = false;
    [Tooltip("Beam only: enough light on the Curator banishes him (Focused Beam).")]
    public bool banishes = false;

    [Header("Sounds (optional)")]
    [Tooltip("Played when the weapon is used (flash, melody, fork strike, mirror raised).")]
    public AudioClip useSound;
    [Tooltip("Mirror only: played when a charge is repelled.")]
    public AudioClip blockSound;
    [Tooltip("Mirror only: played when the last charge is used up.")]
    public AudioClip crackSound;

    public string GetInspectText(ItemState state)
    {
        return state == ItemState.Armed
            ? armedDescription
            : rawDescription + "\n\n" + clueText;
    }
}
