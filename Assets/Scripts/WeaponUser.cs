using UnityEngine;

/// <summary>
/// Left-click uses the selected, armed item.
///   Flash:  stuns the Curator if he is inside the cone and in line of sight.
///   Sleep:  same check, but puts him to sleep (Music Box; use a 360 cone).
///   Mirror: raises the mirror for a few seconds. If the Curator attacks while
///           it is up, the charge is repelled and one mirror charge is used.
///   Decoy:  Tuning Fork. Makes a loud noise where you aim, to pull him away.
/// C combines the selected item with the next slot (needs a RecipeBook).
/// Setup: add to the Main Camera. Inventory is found on the Player parent.
/// </summary>
public class WeaponUser : MonoBehaviour
{
    [SerializeField] Inventory inventory;
    [SerializeField] Interactor interactor;
    [Tooltip("Layers that block sight (walls, shelves). Include the Curator's layer too.")]
    [SerializeField] LayerMask sightMask = ~0;
    [SerializeField] float cooldown = 0.6f;
    [Tooltip("Noise made when using a Flash or Sleep weapon.")]
    [SerializeField] float fireNoise = 2f;

    [Header("Mirror Shard")]
    [Tooltip("The mirror only blocks a Curator this close.")]
    [SerializeField] float mirrorRange = 3f;
    [Tooltip("Degrees, full angle, in front of you that the mirror covers.")]
    [SerializeField] float mirrorCone = 100f;
    [Tooltip("How long the Curator is staggered after a block (seconds).")]
    [SerializeField] float repelStunSeconds = 3f;

    AudioSource audioSource;
    float cooldownTimer;
    float flashAlpha;
    float shieldTimer;
    float shieldDuration = 1f;
    float blockFlash;
    ItemEntry shieldEntry;
    Light beamLight;
    bool beamOn;
    bool beamDeadWarned;
    float beamTimer;

    /// <summary>Used by the HUD (0 to 1) to show how long the mirror stays up.</summary>
    public float ShieldFraction => shieldTimer > 0f ? Mathf.Clamp01(shieldTimer / shieldDuration) : 0f;

    void Awake()
    {
        if (inventory == null) inventory = GetComponentInParent<Inventory>();
        if (interactor == null) interactor = GetComponent<Interactor>();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    void OnEnable()  { CuratorAI.ShieldCheck = TryBlock; }
    void OnDisable() { CuratorAI.ShieldCheck = null; UVReveal.Active = false; }

    void Update()
    {
        beamOn = false;
        ItemEntry selected = inventory != null ? inventory.GetSelected() : null;
        UVReveal.Active = selected != null && selected.state == ItemState.Armed && selected.data.revealsInk
                          && (selected.data.armedCharges <= 0 || selected.charges > 0);

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (flashAlpha > 0f) flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 2.5f);
        if (blockFlash > 0f) blockFlash = Mathf.MoveTowards(blockFlash, 0f, Time.deltaTime * 3f);
        if (shieldTimer > 0f) shieldTimer -= Time.deltaTime;

        if (PauseMenu.Paused || UIFocus.Active || PlayerHealth.Frozen || Interactor.IsInspecting || inventory == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        if (Input.GetKeyDown(KeyCode.C)) TryCombineKey();

        // Beam items are held, not clicked.
        if (selected != null && selected.state == ItemState.Armed && selected.data.weaponType == WeaponType.Beam)
        {
            HandleBeam(selected);
            return;
        }

        if (cooldownTimer > 0f || !Input.GetMouseButtonDown(0)) return;

        ItemEntry item = selected;
        if (item == null) return;

        if (item.state != ItemState.Armed)
        {
            Say("It doesn't work yet. Inspect it (Q) for a clue.");
            return;
        }

        ItemData data = item.data;
        if (data.weaponType == WeaponType.None)
        {
            Say("Nothing happens.");
            return;
        }

        // The mirror costs a charge only when it actually blocks something.
        if (data.weaponType == WeaponType.Mirror)
        {
            RaiseMirror(item);
            return;
        }

        if (!inventory.UseSelected())
        {
            Say("Out of charges.");
            return;
        }

        cooldownTimer = cooldown;
        Play(data.useSound);

        if (data.weaponType == WeaponType.Decoy) FireDecoy(data);
        else FireAtCurator(data);
    }

    // ---------- Flash and Sleep ----------
    void FireAtCurator(ItemData data)
    {
        if (data.weaponType == WeaponType.Flash) flashAlpha = 1f;

        NoiseSystem.Emit(transform.position, fireNoise, transform.root.gameObject);

        CuratorAI curator = FindCuratorInCone(data);
        if (curator == null)
        {
            Say("Missed.");
            return;
        }

        if (data.weaponType == WeaponType.Flash) curator.Stun(data.effectSeconds);
        else if (data.weaponType == WeaponType.Sleep) curator.Sleep(data.effectSeconds);
        Say("Hit!");
    }

    // ---------- UV Lantern / Focused Beam ----------
    void HandleBeam(ItemEntry item)
    {
        if (!Input.GetMouseButton(0))
        {
            beamTimer = 0f;
            beamDeadWarned = false;
            return;
        }

        bool hasPower = item.data.armedCharges <= 0 || item.charges > 0;
        if (!hasPower)
        {
            if (!beamDeadWarned) { Say("The batteries are dead."); beamDeadWarned = true; }
            return;
        }

        beamOn = true;
        EnsureBeamLight(item.data);

        // 1 charge per second of light
        if (item.data.armedCharges > 0)
        {
            beamTimer += Time.deltaTime;
            if (beamTimer >= 1f)
            {
                beamTimer -= 1f;
                inventory.UseEntry(item);
            }
        }

        CuratorAI c = FindCuratorInCone(item.data);
        if (c != null) c.Burn(Time.deltaTime, item.data.banishes);
    }

    void EnsureBeamLight(ItemData data)
    {
        if (beamLight == null)
        {
            GameObject go = new GameObject("BeamLight");
            go.transform.SetParent(transform, false);
            beamLight = go.AddComponent<Light>();
            beamLight.type = LightType.Spot;
            beamLight.shadows = LightShadows.None;
            beamLight.intensity = 6f;
        }
        beamLight.range = Mathf.Max(5f, data.effectRange);
        beamLight.spotAngle = Mathf.Clamp(data.coneAngle, 20f, 90f);
        beamLight.color = data.banishes ? new Color(0.85f, 0.92f, 1f) : new Color(0.6f, 0.35f, 1f);
    }

    void LateUpdate()
    {
        if (beamLight != null) beamLight.enabled = beamOn;
    }

    CuratorAI FindCuratorInCone(ItemData data)
    {
        foreach (CuratorAI c in CuratorAI.All)
        {
            Vector3 to = (c.transform.position + Vector3.up) - transform.position;
            if (to.magnitude > data.effectRange) continue;
            if (Vector3.Angle(transform.forward, to) > data.coneAngle * 0.5f) continue;

            // Line of sight: the first thing the ray hits must be the Curator.
            if (Physics.Raycast(transform.position, to.normalized, out RaycastHit hit,
                    data.effectRange, sightMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<CuratorAI>() == c) return c;
            }
        }
        return null;
    }

    // ---------- Tuning Fork ----------
    void FireDecoy(ItemData data)
    {
        Vector3 target;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit,
                data.effectRange, sightMask, QueryTriggerInteraction.Ignore))
            target = hit.point;
        else
            target = transform.position + transform.forward * data.effectRange;

