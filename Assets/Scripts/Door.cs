using UnityEngine;

/// <summary>
/// A door between two rooms (an edge in the room graph).
///  - Opening or closing it makes noise 5 (GDD noise table).
///  - It can be locked until a puzzle unlocks it, or until the player has a progress flag
///    (the vault key opens the exit).
///  - The Curator opens unlocked doors by himself when he walks up to them.
/// Setup: the Door object is the HINGE. Put the door's mesh (with a Collider) as a child,
/// extending from the hinge along local +X.
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Header("Rooms this door connects (the room graph edge)")]
    public RoomNode roomA;
    public RoomNode roomB;

    [Header("Lock")]
    [SerializeField] bool locked;
    [Tooltip("Progress flag that unlocks this door when you use it (for example vault_key). Empty = needs a puzzle.")]
    [SerializeField] string unlockFlag = "";
    [SerializeField] string lockedMessage = "It's locked.";
    [Tooltip("Opening this door ends the game. Used for the vault exit.")]
    [SerializeField] bool isExit;

    [Header("Motion")]
    [Tooltip("Degrees to swing open. Use a negative number to swing the other way.")]
    [SerializeField] float openAngle = 100f;
    [SerializeField] float swingSpeed = 180f;
    [Tooltip("The Curator opens the door when he is this close (meters).")]
    [SerializeField] float curatorOpenDistance = 3f;

    [Header("Sound")]
    [SerializeField] AudioClip openSound;
    [SerializeField] AudioClip closeSound;
    [SerializeField] AudioClip lockedSound;
    [SerializeField] AudioClip unlockSound;

    public bool IsLocked => locked;
    public bool IsOpen { get; private set; }

    Quaternion closedRotation;
    float angle;
    bool openedByCurator;
    float curatorGoneTimer;

    public string Prompt
    {
        get
        {
            if (locked) return GameProgress.HasFlag(unlockFlag) ? "[E] Unlock door" : "Locked";
            if (isExit) return "[E] Escape";
            return IsOpen ? "[E] Close door" : "[E] Open door";
        }
    }

    void Awake()
    {
        closedRotation = transform.localRotation;
    }

    public void Interact(Interactor who)
    {
        GameObject player = who.transform.root.gameObject;

        if (locked)
        {
            if (GameProgress.HasFlag(unlockFlag))
            {
                Unlock();
                who.ShowMessage("Unlocked.");
            }
            else
            {
                who.ShowMessage(lockedMessage);
                PlaySound(lockedSound);
                NoiseSystem.Emit(transform.position, 2f, player); // rattling the handle
                return;
            }
        }

        if (isExit)
        {
            GameManager.Win();
            return;
        }

        openedByCurator = false;
        SetOpen(!IsOpen);
        NoiseSystem.Emit(transform.position, NoiseLevels.OpenDoor, player);
    }

    public void Unlock()
    {
        if (!locked) return;
        locked = false;
        PlaySound(unlockSound);
    }

    void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        PlaySound(open ? openSound : closeSound);
    }

    void Update()
    {
        UpdateCuratorAutoOpen();

        float target = IsOpen ? openAngle : 0f;
        angle = Mathf.MoveTowards(angle, target, swingSpeed * Time.deltaTime);
        transform.localRotation = closedRotation * Quaternion.Euler(0f, angle, 0f);
    }

    // The Curator pushes through doors that are not locked.
    void UpdateCuratorAutoOpen()
    {
        if (locked) return;

        bool near = false;
        foreach (CuratorAI c in CuratorAI.All)
        {
            if (c == null) continue;
            Vector3 d = c.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude <= curatorOpenDistance * curatorOpenDistance) { near = true; break; }
        }

        if (near)
        {
            curatorGoneTimer = 1.5f;
            if (!IsOpen)
            {
                openedByCurator = true;
                SetOpen(true);
            }
        }
        else if (openedByCurator && IsOpen)
        {
            curatorGoneTimer -= Time.deltaTime;
            if (curatorGoneTimer <= 0f)
            {
                openedByCurator = false;
                SetOpen(false);
            }
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.9f);
    }
}
