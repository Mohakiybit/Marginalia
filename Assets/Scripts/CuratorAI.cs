using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum CuratorState { Patrol, Investigate, Chase, Stunned, Asleep }

/// <summary>
/// The Curator: blind, hunts by sound (GDD Exhibit VI).
/// Patrol -> Investigate (loudest noise heard) -> Chase (close and loud).
/// Stunned / Asleep are set by weapons through Stun() and Sleep().
///
/// If the scene has a RoomGraph, he patrols room to room along the graph and ignores noise
/// he cannot get to (locked doors). Safe rooms (lit lamp) stop a chase.
/// Without a RoomGraph he falls back to the Patrol Points list.
///
/// Setup: put on a capsule with a NavMeshAgent. The player is found automatically.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class CuratorAI : MonoBehaviour
{
    /// <summary>All active Curators (doors and weapons use this instead of searching the scene).</summary>
    public static readonly List<CuratorAI> All = new List<CuratorAI>();

    [Header("Patrol (only used when there is no RoomGraph)")]
    [SerializeField] Transform[] patrolPoints;
    [SerializeField] float waitAtPoint = 2f;

    [Header("Speeds (m/s). Player: crouch 1.5, walk 3.0, sprint 5.5")]
    [SerializeField] float patrolSpeed = 2.0f;
    [SerializeField] float investigateSpeed = 3.5f;
    [SerializeField] float chaseSpeed = 4.5f; // faster than a walk, slower than a sprint
    [Tooltip("Speed multiplier while enraged (the Vault alarm). Keep chase speed x this below player sprint.")]
    [SerializeField] float enrageMultiplier = 1.15f;

    [Header("Hearing")]
    [Tooltip("Meters of hearing range per point of loudness. Keep the same as PlayerDebugOverlay.")]
    [SerializeField] float metersPerNoiseUnit = 3f;
    [Tooltip("Ignore noises older than this (seconds) when deciding.")]
    [SerializeField] float noiseMemory = 4f;

    [Header("Chase")]
    [SerializeField] float chaseDistance = 8f;
    [Tooltip("Player noise must be at least this loud to start a chase (3 = walking).")]
    [SerializeField] float chaseNoiseMin = 3f;
    [SerializeField] float loseTrackAfter = 3f;

    [Header("Attack")]
    [SerializeField] float attackRange = 1.4f;
    [SerializeField] float attackCooldown = 1.5f;

    [Header("Focused Beam")]
    [Tooltip("Seconds of beam light needed to banish him.")]
    [SerializeField] float banishSeconds = 4f;

    [Header("Audio / debug")]
    [SerializeField] AudioClip alertSound;
    [SerializeField] bool showDebugLabel = false;

    [SerializeField] PlayerMovement player;

    public CuratorState State { get; private set; } = CuratorState.Patrol;
    public bool IsEnraged => enrageTimer > 0f;

    /// <summary>Fires when the Curator hits the player. The health system listens to this.</summary>
    public static event Action OnHitPlayer;

    /// <summary>
    /// Set by the player's WeaponUser (Mirror Shard). Asked right before a hit lands;
    /// if it returns true the attack is blocked and OnHitPlayer does not fire.
    /// </summary>
    public static Func<CuratorAI, bool> ShieldCheck;

    NavMeshAgent agent;
    readonly NoiseHeap heard = new NoiseHeap();

    int patrolIndex;
    float waitTimer;
    float stateTimer;       // stun/sleep time left
    float loseTimer;
    float attackTimer;
    float enrageTimer;
    float burnAmount;
    float lastBurnTime = -10f;
    float baseSpeed;
    Vector3 investigateTarget;

    Vector3 startPosition;

    void Awake()
    {
        startPosition = transform.position;
        agent = GetComponent<NavMeshAgent>();
        if (player == null) player = FindUtil.First<PlayerMovement>();
    }

    void OnEnable()
    {
        NoiseSystem.OnNoise += OnNoiseHeard;
        if (!All.Contains(this)) All.Add(this);
    }

    void OnDisable()
    {
        NoiseSystem.OnNoise -= OnNoiseHeard;
        All.Remove(this);
    }

    void Start()
    {
        if (!agent.isOnNavMesh)
            Debug.LogWarning("CuratorAI: the agent is not on the NavMesh. Lower him to the floor and re-bake.", this);

        if (RoomGraph.Instance == null)
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                Debug.LogWarning("CuratorAI: no Patrol Points assigned and no RoomGraph, so he will only move when he hears noise.", this);
            else
            {
                foreach (Transform p in patrolPoints)
                {
                    if (p == null) { Debug.LogWarning("CuratorAI: a Patrol Points slot is empty.", this); continue; }
                    if (p.IsChildOf(transform))
                        Debug.LogWarning($"CuratorAI: patrol point '{p.name}' is a child of the Curator, so it moves with him. Move it out to the scene root.", this);
                }
            }
        }

        GoToPatrolPoint();
    }

    void SetSpeed(float v)
    {
        baseSpeed = v;
        agent.speed = v * (enrageTimer > 0f ? enrageMultiplier : 1f);
    }

    // Only keep noises that are within hearing range of the Curator, and that he can actually get to.
    void OnNoiseHeard(NoiseEvent e)
    {
        if (e.Source == gameObject) return;
        if (State == CuratorState.Stunned || State == CuratorState.Asleep) return;

        float range = e.Loudness * metersPerNoiseUnit;
        if (enrageTimer > 0f) range *= 1.5f;
        if ((e.Position - transform.position).sqrMagnitude > range * range) return;

        RoomGraph graph = RoomGraph.Instance;
        if (graph != null && !graph.CanCuratorInvestigate(transform.position, e.Position)) return;

        heard.Push(e);
    }

    void Update()
    {
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;

        if (enrageTimer > 0f)
        {
            enrageTimer -= Time.deltaTime;
            agent.speed = baseSpeed * (enrageTimer > 0f ? enrageMultiplier : 1f);
        }

        // The beam damage fades if you stop shining it.
        if (burnAmount > 0f && Time.time - lastBurnTime > 1.5f) burnAmount = Mathf.Max(0f, burnAmount - Time.deltaTime);

        if (!agent.isOnNavMesh) return;

        switch (State)
        {
            case CuratorState.Stunned:
            case CuratorState.Asleep:
                TickDisabled();
                break;
            case CuratorState.Patrol:
                CheckForNoise();
                TickPatrol();
                break;
            case CuratorState.Investigate:
                CheckForNoise();
                TickInvestigate();
                break;
            case CuratorState.Chase:
                TickChase();
                break;
        }
    }

    // ---------- Patrol ----------
    void TickPatrol()
    {
        bool hasGraph = RoomGraph.Instance != null;
        if (!hasGraph && (patrolPoints == null || patrolPoints.Length == 0)) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                if (!hasGraph) patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                GoToPatrolPoint();
            }
        }
    }

    void GoToPatrolPoint()
    {
        State = CuratorState.Patrol;
        SetSpeed(patrolSpeed);
        waitTimer = waitAtPoint;

        RoomGraph graph = RoomGraph.Instance;
        if (graph != null)
        {
            RoomNode here = graph.RoomAt(transform.position);
            RoomNode next = graph.PickPatrolRoom(here);
            if (next != null && agent.isOnNavMesh)
            {
                agent.SetDestination(next.RandomPatrolPoint());
                return;
            }
        }

        if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[patrolIndex] != null && agent.isOnNavMesh)
            agent.SetDestination(patrolPoints[patrolIndex].position);
    }

    // ---------- Hearing (uses the heap) ----------
    void CheckForNoise()
    {
        // Pop the loudest recent noise, throw the rest away.
        NoiseEvent loudest = default;
        bool found = false;
        while (heard.TryPop(out NoiseEvent e))
        {
            if (Time.time - e.Time > noiseMemory) continue; // too old
            loudest = e;
            found = true;
            break;
        }
        heard.Clear();

        if (found)
        {
            investigateTarget = loudest.Position;
            State = CuratorState.Investigate;
            SetSpeed(investigateSpeed);
            agent.SetDestination(investigateTarget);
        }

        TryStartChase();
    }

    void TickInvestigate()
    {
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            // Nothing here. Go back to patrol.
            GoToPatrolPoint();
        }
    }

    // ---------- Chase ----------
    bool PlayerIsSafe()
    {
        RoomGraph graph = RoomGraph.Instance;
        return graph != null && player != null && graph.IsInSafeRoom(player.transform.position);
    }

    void TryStartChase()
    {
        if (player == null || PlayerIsSafe()) return;
        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist <= chaseDistance && player.CurrentNoise >= chaseNoiseMin)
        {
            State = CuratorState.Chase;
            SetSpeed(chaseSpeed);
            loseTimer = loseTrackAfter;
            if (alertSound != null) AudioSource.PlayClipAtPoint(alertSound, transform.position, 1f);
        }
    }

    void TickChase()
    {
        if (player == null) { GoToPatrolPoint(); return; }

        // A lit lamp room is a refuge: he gives up at the door.
        if (PlayerIsSafe())
        {
            GoToPatrolPoint();
            return;
        }

        float dist = Vector3.Distance(transform.position, player.transform.position);
        bool loud = player.CurrentNoise >= chaseNoiseMin;

        // Blind: only follows while the player keeps making noise nearby.
        if (loud && dist <= chaseDistance * 1.5f) loseTimer = loseTrackAfter;
        else loseTimer -= Time.deltaTime;

        if (loseTimer <= 0f)
        {
            investigateTarget = player.transform.position;
            State = CuratorState.Investigate;
            SetSpeed(investigateSpeed);
            agent.SetDestination(investigateTarget);
            return;
        }

        agent.SetDestination(player.transform.position);

        if (dist <= attackRange && attackTimer <= 0f)
        {
            attackTimer = attackCooldown;
            if (ShieldCheck != null && ShieldCheck(this)) return; // Mirror Shard blocked it
            OnHitPlayer?.Invoke();
        }
    }

    // ---------- Called when the player dies and respawns ----------
    public void ResetToStart()
    {
        heard.Clear();
        burnAmount = 0f;
        if (!agent.isOnNavMesh) return;
        agent.isStopped = false;
        agent.Warp(startPosition);
        patrolIndex = 0;
        attackTimer = attackCooldown;
        GoToPatrolPoint();
    }

    // ---------- Mirror Shard: knocked back and staggered ----------
    public void Repel(float seconds, Vector3 from)
    {
        Vector3 away = transform.position - from;
        away.y = 0f;
        if (away.sqrMagnitude > 0.001f && agent.isOnNavMesh)
            agent.Move(away.normalized * 2f);
        Disable(CuratorState.Stunned, seconds);
    }

    // ---------- Weapons call these ----------
    public void Stun(float seconds)  { Disable(CuratorState.Stunned, seconds); }
    public void Sleep(float seconds) { Disable(CuratorState.Asleep, seconds); }

    /// <summary>
    /// Focused Beam: called every frame while the beam is on him. He is held in place while lit.
    /// If canBanish is true, enough light drives him out of the Archive for good.
    /// </summary>
    public void Burn(float dt, bool canBanish)
    {
        lastBurnTime = Time.time;
        Disable(CuratorState.Stunned, 0.4f);
        if (!canBanish) return;

        burnAmount += dt;
        if (burnAmount >= banishSeconds) Banish();
    }

    public void Banish()
    {
        GameProgress.SetFlag("curator_banished");
        heard.Clear();
        gameObject.SetActive(false);
    }

    /// <summary>The Vault alarm: faster and hears further for a while.</summary>
    public void Enrage(float seconds)
    {
        enrageTimer = Mathf.Max(enrageTimer, seconds);
        agent.speed = baseSpeed * enrageMultiplier;
    }

    void Disable(CuratorState s, float seconds)
    {
        State = s;
        stateTimer = seconds;
        if (agent.isOnNavMesh) agent.isStopped = true;
        heard.Clear();
    }

    void TickDisabled()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            agent.isStopped = false;
            GoToPatrolPoint();
        }
    }

    // ---------- Debug ----------
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    void OnGUI()
    {
        if (!showDebugLabel) return;
        GUI.color = Color.white;
        GUI.Label(new Rect(12, Screen.height - 30, 300, 20), $"Curator: {State}{(IsEnraged ? " (enraged)" : "")}");
    }
}