        // GDD noise table: tuning fork decoy = 10. The sound happens where you aimed.
        NoiseSystem.Emit(target, NoiseLevels.TuningFork, transform.root.gameObject);
        Say("The fork rings out in the distance.");
    }

    // ---------- Mirror Shard ----------
    void RaiseMirror(ItemEntry item)
    {
        if (item.data.armedCharges > 0 && item.charges <= 0)
        {
            Say("The mirror is cracked.");
            return;
        }

        shieldEntry = item;
        shieldDuration = Mathf.Max(0.5f, item.data.effectSeconds);
        shieldTimer = shieldDuration;
        cooldownTimer = 0.3f;
        Play(item.data.useSound);
        Say("You raise the mirror.");
    }

    /// <summary>Called by the Curator right before he would hit you. True = attack blocked.</summary>
    bool TryBlock(CuratorAI curator)
    {
        if (shieldTimer <= 0f || shieldEntry == null || inventory == null) return false;

        Vector3 to = curator.transform.position - transform.position;
        to.y = 0f;
        if (to.magnitude > mirrorRange) return false;

        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (Vector3.Angle(fwd, to) > mirrorCone * 0.5f) return false;

        if (!inventory.UseEntry(shieldEntry))
        {
            shieldTimer = 0f;
            return false;
        }

        blockFlash = 1f;
        Play(shieldEntry.data.blockSound);
        curator.Repel(repelStunSeconds, transform.position);
        Say("Repelled!");

        if (shieldEntry.data.armedCharges > 0 && shieldEntry.charges <= 0)
        {
            Play(shieldEntry.data.crackSound);
            Say("The mirror cracks!");
            shieldTimer = 0f;
        }
        return true;
    }

    // ---------- Combine ----------
    void TryCombineKey()
    {
        if (inventory.Count < 2 || inventory.SelectedSlot < 0)
        {
            Say("You need two items to combine.");
            return;
        }
        int other = (inventory.SelectedSlot + 1) % inventory.Count;
        inventory.TryCombine(inventory.SelectedSlot, other, out string message);
        Say(message);
    }

    // ---------- Helpers ----------
    void Say(string text) { if (interactor != null) interactor.ShowMessage(text); }

    void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip);
    }

    // Screen effects. Replace with real UI or post-processing later.
    void OnGUI()
    {
        if (flashAlpha > 0f)
        {
            GUI.color = new Color(1f, 1f, 1f, flashAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }

        if (shieldTimer > 0f)
        {
            // A pale silver pane at the bottom of the screen while the mirror is up.
            float w = Screen.width * 0.34f;
            float h = Screen.height * 0.46f;
            Rect r = new Rect((Screen.width - w) / 2f, Screen.height - h, w, h);
            GUI.color = new Color(0.8f, 0.9f, 1f, 0.22f + 0.2f * blockFlash);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.95f, 1f, 0.5f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3f), Texture2D.whiteTexture);
        }

        GUI.color = Color.white;
    }
}
