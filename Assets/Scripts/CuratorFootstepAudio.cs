using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 3D footsteps for the Curator. Louder and closer together as he gets
/// faster, and they get louder as he approaches because the AudioSource
/// is fully 3D (GDD: "footsteps getting louder as he gets closer").
/// Setup: add to the Curator object and drag footstep clips into the slots.
/// An AudioSource is added automatically and configured in code.
/// </summary>
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(CuratorAI))]
[RequireComponent(typeof(NavMeshAgent))]
public class CuratorFootstepAudio : MonoBehaviour
{
    [Header("Clips (mono clips work best for 3D)")]
    [SerializeField] AudioClip[] footstepClips;

    [Header("3D sound")]
    [Tooltip("Full volume inside this distance (meters).")]
    [SerializeField] float minDistance = 2f;
    [Tooltip("Inaudible beyond this distance (meters).")]
    [SerializeField] float maxDistance = 25f;

    [Header("Steps")]
    [SerializeField] float strideLength = 1.8f;
    [SerializeField] float patrolVolume = 0.5f;
    [SerializeField] float investigateVolume = 0.8f;
    [SerializeField] float chaseVolume = 1.0f;

    [Header("Heavy creature feel")]
    [Tooltip("Lower than the player's footsteps so he sounds big.")]
    [SerializeField] float pitchMin = 0.65f;
    [SerializeField] float pitchMax = 0.78f;

    CuratorAI curator;
    NavMeshAgent agent;
    AudioSource source;
    Vector3 lastPos;
    float distanceAccumulated;
    int lastClipIndex = -1;

    void Awake()
    {
        curator = GetComponent<CuratorAI>();
        agent = GetComponent<NavMeshAgent>();
        source = GetComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 1f;                         // fully 3D
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.dopplerLevel = 0f;                         // no pitch warping as he moves
        source.spread = 30f;

        lastPos = transform.position;
    }

    void Update()
    {
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        lastPos = transform.position;

        bool silent = curator.State == CuratorState.Stunned
                   || curator.State == CuratorState.Asleep
                   || agent.velocity.sqrMagnitude < 0.05f;

        if (silent)
        {
            distanceAccumulated = 0f;
            return;
        }

        distanceAccumulated += delta.magnitude;
        if (distanceAccumulated >= strideLength)
        {
            distanceAccumulated -= strideLength;
            PlayStep();
        }
    }

    float CurrentVolume()
    {
        switch (curator.State)
        {
            case CuratorState.Chase: return chaseVolume;
            case CuratorState.Investigate: return investigateVolume;
            default: return patrolVolume;
        }
    }

    void PlayStep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;

        int index = Random.Range(0, footstepClips.Length);
        if (footstepClips.Length > 1 && index == lastClipIndex)
            index = (index + 1) % footstepClips.Length;
        lastClipIndex = index;

        source.pitch = Random.Range(pitchMin, pitchMax);
        source.PlayOneShot(footstepClips[index], CurrentVolume());
    }

    // Shows hearing range in the Scene view when the Curator is selected.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, minDistance);
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}
